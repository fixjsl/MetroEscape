using MonsterStates;
using UnityEngine;

public class MonsterDetection : CharacterSystem<MonsterStateMachine>
{
    IntervalTimer Timer = new();
    bool running;
    int lostFrames;
    const int lostThreshold = 20;         // 2초 유예

    public MonsterDetection(MonsterStateMachine owner) : base(owner) { }
    protected override float interval => 0.1f;

    public override void Start() { running = true; lostFrames = 0; Timer.Reset(); }
    public override void Stop() => running = false;

    public override void Tick()
    {
        if (!running || !Timer.Timer(interval)) return;

        var status = owner.status;
        Collider[] hitPlayers = Physics.OverlapBox(owner.transform.position, status.detectHalfExtents, Quaternion.identity, owner.PlayerLayer);

        if (hitPlayers.Length > 0)
        {
            // 플레이어를 찾음!
            lostFrames = 0;
            owner.SetTarget(hitPlayers[0].GetComponent<PlayerStateMachine>());
            var target = owner.Targetplayer;

            // 빛·소리로만 게이지가 오름 (가까울수록 많이). 몸이 닿으면 100은 MonsterStateMachine.OnCollisionEnter
            // 벽 확인과 거리는 한 번만 구해서 둘이 같이 씀
            bool blocked = Physics.Linecast(owner.transform.position, target.transform.position, owner.ObstacleMask);
            float dist = Mathf.Max(Vector3.Distance(owner.transform.position, target.transform.position), 1f);
            float awareness = CalculateSoundAwareness(target, blocked, dist) + CalculateLightAwareness(target, blocked, dist);
            status.detection_gauge += awareness * status.detectionSpeed * interval;

            if (awareness <= 0)
                DecayDetectionGauge();

            // 감지 게이지 초과 시 Chase 전환
            if (status.detection_gauge >= MonsterStateMachine.MaxDetectionGauge)
            {
                if (owner.ActiveState is MonsterStates.Idle || owner.ActiveState is MonsterStates.Move || owner.ActiveState is MonsterStates.Return)
                {
                    owner.ChangeState<Chase>();
                }
            }
        }
        else
        {
            // 탐지 범위 밖: 게이지를 서서히 감소시킨다
            DecayDetectionGauge();

            if (owner.Targetplayer != null)
            {
                // 순찰 중이면 멈추고 경계
                if (lostFrames == 0 && owner.ActiveState is MonsterStates.Move)
                    owner.ChangeState<MonsterStates.Idle>();

                lostFrames++;
                if (lostFrames >= lostThreshold)
                {
                    lostFrames = 0;
                    owner.LoseTarget();
                }
            }
        }
    }

    // 탐지 게이지를 진정도만큼 감소시킨다. 하한은 0. (MonsterStateMachine에서 옮김)
    void DecayDetectionGauge()
    {
        owner.status.detection_gauge = Mathf.Max(0f, owner.status.detection_gauge - owner.status.recovery * interval);
    }

    float CalculateSoundAwareness(PlayerStateMachine player, bool blocked, float dist)
    {
        float noise = player.status.currentnoise;
        if (blocked) noise *= 0.2f;   // 벽 너머 소리는 약하게
        return noise / dist;
    }

    // 플레이어가 이 적을 비추고 있을 때만 (손전등 범위 안 + 사이에 벽 없음)
    float CalculateLightAwareness(PlayerStateMachine player, bool blocked, float dist)
    {
        if (blocked || !IsInFlashlightCone(player.equip.CurrentLight, owner.Rb.worldCenterOfMass)) return 0f;
        return player.status.currentbrighten / dist;
    }

    // 손전등(Spot Light)이 이 위치를 비추는지: 켜져 있고, 사거리 안이고, 콘 각도 안 (벽은 호출하는 쪽에서 Linecast)
    static bool IsInFlashlightCone(Light light, Vector3 worldPos)
    {
        if (light == null || !light.enabled || light.type != LightType.Spot) return false;

        Vector3 toTarget = worldPos - light.transform.position;
        if (toTarget.sqrMagnitude > light.range * light.range) return false;

        return Vector3.Angle(light.transform.forward, toTarget) <= light.spotAngle * 0.5f;
    }
}
