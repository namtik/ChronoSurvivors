using System.Collections;
using UnityEngine;

// 데드아이: 적을 느리게 하고 내 피해를 올리는 능력
[CreateAssetMenu(fileName = "DeadEye", menuName = "Chrono/Ability/Dead Eye")]
public class DeadEyeAbility : TimeAbility
{
    [Range(0.05f, 1f)] public float SlowScale = 0.3f;
    public float DamageBonus = 0.5f;

    [Header("Power upgrade (per level)")]
    public float SlowScaleMultiplierPerLevel = 0.8f; // 강화 레벨당 적 속도 배율
    public float DamageBonusPerLevel = 0.25f;

    public override IEnumerator Run(TimeAbilityContext ctx)
    {
        GameAssets a = GameAssets.Instance;
        if (a != null)
        {
            AudioManager.Play(a.TimeStop, 0.7f, 0.1f, 0f, 1.3f);
            VfxManager.Spawn(a.TimeStopRing, ctx.Player.transform.position, new Color(1f, 0.8f, 0.4f, 0.9f), 0.5f, 5f, 0.6f, 40f);
        }

        float scale = SlowScale * Mathf.Pow(SlowScaleMultiplierPerLevel, ctx.PowerLevel);
        Weapon weapon = ctx.Player.EquippedWeapon;
        if (weapon != null) weapon.AbilityDamageMultiplier = 1f + DamageBonus + DamageBonusPerLevel * ctx.PowerLevel;

        ctx.Core.SetTimeScale(scale);
        yield return ctx.Core.WaitAbilityTime(ctx.Duration);
        ctx.Core.SetTimeScale(1f);

        if (weapon != null) weapon.AbilityDamageMultiplier = 1f;
        if (a != null) AudioManager.Play(a.TimeResume, 0.6f, 0.1f, 0f, 1f);
    }
}
