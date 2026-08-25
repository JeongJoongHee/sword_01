namespace Sword.Data
{
    /// <summary>
    /// UI 스프라이트 이름이 적히는 <b>단 한 곳</b>.
    ///
    /// 배경·몬스터·검은 CSV 가 이름을 정해 주지만 UI 는 어느 테이블에도 없다.
    /// 그래서 이름 규칙이 오래 미정으로 남아 있었고, 점검기가 UI 폴더를 그냥 지나쳤다.
    /// 2026-08-25 에 <b>폴더에 이미 들어와 있던 방식</b>으로 확정했다 —
    /// 스탯 아이콘은 <see cref="StatType"/> 이름 그대로, 나머지는 PascalCase 한 낱말.
    ///
    /// 여기에 이름을 적으면 <c>ResourceCheck</c> 가 자동으로 검사한다.
    /// </summary>
    public static class UiSprites
    {
        // ── 9-slice ──

        /// <summary>
        /// 만능 프레임. 버튼·패널·스탯 줄·팝업이 전부 이 한 장이다.
        ///
        /// 흰색으로 그려져 있어서 <c>Image.color</c> 로 아무 색이나 입힌다.
        /// 속이 위 236 → 아래 184 그라데이션이고 테두리만 255 라, 색 하나만 넣어도
        /// "위가 밝고 아래가 어두운 속 + 그보다 밝은 테두리"가 나온다.
        ///
        /// <b>쓸 때 Image Type 을 Sliced 로 바꿔야 한다.</b> 그냥 두면 늘어나면서 모서리가 뭉개진다.
        /// 경계값 14 는 파일 이름에 적혀 있고 임포트할 때 자동으로 들어간다 — <c>AssetImportRules</c> 참고.
        /// </summary>
        public const string Frame = "Frame_b14";

        // ── 스탯 아이콘 ──
        //
        // 이 네 이름은 Enchant.csv 의 Stat 열 값과 <b>글자 그대로 같다</b>
        // (Stat.TryParse 가 받는 문자열과 같은 것). 그래서 이름이 어긋날 자리가 없다.

        public const string StatAttack      = "Attack";
        public const string StatCriRate     = "Cri_Rate";
        public const string StatCriDamage   = "Cri_Damage";
        public const string StatAttackSpeed = "Attack_Speed";

        /// <summary>스탯 아이콘 이름. Enchant.csv 의 Stat 열 값과 같다.</summary>
        public static string ForStat(StatType stat) => stat switch
        {
            StatType.Attack      => StatAttack,
            StatType.CriRate     => StatCriRate,
            StatType.CriDamage   => StatCriDamage,
            StatType.AttackSpeed => StatAttackSpeed,
            _ => throw new System.ArgumentOutOfRangeException(nameof(stat)),
        };

        // ── 나머지 ──

        public const string Scroll = "Scroll";   // 주문서 — 보유량 옆
        public const string Timer  = "Timer";    // 제한 시간
        public const string Fail   = "Fail";     // 누적 실패 n/10
        public const string AdDown = "Ad_Down";  // 광고 · 하락률 감소
        public const string AdX2   = "Ad_X2";    // 광고 · 주문서 2배
        public const string Rank   = "Rank";
        public const string Close  = "Close";
        public const string Check  = "Check";
        public const string Logo   = "Logo";

        /// <summary>
        /// 화면을 세우는 데 필요한 것. 없으면 <c>리소스 점검</c> 이 빠진 것으로 센다.
        /// </summary>
        public static readonly string[] Required =
        {
            Frame,
            StatAttack, StatCriRate, StatCriDamage, StatAttackSpeed,
            Scroll, Timer, Fail,
        };

        /// <summary>
        /// 랭킹·광고·인트로에 붙는 것. 그 단계에 가기 전에는 없어도 된다 —
        /// 점검기가 알려는 주되 빠진 것으로 세지 않는다.
        /// </summary>
        public static readonly string[] Later =
        {
            AdDown, AdX2, Rank, Close, Check, Logo,
        };
    }
}
