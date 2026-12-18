using System;
using UnityEngine;
[System.Serializable]
public class PlayerStatus
{
    [Header("Default Stat")]
    public string Name;
    public int Maxhp;
    private float hp;
    public float Hp { 
        get => hp;
        set {
            bool wasAlive = hp > 0;
            hp = Mathf.Clamp(value, 0, Maxhp);
            ChangeHP?.Invoke(hp);
            if (wasAlive && hp <= 0) OnDie?.Invoke();
        } 
    }
    public int MaxStamina;

    public int curMaxStamina;
    private float stamina;
    public float Stamina
    {
        get => stamina; 
        set
        {
            stamina = Mathf.Clamp(value, 0, curMaxStamina);
           ChangeStamina?.Invoke(stamina);

            if (stamina <= 0) { isTired = true; StaminaEmpty?.Invoke(); }
            else if (isTired && stamina >= curMaxStamina * TiredRecoverRatio) isTired = false;
        }
    }
    // 스태미나가 0이 되면 true, 지금 최대치(curMaxStamina)의 30%까지 회복하면 false (PlayerStateMachine에서 옮김)
    // 기본 최대치(MaxStamina) 기준이면 목마름×과적으로 최대치가 30% 아래로 줄었을 때 영원히 안 풀림
    public bool isTired { get; private set; }
    const float TiredRecoverRatio = 0.3f;   // 지침은 지금 최대치의 30%까지 회복하면 풀림
    public void TickStamina(bool sprinting, float dt) {
        if (!sprinting && Stamina >= curMaxStamina) return;
        Stamina += sprinting ? -SprintCost * dt : StaminaRecoveryRate * dt; 
    }
    public float currentspeed;
    public float walkspeed;
    [UnityEngine.Serialization.FormerlySerializedAs("crunchspeed")]
    public float crouchspeed;
    public float sprintspeed;
    [UnityEngine.Serialization.FormerlySerializedAs("crunchsprintspeed")]
    public float crouchsprintspeed;

    [Header("Player Status")]
    public float parryduration;
    public readonly int MaxHungry = 100;
    private int hungry; 
    public int Hungry
    {
        get => hungry; 
        set
        {
           hungry = Mathf.Clamp(value, 0, MaxHungry);
           ChangeHungry?.Invoke(hungry);
           if(hungry <= penaltyThreshold)
            {
                 curMaxCarryWeight = maxCarryWeight * 0.4f;
            }
            else
            {
                curMaxCarryWeight = maxCarryWeight;
            }
            RefreshMaxStamina();   // 들 수 있는 무게가 바뀌면 과적 여부도 바뀜
        }
    }
    public readonly int MaxWater = 100;
    private int water;
    public int Water
    {
        get => water;
        set
        {
            water = Mathf.Clamp(value, 0 , MaxWater);
            ChangeWater?.Invoke(water);
            RefreshMaxStamina();
        }
    }

    // 최대 스태미나 = 기본 × 목마름 페널티 × 과적 페널티
    void RefreshMaxStamina()
    {
        float ratio = 1f;
        if (water <= penaltyThreshold) ratio *= 0.4f;
        if (IsOverweight) ratio *= overweightStaminaRatio;
        curMaxStamina = (int)(MaxStamina * ratio);
        if (stamina > curMaxStamina) Stamina = curMaxStamina;
    }
    public float DodgeCooldown;
    [Header("Stamina Cost")]
    public float parryCost;
    public float DodgeCost;
    public float SprintCost;
    [Header("Player Hidden")]
    public float currentnoise;
    public float currentbrighten;
    [Header("Noise")]
    [SerializeField] private float _noiseIdle;
    [SerializeField] private float _noiseCrouch;
    [SerializeField] private float _noiseWalk;
    [SerializeField] private float _noiseSprint;
    public float noiseIdle
    {
        get => _noiseIdle;
        set { _noiseIdle = value; ChangeNoiseStat?.Invoke(); }
    }
    public float noiseCrouch
    {
        get => _noiseCrouch;
        set { _noiseCrouch = value; ChangeNoiseStat?.Invoke(); }
    }
    public float noiseWalk
    {
        get => _noiseWalk;
        set { _noiseWalk = value; ChangeNoiseStat?.Invoke(); }
    }
    public float noiseSprint
    {
        get => _noiseSprint;
        set { _noiseSprint = value; ChangeNoiseStat?.Invoke(); }
    }
    //ItemMethod
    public StatModifierSet Modifiers { get; } = new StatModifierSet();


