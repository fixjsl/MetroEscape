using UnityEngine;
using UnityEngine.UI;

public class MonsterUI : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] private Image hpFill;
    [SerializeField] private Image ghostFill;   // 데미지 표시용 (노랑/주황)
    [SerializeField] private float ghostDelay = 0.5f;   // 줄어들기 시작까지 대기
    [SerializeField] private float ghostSpeed = 2f;     // 줄어드는 속도

    // 추적 게이지는 플레이어에게 보여 주지 않음 (디버그 수치는 MonsterDebug)

    private MonsterStateMachine monster;
    private Transform hpAnchor;

    private float ghostTimer;
    private bool ghostWaiting;

    private CanvasGroup _cg;          // UI 전체 알파 제어용

    public void Init(MonsterStateMachine target, Transform hpPoint)
    {
        monster = target;
        hpAnchor = hpPoint;

        // UICamera를 Canvas에 자동 연결
        var canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            Camera uiCam = GameObject.Find("UICamera")?.GetComponent<Camera>();
            if (uiCam != null) canvas.worldCamera = uiCam;
        }

        // CanvasGroup 이 없으면 자동으로 추가
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
        _cg.alpha = 0f;

        monster.status.ChangeHP += OnHPChanged;
        monster.status.OnDie += OnMonsterDie;
        OnHPChanged(monster.status.Hp);
    }

    void Update()
    {
        if (monster == null) return;

        // HP바는 전투 중에만, 처음 HP를 잃은 뒤부터 (몬스터는 회복이 없어서 Hp < Maxhp = 피해를 받음)
        if (_cg != null)
        {
            var state = monster.ActiveState;
            bool inCombat = state != null && !(state is MonsterStates.Idle || state is MonsterStates.Move
                                               || state is MonsterStates.Return || state is MonsterStates.Die);
            bool damaged = monster.status.Hp < monster.status.Maxhp;
            float target = (inCombat && damaged) ? 1f : 0f;
            _cg.alpha = Mathf.MoveTowards(_cg.alpha, target, 8f * Time.deltaTime);
        }

        // 고스트 HP 처리
        if (ghostFill != null && ghostWaiting)
        {
            ghostTimer -= Time.deltaTime;
            if (ghostTimer <= 0f)
            {
                ghostWaiting = false;
                ghostFill.fillAmount = Mathf.MoveTowards(ghostFill.fillAmount, hpFill.fillAmount, ghostSpeed * Time.deltaTime);
            }
        }
        else if (ghostFill != null && ghostFill.fillAmount > hpFill.fillAmount)
        {
            ghostFill.fillAmount = Mathf.MoveTowards(ghostFill.fillAmount, hpFill.fillAmount, ghostSpeed * Time.deltaTime);
        }

        if (hpAnchor != null)
            hpFill.transform.parent.position = hpAnchor.position;
    }

    void OnHPChanged(float hp)
    {
        if (hpFill == null) return;

        float newFill = hp / monster.status.Maxhp;

        // 데미지일 때만 고스트 활성화
        if (newFill < hpFill.fillAmount)
        {
            ghostWaiting = true;
            ghostTimer = ghostDelay;
        }

        hpFill.fillAmount = newFill;
    }

    void OnMonsterDie()
    {
        gameObject.SetActive(false);
    }

    public void ResetForRespawn()
    {
        gameObject.SetActive(true);
        _cg.alpha = 0f;
        OnHPChanged(monster.status.Maxhp);
    }

    void OnDestroy()
    {
        if (monster != null)
        {
            monster.status.ChangeHP -= OnHPChanged;
            monster.status.OnDie -= OnMonsterDie;
        }
    }
}
