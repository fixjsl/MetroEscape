using MonsterStates;
using UnityEngine;

public class MonsterDetection : CharacterSystem<MonsterStateMachine>
{
    IntervalTimer Timer = new();
    bool running;
    int lostFrames;
    const int lostThreshold = 20;         // 2초 유예

    // 지금 손전등이 이 적을 비추는 중 (벽에 막히면 false). 0.1초마다 갱신
    public bool IsLit { get; private set; }

    public MonsterDetection(MonsterStateMachine owner) : base(owner) { }
    protected override float interval => 0.1f;

    public override void Start() { running = true; lostFrames = 0; Timer.Reset(); }
    public override void Stop() { running = false; IsLit = false; }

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
            // 벽 확인은 몸 중심끼리 (발끝끼리 그으면 선 끝이 바닥 콜라이더에 닿아 항상 막힌 것으로 나옴)
            bool blocked = Physics.Linecast(owner.Rb.worldCenterOfMass, target.Rb.worldCenterOfMass, owner.ObstacleMask);
            float dist = Mathf.Max(Vector3.Distance(owner.transform.position, target.transform.position), 1f);
            bool lit = !blocked && IsInFlashlightCone(target.equip.CurrentLight, owner.Rb.worldCenterOfMass);
            IsLit = lit;
            float awareness = CalculateSoundAwareness(target, blocked, dist) + CalculateLightAwareness(target, lit, dist);
            status.detection_gauge += awareness * status.detectionSpeed * interval;

            if (awareness <= 0)
                DecayDetectionGauge();

            // 손전등 감지 진행도 (플레이어가 이 적을 알아차림). 전투 중(발각)엔 감지가 풀리지 않음
            owner.Sense.Tick(lit, interval, status.senseTime, status.senseKeepTime, InCombat());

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
            IsLit = false;
            // 탐지 범위 밖: 게이지를 서서히 감소시킨다.
            // 손전등 감지는 실제로 멀어졌을 때만 풀림. 처형·회피 중엔 플레이어 레이어가 Dodge로 바뀌어
            // 위 OverlapBox에 안 잡히므로, 레이어와 상관없이 플레이어 몸이 범위 안인지 한 번 더 봄
            if (!InCombat() && !IsPlayerInBox(status.detectHalfExtents))
                owner.Sense.Reset();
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

    // 발각됨 (게이지 100). 상태가 전투인지(MonsterState.IsCombat)와는 다른 기준
    bool InCombat() => owner.status.detection_gauge >= MonsterStateMachine.MaxDetectionGauge;

    bool IsPlayerInBox(Vector3 halfExtents)
    {
        var p = PlayerStateMachine.Instance;
        if (p == null || !p.TryGetComponent<Collider>(out var body)) return false;
        return new Bounds(owner.transform.position, halfExtents * 2f).Intersects(body.bounds);
    }

    // 플레이어가 이 적을 비추고 있을 때만 (손전등 범위 안 + 사이에 벽 없음)
    float CalculateLightAwareness(PlayerStateMachine player, bool lit, float dist)
    {
        if (!lit) return 0f;
        return player.status.currentbrighten / dist;
    }

    // 손전등(Spot Light)이 이 위치를 비추는지: 켜져 있고, 사거리 안이고, 콘 각도 안 (벽은 호출하는 쪽에서 Linecast)
    static bool IsInFlashlightCone(Light light, Vector3 worldPos)
    {
        if (light == null || !light.isActiveAndEnabled || light.type != LightType.Spot) return false;

        Vector3 toTarget = worldPos - light.transform.position;
        if (toTarget.sqrMagnitude > light.range * light.range) return false;

        return Vector3.Angle(light.transform.forward, toTarget) <= light.spotAngle * 0.5f;
    }
}
