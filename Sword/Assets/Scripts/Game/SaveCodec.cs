using System;
using System.Security.Cryptography;
using System.Text;

namespace Sword.Game
{
    /// <summary>
    /// 세이브 문자열을 암호화하고 되돌린다.
    ///
    /// <b>솔직히 말하면 이건 난독화지 보안이 아니다.</b> 열쇠가 앱 안에 같이 들어가는 이상
    /// 마음먹고 뜯는 사람은 뜯는다. 목적은 두 가지다 —
    /// 파일을 열어서 주문서 숫자를 눈으로 고치는 것을 막고, 망가진 세이브를 알아채는 것.
    ///
    /// 형식: <c>SW1.{base64(IV 16바이트 + AES-CBC 암호문)}</c>
    /// 평문 안에 SHA-256 앞 8바이트를 함께 넣어 복호화 후 변조를 확인한다.
    /// </summary>
    public static class SaveCodec
    {
        public const string Prefix = "SW1.";

        // 앱에 같이 들어가는 열쇠. 바꾸면 기존 세이브를 못 읽는다.
        static readonly byte[] Key =
        {
            0x53, 0x77, 0x6F, 0x72, 0x64, 0x30, 0x31, 0x2D,
            0x4B, 0x65, 0x79, 0x2D, 0x32, 0x30, 0x32, 0x36,
        };

        const int IvSize = 16;
        const int DigestSize = 8;

        public static string Encode(string plain)
        {
            if (plain == null) throw new ArgumentNullException(nameof(plain));

            byte[] body = Encoding.UTF8.GetBytes(plain);
            byte[] digest = Digest(body);

            var payload = new byte[DigestSize + body.Length];
            Buffer.BlockCopy(digest, 0, payload, 0, DigestSize);
            Buffer.BlockCopy(body, 0, payload, DigestSize, body.Length);

            using (var aes = Aes.Create())
            {
                aes.Key = Key;
                aes.GenerateIV();
                using (var enc = aes.CreateEncryptor())
                {
                    byte[] cipher = enc.TransformFinalBlock(payload, 0, payload.Length);
                    var all = new byte[IvSize + cipher.Length];
                    Buffer.BlockCopy(aes.IV, 0, all, 0, IvSize);
                    Buffer.BlockCopy(cipher, 0, all, IvSize, cipher.Length);
                    return Prefix + Convert.ToBase64String(all);
                }
            }
        }

        /// <summary>
        /// 되돌린다. 망가졌거나 손댔으면 <c>false</c> — <b>예외를 던지지 않는다.</b>
        /// 세이브 하나 깨졌다고 앱이 못 켜지면 안 된다.
        /// </summary>
        public static bool TryDecode(string encoded, out string plain)
        {
            plain = null;
            if (string.IsNullOrEmpty(encoded) || !encoded.StartsWith(Prefix, StringComparison.Ordinal))
                return false;

            try
            {
                byte[] all = Convert.FromBase64String(encoded.Substring(Prefix.Length));
                if (all.Length <= IvSize) return false;

                var iv = new byte[IvSize];
                Buffer.BlockCopy(all, 0, iv, 0, IvSize);

                byte[] payload;
                using (var aes = Aes.Create())
                {
                    aes.Key = Key;
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                        payload = dec.TransformFinalBlock(all, IvSize, all.Length - IvSize);
                }

                if (payload.Length < DigestSize) return false;

                var body = new byte[payload.Length - DigestSize];
                Buffer.BlockCopy(payload, DigestSize, body, 0, body.Length);

                byte[] expected = Digest(body);
                for (int i = 0; i < DigestSize; i++)
                    if (payload[i] != expected[i]) return false;

                plain = Encoding.UTF8.GetString(body);
                return true;
            }
            catch (Exception)
            {
                // 형식이 깨졌거나 열쇠가 안 맞는 경우. 원인을 나눠 봐야 할 일이 없다.
                return false;
            }
        }

        static byte[] Digest(byte[] body)
        {
            using (var sha = SHA256.Create())
            {
                var salted = new byte[body.Length + Key.Length];
                Buffer.BlockCopy(body, 0, salted, 0, body.Length);
                Buffer.BlockCopy(Key, 0, salted, body.Length, Key.Length);
                return sha.ComputeHash(salted);
            }
        }
    }
}
