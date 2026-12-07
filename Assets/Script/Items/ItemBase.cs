using UnityEngine;

public enum ItemType { Weapon, Consumable, Material, Equipment, InteractObject, KeyItem }

[CreateAssetMenu(fileName = "ItemBase", menuName = "Scriptable Objects/ItemBase")]
public class ItemBase : ScriptableObject
{
    public Sprite icon;
    public int itemcode;
    public ItemType itemType;
    [TextArea(2, 4)] public string description;
    public int maxamount;
    public float weight;
    public bool canBurnAsFuel;

    public virtual bool OnUse(PlayerStateMachine player) { return true; }
    public virtual string GetEffectDescription() { return ""; }
}
