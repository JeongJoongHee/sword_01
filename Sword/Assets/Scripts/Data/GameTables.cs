using System;

namespace Sword.Data
{
    /// <summary>
    /// 테이블 5종을 한 번 읽어 들고 있는 곳.
    ///
    /// CSV 원본은 저장소 루트의 @*.csv 가 정본이고, 여기서 읽는 것은
    /// Assets/Resources/Tables/ 에 복사해 둔 사본이다. 원본을 고치면
    /// 에디터 메뉴 "검 키우기 / 테이블 다시 들여오기" 로 사본을 갱신할 것.
    ///
    /// 이 파일은 UnityEngine 에 기대지 않는다. Resources 접근은 GameTables.Unity.cs 에 있다.
    /// </summary>
    public static partial class GameTables
    {
        public static readonly string[] FileNames =
        {
            "Base", "Enchant", "Monster", "Stage", "Sword_Image",
        };

        public static BaseTable Base { get; private set; }
        public static EnchantTable Enchant { get; private set; }
        public static MonsterTable Monster { get; private set; }
        public static StageTable Stage { get; private set; }
        public static SwordImageTable SwordImage { get; private set; }

        public static bool IsLoaded { get; private set; }

        /// <summary>
        /// 텍스트를 어디서 가져올지 바깥에서 정한다. 런타임은 Resources, 에디터 검증은 파일에서 읽는다.
        /// </summary>
        public static void Load(Func<string, string> textOf)
        {
            if (textOf == null) throw new ArgumentNullException(nameof(textOf));

            var csv = new Csv[FileNames.Length];
            for (int i = 0; i < FileNames.Length; i++)
                csv[i] = new Csv(FileNames[i], textOf(FileNames[i]));

            // 전부 성공한 뒤에 한꺼번에 갈아 끼운다. 중간에 터져도 반쯤 읽힌 상태가 남지 않게.
            var loadedBase = new BaseTable(csv[0]);
            var loadedEnchant = new EnchantTable(csv[1]);
            var loadedMonster = new MonsterTable(csv[2]);
            var loadedStage = new StageTable(csv[3]);
            var loadedSword = new SwordImageTable(csv[4]);

            Base = loadedBase;
            Enchant = loadedEnchant;
            Monster = loadedMonster;
            Stage = loadedStage;
            SwordImage = loadedSword;
            IsLoaded = true;
        }

        public static void Unload()
        {
            Base = null;
            Enchant = null;
            Monster = null;
            Stage = null;
            SwordImage = null;
            IsLoaded = false;
        }
    }
}
