using System.Collections.Generic;
using UnityEngine;
using PlayerStates;

public enum StateType
{
    None, idle, Dodge, Attack, interact,Parry, crouch, WeaponSwap
}
[RequireComponent(typeof(BoxCollider))]
public class PlayerStateMachine : SingletonBehaviour<PlayerStateMachine>, IEffectTarget, IDamageable
{
    public PlayerInput input;
    public PlayerEquipment equip;
    public PlayerArmor armor;
    public PlayerCombat combat;
    public PlayerInteract interact;
    //IEffectTarget
    public StatModifierSet Modifiers => status.Modifiers;
    //IDamageable (이미 죽었으면 무시 → OnDie 중복 방지)
    public void Heal(float amount)
    {
        if (status.Hp <= 0) return;
        status.Hp += amount;
    }
    public void TakeDamage(float amount)
    {
        if (status.Hp <= 0) return;
        status.Hp -= amount;
    }

    public readonly StateMachine<PlayerState> fsm = new();
    //플레이어 객체 및 상태
    public Rigidbody Rb { get; private set; }
    public Animator animator{  get; private set; }
    public BoxCollider Col { get; private set; }
    public Vector3 StandSize { get; private set; }
    public Vector3 StandCenter { get; private set; }
    public float crouchHeight = 1f;
    public PlayerStatus status = new PlayerStatus();
    public Inventory inventory;

    public Transform weaponSlot;
    [SerializeField] private AttackHitbox attackHitbox;
    [SerializeField] private ArmorPartTree[] armorTrees;   // 머리·상체·팔·다리 업그레이드 트리

    [Header("Light")]
    [SerializeField] private Light headlamp;                 // 손전등 Spot Light. 비우면 자식 중 켜져 있는 첫 Spot Light
    [SerializeField] private GameObject[] headlampParts;     // 손전등과 같이 켜고 끄는 것 (빛 원뿔, 주변 Point Light)

    [Header("SFX")]
    [SerializeField] public AudioClip footstepWalk;
    [SerializeField] public AudioClip footstepSprint;
    [SerializeField] public AudioClip dodgeSound;
    [SerializeField] public AudioClip hitSound;
    [SerializeField] public AudioClip deathSound;

    //현재 플레이어의 상태
    public PlayerState ActiveState => fsm.Current;
    public List<CharacterSystem<PlayerStateMachine>> Passive { get; private set; } = new();
    public bool isMovementLocked { get; private set; }
    public void SetMovementLocked(bool locked) => isMovementLocked = locked;
    public void PlaySFX(AudioClip clip) { if (clip != null) GameManager.Instance.audio.PlaySFX(clip); }

    //파리 관련 상태
    public bool isParrying => ActiveState is Parry parry && parry.IsInParryWindow;

    [SerializeField] private ItemBase startItem;
    [SerializeField] private int startItemCount = 1;
    [SerializeField] private DeathDrop deathDropPrefab;   // 사망 시 잃은 아이템을 담아 사망 지점에 남기는 더미
    public DeathDrop DeathDropPrefab => deathDropPrefab;
    public EffectRunner effects;

    //
    public void stateInit()
    {
        // 판단이 필요한 키만 여기서 결정 (나머지 키는 PlayerInput 안에서 처리)
        input.AttackPressed += () => { if (equip.CurrentWeapon != null) input.SetBuffer(StateType.Attack); };
        input.GuardPressed += () => { if (equip.CurrentWeapon != null) input.SetBuffer(StateType.Parry); };
        input.LightPressed += equip.ToggleLight;
        input.WeaponSwitchPressed += () => { if (ShouldBufferWeaponSwap(equip.CanSwitchWeapon, ActiveState is WeaponSwap)) input.SetBuffer(StateType.WeaponSwap); };
        input.Enable();
        foreach (var s in StateFactory.CreateAll<PlayerState>(this))
        {
            fsm.Register(s);
            if (s.BufferKey != StateType.None) bufferTargets.Add(s.BufferKey, s);   // 같은 키가 두 상태에 있으면 여기서 에러
        }
        status.OnDie += () => ChangeState<Die>();

        Passive.Add(new NoiseAndBrightness(this));
        Passive.Add(new HungerThirst(this));

        fsm.Start<Idle>();
    }



