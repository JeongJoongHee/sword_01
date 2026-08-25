using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Sword.Data;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// CSV 이름 그대로 단색 임시 그림을 만든다. <b>없는 파일만</b> 만들고 있는 것은 건드리지 않는다.
    ///
    /// 실제 리소스가 준비되기 전에 게임을 굴려 보고 싶을 때만 쓰는 도구다.
    /// 진짜 그림이 들어오면 같은 이름으로 덮어쓰면 되고, 임시본은 메뉴로 한 번에 지울 수 있다.
    /// </summary>
    public static class PlaceholderGenerator
    {
        const int BgWidth = 1280, BgHeight = 2160;
        // 실제로 들어온 몬스터 그림은 보스도 512² 다 (2026-08-25). 임시본도 같은 크기로 맞춘다.
        const int MonsterSize = 512, BossSize = 512;
        const int SwordWidth = 512, SwordHeight = 1024;

        [MenuItem("검 키우기/임시 리소스 생성 (없는 것만)")]
        public static void Generate()
        {
            GameTables.Load(LoadTableFromDisk);

            Made.Clear();
            int made = 0;
            var seen = new HashSet<string>();

            foreach (var stage in GameTables.Stage.InOrder)
            {
                if (!seen.Add(stage.BgImage)) continue;
                made += Write(ResourcePaths.BgFolder, stage.BgImage, BgWidth, BgHeight, 0.30f);
            }

            foreach (var m in GameTables.Monster.All)
            {
                int size = m.Type == MonsterType.Boss ? BossSize : MonsterSize;
                made += Write(ResourcePaths.MonsterFolder, m.Image, size, size, 0.62f);
            }

            foreach (var s in GameTables.SwordImage.All)
                made += Write(ResourcePaths.SwordFolder, s.Image, SwordWidth, SwordHeight, 0.75f);

            if (Made.Count > 0)
            {
                var existing = File.Exists(ManifestPath)
                    ? new List<string>(File.ReadAllLines(ManifestPath, Encoding.UTF8))
                    : new List<string>();
                existing.AddRange(Made);
                File.WriteAllLines(ManifestPath, existing, Encoding.UTF8);
                Made.Clear();
            }

            AssetDatabase.Refresh();
            Debug.Log(made == 0
                ? "[임시 리소스] 새로 만든 것 없음 — 전부 이미 있다"
                : $"[임시 리소스] {made}개 만들었다");
        }

        [MenuItem("검 키우기/임시 리소스 지우기")]
        public static void Clear()
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.Log("[임시 리소스] 만든 기록이 없다");
                return;
            }

            int removed = 0;
            foreach (var line in File.ReadAllLines(ManifestPath, Encoding.UTF8))
            {
                var assetPath = line.Trim();
                if (assetPath.Length == 0) continue;
                // 목록에 있는 것만 지운다. 사용자가 넣은 진짜 그림은 건드리지 않는다
                if (AssetDatabase.DeleteAsset(assetPath)) removed++;
            }

            File.Delete(ManifestPath);
            AssetDatabase.Refresh();
            Debug.Log($"[임시 리소스] {removed}개 지웠다");
        }

        /// <returns>만들었으면 1, 이미 있으면 0</returns>
        static int Write(string folder, string name, int width, int height, float brightness)
        {
            string dir = ResourcePaths.AssetsRoot + folder.TrimEnd('/');
            Directory.CreateDirectory(dir);

            string path = Path.Combine(dir, name + ".png");
            if (File.Exists(path)) return 0;

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                // 이름에서 색을 뽑아 서로 구분되게 한다
                float hue = (Hash(name) % 360) / 360f;
                var fill = Color.HSVToRGB(hue, 0.35f, brightness);
                var edge = Color.HSVToRGB(hue, 0.55f, brightness * 0.55f);

                const int border = 8;
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                {
                    bool edgeRow = y < border || y >= height - border;
                    for (int x = 0; x < width; x++)
                    {
                        bool onEdge = edgeRow || x < border || x >= width - border;
                        pixels[y * width + x] = onEdge ? edge : fill;
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, false);

                File.WriteAllBytes(path, tex.EncodeToPNG());
                Made.Add((folder + name + ".png").Insert(0, ResourcePaths.AssetsRoot));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
            return 1;
        }

        /// <summary>
        /// 만든 파일 목록. Unity 는 점으로 시작하는 파일을 무시하므로 에셋으로 잡히지 않는다.
        /// </summary>
        static string ManifestPath => ResourcePaths.AssetsRoot + "Sprites/.placeholders";

        static readonly List<string> Made = new List<string>();

        static int Hash(string s)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in s) h = h * 31 + c;
                return Math.Abs(h);
            }
        }

        static string LoadTableFromDisk(string name)
        {
            string path = Path.Combine(ResourcePaths.AssetsRoot + "Tables", name + ".csv");
            return File.ReadAllText(path, Encoding.UTF8);
        }
    }
}
