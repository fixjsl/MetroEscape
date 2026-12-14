using System.Collections.Generic;
using UnityEngine;

// 레시피를 어디서 만드나
public enum CraftStation { Workbench, Campfire }

[CreateAssetMenu(fileName = "RecipeSO", menuName = "Scriptable Objects/RecipeSO")]
public class RecipeSO : ScriptableObject
{
    [System.Serializable]
    public struct Ingredient
    {
        public ItemBase item;
        public int amount;
    }

    public CraftStation station = CraftStation.Workbench;
    public ItemBase result;
    public int resultcount = 1;
    public List<Ingredient> ingredients = new();

    public bool CanCraft(Inventory inventory) => HasAll(ingredients, inventory);
    public bool Craft(Inventory inventory)
    {
        if (!Consume(ingredients, inventory)) return false;

        if (inventory.AddItem(result,resultcount)) return true;

        foreach (var material in ingredients)
            inventory.RestoreItem(material.item, material.amount);
        return false;
    }

    // 재료 검사·소모 (레시피, 방어구 업그레이드·수리가 같이 씀)
    public static bool HasAll(List<Ingredient> list, Inventory inventory)
    {
        if (list == null) return true;
        foreach (var material in list)
        {
            if (material.item == null) return false;
            if (!inventory.slots.TryGetValue(material.item.itemcode, out int count)) return false;
            if (count < material.amount) return false;
        }
        return true;
    }
    public static bool Consume(List<Ingredient> list, Inventory inventory)
    {
        if (!HasAll(list, inventory)) return false;
        if (list != null)
            foreach (var material in list)
                inventory.RemoveItem(material.item, material.amount);
        return true;
    }
}
