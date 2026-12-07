using UnityEngine;
using UnityEngine.UI;
//튜토리얼 코드
public class GameStartFlow : SingletonBehaviour<GameStartFlow>
{


    [Header("Tutorial Pages")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Image tutorialImage;
    [SerializeField] private Button nextButton;
    [SerializeField] private Sprite[] pages;

    [Header("Start Weapon")]
    [SerializeField] private Weapon startWeaponPrefab;   // 첫 무기는 중식도 고정 (튜토리얼 씬에서는 탁자 위 WeaponPickup으로 줍기)

    private int currentPage = 0;

    protected override void Awake()
    {
        base.Awake();
        nextButton.onClick.AddListener(OnNext);
    }

    void Start()
    {
        Time.timeScale = 0f;
        PlayerStateMachine.Instance.SetMovementLocked(true);

        ShowPage(0);
        tutorialPanel.SetActive(true);
    }

    void ShowPage(int index)
    {
        tutorialImage.sprite = pages[index];
    }

    void OnNext()
    {
        currentPage++;
        if (currentPage < pages.Length)
            ShowPage(currentPage);
        else
        {
            tutorialPanel.SetActive(false);
            OnWeaponSelected();
        }
    }

    // 설명 페이지를 다 넘기면 시작 무기를 쥐여 주고 게임 시작
    public void OnWeaponSelected()
    {
        var player = PlayerStateMachine.Instance;
        if (player.equip.CurrentWeapon == null && startWeaponPrefab != null)
            player.equip.EquipWeapon(Instantiate(startWeaponPrefab));

        player.SetMovementLocked(false);
        Time.timeScale = 1f;
        GameManager.Instance.clock.Restart();
    }
}
