using UnityEngine;

namespace Sword.Data
{
    /// <summary>GameTables 의 Unity 쪽 절반. Resources 에서 CSV 를 읽는다.</summary>
    public static partial class GameTables
    {
        public const string ResourceFolder = "Tables/";

        /// <summary>아직 안 읽었으면 읽는다. 게임 진입점에서 한 번 부르면 된다.</summary>
        public static void EnsureLoaded()
        {
            if (IsLoaded) return;
            Load();
        }

        public static void Load() => Load(LoadFromResources);

        static string LoadFromResources(string name)
        {
            var asset = Resources.Load<TextAsset>(ResourceFolder + name);
            if (asset == null)
                throw new CsvException($"Resources/{ResourceFolder}{name}.csv 를 찾을 수 없다");
            return asset.text;
        }
    }
}
