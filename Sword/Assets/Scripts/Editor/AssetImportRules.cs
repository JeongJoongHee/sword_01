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
