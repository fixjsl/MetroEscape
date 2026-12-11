using UnityEngine;
using MonsterStates;

// 발각 전에만 눈빛 파티클을 켬. 주기·번쩍이는 시간은 파티클 설정(Duration·Lifetime)에서 조정
// 손전등이 비추는 동안은 숨김 (주기는 계속 돌아서, 빛이 떠나면 원래 박자대로 보임)
[RequireComponent(typeof(MonsterStateMachine))]
public class MonsterEyeGlow : MonoBehaviour
{
    [SerializeField] ParticleSystem glow;   // 늑대 자식에 둔 눈빛 이펙트

    MonsterStateMachine monster;
    ParticleSystemRenderer glowRenderer;
    bool isOn;

    void Awake()
    {
        monster = GetComponent<MonsterStateMachine>();
        if (glow == null) return;
        glowRenderer = glow.GetComponent<ParticleSystemRenderer>();
        glow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void LateUpdate()
    {
        if (glow == null) return;

        bool on = ShouldGlow(monster);
        if (on != isOn)
        {
            isOn = on;
            if (on) glow.Play();
            else glow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // 남은 빛도 바로 지움
        }

        bool show = !monster.IsLit;
        if (glowRenderer != null && glowRenderer.enabled != show) glowRenderer.enabled = show;
    }

    // 살아 있고 발각 전
    public static bool ShouldGlow(MonsterStateMachine m) =>
        !(m.ActiveState is Die) && m.CanBeExecuted();
}