    protected override void Awake() {
        base.Awake();
        inventory = new Inventory(status);
        status.curMaxCarryWeight = status.maxCarryWeight;
        if (startItem != null)
            inventory.AddItem(startItem, startItemCount);
        Rb = GetComponent<Rigidbody>();
        Col = GetComponent<BoxCollider>();
        StandSize = Col.size;
        StandCenter = Col.center;
        animator = GetComponent<Animator>();
        animator.SetLayerWeight(1, 0f);
        attackHitbox.Init(this);

        input = new();
        combat = new(attackHitbox);
        interact = new PlayerInteract(this.transform);
        equip = new(animator, weaponSlot, attackHitbox, inventory);
        equip.EquipLight(headlamp != null ? headlamp : FindHeadlamp(), headlampParts);
        armor = new PlayerArmor(armorTrees, status);

        status.Init();   // 스탯 초기화

        effects = new EffectRunner(this);

        stateInit();
        InputBindings.Init(input.Actions);
    }
    // 시스템 시작은 Start에서 (GameManager 등 다른 오브젝트의 Awake가 끝난 뒤)
    // headlamp를 안 넣었을 때: 자식 중 켜져 있는 Spot Light (꺼진 옛 라이트·Point Light는 건너뜀)
    Light FindHeadlamp()
    {
        foreach (var l in GetComponentsInChildren<Light>())
            if (l.type == LightType.Spot) return l;
        return null;
    }

    void Start()
    {
        foreach (var s in Passive) s.Start();
    }
    protected override void OnDestroy()
    {
        foreach (var s in Passive) s.Stop();
        base.OnDestroy();
    }
    void Update()
    {
        input.Tick();
        effects.Tick(Time.deltaTime);
        CheckStateChange();

        combat.Tick();
        foreach (var s in Passive) s.Tick();

        ActiveState?.LogicUpdate();
    }

    [SerializeField] private float fallMultiplier = 3f;

    void FixedUpdate()
    {
        ActiveState?.PhysicalUpdate();

        if (Rb.linearVelocity.y < 0)
            Rb.AddForce(Vector3.down * fallMultiplier, ForceMode.Acceleration);
    }
    //현재 상태에서 다른 상태로 전환 하는 함수
    public void ChangeState<T>() where T : PlayerState
    {
        input.ClearBuffer();
        fsm.ChangeState<T>();
    }
    // 전환 규칙 (순서는 여기서만): 공격 중 캔슬·콤보 → 누른 순간 입력(버퍼) → 누르고 있는 입력 → Idle
    // 상태로 들어올 때의 판단(진입 규칙)은 각 상태의 EnterFromBuffer
    public bool CheckStateChange()
    {
        if (isMovementLocked) return false;
        if (TryAttackWindow()) return true;
        if (!ActiveState.canChanged) return false;
        if (input.Buffer != StateType.None)
        {
            BufferState();
            return true;
        }
        return TryHeldInput();
    }

    // 공격 중(canChanged 무관): 캔슬 구간이면 회피·패링으로 끊기, 콤보 구간이면 다음 타
    bool TryAttackWindow()
    {
        if (combat.isInCancelWindow && (input.Buffer == StateType.Dodge || input.Buffer == StateType.Parry))
        {
            combat.CloseAllAttackWindows();   // 안 끄면 다음 상태에서도 콤보 구간이 남음
            BufferState();
            return true;
        }
        if (combat.isInComboWindow && input.Buffer == StateType.Attack)
        {
            combat.CloseAllAttackWindows();
            (ActiveState as Attack)?.DoCombo();
            input.ConsumeBuffer(StateType.Attack);
            return true;
        }
        return false;
    }

    // 누르고 있는 입력: 웅크리기·가드·이동. 아무것도 없으면 Idle
    bool TryHeldInput()
    {
        if (input.IsCrouch && ActiveState is not Crouch)
        {
            ChangeState<Crouch>();
            return true;
        }
        if (ActiveState is Parry && input.IsGuard)
        {
            ChangeState<Guard>();
            return true;
        }
        if ((ActiveState is Guard || ActiveState is Parry) && !input.IsGuard)
        {
            ChangeState<Idle>();
            return true;
        }
        if (ActiveState is Crouch && input.IsCrouch) return false;
        if (input.MoveInput != 0f)
        {
            if (ActiveState is not Move) ChangeState<Move>();
            return true;
        }
        if (ActiveState is not Idle)
        {
            ChangeState<Idle>();
            return true;
        }
        return false;
    }

