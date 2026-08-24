using Sword.Data;

namespace Sword.Game
{
    /// <summary>
    /// 전투에 실제로 들어가는 4스탯. <b>상한이 적용된 값</b>이다.
    ///
    /// 원값(<see cref="Formula.StatValue"/>)이 아니라 상한값을 쓴다는 것이 핵심이다.
    /// 치확 80% · 공속 5.0/s 상한은 Base.csv 의 Cap_ 열에서 온다.
    /// </summary>
    public readonly struct CombatStats
    {
        /// <summary>공격력. 실수치.</summary>
        public readonly double Attack;

        /// <summary>치명타 확률. 만분율. 상한 적용됨.</summary>
        public readonly int CriRate;

        /// <summary>치명타 추가 피해. 만분율. 상한 없음.</summary>
        public readonly long CriDamage;

        /// <summary>공격 속도. 만분율(10000 = 1.0회/초). 상한 적용됨.</summary>
        public readonly long AttackSpeed;

        public CombatStats(double attack, int criRate, long criDamage, long attackSpeed)
        {
            Attack = attack;
            CriRate = criRate;
            CriDamage = criDamage;
            AttackSpeed = attackSpeed;
        }

        public static CombatStats From(PlayerState state) => new CombatStats(
            Formula.EffectiveStatValue(StatType.Attack, state.Level(StatType.Attack)),
            (int)Formula.EffectiveStatValue(StatType.CriRate, state.Level(StatType.CriRate)),
            Formula.EffectiveStatValue(StatType.CriDamage, state.Level(StatType.CriDamage)),
            Formula.EffectiveStatValue(StatType.AttackSpeed, state.Level(StatType.AttackSpeed)));

        /// <summary>초당 공격 횟수.</summary>
        public double AttacksPerSecond => Formula.ToRatio(AttackSpeed);

        /// <summary>공격 한 번 사이의 간격(초).</summary>
        public double AttackInterval
        {
            get
            {
                double aps = AttacksPerSecond;
                return aps <= 0 ? double.PositiveInfinity : 1.0 / aps;
            }
        }

        /// <summary>
        /// 기댓값 DPS = max(1, ATK − DEF) × (1 + CRI × CRD) × SPD.
        /// 밸런싱과 "이 스테이지를 깰 수 있나" 판단에 쓴다. 실제 전투는 한 대씩 굴린다.
        /// </summary>
        public double ExpectedDps(double defense) =>
            Formula.BaseDamage(Attack, defense)
            * (1.0 + Formula.ToRatio(CriRate) * Formula.ToRatio(CriDamage))
            * AttacksPerSecond;
    }
}
