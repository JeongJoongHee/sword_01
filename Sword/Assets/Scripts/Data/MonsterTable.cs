using System.Collections.Generic;

namespace Sword.Data
{
    public enum MonsterType
    {
        Normal = 1,
        MiddleBoss = 2, // 예약. 현재 데이터에는 없다
        Boss = 3,
    }

    public sealed class MonsterRow
    {
        public int Index;
        public MonsterType Type;
        public string Name;
        public string Image;
        public long Hp;   // 기준 체력. 스테이지 배율을 곱해서 쓴다
        public long Def;  // 기준 방어력. 마찬가지
    }

    /// <summary>Monster.csv — 몬스터 원형 30종. 100스테이지 구간마다 6종(일반 5 + 보스 1).
    /// Index 는 5000 + 구간 + 슬롯 — 예: 201~300스테이지의 첫 일반몹은 5300.</summary>
    public sealed class MonsterTable
    {
        readonly Dictionary<int, MonsterRow> _byIndex;
        readonly List<MonsterRow> _all;

        public IReadOnlyList<MonsterRow> All => _all;
        public int Count => _all.Count;

        public MonsterRow Get(int index)
        {
            if (_byIndex.TryGetValue(index, out var row)) return row;
            throw new CsvException($"Monster.csv 에 Index {index} 가 없다");
        }

        public bool TryGet(int index, out MonsterRow row) => _byIndex.TryGetValue(index, out row);

        public MonsterTable(Csv csv)
        {
            csv.RequireColumns("Index", "Monster_Type", "Monster_Name", "Monster_Image",
                "Monster_Hp", "Monster_Def");

            _all = new List<MonsterRow>(csv.RowCount);
            _byIndex = new Dictionary<int, MonsterRow>(csv.RowCount);

            for (int r = 0; r < csv.RowCount; r++)
            {
                var row = new MonsterRow
                {
                    Index = csv.GetInt(r, "Index"),
                    Type = (MonsterType)csv.GetInt(r, "Monster_Type"),
                    Name = csv.GetString(r, "Monster_Name"),
                    Image = csv.GetString(r, "Monster_Image"),
                    Hp = csv.GetLong(r, "Monster_Hp"),
                    Def = csv.GetLong(r, "Monster_Def"),
                };

                if (row.Index == 0)
                    throw new CsvException($"Monster.csv {r + 2}번째 줄 Index 가 0이다. 0은 '몬스터 없음'으로 쓴다");
                if (_byIndex.ContainsKey(row.Index))
                    throw new CsvException($"Monster.csv 에 Index {row.Index} 가 두 번 나온다");

                _byIndex.Add(row.Index, row);
                _all.Add(row);
            }
        }
    }
}
