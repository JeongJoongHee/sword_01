namespace Sword.Data
{
    /// <summary>
    /// 리소스가 어디에 놓이는지 정하는 <b>단 한 곳</b>.
    ///
    /// 런타임 로더(SpriteBank)와 에디터 점검기(ResourceCheck)가 둘 다 여기를 본다.
    /// 경로 규칙을 두 곳에 적으면 언젠가 갈라진다 — 이 프로젝트가 문서에서 겪은 문제와 같다.
    ///
    /// 파일 이름은 <b>CSV 값을 글자 그대로</b> 쓴다. 테이블마다 규칙이 다르다는 점에 주의 —
    /// 배경은 <c>Bg_1</c> 처럼 0을 채우지 않고, 검은 <c>Sword_01</c> 처럼 채운다.
    /// </summary>
    public static class ResourcePaths
    {
        /// <summary>Resources 폴더의 에셋 경로 접두사. 에디터에서 실제 파일을 찾을 때 쓴다.</summary>
        public const string AssetsRoot = "Assets/Resources/";

        public const string BgFolder     = "Sprites/Bg/";
        public const string MonsterFolder = "Sprites/Monster/";
        public const string SwordFolder  = "Sprites/Sword/";
        public const string UiFolder     = "Sprites/UI/";
        public const string AudioFolder  = "Audio/";

        /// <param name="bgImg">Stage.csv 의 Bg_img 값. 예: "Bg_1"</param>
        public static string Background(string bgImg) => BgFolder + bgImg;

        /// <param name="image">Monster.csv 의 Monster_Image 값. 예: "Mon_300_01"</param>
        public static string Monster(string image) => MonsterFolder + image;

        /// <param name="image">Sword_Image.csv 의 Image 값. 예: "Sword_01"</param>
        public static string Sword(string image) => SwordFolder + image;

        public static string Ui(string name) => UiFolder + name;
        public static string Audio(string name) => AudioFolder + name;
    }
}
