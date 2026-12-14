using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 시작 메뉴의 슬롯 3개 선택 화면. 새 게임이면 아무 슬롯이나(저장 있으면 덮어쓸지 확인), 이어하기면 저장 있는 슬롯만
public class SaveSlotMenu : MonoBehaviour
{
    public enum Mode { NewGame, Continue }

    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Button[] slotButtons = new Button[SaveSystem.SlotCount];
    [SerializeField] private TextMeshProUGUI[] slotTexts = new TextMeshProUGUI[SaveSystem.SlotCount];
    [SerializeField] private Button backButton;

    [Header("덮어쓰기 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    Mode mode;
    Action<int> onPicked;
    Action onBack;
    int confirmSlot = -1;

    void Awake()
    {
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slot = i;
            if (slotButtons[i] != null) slotButtons[i].onClick.AddListener(() => OnSlot(slot));
        }
        if (backButton != null) backButton.onClick.AddListener(Back);
        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(ConfirmYes);
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(CloseConfirm);
        if (panel != null) panel.SetActive(false);
        CloseConfirm();
    }

    public void Open(Mode mode, Action<int> picked, Action back)
    {
        this.mode = mode;
        onPicked = picked;
        onBack = back;
        if (titleText != null) titleText.text = mode == Mode.NewGame ? "새 게임" : "이어하기";
        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            var info = SaveSystem.HasSave(i) ? SaveSystem.ReadInfo(i) : null;
            if (i < slotTexts.Length && slotTexts[i] != null) slotTexts[i].text = $"슬롯 {i + 1}\n{Describe(info)}";
            if (i < slotButtons.Length && slotButtons[i] != null) slotButtons[i].interactable = CanPick(mode, SaveSystem.HasSave(i));
        }
        CloseConfirm();
        if (panel != null) panel.SetActive(true);
    }

    // 이어하기는 저장 있는 슬롯만, 새 게임은 어느 슬롯이나
    public static bool CanPick(Mode mode, bool hasSave) => mode == Mode.NewGame || hasSave;

    public static string Describe(SaveInfo i) =>
        i == null ? "빈 슬롯" : $"{i.day}일차 {i.hour:D2}:{i.minute:D2}  {i.zone}\n{i.savedAt}";

    void OnSlot(int slot)
    {
        if (mode == Mode.NewGame && SaveSystem.HasSave(slot))
        {
            confirmSlot = slot;   // 저장이 있으면 덮어쓸지 한 번 물음
            if (confirmPanel != null) { confirmPanel.SetActive(true); return; }
        }
        Pick(slot);
    }

    void ConfirmYes()
    {
        int slot = confirmSlot;
        CloseConfirm();
        if (slot >= 0) Pick(slot);
    }

    void CloseConfirm()
    {
        confirmSlot = -1;
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    void Pick(int slot)
    {
        if (panel != null) panel.SetActive(false);
        onPicked?.Invoke(slot);
    }

    void Back()
    {
        CloseConfirm();
        if (panel != null) panel.SetActive(false);
        onBack?.Invoke();
    }
}
