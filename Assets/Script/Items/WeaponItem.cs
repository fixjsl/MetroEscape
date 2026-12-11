using UnityEngine;

// 가방에 들어가는 무기 아이템. 장착하면 weaponPrefab을 만들어 손에 쥠
[CreateAssetMenu(fileName = "WeaponItem", menuName = "Scriptable Objects/Item/Weapon")]
public class WeaponItem : ItemBase
{
    public Weapon weaponPrefab;   // 장착할 때 만들 무기 (이 무기 프리팹의 iteminfo도 이 아이템이어야 함)
}
