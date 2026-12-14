using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class StartMenu : MonoBehaviour
{
    [SerializeField] private GameObject StartMenuPanel;
    [SerializeField] private Button startButton;      // 새 게임
    [SerializeField] private Button continueButton;   // 이어하기 (저장이 하나도 없으면 비활성)
    [SerializeField] private SaveSlotMenu slotMenu;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button     BackButton;

    [Header("Intro Video")]
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private Button skipButton;

    void Awake()
    {
        startButton.onClick.AddListener(OnStart);
        if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
        settingsButton.onClick.AddListener(OnSettings);
        quitButton.onClick.AddListener(OnQuit);
        BackButton.onClick.AddListener(OnExitSetting);

        if (skipButton != null)
        {
            skipButton.onClick.AddListener(LoadGameScene);
            skipButton.gameObject.SetActive(false);
        }

        if (videoPlayer != null)
            videoPlayer.loopPointReached += _ => LoadGameScene();
    }

    void OnEnable()
    {
        if (continueButton != null) continueButton.interactable = SaveSystem.AnySave();
    }

    // 새 게임: 슬롯을 고르고(저장 있으면 덮어쓰기 확인) 인트로 → 게임
    void OnStart()
    {
        if (slotMenu == null) { SaveSystem.BeginNew(0); PlayIntroThenLoad(); return; }   // 슬롯 화면을 아직 안 붙였으면 1번 슬롯
        StartMenuPanel.SetActive(false);
        slotMenu.Open(SaveSlotMenu.Mode.NewGame, slot => { SaveSystem.BeginNew(slot); PlayIntroThenLoad(); }, BackToMenu);
    }

    // 이어하기: 저장 있는 슬롯을 고르면 인트로 없이 바로 게임
    void OnContinue()
    {
        if (!SaveSystem.AnySave()) return;
        if (slotMenu == null) return;
        StartMenuPanel.SetActive(false);
        slotMenu.Open(SaveSlotMenu.Mode.Continue, slot => { if (SaveSystem.BeginContinue(slot)) LoadGameScene(); else BackToMenu(); }, BackToMenu);
    }

    void BackToMenu()
    {
        StartMenuPanel.SetActive(true);
        if (continueButton != null) continueButton.interactable = SaveSystem.AnySave();
    }

    private void PlayIntroThenLoad()
{
    if (videoPlayer == null || videoPlayer.clip == null)
    {
        LoadGameScene();
        return;
    }

    StartMenuPanel.SetActive(false);
    videoPanel.SetActive(true);
    skipButton.gameObject.SetActive(true);
    videoPlayer.Play();
}

    void LoadGameScene()
    {
        // Core 위에 게임 씬을 올림 (Core는 그대로). 이어하기면 저장한 씬으로
        var loaded = SaveSystem.Loaded;
        SceneFlow.Go(loaded != null && !string.IsNullOrEmpty(loaded.rootScene) ? loaded.rootScene : "Base&Main1");
    }

    void OnSettings()
    {
        StartMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }
    void OnExitSetting()
    {
        StartMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
