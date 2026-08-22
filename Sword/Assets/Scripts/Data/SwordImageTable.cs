using System.Collections.Generic;

namespace Sword.Data
{
    public sealed class SwordImageRow
    {
        public int Index;
        public long Min;   // Total_Enchant_01
        public long Max;   // Total_Enchant_02 (포함)
        public string Image;
    }

    /// <summary>
    /// Sword_Image.csv — 강화 수치(4스탯 합) 구간별 검 이미지 10종.
    /// 10행뿐이라 순차 검색으로 충분하다.
    /// </summary>
    public sealed class SwordImageTable
    {
        readonly List<SwordImageRow> _rows;

        public IReadOnlyList<SwordImageRow> All => _rows;

        /// <summary>구간에 맞는 이미지 이름. 어느 구간에도 안 걸리면 마지막 구간을 쓴다.</summary>
        public string ImageFor(long totalEnchant)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (totalEnchant >= row.Min && totalEnchant <= row.Max) return row.Image;
            }
            return _rows[_rows.Count - 1].Image;
        }

        public SwordImageTable(Csv csv)
        {
            csv.RequireColumns("Index", "Total_Enchant_01", "Total_Enchant_02", "Image");

            _rows = new List<SwordImageRow>(csv.RowCount);
            for (int r = 0; r < csv.RowCount; r++)
            {
                var row = new SwordImageRow
                {
                    Index = csv.GetInt(r, "Index"),
                    Min = csv.GetLong(r, "Total_Enchant_01"),
                    Max = csv.GetLong(r, "Total_Enchant_02"),
                    Image = csv.GetString(r, "Image"),
                };
                if (row.Max < row.Min)
                    throw new CsvException($"Sword_Image.csv {r + 2}번째 줄 구간이 뒤집혔다: {row.Min} … {row.Max}");
                _rows.Add(row);
            }

            if (_rows.Count == 0)
                throw new CsvException("Sword_Image.csv 에 행이 없다");
        }
    }
}
