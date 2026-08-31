using System;
using System.Globalization;

namespace Sword.Ui
{
    /// <summary>
    /// 숫자 축약 표기. 기술 사양의 규칙 그대로 —
    /// 1,000 단위로 <c>K M B T</c>, 그 다음부터 <c>aa ab ac …</c> (기획서 §8).
    ///
    /// 방치형은 자릿수가 금방 20자리를 넘어가서 그대로 찍으면 화면이 무너진다.
    /// 그래서 <b>화면에 나가는 숫자는 전부 여기를 거친다.</b>
    /// 계산은 double/long 그대로 하고 여기서는 표시만 바꾼다.
    /// </summary>
    public static class NumberFormat
    {
        static readonly string[] Short = { "", "K", "M", "B", "T" };

        /// <summary>
        /// 1,000 미만은 그대로, 그 위는 소수점 두 자리까지 줄여서.
        /// 예: 1234 → "1.23K", 15_000_000 → "15.0M"
        /// </summary>
        public static string Abbrev(double value)
        {
            if (double.IsNaN(value)) return "0";
            if (value < 0) return "-" + Abbrev(-value);
            if (value < 1000) return ((long)value).ToString(CultureInfo.InvariantCulture);

            int tier = 0;
            while (value >= 1000 && tier < 1000)
            {
                value /= 1000;
                tier++;
            }

            string suffix = tier < Short.Length ? Short[tier] : Letters(tier - Short.Length);

            // 세 자리 유효숫자를 유지한다 — 1.23K · 12.3K · 123K
            string number =
                value < 10 ? value.ToString("0.00", CultureInfo.InvariantCulture) :
                value < 100 ? value.ToString("0.0", CultureInfo.InvariantCulture) :
                              value.ToString("0", CultureInfo.InvariantCulture);

            return number + suffix;
        }

        public static string Abbrev(long value) => Abbrev((double)value);

        /// <summary>0 → "aa", 1 → "ab" … 26 → "ba". T 다음의 접미사다.</summary>
        static string Letters(int n)
        {
            if (n < 0) n = 0;
            int first = n / 26, second = n % 26;
            if (first > 25) return "??";           // 26² 단계면 사실상 도달 불가
            return string.Concat((char)('a' + first), (char)('a' + second));
        }

        /// <summary>만분율을 백분율 문자열로. 10000 → "100%", 10 → "0.1%"</summary>
        public static string Percent(long myriad)
        {
            double pct = myriad / 100.0;
            return pct.ToString(Math.Abs(pct % 1) < 0.0001 ? "0" : "0.0",
                                CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>만분율 공격속도를 "1.00 회/초" 로.</summary>
        public static string PerSecond(long myriad) =>
            (myriad / 10000.0).ToString("0.00", CultureInfo.InvariantCulture) + " 회/초";

        /// <summary>남은 시간을 "12.3초" 로. 전투 타이머용.</summary>
        public static string Seconds(double seconds)
        {
            if (seconds < 0) seconds = 0;
            return seconds.ToString("0.0", CultureInfo.InvariantCulture) + "초";
        }
    }
}
