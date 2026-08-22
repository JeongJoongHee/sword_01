namespace Sword.Data
{
    /// <summary>
    /// Base.csv — 0강 기본 스탯. 한 행뿐이다.
    ///
    /// 단위가 스탯마다 다르다. 원본 정수를 그대로 들고 있고 해석은 쓰는 쪽에 맡긴다.
    ///  - Attack       : 실수치 (1)
    ///  - CriRate      : 만분율 (10 = 0.1%)
    ///  - CriDamage    : 만분율 (100 = 1%)
    ///  - AttackSpeed  : 만분율 배율 (10000 = 1.0회/초)
    /// </summary>
    public sealed class BaseTable
    {
        readonly long[] _stat = new long[Stat.Count];

        public long this[StatType stat] => _stat[(int)stat];

        public BaseTable(Csv csv)
        {
            if (csv.RowCount < 1)
                throw new CsvException("Base.csv 에 행이 없다");

            for (int i = 0; i < Stat.Count; i++)
            {
                var stat = (StatType)i;
                _stat[i] = csv.GetLong(0, Stat.BaseColumn(stat));
            }
        }
    }
}
