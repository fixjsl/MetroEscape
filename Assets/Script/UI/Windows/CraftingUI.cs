using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CraftingUI : UIPanel<CraftingUI>, ICraftingWindow
{
    [Header("탭 버튼 (0:무기 1:방어구 2:식료품 3:상위재료)")]
    [SerializeField] private Button[] tabButtons;

    [Header("레시피 목록")]
    [SerializeField] private Transform recipeListParent;
    [SerializeField] private CraftingSlotUI craftingSlotPrefab;

    [Header("상세 패널")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private Image selectedIcon;
    [SerializeField] private TMP_Text selectedNameText;
    [SerializeField] private TMP_Text selectedDescText;
    [SerializeField] private Transform materialListParent;
    [SerializeField] private CraftingMaterialUI materialPrefab;
    [SerializeField] private Button craftButton;

    private static readonly ItemType[] TabTypes =
        { ItemType.Weapon, ItemType.Equipment, ItemType.Consumable, ItemType.Material };

    private int currentTab;
    private CraftStation station = CraftStation.Workbench;   // 화로에서 열면 Campfire: 탭 없이 요리 레시피만
    private Func<bool> stationReady;                         // 화로: 불이 붙어 있어야 만들 수 있음
    private RecipeSO selectedRecipe;
    private readonly List<CraftingSlotUI> activeSlots = new();
    private readonly List<CraftingMaterialUI> activeMaterials = new();

    protected override void Awake()
    {
        base.Awake();
        GameUI.Crafting = this;
        GameUI.Cooking = this;
        root.SetActive(false);
    }

    void Start()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            tabButtons[i].onClick.AddListener(() => SelectTab(idx));
        }
        craftButton.onClick.AddListener(OnCraftClicked);
    }


    public void OpenAt(CraftStation station, Func<bool> stationReady)
    {
        this.station = station;
        this.stationReady = stationReady;
        Open();
    }

    protected override void OnOpened()
    {
        bool workbench = station == CraftStation.Workbench;
        foreach (var tab in tabButtons) tab.gameObject.SetActive(workbench);
        SelectTab(0);
    }

    protected override void OnClosed()
    {
        selectedRecipe = null;
        station = CraftStation.Workbench;     // 제작대에서 그냥 Open()하면 제작대 모드
        stationReady = null;
    }

    void Update()
    {
        if (IsOpen && stationReady != null) UpdateCraftButton();   // 화로 불이 꺼지면 버튼도 꺼짐
    }


    private void SelectTab(int index)
    {
        currentTab = index;
        selectedRecipe = null;
        detailPanel.SetActive(false);
        RefreshList();
    }

    private void RefreshList()
    {
        foreach (var slot in activeSlots) Destroy(slot.gameObject);
        activeSlots.Clear();


        var recipes = station == CraftStation.Workbench
            ? ItemManager.RecipesFor(TabTypes[currentTab])  // 규칙은 DB에게, UI는 그리기만
            : ItemManager.RecipesAt(station);
        foreach (var r in recipes)
        {
            var slot = Instantiate(craftingSlotPrefab, recipeListParent);
            var captured = r;
            slot.Setup(r.result, () => SelectRecipe(captured));
            activeSlots.Add(slot);
        }
    }

    private void SelectRecipe(RecipeSO recipe)
    {
        selectedRecipe = recipe;
        detailPanel.SetActive(true);

        if (selectedIcon != null) selectedIcon.sprite = recipe.result.icon;
        if (selectedNameText != null) selectedNameText.text = recipe.result.name;
        if (selectedDescText != null) selectedDescText.text = recipe.result.description;

        foreach (var m in activeMaterials) Destroy(m.gameObject);
        activeMaterials.Clear();

        var inventory = PlayerStateMachine.Instance.inventory;
        foreach (var mat in recipe.ingredients)
        {
            inventory.slots.TryGetValue(mat.item.itemcode, out int have);
            var entry = Instantiate(materialPrefab, materialListParent);
            entry.Setup(mat.item, mat.amount, have);
            activeMaterials.Add(entry);
        }

        foreach (var slot in activeSlots)
            slot.SetSelected(slot.Item == recipe.result);

        UpdateCraftButton();
    }

    private void UpdateCraftButton()
    {
        craftButton.interactable = selectedRecipe != null &&
            (stationReady == null || stationReady()) &&
            selectedRecipe.CanCraft(PlayerStateMachine.Instance.inventory);
    }

    private void OnCraftClicked()
    {
        if (selectedRecipe == null) return;
        if (stationReady != null && !stationReady()) return;

        // 제작에 실패하면 재료가 되돌려지므로 화면 상태도 바뀌지 않는다.
        // 실패 사유는 인벤토리의 무게·슬롯 초과 안내가 표시한다.
        if (!selectedRecipe.Craft(PlayerStateMachine.Instance.inventory)) return;

        SelectRecipe(selectedRecipe);
    }
}
