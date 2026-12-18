using System;
using System.Collections.Generic;
using UnityEngine;

// 죽을 때 바닥에 떨어뜨리는 아이템 + 몸에 붙은 시체 상자
// 프리팹 값(lootTable 등)은 MonsterStateMachine의 [SerializeField]에 그대로 두고 생성자로 받음
public class MonsterLoot
{
    readonly Transform body;
    readonly LootTable lootTable;
    readonly ItemPickup itemPickupPrefab;
    readonly ContainerObject corpse;

    public event Action<ItemPickup> LootSpawned;   // 떨어뜨린 아이템 하나 (세이브가 기록)

    public MonsterLoot(Transform body, LootTable lootTable, ItemPickup itemPickupPrefab, ContainerObject corpse)
    {
        this.body = body;
        this.lootTable = lootTable;
        this.itemPickupPrefab = itemPickupPrefab;
        this.corpse = corpse;
        if (corpse != null) corpse.enabled = false;   // 살아 있는 동안은 못 엶
    }

    public void SpawnLoot()
    {
        if (lootTable == null || itemPickupPrefab == null) return;
        var drops = lootTable.Roll();
        for (int i = 0; i < drops.Count; i++)
        {
            var pos = body.position + Vector3.up * 0.5f + Vector3.right * (i * 0.5f);
            var pickup = UnityEngine.Object.Instantiate(itemPickupPrefab, pos, Quaternion.identity);
            pickup.Setup(drops[i].item, drops[i].count);
            LootSpawned?.Invoke(pickup);
        }
    }

    public void OpenCorpse() { if (corpse != null) corpse.enabled = true; }   // 죽었을 때 (Die.Enter)

    // 풀에서 다시 쓸 때 이전 시체 내용 비움
    public void ResetCorpse()
    {
        if (corpse == null) return;
        corpse.enabled = false;
        corpse.SetContents(null);
    }

    // 세이브에서 불러온 시체 내용. null이면 아직 안 뒤진 시체 (열 때 새로 굴림)
    public void RestoreCorpse(List<(ItemBase item, int count)> items)
    {
        if (corpse != null) corpse.SetContents(items);
    }
}
