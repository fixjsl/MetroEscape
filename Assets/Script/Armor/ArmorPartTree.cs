using System.Collections.Generic;
using UnityEngine;

// 부위 하나의 업그레이드 트리: 시작 → 갈림길(A/B 중 하나) → 마지막
[CreateAssetMenu(fileName = "ArmorPartTree", menuName = "Scriptable Objects/Armor/Part Tree")]
public class ArmorPartTree : ScriptableObject
{
    public ArmorPart part;

    [Header("내구도")]
    public float maxDurability;                                  // 0 = 미정 → 닳지 않음
    public float durabilityLossPerHit;                           // 맞을 때마다 깎이는 양
    public List<RecipeSO.Ingredient> repairCost = new();

    [Header("트리")]
    public ArmorNode start = new();
    public bool hasBranch = true;                                // false면 갈림길 없이 일자 (A만 씀)
    public ArmorNode branchA = new();
    public ArmorNode branchB = new();
    public ArmorNode final = new();
}
