namespace Sword.Data
{
    /// <summary>
    /// 테이블 값을 실제 수치로 바꾸는 계산식. CLAUDE.md · 확정된 계산식이 정본이다.
    /// 여기 없는 값을 코드에 직접 적지 말 것. 수치는 전부 CSV 에서 온다.
    /// </summary>
    public static class Formula
    {
        /// <summary>만분율의 분모. 10000 = 100%.</summary>
        public const int Myriad = 10000;

        /// <summary>
        /// 스탯값 = Base + Σ(lv = 0 … L−1) Enchant_Value(lv).
        /// 누적합이다. 구간 값을 그대로 쓰면 공격력이 31에서 멈춘다.
        /// 단위는 Base 와 같다(치확·치피·공속은 만분율).
        /// </summary>
        public static long StatValue(StatType stat, int level) =>
            GameTables.Base[stat] + GameTables.Enchant.Cumulative(stat, level);

        /// <summary>
        /// 이 스탯의 상한(만분율). 상한이 없는 스탯은 0을 돌려준다.
        /// 값은 Base.csv 에 있다 — 코드에 박지 않는다.
        /// </summary>
        public static long Cap(StatType stat) => stat switch
        {
            StatType.CriRate => GameTables.Base.CapCriRate,
            StatType.AttackSpeed => GameTables.Base.CapAttackSpeed,
            _ => 0,
        };

        /// <summary>
        /// 상한을 적용한 스탯값. <b>전투와 화면 표시는 이쪽을 쓴다.</b>
        /// <see cref="StatValue"/> 는 상한 없는 원값이라 "얼마나 넘겼는지" 보여줄 때만 쓸 것.
        /// </summary>
        public static long EffectiveStatValue(StatType stat, int level)
        {
            long raw = StatValue(stat, level);
            long cap = Cap(stat);
            return cap > 0 && raw > cap ? cap : raw;
        }

        /// <summary>상한에 이미 닿았는가. 화면에서 "MAX" 를 띄울 때 쓴다.</summary>
        public static bool IsCapped(StatType stat, int level)
        {
            long cap = Cap(stat);
            return cap > 0 && StatValue(stat, level) >= cap;
        }

        /// <summary>만분율 정수를 배율(1.0 = 100%)로. 화면 표시·실수 계산용.</summary>
        public static double ToRatio(long myriad) => myriad / (double)Myriad;

        /// <summary>
        /// 몬스터 실 체력 = Monster_Hp × 스테이지 배율 ÷ 10000.
        /// 배율이 만분율이라는 것에 주의. 현재 Stage.csv 는 전부 1이라 결과가 0.01이 된다(밸런싱 대상).
        /// </summary>
        public static double MonsterHp(MonsterRow monster, StageSlot slot) =>
            monster.Hp * slot.HpRate / (double)Myriad;

        /// <summary>몬스터 실 방어력 = Monster_Def × 스테이지 배율 ÷ 10000.</summary>
        public static double MonsterDef(MonsterRow monster, StageSlot slot) =>
            monster.Def * slot.DefRate / (double)Myriad;

        /// <summary>기본 피해 = max(1, 공격력 − 방어력).</summary>
        public static double BaseDamage(double attack, double defense)
        {
            double d = attack - defense;
            return d < 1.0 ? 1.0 : d;
        }

        /// <summary>
        /// 확률 판정. 만분율을 정수 그대로 비교한다.
        /// 중간에 float 을 거치면 "성공률 100%인데 실패"가 나온다.
        /// </summary>
        /// <param name="roll">0 이상 10000 미만의 난수.</param>
        public static bool Hits(int roll, int rateMyriad) => roll < rateMyriad;
    }
}
