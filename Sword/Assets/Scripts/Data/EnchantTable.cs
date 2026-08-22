using System.Collections.Generic;

namespace Sword.Data
{
    /// <summary>강화 레벨 한 칸의 판정값. 전부 원본 정수 그대로(확률은 만분율).</summary>
    public readonly struct EnchantStep
    {
        public readonly long Value;      // 성공 시 스탯 증가량
        public readonly long DownValue;  // 하락 시 레벨 감소 폭
        public readonly int SucRate;     // 만분율
        public readonly int DownRate;    // 만분율. 실패했을 때 하락할 확률
        public readonly long NeedCnt;    // 소모 주문서 (성공·실패 무관)

        public EnchantStep(long value, long downValue, int sucRate, int downRate, long needCnt)
        {
            Value = value;
            DownValue = downValue;
            SucRate = sucRate;
            DownRate = downRate;
            NeedCnt = needCnt;
        }
    }

    /// <summary>
    /// Enchant.csv — 스탯별 강화 구간 120행.
    ///
    /// CSV 는 Start_Lv~End_Lv 구간으로 적혀 있지만 여기서 <b>스탯별 레벨 배열로 펼쳐</b> 둔다.
    /// 강화는 초당 여러 번 조회될 수 있어 구간 이진탐색을 남겨둘 이유가 없다.
    ///
    /// 성장은 누적합이다 (CLAUDE.md · 확정된 계산식).
    ///     스탯값 = Base + Σ(lv = 0 … L−1) Enchant_Value(lv)
    /// Σ 를 매번 돌지 않도록 <see cref="Cumulative"/> 를 로드 시점에 미리 채운다.
    /// </summary>
    public sealed class EnchantTable
    {
        readonly EnchantStep[][] _step; // [스탯][레벨] 0 … MaxLevel-1
        readonly long[][] _cumulative;  // [스탯][레벨] 0 … MaxLevel, 길이 MaxLevel+1

        /// <summary>도달 가능한 최대 강화 레벨. 이 레벨에서는 더 강화할 수 없다.</summary>
        public int MaxLevel { get; }

        public bool CanEnchant(int level) => level >= 0 && level < MaxLevel;

        /// <summary>레벨 <paramref name="level"/> 에서 <paramref name="level"/>+1 로 가는 판정값.</summary>
        public EnchantStep Step(StatType stat, int level)
        {
            if (!CanEnchant(level))
                throw new CsvException($"강화 레벨 {level} 은 범위를 벗어났다 (0 … {MaxLevel - 1})");
            return _step[(int)stat][level];
        }

        /// <summary>Σ(lv = 0 … level−1) Enchant_Value. level 은 0 … MaxLevel.</summary>
        public long Cumulative(StatType stat, int level)
        {
            if (level < 0 || level > MaxLevel)
                throw new CsvException($"강화 레벨 {level} 은 범위를 벗어났다 (0 … {MaxLevel})");
            return _cumulative[(int)stat][level];
        }

        public EnchantTable(Csv csv)
        {
            csv.RequireColumns("Index", "Start_Lv", "End_Lv", "Stat",
                "Enchant_Value", "Enchant_Down_Value", "Suc_Rate", "Down_Rate", "Need_Cnt");

            // 1차: 최대 레벨을 먼저 알아야 배열을 잡는다
            int maxEnd = -1;
            for (int r = 0; r < csv.RowCount; r++)
            {
                int end = csv.GetInt(r, "End_Lv");
                if (end > maxEnd) maxEnd = end;
            }
            if (maxEnd < 0)
                throw new CsvException("Enchant.csv 에 행이 없다");

            MaxLevel = maxEnd + 1;

            _step = new EnchantStep[Stat.Count][];
            _cumulative = new long[Stat.Count][];
            var filled = new bool[Stat.Count][];
            for (int s = 0; s < Stat.Count; s++)
            {
                _step[s] = new EnchantStep[MaxLevel];
                _cumulative[s] = new long[MaxLevel + 1];
                filled[s] = new bool[MaxLevel];
            }

            // 2차: 구간을 레벨 단위로 펼친다
            for (int r = 0; r < csv.RowCount; r++)
            {
                var statName = csv.GetString(r, "Stat");
                if (!Stat.TryParse(statName, out var stat))
                    throw new CsvException($"Enchant.csv {r + 2}번째 줄 Stat = \"{statName}\" 를 모른다");

                int start = csv.GetInt(r, "Start_Lv");
                int end = csv.GetInt(r, "End_Lv");
                if (start < 0 || end < start || end >= MaxLevel)
                    throw new CsvException(
                        $"Enchant.csv {r + 2}번째 줄 구간이 이상하다: {start} … {end}");

                var step = new EnchantStep(
                    csv.GetLong(r, "Enchant_Value"),
                    csv.GetLong(r, "Enchant_Down_Value"),
                    csv.GetInt(r, "Suc_Rate"),
                    csv.GetInt(r, "Down_Rate"),
                    csv.GetLong(r, "Need_Cnt"));

                int si = (int)stat;
                for (int lv = start; lv <= end; lv++)
                {
                    if (filled[si][lv])
                        throw new CsvException(
                            $"Enchant.csv {Stat.Korean(stat)} 레벨 {lv} 구간이 겹친다");
                    _step[si][lv] = step;
                    filled[si][lv] = true;
                }
            }

            // 3차: 빈 레벨 확인 + 누적합
            for (int s = 0; s < Stat.Count; s++)
            {
                var gaps = new List<string>();
                for (int lv = 0; lv < MaxLevel; lv++)
                {
                    if (!filled[s][lv])
                    {
                        if (gaps.Count < 5) gaps.Add(lv.ToString());
                        continue;
                    }
                    _cumulative[s][lv + 1] = _cumulative[s][lv] + _step[s][lv].Value;
                }
                if (gaps.Count > 0)
                    throw new CsvException(
                        $"Enchant.csv 에 {Stat.Korean((StatType)s)} 구간이 비어 있다: 레벨 {string.Join(", ", gaps)} …");
            }
        }
    }
}
