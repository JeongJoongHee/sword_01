namespace Sword.Data
{
    /// <summary>
    /// Base.csv — 한 행뿐인 <b>전역 값 테이블</b>.
    ///
    /// 원래는 0강 기본 스탯만 있었는데, CSV 에 둘 곳이 마땅치 않은 전역 상수(상한·임계값)를
    /// 여기로 모으기로 했다 (2026-08-24 결정). 새 테이블을 하나 더 만드는 것보다 싸다.
    /// <b>계속 늘어나면 Config 테이블로 쪼갤 것.</b>
    ///
    /// 단위가 값마다 다르다. 원본 정수를 그대로 들고 있고 해석은 쓰는 쪽에 맡긴다.
    ///  - Attack       : 실수치 (1)
    ///  - CriRate      : 만분율 (10 = 0.1%)
    ///  - CriDamage    : 만분율 (100 = 1%)
    ///  - AttackSpeed  : 만분율 배율 (10000 = 1.0회/초)
    /// </summary>
    public sealed class BaseTable
    {
        readonly long[] _stat = new long[Stat.Count];

        public long this[StatType stat] => _stat[(int)stat];

        /// <summary>치명타 확률 상한(만분율). 8000 = 80%.</summary>
        public long CapCriRate { get; }

        /// <summary>공격 속도 상한(만분율). 50000 = 5.0회/초.</summary>
        public long CapAttackSpeed { get; }

        /// <summary>검이 파괴되는 누적 도전 실패 횟수.</summary>
        public int BreakFailCount { get; }

        /// <summary>오프라인 보상으로 인정하는 최대 경과 시간(초). 43200 = 12시간.</summary>
        public double OffMaxSeconds { get; }

        public BaseTable(Csv csv)
        {
            if (csv.RowCount < 1)
                throw new CsvException("Base.csv 에 행이 없다");

            csv.RequireColumns("Cap_Cri_Rate", "Cap_Attack_Speed", "Break_Fail_Cnt", "Off_Max_Sec");

            for (int i = 0; i < Stat.Count; i++)
            {
                var stat = (StatType)i;
                _stat[i] = csv.GetLong(0, Stat.BaseColumn(stat));
            }

            CapCriRate = csv.GetLong(0, "Cap_Cri_Rate");
            CapAttackSpeed = csv.GetLong(0, "Cap_Attack_Speed");
            BreakFailCount = csv.GetInt(0, "Break_Fail_Cnt");
            OffMaxSeconds = csv.GetDouble(0, "Off_Max_Sec");

            if (CapCriRate <= 0) throw new CsvException("Base.csv Cap_Cri_Rate 는 0보다 커야 한다");
            if (CapAttackSpeed <= 0) throw new CsvException("Base.csv Cap_Attack_Speed 는 0보다 커야 한다");
            if (BreakFailCount <= 0) throw new CsvException("Base.csv Break_Fail_Cnt 는 0보다 커야 한다");
            if (OffMaxSeconds <= 0) throw new CsvException("Base.csv Off_Max_Sec 는 0보다 커야 한다");
        }
    }
}
