internal static class CriticalHit
{
    internal const int ChancePercent = 25;
    internal const float DamageMultiplier = 1.2f;
    internal const float StaggerMultiplier = 1.5f;

    // Roll once per target, after immunity checks. Reuse the result for damage, stun and UI.
    internal static bool Roll() => UnityEngine.Random.Range(0, 100) < ChancePercent;
}
