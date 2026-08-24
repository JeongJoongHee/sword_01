using System;
using System.IO;
using UnityEngine;

namespace Sword.Game
{
    /// <summary>세이브가 실제로 어디에 앉는지. 테스트가 파일을 안 건드리게 갈라 뒀다.</summary>
    public interface ISaveStore
    {
        bool Exists { get; }
        string Read();
        void Write(string text);
        void Delete();
    }

    /// <summary>진짜 저장 위치. Android 에서는 앱 전용 폴더라 삭제 전까지 남는다.</summary>
    public sealed class FileSaveStore : ISaveStore
    {
        public const string DefaultFileName = "sword.sav";

        readonly string _path;
        public string Path => _path;

        public FileSaveStore(string fileName = DefaultFileName)
            : this(Application.persistentDataPath, fileName) { }

        public FileSaveStore(string directory, string fileName)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentNullException(nameof(directory));
            _path = System.IO.Path.Combine(directory, fileName);
        }

        public bool Exists => File.Exists(_path);

        public string Read() => File.ReadAllText(_path);

        public void Write(string text)
        {
            string dir = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            // 쓰다가 앱이 죽으면 세이브가 반쯤 남는다. 임시 파일에 다 쓰고 나서 바꿔치기한다.
            string temp = _path + ".tmp";
            File.WriteAllText(temp, text);
            if (File.Exists(_path)) File.Delete(_path);
            File.Move(temp, _path);
        }

        public void Delete()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }
    }

    /// <summary>메모리에만 있는 세이브. 테스트용.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        string _text;

        public bool Exists => _text != null;
        public string Read() => _text ?? throw new InvalidOperationException("저장된 것이 없다");
        public void Write(string text) => _text = text;
        public void Delete() => _text = null;

        /// <summary>저장 내용을 밖에서 망가뜨린다. 변조 감지를 확인할 때 쓴다.</summary>
        public void Corrupt(string garbage) => _text = garbage;
    }

    /// <summary>시간을 어디서 읽는지. 테스트가 시계를 돌릴 수 있게 갈라 뒀다.</summary>
    public interface IClock
    {
        /// <summary>UTC 기준 유닉스 초.</summary>
        long NowUnix { get; }
    }

    public sealed class SystemClock : IClock
    {
        public long NowUnix => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>테스트용 시계. 손으로 돌린다.</summary>
    public sealed class FakeClock : IClock
    {
        public long NowUnix { get; set; }
        public FakeClock(long now = 1_700_000_000) => NowUnix = now;
        public void Advance(long seconds) => NowUnix += seconds;
    }
}
