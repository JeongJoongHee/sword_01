using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sword.Data
{
    /// <summary>
    /// 테이블 CSV 한 장. 열은 헤더 이름으로 찾는다.
    ///
    /// 파서 규약 (CLAUDE.md · 파서 주의사항)
    ///  - UTF-8 BOM 제거. 5개 파일 전부 BOM이 붙어 있다
    ///  - CRLF / LF 양쪽 처리
    ///  - 전 필드 Trim. 과거에 "Werewolf " 같은 후행 공백이 있었다
    ///  - 큰따옴표로 감싼 필드 안의 쉼표·줄바꿈 허용
    ///
    /// 값이 잘못됐을 때는 조용히 0을 돌려주지 않고 파일·행·열을 붙여 던진다.
    /// 데이터로 굴러가는 게임이라 여기서 삼키면 원인을 못 찾는다.
    /// </summary>
    public sealed class Csv
    {
        readonly string _name;
        readonly Dictionary<string, int> _column;
        readonly List<string[]> _rows;

        public string Name => _name;
        public int RowCount => _rows.Count;

        public Csv(string name, string text)
        {
            _name = name;
            if (string.IsNullOrEmpty(text))
                throw new CsvException($"{name}.csv 가 비어 있다");

            var all = SplitRows(StripBom(text));
            if (all.Count < 1)
                throw new CsvException($"{name}.csv 에 헤더가 없다");

            var header = all[0];
            _column = new Dictionary<string, int>(header.Length, StringComparer.Ordinal);
            for (int i = 0; i < header.Length; i++)
            {
                if (header[i].Length == 0) continue;
                if (_column.ContainsKey(header[i]))
                    throw new CsvException($"{name}.csv 헤더에 '{header[i]}' 가 두 번 나온다");
                _column.Add(header[i], i);
            }

            _rows = all.GetRange(1, all.Count - 1);
        }

        public bool HasColumn(string column) => _column.ContainsKey(column);

        /// <summary>헤더에 이 열들이 전부 있는지 확인한다. 없으면 어떤 열이 빠졌는지 알려준다.</summary>
        public void RequireColumns(params string[] columns)
        {
            List<string> missing = null;
            foreach (var c in columns)
            {
                if (_column.ContainsKey(c)) continue;
                (missing ??= new List<string>()).Add(c);
            }
            if (missing != null)
                throw new CsvException($"{_name}.csv 에 열이 없다: {string.Join(", ", missing)}");
        }

        public string GetString(int row, string column)
        {
            if (row < 0 || row >= _rows.Count)
                throw new CsvException($"{_name}.csv 행 범위를 벗어났다: {row} (전체 {_rows.Count})");
            if (!_column.TryGetValue(column, out int col))
                throw new CsvException($"{_name}.csv 에 '{column}' 열이 없다");

            var fields = _rows[row];
            if (col >= fields.Length)
                throw new CsvException(
                    $"{_name}.csv {Where(row)} '{column}' 칸이 없다 (열 {fields.Length}개뿐)");
            return fields[col];
        }

        public int GetInt(int row, string column)
        {
            var raw = GetString(row, column);
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                return v;
            throw new CsvException($"{_name}.csv {Where(row)} '{column}' = \"{raw}\" 는 정수가 아니다");
        }

        public long GetLong(int row, string column)
        {
            var raw = GetString(row, column);
            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v))
                return v;
            throw new CsvException($"{_name}.csv {Where(row)} '{column}' = \"{raw}\" 는 정수가 아니다");
        }

        public double GetDouble(int row, string column)
        {
            var raw = GetString(row, column);
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return v;
            throw new CsvException($"{_name}.csv {Where(row)} '{column}' = \"{raw}\" 는 숫자가 아니다");
        }

        // 파일에서 눈으로 찾을 수 있게 헤더를 포함한 실제 줄 번호로 말한다.
        string Where(int row) => $"{row + 2}번째 줄";

        const char Bom = (char)0xFEFF;

        static string StripBom(string text) =>
            text.Length > 0 && text[0] == Bom ? text.Substring(1) : text;

        static List<string[]> SplitRows(string text)
        {
            var rows = new List<string[]>();
            var fields = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            bool rowHasContent = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                if (quoted)
                {
                    if (c != '"') { field.Append(c); continue; }
                    // "" 는 따옴표 한 개
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = false;
                    continue;
                }

                switch (c)
                {
                    case '"':
                        quoted = true;
                        rowHasContent = true;
                        break;
                    case ',':
                        fields.Add(field.ToString().Trim());
                        field.Clear();
                        rowHasContent = true;
                        break;
                    case '\r':
                        break; // CRLF 의 CR. LF 에서 줄을 끊는다
                    case '\n':
                        fields.Add(field.ToString().Trim());
                        field.Clear();
                        if (rowHasContent) rows.Add(fields.ToArray());
                        fields.Clear();
                        rowHasContent = false;
                        break;
                    default:
                        field.Append(c);
                        rowHasContent = true;
                        break;
                }
            }

            // 마지막 줄에 개행이 없는 경우
            if (rowHasContent)
            {
                fields.Add(field.ToString().Trim());
                rows.Add(fields.ToArray());
            }

            return rows;
        }
    }

    public sealed class CsvException : Exception
    {
        public CsvException(string message) : base(message) { }
    }
}
