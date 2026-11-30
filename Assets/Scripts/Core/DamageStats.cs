// 이번 판에서 공격 출처별로 적에게 준 피해량 (결과 화면 피해 기록용)
public enum DamageSource { Weapon = 0, OrbitBlades = 1, Explosion = 2, Shockwave = 3 }

public static class DamageStats
{
    public const int SourceCount = 4;

    private static readonly float[] Totals = new float[SourceCount];

    public static float Get(DamageSource source) => Totals[(int)source];

    public static void Add(int source, float amount)
    {
        if (source >= 0 && source < SourceCount) Totals[source] += amount;
    }

    public static void Reset()
    {
        for (int i = 0; i < SourceCount; i++) Totals[i] = 0f;
    }
}
