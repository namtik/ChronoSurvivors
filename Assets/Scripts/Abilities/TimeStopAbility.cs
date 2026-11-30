using System.Collections;
using UnityEngine;

// 시간 정지: 모든 적을 멈추는 능력
[CreateAssetMenu(fileName = "TimeStop", menuName = "Chrono/Ability/Time Stop")]
public class TimeStopAbility : TimeAbility
{
    [Tooltip("전용 강화 레벨당 정지 중 피해 증가율")]
    public float ShatterBonusPerLevel = 0.4f;

    public override IEnumerator Run(TimeAbilityContext ctx)
    {
        GameAssets a = GameAssets.Instance;
        Vector3 pos = ctx.Player.transform.position;
        if (a != null)
        {
            AudioManager.Play(a.TimeStop, 0.8f, 0.1f, 0f, 0.7f);
            VfxManager.Spawn(a.TimeStopRing, pos, new Color(0.5f, 0.95f, 1f, 0.9f), 0.5f, 6f, 0.7f, 90f);
        }

        Weapon weapon = ctx.Player.EquippedWeapon;
        if (weapon != null) weapon.AbilityDamageMultiplier = 1f + ShatterBonusPerLevel * ctx.PowerLevel;

        ctx.Core.SetTimeScale(0f);
        yield return ctx.Core.WaitAbilityTime(ctx.Duration);
        ctx.Core.SetTimeScale(1f);

        if (weapon != null) weapon.AbilityDamageMultiplier = 1f;
        if (a != null) AudioManager.Play(a.TimeResume, 0.6f, 0.1f, 0f, 1.2f);
    }
}