    // 교체 중에 들어온 휠은 무시 (버퍼에 남으면 교체가 끝나자마자 다시 교체돼 원래 무기로 돌아감)
    public static bool ShouldBufferWeaponSwap(bool canSwitch, bool isSwapping) => canSwitch && !isSwapping;

    // 처형 대상은 플레이어가 바라보는 쪽(x축 앞)에 있어야 함. 횡스크롤이라 x만 봄
    public static bool IsInFront(Vector3 origin, Vector3 forward, Vector3 point)
        => (point.x - origin.x) * forward.x > 0f;

    // 버퍼 입력 → 그 입력을 받는 상태에 진입을 맡김 (상태의 BufferKey로 stateInit에서 자동 등록)
    private readonly Dictionary<StateType, PlayerState> bufferTargets = new();
    public void BufferState()
    {
        var buffered = input.Buffer;   // ChangeState가 버퍼를 비우므로 미리 저장
        if (bufferTargets.TryGetValue(buffered, out var target)) target.EnterFromBuffer();
        else ChangeState<Idle>();
        input.ConsumeBuffer(buffered);
    }

    // 처형 대상: 앞쪽의 스턴 걸린 적, 없으면 (광원 Off일 때) 손전등으로 감지해 둔 발각 전 적
    public MonsterStateMachine FindExecutionTarget()
    {
        MonsterStateMachine execTarget = null;
        float executionRange = equip.CurrentWeapon.status.executionRange;

        // 스턴 처형 (기존)
        Collider[] stunHits = Physics.OverlapSphere(transform.position,
            executionRange, 1 << LayerCache.Stun);
        foreach (var col in stunHits)
        {
            if (!IsInFront(transform.position, transform.forward, col.bounds.center)) continue;
            execTarget = col.GetComponentInParent<MonsterStateMachine>();
            if (execTarget != null) break;
        }

        // 기습: 광원 Off + 발각 전 + 손전등으로 감지해 둔 적
        if (execTarget == null && !equip.IsLightOn)
        {
            Collider[] monsterHits = Physics.OverlapSphere(transform.position,
                executionRange, 1 << LayerCache.Monster);
            foreach (var col in monsterHits)
            {
                if (!IsInFront(transform.position, transform.forward, col.bounds.center)) continue;
                var m = col.GetComponentInParent<MonsterStateMachine>();
                if (m != null && m.CanBeExecuted() && m.Sense.IsSensed) { execTarget = m; break; }
            }
        }
        return execTarget;
    }

    //input 활성화
    public void OnEnable()
    {
        input?.Enable();
    }
    public void OnDisable()
    {
        input?.Disable();
    }


    //이벤트 이벤트 호출 함수
    public void OnHit(float Damage)
    {
        // 패링·회피로 안 맞았으면 방어구도 안 닳음. 방어는 맞은 거라 방어구가 막고 닳음
        if (ArmorTakesHit(ActiveState)) Damage = armor.ApplyDefense(Damage);
        if (ActiveState.isBlock)
        {
            ActiveState?.HandleDamage(Damage);
            return;
        }
        ChangeState<Hit>();
        ActiveState?.HandleDamage(Damage);
    }


    public static bool ArmorTakesHit(PlayerState state) => state is not Parry && state is not Dodge;

    //애니메이션 회전
    void OnAnimatorMove()
    {
        Rb.MoveRotation(Rb.rotation * animator.deltaRotation);
    }
    // 일반 클래스는 Unity 메시지를 못 받으므로 여기서 넘겨줌
    void OnAnimatorIK(int layerIndex) => equip.OnAnimatorIK(layerIndex);

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        var weapon = equip?.CurrentWeapon;
        if (weapon == null) return;
        // 처형: 앞쪽 반원만 유효 (선은 바라보는 방향)
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, weapon.status.executionRange);
        Gizmos.DrawLine(transform.position, transform.position + new Vector3(Mathf.Sign(transform.forward.x), 0f, 0f) * weapon.status.executionRange);
        // 공격: AttackHitbox.SetupRange와 같은 길이 (attackRange × 10)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, weapon.status.attackRange * 10f);
    }
#endif
}
