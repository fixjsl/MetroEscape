using System.Collections;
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
    [SerializeField] private WeaponItem startBagWeapon;  // 가방에 미리 넣어 주는 두 번째 무기 (도끼)

    private int currentPage = 0;

    protected override void Awake()
    {
        base.Awake();
        nextButton.onClick.AddListener(OnNext);
    }

    IEnumerator Start()
    {
        // 메뉴에서 들어오면 이 씬이 먼저 올라오고 플레이어(GameplayRig)는 그 뒤에 생김 → 플레이어가 생기고 자기 Start까지 돈 뒤에 시작
        while (PlayerStateMachine.Instance == null || SceneFlow.IsBusy) yield return null;
        yield return null;

        if (SaveSystem.Loaded != null) { yield return ContinueRoutine(SaveSystem.Loaded); yield break; }   // 이어하기는 설명·시작 무기 없이
        Time.timeScale = 0f;
        PlayerStateMachine.Instance.SetMovementLocked(true);

        ShowPage(0);
        tutorialPanel.SetActive(true);
    }

    // 이어하기: 플레이어 상태를 되살리고, 저장한 구역이 올라오면 그 자리에 놓음
    IEnumerator ContinueRoutine(SaveData data)
    {
        tutorialPanel.SetActive(false);
        Time.timeScale = 1f;
        var player = PlayerStateMachine.Instance;
        var clock = GameManager.Instance.clock;
        player.SetMovementLocked(true);
        player.Rb.isKinematic = true;   // 구역이 올라오기 전에 떨어지지 않게

        SaveSystem.RestorePlayer(data, player, clock);

        if (!string.IsNullOrEmpty(data.zone))
        {
            GameSceneLoadManager.Request(data.zone);
            float wait = 0f;
            while ((SceneFlow.IsBusy || !SceneFlow.IsLoaded(data.zone)) && wait < 15f) { wait += Time.unscaledDeltaTime; yield return null; }
        }
        yield return null;   // 구역 오브젝트 Start(상자·몬스터 되살리기)가 돈 뒤

        player.transform.position = data.position;
        player.Rb.position = data.position;
        player.Rb.linearVelocity = Vector3.zero;
        player.Rb.isKinematic = false;
        player.SetMovementLocked(false);
        clock.Resume();
        SaveSystem.ClearLoaded();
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
        if (startBagWeapon != null && !player.inventory.slots.ContainsKey(startBagWeapon.itemcode))
            player.inventory.AddItem(startBagWeapon);

        player.SetMovementLocked(false);
        Time.timeScale = 1f;
        GameManager.Instance.clock.Restart();
    }
}
