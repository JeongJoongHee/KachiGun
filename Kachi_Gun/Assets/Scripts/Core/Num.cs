using System;

namespace KachiGun
{
    /// <summary>큰 수 표기: 1,000 = 1k · 10^6 = 1m · 10^9 = 1b · 10^12 = 1t · 그 위는 10^15 = 1aa, 1ab … (세 자리마다 한 단계)</summary>
    public static class Num
    {
        public static string F(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "∞";
            if (v < 0) return "-" + F(-v);
            if (v < 1000) return Math.Floor(v).ToString("0");
            int k = (int)Math.Floor(Math.Log10(v) / 3);
            double m = v / Math.Pow(10, k * 3);
            if (m >= 1000) { k++; m /= 1000; }     // 로그 계산 오차 보정(내림 표기라 999,999 = 999k)
            string unit = Unit(k);
            // 11-12 나라 설정과 상관없이 소수점은 점 (쉼표를 쓰는 나라 폰에서 "1,50k" 로 보였음 — 아래 끝자리 0 지우기가 점만 찾음)
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string s = m < 10 ? Trunc(m, 2).ToString("0.00", inv) : m < 100 ? Trunc(m, 1).ToString("0.0", inv) : Math.Floor(m).ToString("0", inv);
            if (s.Contains(".")) s = s.TrimEnd('0').TrimEnd('.');
            return s + unit;
        }

        /// <summary>11-30 사용자 "전투력은 4자리까지": 늘 숫자 4개 (7.104m · 28.74k · 226.3k), 9999 까지는 줄이지 않고 그대로. 내림 표기</summary>
        public static string F4(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) return F(v);
            if (v < 10000) return Math.Floor(v).ToString("0");
            int k = (int)Math.Floor(Math.Log10(v) / 3);
            double m = v / Math.Pow(10, k * 3);
            if (m >= 1000) { k++; m /= 1000; }
            else if (m < 1) { k--; m *= 1000; }     // 로그 계산 오차 보정
            int d = m < 10 ? 3 : m < 100 ? 2 : 1;
            return Trunc(m + 1e-9, d).ToString("F" + d, System.Globalization.CultureInfo.InvariantCulture) + Unit(k);
        }

        static double Trunc(double v, int d) { double p = Math.Pow(10, d); return Math.Floor(v * p) / p; }

        static readonly string[] Named = { "", "k", "m", "b", "t" };

        // 1 → k · 2 → m · 3 → b · 4 → t · 5 → aa · 6 → ab … 30 → az · 31 → ba …
        static string Unit(int k)
        {
            if (k < Named.Length) return Named[k];
            int n = k - Named.Length;
            return $"{(char)('a' + n / 26 % 26)}{(char)('a' + n % 26)}";
        }

        /// <summary>다이아처럼 소수가 생기는 값: 정수 부분만</summary>
        public static string Gem(double v) => F(Math.Floor(v + 1e-6));

        public static string Time(double sec)
        {
            if (sec < 0) sec = 0;
            int s = (int)Math.Ceiling(sec);
            return s >= 60 ? $"{s / 60}:{s % 60:00}" : L.F("{0}초", s);
        }
    }
}
