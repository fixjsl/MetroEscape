using UnityEngine;

// 쉼터 의자: 상호작용하면 쉬기. 쉬는 동안 시간이 빨리 흐르고 게임 1분마다 HP가 회복됨
// 움직이거나 공격·회피 입력이 들어오거나, 맞거나, 자리를 뜨면 일어남
public class RestSpot : InteractableBase
{
    [SerializeField] private float timeSpeed = 10f;    // 쉬는 동안 시간 배속 (기획 00 미정, 임시값)
    [SerializeField] private float hpPerMinute = 1f;   // 쉬는 동안 게임 1분마다 회복 HP (기획 00 미정, 임시값)

    public bool IsResting { get; private set; }
    private GameClock clock;
    private PlayerStateMachine player;
    private float lastHp;

    public override string InteractMessage => Prompt(IsResting ? "일어나기" : "쉬기");

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (IsResting) StopRest();
        else StartRest(GameManager.Instance != null ? GameManager.Instance.clock : null, PlayerStateMachine.Instance);
    }

    // 테스트에서 시계·플레이어를 직접 넣을 수 있게 분리
    public void StartRest(GameClock c, PlayerStateMachine p)
    {
        if (IsResting || c == null || p == null) return;
        clock = c;
        player = p;
        lastHp = p.status.Hp;
        clock.Speed = timeSpeed;
        clock.ChangeTime += OnMinute;
        IsResting = true;
        RefreshPrompt();
    }

    public void StopRest()
    {
        if (!IsResting) return;
        IsResting = false;
        if (clock != null)
        {
            clock.Speed = 1f;
            clock.ChangeTime -= OnMinute;
        }
        clock = null;
        player = null;
        RefreshPrompt();
    }

    void OnMinute(int hour, int minute)
    {
        if (player == null) return;
        player.status.Hp = Mathf.Min(player.status.Hp + hpPerMinute, player.status.Maxhp);
        lastHp = player.status.Hp;
    }

    void Update()
    {
        if (!IsResting || player == null) return;
        if (ShouldWakeUp(player.input.MoveInput, player.input.Buffer, player.status.Hp, lastHp)) StopRest();
    }

    // 움직이거나, 공격·회피 같은 입력이 들어오거나, HP가 줄면(맞음) 일어남
    public static bool ShouldWakeUp(float moveInput, StateType buffer, float hp, float lastHp) =>
        moveInput != 0f || buffer != StateType.None || hp < lastHp;

    protected override void OnPlayerExited(PlayerStateMachine p) => StopRest();
    void OnDestroy() => StopRest();
}
