using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CampfireUI : UIPanel<CampfireUI>, ICampfireWindow
{

    [SerializeField] private CraftingMaterialUI fuelSlot;
    [SerializeField] private CraftingMaterialUI lighterSlot;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionButtonText;

    private Campfire currentCampfire;

    protected override void Awake()
    {
        base.Awake();
        GameUI.Campfire = this;
        root.SetActive(false);
        actionButton.onClick.AddListener(OnActionClicked);
    }

    
    public void Open(Campfire campfire)
    {
        currentCampfire = campfire;
        currentCampfire.Changed += Refresh;
        Open();
    }
    protected override void OnOpened() => Refresh();

    protected override void OnClosed()
    {
        if (currentCampfire != null) currentCampfire.Changed -= Refresh;
        currentCampfire = null;
    }


    public void Refresh()
    {
        if (!IsOpen || currentCampfire == null) return;
        var campfire = currentCampfire;
        var inv = PlayerStateMachine.Instance.inventory;

        if (campfire.IsBurning)
        {
            fuelSlot.gameObject.SetActive(false);
            lighterSlot.gameObject.SetActive(false);
            actionButtonText.text = "요리하기";
            actionButton.interactable = true;
        }
        else
        {
            fuelSlot.gameObject.SetActive(true);
            int haveFuel = Campfire.CountFuel(inv);
            fuelSlot.Setup(campfire.FuelIcon, campfire.RequiredFuelCount, haveFuel);

            lighterSlot.gameObject.SetActive(campfire.LighterItem != null);
            if (campfire.LighterItem != null)
            {
                inv.slots.TryGetValue(campfire.LighterItem.itemcode, out int haveLighter);
                lighterSlot.Setup(campfire.LighterItem, 1, haveLighter);
            }

            actionButtonText.text = "불 피우기";
            actionButton.interactable = campfire.CanLight(inv);
        }
    }

    private void OnActionClicked()
    {
        if (currentCampfire == null) return;
        if (currentCampfire.IsBurning)
        {
            var campfire = currentCampfire;
            Close();
            campfire.ToggleCooking();   // 불이 붙었으면 요리 레시피 창으로
        }
        else
            currentCampfire.LightFire();
    }
}
