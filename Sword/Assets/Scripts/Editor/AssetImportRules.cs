using System;
using System.Globalization;
using System.IO;
using Sword.Data;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 폴더에 따라 임포트 설정을 자동으로 잡아 준다.
    /// 그림을 넣을 때마다 인스펙터를 손으로 만지지 않게 하려는 것이다.
    ///
    /// <b>처음 들어올 때만 적용한다</b>(importSettingsMissing). 나중에 손으로 조정한 값을
    /// 다시 임포트할 때 덮어쓰면 오히려 방해가 된다.
    /// </summary>
    public sealed class AssetImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ResourcePaths.AssetsRoot + "Sprites/")) return;

            var ti = (TextureImporter)assetImporter;

            // 9-slice 경계는 파일 이름이 정본이다 — 아래 ApplyBorder 주석 참고.
            // 다른 설정과 달리 importSettingsMissing 을 보지 않고 항상 다시 적용한다.
            ApplyBorder(ti);

            if (!ti.importSettingsMissing) return; // 이미 설정이 있으면 건드리지 않는다

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);

            int maxSize;
            TextureImporterFormat format;

            if (Contains(ResourcePaths.BgFolder))
            {
                // 배경은 1280×2160 이라 2048 로 자르면 아래가 뭉개진다
                maxSize = 4096;
                format = TextureImporterFormat.ASTC_6x6;
                ti.alphaSource = TextureImporterAlphaSource.None;
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }
            else if (Contains(ResourcePaths.MonsterFolder) || Contains(ResourcePaths.SwordFolder))
            {
                maxSize = 1024;
                format = TextureImporterFormat.ASTC_6x6;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                settings.spriteMeshType = SpriteMeshType.Tight;
            }
            else // UI
            {
                maxSize = 256;
                format = TextureImporterFormat.ASTC_4x4;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }

            ti.SetTextureSettings(settings);
            ti.maxTextureSize = maxSize;

            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = maxSize,
                format = format,
                compressionQuality = 50,
            });

            Debug.Log($"[임포트] {assetPath} — 최대 {maxSize} · {format}");
        }

        /// <summary>
        /// 파일 이름 끝의 <c>_b</c> 표기를 9-slice 경계로 읽어 넣는다.
        ///
        /// <code>
        ///   Frame_b14        → 네 변 모두 14
        ///   Toast_b8-20-8-6  → 왼 8 · 위 20 · 오 8 · 아래 6
        /// </code>
        ///
        /// <b>왜 이름에 싣는가</b> — 경계값은 Sprite Editor 를 열어야만 보이고, 빠뜨리면
        /// 오류 없이 조용히 모서리가 뭉개진 채로 돌아간다. 이름에 적어 두면 폴더만 봐도
        /// 무엇이 9-slice 인지 알 수 있고 다시 임포트해도 잃지 않는다.
        ///
        /// 그래서 이 값만은 <b>손으로 조정한 값보다 우선한다.</b> 경계를 바꾸고 싶으면
        /// 인스펙터가 아니라 파일 이름을 바꾼다. 표기가 없는 파일은 건드리지 않는다.
        /// </summary>
        void ApplyBorder(TextureImporter ti)
        {
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!TryParseBorder(name, out var border)) return;
            if (ti.spriteBorder == border) return;

            ti.spriteBorder = border;
            Debug.Log($"[임포트] {assetPath} — 9-slice 경계 " +
                      $"왼{border.x} 아래{border.y} 오{border.z} 위{border.w}");
        }

        /// <returns>Unity 의 순서대로 (왼, 아래, 오, 위). 표기가 없으면 false.</returns>
        static bool TryParseBorder(string fileName, out Vector4 border)
        {
            border = default;

            int at = fileName.LastIndexOf("_b", StringComparison.Ordinal);
            if (at < 0) return false;

            string tail = fileName.Substring(at + 2);
            if (tail.Length == 0) return false;

            var parts = tail.Split('-');
            if (parts.Length != 1 && parts.Length != 4) return false;

            var v = new int[4];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out v[i]))
                    return false; // Attack_Speed 처럼 _b 뒤가 숫자가 아니면 그냥 이름이다
                if (v[i] < 0) return false;
            }

            border = parts.Length == 1
                ? new Vector4(v[0], v[0], v[0], v[0])
                : new Vector4(v[0], v[3], v[2], v[1]); // 이름은 왼-위-오-아래, Unity 는 왼-아래-오-위
            return true;
        }

        /// <summary>경계가 그림보다 크면 조용히 깨진다. 들어온 뒤에 크기를 알 수 있어 여기서 본다.</summary>
        void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(ResourcePaths.AssetsRoot + "Sprites/")) return;

            var b = ((TextureImporter)assetImporter).spriteBorder;
            if (b == Vector4.zero) return;

            if (b.x + b.z >= texture.width || b.y + b.w >= texture.height)
                Debug.LogError(
                    $"[임포트] {assetPath} — 9-slice 경계가 그림보다 크다. " +
                    $"그림 {texture.width}×{texture.height} · 경계 가로 {b.x}+{b.z} 세로 {b.y}+{b.w}. " +
                    "파일 이름의 _b 값을 줄일 것");
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(ResourcePaths.AssetsRoot + ResourcePaths.AudioFolder)) return;

            var ai = (AudioImporter)assetImporter;
            if (!ai.importSettingsMissing) return;

            ai.forceToMono = true;
            ai.loadInBackground = false;

            // 전부 짧은 효과음이라 미리 풀어 두는 편이 재생 지연이 없다
            ai.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.7f,
            };

            Debug.Log($"[임포트] {assetPath} — 모노 · Vorbis · Decompress on Load");
        }

        bool Contains(string folder) =>
            assetPath.StartsWith(ResourcePaths.AssetsRoot + folder);
    }
}
