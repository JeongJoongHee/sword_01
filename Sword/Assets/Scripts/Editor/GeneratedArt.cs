using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 연출에 쓰는 <b>단색·그라데이션 그림</b>을 코드로 만든다.
    /// 광원 · 파문 링 · 검흔 · 비네트 넷뿐이고 전부 모양이 단순해서 그릴 것이 없다.
    ///
    /// <b>Resources 밖에 둔다</b>(<c>Assets/Art/Generated/</c>). Resources 안에 넣으면
    /// «리소스 점검» 이 세는 목록과 섞이고, 씬이 직접 참조하므로 Resources 일 이유도 없다.
    ///
    /// 사용자가 진짜 그림으로 갈아 끼우고 싶으면 같은 경로에 덮어쓰면 된다 —
    /// 이미 있는 파일은 다시 만들지 않는다.
    /// </summary>
    public static class GeneratedArt
    {
        public const string Folder = "Assets/Art/Generated";

        public const string Glow = Folder + "/Glow.png";       // 검 뒤 광원
        public const string Ring = Folder + "/Ring.png";       // 터치 파문 · 크리티컬 충격파
        public const string Slash = Folder + "/Slash.png";     // 검흔
        public const string Vignette = Folder + "/Vignette.png"; // 위아래 어둠
        public const string Solid = Folder + "/Solid.png";     // 단색 판 (HP 바 등)

        [MenuItem("검 키우기/연출용 그림 만들기 (없는 것만)")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);

            Make(Glow, 256, 256, GlowPixel);
            Make(Ring, 256, 256, RingPixel);
            Make(Slash, 512, 32, SlashPixel);
            Make(Vignette, 8, 256, VignettePixel);
            Make(Solid, 8, 8, (x, y, w, h) => Color.white);

            AssetDatabase.Refresh();
            Debug.Log("[연출 그림] 확인 완료 — " + Folder);
        }

        delegate Color Pixel(int x, int y, int w, int h);

        static void Make(string path, int w, int h, Pixel fn)
        {
            if (File.Exists(path))
            {
                Configure(path);
                return;
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = fn(x, y, w, h);
            tex.SetPixels(pixels);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Configure(path);
            Debug.Log($"[연출 그림] 만들었다: {path}");
        }

        /// <summary>스프라이트로, 밉맵 없이, 압축 없이. 작은 그림이라 원본 그대로가 낫다.</summary>
        static void Configure(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.alphaIsTransparency == false)
            { importer.alphaIsTransparency = true; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

            if (changed) importer.SaveAndReimport();
        }

        // ── 픽셀 ──

        /// <summary>가운데가 밝고 가장자리로 사라지는 원. 감마를 줘서 가장자리를 부드럽게.</summary>
        static Color GlowPixel(int x, int y, int w, int h)
        {
            float d = Radius(x, y, w, h);
            float a = Mathf.Clamp01(1f - d);
            return new Color(1f, 1f, 1f, Mathf.Pow(a, 2.2f));
        }

        /// <summary>속이 빈 고리. 파문과 크리티컬 충격파가 같은 그림을 쓴다.</summary>
        static Color RingPixel(int x, int y, int w, int h)
        {
            float d = Radius(x, y, w, h);
            const float edge = 0.94f, thickness = 0.10f;
            float a = 1f - Mathf.Clamp01(Mathf.Abs(d - edge + thickness * 0.5f) / (thickness * 0.5f));
            return new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, a));
        }

        /// <summary>양 끝이 뾰족하고 가운데가 굵은 흰 줄. 회전시켜 검흔으로 쓴다.</summary>
        static Color SlashPixel(int x, int y, int w, int h)
        {
            float u = x / (float)(w - 1);          // 0 … 1 (길이)
            float v = Mathf.Abs(y / (h - 1f) - 0.5f) * 2f;  // 0 … 1 (가운데에서의 거리)

            float along = Mathf.Sin(u * Mathf.PI);  // 양 끝에서 0
            along = Mathf.Pow(along, 1.6f);
            float across = 1f - Mathf.Clamp01(v / Mathf.Max(0.04f, along));
            float a = Mathf.Pow(Mathf.Clamp01(across), 1.4f) * along;

            return new Color(1f, 0.96f, 0.86f, a);
        }

        /// <summary>위아래만 어두운 세로 그라데이션. 가로 8px 이면 충분하다(늘려서 쓴다).</summary>
        static Color VignettePixel(int x, int y, int w, int h)
        {
            float t = y / (h - 1f);                 // 0 = 아래, 1 = 위
            float top = Mathf.Clamp01((t - 0.72f) / 0.28f) * 0.40f;
            float bottom = Mathf.Clamp01((0.30f - t) / 0.30f) * 0.62f;
            return new Color(0f, 0f, 0f, Mathf.Clamp01(top + bottom));
        }

        static float Radius(int x, int y, int w, int h)
        {
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / cx;
        }
    }
}
