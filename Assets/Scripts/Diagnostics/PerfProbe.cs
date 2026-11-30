using System.Collections.Generic;
using System.Diagnostics;

// 시스템별 실행 시간 누적 측정 (벤치마크 중에만 동작)
public static class PerfProbe
{
    public static bool Enabled;

    private static readonly Dictionary<string, double> Totals = new Dictionary<string, double>();
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

    public static long Begin() => Enabled ? Stopwatch.GetTimestamp() : 0;

    public static void End(string key, long start)
    {
        if (Enabled) Add(key, (Stopwatch.GetTimestamp() - start) * TicksToMs);
    }

    public static void Add(string key, double value)
    {
        if (!Enabled) return;
        Totals.TryGetValue(key, out double v);
        Totals[key] = v + value;
    }

    public static double Get(string key) => Totals.TryGetValue(key, out double v) ? v : 0.0;

    public static void Reset() => Totals.Clear();
}
