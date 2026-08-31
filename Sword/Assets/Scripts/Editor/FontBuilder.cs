using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Sword.EditorTools
{
    /// <summary>
    /// 한글 TMP 폰트를 만든다. <c>Resources/Font/*.ttf</c> → <c>Resources/Font/*_SDF.asset</c>.
    ///
    /// <b>Dynamic 으로 만든다.</b> 한글은 상용 2,350자만 해도 아틀라스가 커지고,
    /// 미리 구우면 나중에 안 넣은 글자가 네모로 나온다. Dynamic 은 필요한 글자를
    /// 그때그때 아틀라스에 그려 넣으므로 어떤 글자가 나올지 몰라도 된다.
    /// 대신 <b>첫 노출에 한 번 그리는 비용</b>이 있다 — 프레임이 튀면 그때 정적으로 바꾼다.
    ///
    /// TMP 는 <c>TMP Settings</c> 에셋이 없으면 아무것도 못 그린다. 이 프로젝트는
    /// TMP Essential Resources 를 임포트한 적이 없어서(에디터를 띄운 적이 없다)
    /// 여기서 설정 에셋까지 같이 세운다.
    /// </summary>
    public static class FontBuilder
    {
        const string FontFolder = "Assets/Resources/Font";
        const string TmpFolder = "Assets/TextMesh Pro/Resources";
        const string SettingsPath = TmpFolder + "/TMP Settings.asset";

        /// <summary>본문용. 이 이름으로 씬 빌더가 찾아 쓴다.</summary>
        public const string RegularAssetPath = FontFolder + "/MonaS12TextKR SDF.asset";
        public const string BoldAssetPath = FontFolder + "/MonaS12TextKR-Bold SDF.asset";

        // 90 정도면 1080 폭에서 40~50px 글자가 또렷하다. 아틀라스는 넉넉히 2048².
        const int SamplingPointSize = 90;
        const int AtlasPadding = 9;
        const int AtlasSize = 2048;

        /// <summary>
        /// TMP Essential Resources 를 임포트한다. 이걸 먼저 해야 그 뒤가 전부 된다 —
        /// <c>TextMeshPro/Distance Field</c> 셰이더와 <c>TMP Settings</c> 가 그 안에 들어 있고,
        /// 패키지 폴더에는 <b>에디터 내부용 셰이더 한 장밖에 없다.</b>
        ///
        /// 에디터를 띄우면 «Window / TextMeshPro / Import TMP Essential Resources» 로 하는 일인데,
        /// 이 프로젝트는 배치로만 돌리므로 <c>.unitypackage</c> 를 직접 임포트한다.
        ///
        /// ⚠ <c>AssetDatabase.ImportPackage</c> 는 <b>비동기</b>다. 배치에서 <c>-quit</c> 와 같이 쓰면
        /// 임포트가 끝나기 전에 에디터가 죽어 아무것도 안 들어온다(2026-08-31에 겪었다).
        /// 그래서 <c>ImportPackageImmediately</c> 를 리플렉션으로 부른다 — 공개 API 가 아니다.
        ///
        /// <b>임포트 뒤에는 에디터를 한 번 껐다 켜야 한다.</b> 같은 실행 안에서는 새로 들어온
        /// 셰이더를 <c>Shader.Find</c> 가 못 찾는다. 그래서 이 메뉴는 두 번에 나눠 도는 구조다.
        /// </summary>
        [MenuItem("검 키우기/폰트 · 1단계 TMP 리소스 들여오기")]
        public static void ImportTmpEssentials()
        {
            if (Shader.Find("TextMeshPro/Distance Field") != null)
            {
                Debug.Log("[폰트] TMP 리소스가 이미 들어와 있다");
                return;
            }

            string package = FindEssentialsPackage();
            if (package == null)
            {
                Debug.LogError("[폰트] TMP Essential Resources.unitypackage 를 못 찾았다");
                return;
            }

            Debug.Log($"[폰트] 들여온다: {package}");

            var immediate = typeof(AssetDatabase).GetMethod("ImportPackageImmediately",
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(string) }, null);

            if (immediate != null) immediate.Invoke(null, new object[] { package });
            else
            {
                Debug.LogWarning("[폰트] ImportPackageImmediately 가 없다 — 비동기로 넣는다. " +
                                 "배치라면 아무것도 안 들어올 수 있다");
                AssetDatabase.ImportPackage(package, interactive: false);
            }

            AssetDatabase.Refresh();
            Debug.Log("[폰트] 1단계 끝. 이어서 «폰트 · 2단계 SDF 만들기» 를 <b>새 실행에서</b> 돌릴 것");
        }

        static string FindEssentialsPackage()
        {
            foreach (var root in new[] { "Packages", "Library/PackageCache" })
            {
                string full = Path.Combine(Directory.GetCurrentDirectory(), root);
                if (!Directory.Exists(full)) continue;
                var hits = Directory.GetFiles(full, "TMP Essential Resources.unitypackage",
                                              SearchOption.AllDirectories);
                if (hits.Length > 0) return hits[0];
            }
            return null;
        }

        [MenuItem("검 키우기/폰트 · 2단계 SDF 만들기")]
        public static void Build()
        {
            if (Shader.Find("TextMeshPro/Distance Field") == null)
            {
                Debug.LogError("[폰트] TMP 셰이더가 없다. «폰트 · 1단계 TMP 리소스 들여오기» 를 먼저 돌릴 것");
                return;
            }

            EnsureTmpSettings();

            var regular = BuildOne("MonaS12TextKR", RegularAssetPath);
            var bold = BuildOne("MonaS12TextKR-Bold", BoldAssetPath);

            if (regular != null) SetDefaultFont(regular);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[폰트] 완료 — 본문 {(regular != null ? "OK" : "실패")} · " +
                      $"굵게 {(bold != null ? "OK" : "실패")}");
        }

        static TMP_FontAsset BuildOne(string ttfName, string assetPath)
        {
            string ttfPath = $"{FontFolder}/{ttfName}.ttf";
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError($"[폰트] {ttfPath} 가 없다");
                return null;
            }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                Debug.Log($"[폰트] 이미 있다 — 그대로 쓴다: {assetPath}");
                return existing;
            }

            var asset = TMP_FontAsset.CreateFontAsset(
                font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);

            if (asset == null)
            {
                Debug.LogError($"[폰트] {ttfName} 변환 실패");
                return null;
            }

            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            Directory.CreateDirectory(FontFolder);
            AssetDatabase.CreateAsset(asset, assetPath);

            // 아틀라스 텍스처와 머티리얼은 폰트 에셋 안에 함께 저장해야 한다.
            // 안 그러면 다음에 열었을 때 참조가 끊어져 글자가 안 나온다.
            if (asset.atlasTextures != null)
                foreach (var tex in asset.atlasTextures)
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, asset);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);

            AssetDatabase.SaveAssets();
            Debug.Log($"[폰트] 만들었다: {assetPath}");
            return asset;
        }

        /// <summary>
        /// TMP Settings 가 없으면 만든다. Essential Resources 임포트 없이 세우는 최소한이다.
        /// </summary>
        static void EnsureTmpSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath) != null) return;

            Directory.CreateDirectory(TmpFolder);
            var settings = ScriptableObject.CreateInstance<TMP_Settings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[폰트] TMP Settings 를 만들었다: {SettingsPath}");
        }

        /// <summary>
        /// 새로 만든 한글 폰트를 TMP 기본 폰트로 세운다.
        /// TMP_Settings 의 필드는 전부 private 이라 SerializedObject 로 넣는다.
        /// </summary>
        static void SetDefaultFont(TMP_FontAsset font)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            if (settings == null) return;

            var so = new SerializedObject(settings);
            Set(so, "m_defaultFontAsset", font);
            so.FindProperty("m_defaultFontSize")?.SetFloat(32f);
            so.FindProperty("m_autoSizeTextContainer")?.SetBool(false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            Debug.Log("[폰트] TMP 기본 폰트를 한글 폰트로 세웠다");
        }

        static void Set(SerializedObject so, string path, Object value)
        {
            var p = so.FindProperty(path);
            if (p == null) { Debug.LogWarning($"[폰트] TMP_Settings 에 {path} 가 없다"); return; }
            p.objectReferenceValue = value;
        }
    }

    static class SerializedPropertyExtensions
    {
        public static void SetFloat(this SerializedProperty p, float v)
        {
            if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
        }

        public static void SetBool(this SerializedProperty p, bool v)
        {
            if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v;
        }
    }
}