    [Header("Recovery")]
    // 예전 이름 staminaRecoverey로 저장된 값(10/15)을 그대로 읽어옴 — 이게 없으면 0이 돼서 회복이 안 됨
    [UnityEngine.Serialization.FormerlySerializedAs("staminaRecoverey")]
    public float StaminaRecovery;
    [Header("Survival")]
    // 배고픔·목마름은 slowBelow(60) 위에서는 빠르게, 아래에서는 느리게 줄어듦 (수치는 수치 테이블 미정)
    public float hungerDecreasePerMinute = 0.1f;   // 60 위 (빠르게)
    public float waterDecreasePerMinute = 0.3f;    // 60 위 (빠르게)
    public float hungerDecreaseSlow = 0.05f;       // 60 이하 (느리게)
    public float waterDecreaseSlow = 0.15f;        // 60 이하 (느리게)
    public int slowBelow = 60;
    public int penaltyThreshold = 30;              // 이 값 이하면 페널티 (배고픔: 들 수 있는 무게, 목마름: 최대 스태미나)
    public float StaminaRecoveryRate => StaminaRecovery * Modifiers.GetMultiplier(StatType.Stamina);
    public float HungerDecayRate => (hungry > slowBelow ? hungerDecreasePerMinute : hungerDecreaseSlow) * Modifiers.GetMultiplier(StatType.Hungry);
    public float ThirstDecayRate => (water > slowBelow ? waterDecreasePerMinute : waterDecreaseSlow) * Modifiers.GetMultiplier(StatType.Thirst);

    public float dodgeSpeed;

    [Header("Inventory Status")]
    public float maxCarryWeight;
    public float curMaxCarryWeight;
    public float maxSlots;
    public float curdeathItemLossRate;

    [Header("Overweight")]
    // 무게 한도(curMaxCarryWeight)를 넘어도 줍되, 넘으면 최대 스태미나·이동속도가 줄어듦 (단계·수치는 기획 미정)
    public float overweightLimitRatio = 1.5f;      // 한도의 몇 배까지 주울 수 있나
    public float overweightStaminaRatio = 0.6f;
    public float overweightSpeedRatio = 0.7f;
    public float carriedWeight { get; private set; }
    public bool IsOverweight => carriedWeight > curMaxCarryWeight + 0.0001f;
    public float SpeedMultiplier => (IsOverweight ? overweightSpeedRatio : 1f) * Modifiers.GetMultiplier(StatType.Speed);   // 과적, 방어구(상체)
    public float MaxCarryLimit => curMaxCarryWeight * overweightLimitRatio;
    public void SetCarriedWeight(float weight)   // Inventory가 무게가 바뀔 때마다 부름
    {
        carriedWeight = weight;
        RefreshMaxStamina();
    }
    //Event
    //base Stat event
    public event Action<float> ChangeHP;
    public event Action OnDie;
    public event Action<float> ChangeStamina;
    public event Action StaminaEmpty;
    public event Action<int> ChangeHungry;
    public event Action<int> ChangeWater;
    //Noise stat event
    public event Action ChangeNoiseStat;
    // ✨ 시작 스탯 채우기 (PlayerStateMachine.Awake의 "스탯 초기화" 5줄을 옮김)
    public void Init()
    {
        curMaxStamina = MaxStamina;
        Hp      = Maxhp;
        Hungry  = MaxHungry;
        Water   = MaxWater;
        Stamina = curMaxStamina;   // 배고픔·목마름을 먼저 채워야 최대치가 페널티 없이 잡힘
    }
    public void UseStamina(float amount)
    {
        Stamina -= amount; 
    }
}
