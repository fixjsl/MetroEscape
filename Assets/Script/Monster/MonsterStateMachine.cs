
using System.Collections.Generic;
using UnityEngine;
using MonsterStates;


public class MonsterStateMachine : MonoBehaviour, IEffectTarget, IDamageable
{
    public readonly StateMachine<MonsterState> fsm = new();
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] protected LayerMask playerLayer;
    public LayerMask ObstacleMask => obstacleMask;   // MonsterDetection이 읽음
    public LayerMask PlayerLayer => playerLayer;     // MonsterDetection이 읽음
    private MonsterDetection detection;              // UseDetection이 false면 null (보스)
    // UI 등 바깥에서 구독 (MonsterUIBinder)
    public event System.Action Hidden;      // HideUI() — 풀로 돌아갈 때
    public event System.Action Respawned;   // CycleRespawn() 끝
    public event System.Action Died;        // 죽은 순간 (처치 기록용)
    public event System.Action<ItemPickup> LootSpawned;   // 죽으면서 떨어뜨린 아이템 하나 (세이브가 기록)
    public ItemPickup ItemPickupPrefab => itemPickupPrefab;
    public PlayerStateMachine Targetplayer {  get; private set; }
    public MonsterState ActiveState => fsm.Current;
    public Rigidbody Rb { get; private set; }
    public Animator animator { get; private set; }
    private Collider _col;
    private bool _playerPassing;                   // 지금 플레이어 몸과 충돌을 끈 상태인지
    public MonsterStatus status;
    public const float MaxDetectionGauge = 100f;   // 감지 게이지 최대(= 발견)
    public SenseMeter Sense { get; } = new();      // 손전등 감지 진행도 (MonsterDetection이 올리고 MonsterOutline·기습이 읽음)
    public int[] AttackHashes => status.AttackHashes;
    [SerializeField] private LootTable lootTable;
    [SerializeField] private ItemPickup itemPickupPrefab;
    [SerializeField] private ContainerObject corpse;
    public ContainerObject Corpse => corpse;

    [SerializeField]
    public Transform spawnpoint;
    [SerializeField] private float hitAnimLength = 0.5f;
    public float HitAnimLength => hitAnimLength;
    [SerializeField] private float stunAnimLength = 1f;
    public float StunAnimLength => stunAnimLength;
    [SerializeField] private Collider attackCollider; 
     public bool IsReturningFromAttack { get; set; }
    public Collider AttackCollider => attackCollider;
    // 훅영역
    public bool PreserveBattleTimer { get; set; } = false;
    protected virtual bool UseDetection => true; //탐지
    public virtual bool Patrols => true; // 순찰
    public virtual float ReturnSpeed => status.speed;//속도
    public virtual int ReturnAnim => MonsterAnim.move; //애니메이션
    public virtual void OnReturnArrived() => ChangeState<MonsterStates.Idle>();
    public virtual void OnReachedBattleRange() => ChangeState<MonsterStates.Battle>();
    public virtual void ChooseAttack() => ChangeState<MonsterStates.Attack>();
    public virtual int PickAttackAnim() => AttackHashes[Random.Range(0, AttackHashes.Length)];
    public virtual float BattleChargeSpeed => status.chasespeed;
    public virtual float ApproachAnimSpeed => 0.7f;
    public virtual bool KeepsBattleTimer => false;
    public virtual bool ScalesStunAnim => true;
    public virtual bool RespawnsOnCycle => true;
    public virtual bool IgnoresHitReaction => ActiveState.isBlock;
    public bool hasCried = false;
    public event System.Action Cry;
    public void RaiseCried()
    {
        if (hasCried) return;
        if (status.detection_gauge <= status.cryThreshold) return;
        hasCried = true;
        Cry?.Invoke();
        
    }
    protected AudioSource _audio;

    // 효과(출혈 등)
    public StatModifierSet Modifiers { get; } = new();   // 몬스터는 아직 스탯 버프 없음. 효과 시스템이 요구해서 둠
    public EffectRunner effects { get; private set; }
    public void Heal(float amount) { if (status.Hp <= 0) return; status.Hp += amount; }
    public void TakeDamage(float amount) { if (status.Hp <= 0) return; status.Hp -= amount; }   // 움찔 없이 HP만
    public virtual void OnAggro() {
        status.detection_gauge = MaxDetectionGauge;
        if (Targetplayer == null) SetTarget(PlayerStateMachine.Instance);
    }
    // 플레이어와 몸이 부딪히면 바로 발각
    protected virtual void OnCollisionEnter(Collision collision)
    {
        if ((playerLayer.value & (1 << collision.gameObject.layer)) == 0) return;
        if (status.detection_gauge >= MaxDetectionGauge) return;
        OnAggro();
    }
    private void OnCry()
    {
        if (_audio != null && status.crysound != null) _audio.PlayOneShot(status.crysound);
    }
    public virtual void stateInit()
    {
        foreach (var s in StateFactory.CreateAll<MonsterState>(this, t => t.Namespace == "MonsterStates")) fsm.Register(s);
        fsm.Start<MonsterStates.Idle>();
    }
    protected virtual void Awake()
    {

        status = Instantiate(status);
        baseMaxhp = status.Maxhp;
        baseAtk = status.atk;
        IsReturningFromAttack = false;
        status.Hp = status.Maxhp;
        Rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        _col = GetComponent<Collider>();
        _audio = GetComponent<AudioSource>();
        if (corpse != null) corpse.enabled = false;
        status.OnDie += OnDieHandler;
        status.OnDie += SpawnLoot;
        Cry += OnCry; 
        if (UseDetection) detection = new MonsterDetection(this);
        effects = new EffectRunner(this);
        stateInit();

        MonsterManager.Register(this);
    }
    public bool IsFrozen { get; private set; }

    public void Freeze()
    {
        IsFrozen = true;
        Rb.isKinematic = true;
    }

    public void Unfreeze()
    {
        IsFrozen = false;
        Rb.isKinematic = false;
    }

    protected virtual void Update()
    {
        if (!(ActiveState is Die)) effects.Tick(Time.deltaTime);
        if (!IsFrozen) ActiveState?.LogicUpdate();
        // 처형당하는 중(Freeze)엔 감지를 멈춤: 플레이어가 Dodge 레이어라 놓친 걸로 처리돼 게이지가 줄고 타깃을 잃어서,
        // 처형이 끝나도 전투로 안 돌아오고 기습 처형이 또 됐음
        if (!IsFrozen) detection?.Tick();
        RaiseCried();
        UpdatePlayerPassThrough();
    }

    // 손전등으로 감지해 둔(기습 가능한) 적은 플레이어 몸과 부딪히지 않음.
    // 부딪히면 OnCollisionEnter가 발각(전투)으로 넘겨서 기습할 수 없었음.
    // 레이어를 바꾸면 Stun 레이어 교체·처형 OverlapSphere 마스크와 엉키므로, 이 몸과 플레이어 몸 한 쌍만 충돌을 끔
    void UpdatePlayerPassThrough()
    {
        bool pass = Sense.IsSensed && CanBeExecuted() && !(ActiveState is Die);
        if (pass == _playerPassing) return;
        var player = PlayerStateMachine.Instance;
        if (player == null || _col == null) return;
        IgnoreBodies(_col, player.GetComponents<Collider>(), pass);
        _playerPassing = pass;
    }

    // body와 others 중 트리거가 아닌 콜라이더끼리 충돌을 끄거나 켬 (트리거=공격 판정은 그대로)
    public static void IgnoreBodies(Collider body, Collider[] others, bool ignore)
    {
        foreach (var c in others)
            if (c != null && !c.isTrigger) Physics.IgnoreCollision(body, c, ignore);
    }
    protected virtual void FixedUpdate()
    {
        if (!IsFrozen) ActiveState?.PhysicalUpdate();
    }
    public void ChangeState<T>() where T : MonsterState
    {
        fsm.ChangeState<T>();
    }
    public virtual void OnHit(float Damage, float stunStrength, float knockback = 0f)
    {

        OnAggro();
        if (IgnoresHitReaction)
        {
            ActiveState?.HandleDamage(Damage);
            return;
        }
        var hitState = fsm.Get<MonsterStates.Hit>() as MonsterStates.Hit;
        hitState.SetHitDuration(stunStrength);
        hitState.SetKnockback(knockback);
        ChangeState<MonsterStates.Hit>();
        ActiveState?.HandleDamage(Damage);
    }
    public virtual void OnExeHit(float Damage)
    {
        ActiveState?.HandleDamage(Damage);
        if (status.Hp <= 0) return;
        OnAggro();   // 기습당하면 발각(게이지 100). 안 올리면 전투 중에도 기습 가능·몸 통과·눈빛이 남음
        ChangeState<Battle>();
    }
    public void HideUI()
    {
        Hidden?.Invoke();
    }
    protected virtual void OnEnable()
    {
        StartDetection();
    }
    protected virtual void OnDisable()
    {
        StopDetection();
    }
    public void StartDetection() => detection?.Start();
    public void StopDetection() => detection?.Stop();
    public bool IsLit => detection != null && detection.IsLit;   // 손전등이 지금 비추는 중

    public bool IsInBattleRange()
    {
        if (Targetplayer == null) return false;
        Vector3 delta = Targetplayer.transform.position - transform.position;
        return Mathf.Abs(delta.x) <= status.battleHalfExtents.x &&
               Mathf.Abs(delta.y) <= status.battleHalfExtents.y;
    }

    // 기습 가능: 아직 발각 전 (광원 Off 조건은 플레이어 쪽에서 봄). 보스는 기습 불가
    // 기습(발각 전 처형)은 적이 아직 모를 때만: 게이지 100 미만 + 전투 상태가 아님
    // (전투 중에도 빛·소리가 없으면 게이지가 줄어서, 전투 중인 적이 다시 기습 대상이 됐음)
    public virtual bool CanBeExecuted() => status.detection_gauge < MaxDetectionGauge && !IsInCombatState;
    public bool IsInCombatState => IsCombatState(ActiveState);
    public static bool IsCombatState(MonsterState s) =>
        s is Battle || s is MonsterStates.Attack || s is Chase || s is MonsterStates.Hit || s is Stun;

    public void SetTarget(PlayerStateMachine target)
    {
        Targetplayer = target;
    }

    public virtual void LoseTarget()
    {
        Targetplayer = null;
        ChangeState<Return>();
    }

    public virtual void ChangeStun()
    {
        ChangeState<Stun>();
    }
    public bool NeedTurn(float targetx)
    {
        float dirToPlayer = targetx - transform.position.x;
        // 내가 바라보는 방향
        float myDir = Vector3.Dot(transform.forward, Vector3.right);
        return (dirToPlayer > 0 && myDir < 0) || (dirToPlayer < 0 && myDir > 0);
    }
    public void FaceTowardX(float targetx)
    {
        float dirToPlayer = targetx - transform.position.x;
        float targetY = dirToPlayer > 0 ? 90f : 270f;
        Rb.rotation = Quaternion.Euler(0, targetY, 0);
    }
    // 밤 강화: 최대 HP·공격력에 배율 (낮이면 1 = 원래 값). HP는 비율을 유지해서 늘고 줆
    float baseMaxhp, baseAtk;
    public void ApplyPower(float k)
    {
        float ratio = status.Maxhp > 0 ? status.Hp / status.Maxhp : 1f;
        status.Maxhp = baseMaxhp * k;
        status.atk = baseAtk * k;
        if (status.Hp > 0) status.Hp = status.Maxhp * ratio;   // 죽은 몬스터는 그대로 (살아나면 안 됨)
    }

    public void CycleRespawn()
    {
        ApplyPower(MonsterManager.Power);   // 밤에 새로 나온 몬스터도 강함
        gameObject.SetActive(true);
        enabled = true;

        gameObject.layer = LayerCache.Monster;
        if (_col != null) { _col.isTrigger = false; _col.enabled = true; }
        if (AttackCollider != null)
        {
            AttackCollider.gameObject.layer = LayerCache.MonsterHitbox;
            AttackCollider.enabled = false;
        }

        if (corpse != null) { corpse.enabled = false; corpse.SetContents(null); }   // 풀에서 다시 쓸 때 이전 시체 내용 비움

        IsFrozen = false;
        Rb.isKinematic = false;
        animator.applyRootMotion = true;
        animator.speed = 1f;

        status.Hp = status.Maxhp;
        status.detection_gauge = 0f;
        Sense.Reset();
        hasCried = false;
        effects.ClearAll();
        IsReturningFromAttack = false;
        Targetplayer = null;

        // Transform도 같이 옮김: 방금 Instantiate·SetParent로 Transform이 바뀐 프레임에 Rb.position만 바꾸면
        // 다음 물리 단계에서 Transform 값(풀에서 나온 자리 = 원점)으로 되돌아감
        if (spawnpoint != null)
        {
            transform.position = spawnpoint.position;
            Rb.position = spawnpoint.position;
        }
        Rb.linearVelocity = Vector3.zero;

        ChangeState<MonsterStates.Idle>();
        Respawned?.Invoke();
    }

    // 세이브에서 불러온 시체: 그 자리에 죽은 상태로 놓음 (Hp는 안 건드려서 죽음 처리·드롭이 다시 안 일어남)
    public void RestoreAsCorpse(Vector3 position, List<(ItemBase item, int count)> corpseItems)
    {
        transform.position = position;
        Rb.position = position;
        Rb.linearVelocity = Vector3.zero;
        if (corpse != null) corpse.SetContents(corpseItems);   // null이면 아직 안 뒤진 시체 (열 때 새로 굴림)
        effects.ClearOnDeath();
        ChangeState<MonsterStates.Die>();
    }

    protected virtual void OnDieHandler()
    {
        Died?.Invoke();
        effects.ClearOnDeath();
        ChangeState<MonsterStates.Die>();
    }
    public bool TurnToward(float targetX, int moveAnim)
    {
        if (NeedTurn(targetX))
        {
            animator.CrossFade(MonsterAnim.moveTurn, 0.01f);
            return true;
        }
        animator.CrossFade(moveAnim, 0.01f);
        return false;
    }
    public void FinishTurn(float targetX, int moveAnim)
    {
        FaceTowardX(targetX);
        animator.CrossFade(moveAnim, 0.0001f);
    }
    private void SpawnLoot()
    {
        if (lootTable == null || itemPickupPrefab == null) return;
        var drops = lootTable.Roll();
        for (int i = 0; i < drops.Count; i++)
        {
            var pos = transform.position + Vector3.up * 0.5f + Vector3.right * (i * 0.5f);
            var pickup = Instantiate(itemPickupPrefab, pos, Quaternion.identity);
            pickup.Setup(drops[i].item, drops[i].count);
            LootSpawned?.Invoke(pickup);
        }
    }

    void OnAnimatorMove()
    {
        Rb.MoveRotation(Rb.rotation * animator.deltaRotation);
    }
    private void OnDestroy()
    {
        MonsterManager.Unregister(this);
    }

}
