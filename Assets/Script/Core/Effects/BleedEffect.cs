using UnityEngine;

// 출혈: duration초 동안 초당 damagePerSecond 데미지. 다시 걸려도 시간이 새로 시작되지 않음 (중첩 없음)
// 움찔(모션)·이펙트는 나중에
[System.Serializable]
public class BleedEffect : TimedEffect
{
    public float damagePerSecond = 0f;

    // 모두 이 정의 하나를 씀. EffectRunner는 "같은 정의"로 중첩을 막아서, 무기마다 따로 만들면 출혈이 겹쳐 걸림
    // duration은 0이면 무한 지속이 되므로 0으로 두지 말 것
    public static readonly BleedEffect Shared = new BleedEffect { duration = 5f, damagePerSecond = 0f };   // 값은 임시

    public override void OnTick(IEffectTarget target, ActiveEffect active, float dt)
    {
        if (damagePerSecond > 0f && target is IDamageable d)
            d.TakeDamage(damagePerSecond * dt);
    }

    public override void OnReapply(ActiveEffect active) { }   // 시간 그대로

    public override string Describe() => $"{duration}초 동안 초당 {damagePerSecond} 출혈 데미지";

    // 확률(%) 판정. random01은 Random.value (테스트에서 직접 넣음)
    public static bool Roll(float chancePercent, float random01) => chancePercent > 0f && random01 * 100f < chancePercent;
}
