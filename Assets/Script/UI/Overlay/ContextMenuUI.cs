using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ContextMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button quickSlot1Btn;
    [SerializeField] private Button quickSlot2Btn;
    [SerializeField] private Button useBtn;
    [SerializeField] private Button dropBtn;

    private TMP_Text useBtnText;
    private TMP_Text quickSlot1Text, quickSlot2Text;
    private string quickSlot1Label, quickSlot2Label;   // 원래 글자 (퀵슬롯 1·2). 무기일 땐 "무기 1번 장착"으로 바꿔 씀
    private ItemBase currentItem;
    private Inventory inventory;
    private System.Action onUseOverride;

    void Awake()
    {
        panel.SetActive(false);
        quickSlot1Btn.onClick.AddListener(() => AssignQuickSlot(0));
        quickSlot2Btn.onClick.AddListener(() => AssignQuickSlot(1));
        useBtn.onClick.AddListener(Use);
        dropBtn.onClick.AddListener(Drop);
        useBtnText = useBtn.GetComponentInChildren<TMP_Text>();
        quickSlot1Text = quickSlot1Btn.GetComponentInChildren<TMP_Text>();
        quickSlot2Text = quickSlot2Btn.GetComponentInChildren<TMP_Text>();
        quickSlot1Label = quickSlot1Text != null ? quickSlot1Text.text : "";
        quickSlot2Label = quickSlot2Text != null ? quickSlot2Text.text : "";
    }

    public void Show(ItemBase item, Vector2 screenPos, Inventory inv, System.Action onUse = null, bool showDrop = true)
    {
        if (item.itemType == ItemType.KeyItem) return;

        currentItem = item;
        inventory = inv;
        onUseOverride = onUse;
        ((RectTransform)panel.transform).position = screenPos;

        bool isConsumable = item.itemType == ItemType.Consumable;
        bool isInteractObject = item.itemType == ItemType.InteractObject;
        bool isWeapon = item is WeaponItem;

        // 무기는 퀵슬롯 버튼 자리에 무기 1번·2번 장착
        quickSlot1Btn.gameObject.SetActive(isConsumable || isWeapon);
        quickSlot2Btn.gameObject.SetActive(isConsumable || isWeapon);
        if (quickSlot1Text != null) quickSlot1Text.text = isWeapon ? "무기 1번 장착" : quickSlot1Label;
        if (quickSlot2Text != null) quickSlot2Text.text = isWeapon ? "무기 2번 장착" : quickSlot2Label;
        useBtn.gameObject.SetActive(isConsumable || isInteractObject);
        dropBtn.gameObject.SetActive(showDrop);

        if (useBtnText != null)
            useBtnText.text = isInteractObject ? "설치" : "사용";

        panel.SetActive(true);
    }

    public void Hide()
    {
        panel.SetActive(false);
        currentItem = null;
    }

    void AssignQuickSlot(int index)
    {
        if (currentItem is WeaponItem weapon)
            PlayerStateMachine.Instance.equip.EquipFromBag(weapon, index);
        else
            inventory.SetQuickSlot(index, currentItem.itemcode);
        Hide();
    }

    void Use()
    {
        if (onUseOverride != null)
            onUseOverride.Invoke();
        else
            inventory.UseItem(currentItem, PlayerStateMachine.Instance);
        Hide();
    }

    void Drop()
    {
        inventory.DropItem(currentItem, 1);
        Hide();
    }
}
