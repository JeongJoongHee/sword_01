using System.Collections.Generic;

namespace Sword.Data
{
    /// <summary>
    /// 스테이지의 몬스터 슬롯 한 칸.
    /// Hp/Def 는 <b>만분율 배율</b>이다. 실 스탯은 Monster 테이블 값에 곱해서 10000으로 나눈다.
    /// </summary>
    public readonly struct StageSlot
    {
        public readonly int MonsterId;
        public readonly int HpRate;   // 만분율
        public readonly int DefRate;  // 만분율

        public bool Exists => MonsterId != 0;

        public StageSlot(int monsterId, int hpRate, int defRate)
        {
            MonsterId = monsterId;
            HpRate = hpRate;
            DefRate = defRate;
        }
    }

    public sealed class StageRow
    {
        public int Index;
        public string BgImage;      // "Bg_1" 같은 문자열
        public long TouchScroll;    // 배경 터치 1회 획득 주문서
        public long OffScroll;      // 방치 1틱 획득 주문서
        public double OffDelay;     // 방치 틱 간격(초)
        public double Limit;        // 도전 제한 시간(초)

        /// <summary>일반 몬스터 슬롯 5칸. 순서대로 한 마리씩 나오고 MonsterId 가 0이면 없음.</summary>
        public StageSlot[] Normals;
        public StageSlot Boss;

        public const int NormalSlotCount = 5;
    }

    /// <summary>Stage.csv — 500행. Index 100000 … 100499.</summary>
    public sealed class StageTable
    {
        readonly List<StageRow> _rows;                 // CSV 에 적힌 순서
        readonly Dictionary<int, StageRow> _byIndex;

        /// <summary>CSV 순서대로. 스테이지 번호 ↔ Index 매핑은 아직 미결정이라 여기서 정하지 않는다.</summary>
        public IReadOnlyList<StageRow> InOrder => _rows;
        public int Count => _rows.Count;

        public StageRow Get(int index)
        {
            if (_byIndex.TryGetValue(index, out var row)) return row;
            throw new CsvException($"Stage.csv 에 Index {index} 가 없다");
        }

        public bool TryGet(int index, out StageRow row) => _byIndex.TryGetValue(index, out row);

        public StageTable(Csv csv)
        {
            csv.RequireColumns("Index", "Bg_img", "Touch_Scroll", "Off_Scroll", "Off_Delay",
                "Boss_Id", "Boss_Hp", "Boss_Def", "Limit");

            _rows = new List<StageRow>(csv.RowCount);
            _byIndex = new Dictionary<int, StageRow>(csv.RowCount);

            for (int r = 0; r < csv.RowCount; r++)
            {
                var row = new StageRow
                {
                    Index = csv.GetInt(r, "Index"),
                    BgImage = csv.GetString(r, "Bg_img"),
                    TouchScroll = csv.GetLong(r, "Touch_Scroll"),
                    OffScroll = csv.GetLong(r, "Off_Scroll"),
                    OffDelay = csv.GetDouble(r, "Off_Delay"),
                    Limit = csv.GetDouble(r, "Limit"),
                    Normals = new StageSlot[StageRow.NormalSlotCount],
                };

                for (int i = 0; i < StageRow.NormalSlotCount; i++)
                {
                    string prefix = $"Monster_{i + 1:00}_";
                    row.Normals[i] = new StageSlot(
                        csv.GetInt(r, prefix + "Id"),
                        csv.GetInt(r, prefix + "Hp"),
                        csv.GetInt(r, prefix + "Def"));
                }

                row.Boss = new StageSlot(
                    csv.GetInt(r, "Boss_Id"),
                    csv.GetInt(r, "Boss_Hp"),
                    csv.GetInt(r, "Boss_Def"));

                if (_byIndex.ContainsKey(row.Index))
                    throw new CsvException($"Stage.csv 에 Index {row.Index} 가 두 번 나온다");

                _byIndex.Add(row.Index, row);
                _rows.Add(row);
            }

            if (_rows.Count == 0)
                throw new CsvException("Stage.csv 에 행이 없다");
        }
    }
}
