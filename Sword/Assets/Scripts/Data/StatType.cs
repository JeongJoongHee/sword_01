using System;

namespace Sword.Data
{
    /// <summary>
    /// 강화 대상 4스탯. Enchant 테이블의 Stat 열 값과 1:1로 대응한다.
    /// 값은 배열 첨자로 그대로 쓰므로 0부터 빈틈없이 이어져야 한다.
    /// </summary>
    public enum StatType
    {
        Attack = 0,
        CriRate = 1,
        CriDamage = 2,
        AttackSpeed = 3,
    }

    public static class Stat
    {
        public const int Count = 4;

        /// <summary>Enchant.csv 의 Stat 열 문자열 → StatType.</summary>
        public static bool TryParse(string csvName, out StatType stat)
        {
            switch (csvName)
            {
                case "Attack":       stat = StatType.Attack;      return true;
                case "Cri_Rate":     stat = StatType.CriRate;     return true;
                case "Cri_Damage":   stat = StatType.CriDamage;   return true;
                case "Attack_Speed": stat = StatType.AttackSpeed; return true;
                default:             stat = default;              return false;
            }
        }

        /// <summary>Base.csv 의 열 이름.</summary>
        public static string BaseColumn(StatType stat) => stat switch
        {
            StatType.Attack      => "Stat_Attack",
            StatType.CriRate     => "Stat_Cri_Rate",
            StatType.CriDamage   => "Stat_Cri_Damage",
            StatType.AttackSpeed => "Stat_Attack_Speed",
            _ => throw new ArgumentOutOfRangeException(nameof(stat)),
        };

        public static string Korean(StatType stat) => stat switch
        {
            StatType.Attack      => "공격력",
            StatType.CriRate     => "치명타 확률",
            StatType.CriDamage   => "치명타 피해",
            StatType.AttackSpeed => "공격 속도",
            _ => throw new ArgumentOutOfRangeException(nameof(stat)),
        };
    }
}
