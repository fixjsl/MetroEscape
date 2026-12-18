using UnityEngine;

// 손전등으로 감지해 둔(기습 가능한) 적은 플레이어 몸과 부딪히지 않음.
// 부딪히면 OnCollisionEnter가 발각(전투)으로 넘겨서 기습할 수 없었음.
// 레이어를 바꾸면 Stun 레이어 교체·처형 OverlapSphere 마스크와 엉키므로, 이 몸과 플레이어 몸 한 쌍만 충돌을 끔
public class MonsterPassThrough : CharacterSystem<MonsterStateMachine>
{
    readonly Collider body;
    bool passing;   // 지금 플레이어 몸과 충돌을 끈 상태인지

    public MonsterPassThrough(MonsterStateMachine owner, Collider body) : base(owner) { this.body = body; }

    public override void Tick()
    {
        bool pass = owner.Sense.IsSensed && owner.CanBeExecuted() && !(owner.ActiveState is MonsterStates.Die);
        if (pass == passing) return;
        var player = PlayerStateMachine.Instance;
        if (player == null || body == null) return;
        MonsterStateMachine.IgnoreBodies(body, player.GetComponents<Collider>(), pass);
        passing = pass;
    }
}
