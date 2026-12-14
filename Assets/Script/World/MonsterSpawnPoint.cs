using System.Collections.Generic;
using UnityEngine;

public enum SpawnTime { Always, NightOnly }   // 이 포인트에서 언제 나오나

public class MonsterSpawnPoint : MonoBehaviour
{
    [SerializeField] private MonsterStateMachine prefab;
    [SerializeField] private SpawnTime spawnTime = SpawnTime.Always;
    public MonsterStateMachine Prefab => prefab;
    public SpawnTime SpawnTime => spawnTime;

    // MonsterManager가 채움. 바뀔 때 죽음·드롭·시체 구독을 옮김
    private MonsterStateMachine current;
    public MonsterStateMachine Current
    {
        get => current;
        set
        {
            if (current != null)
            {
                current.Died -= OnCurrentDied;
                current.LootSpawned -= OnLootSpawned;
                if (current.Corpse != null) current.Corpse.ContentsChanged -= SaveCorpse;
            }
            current = value;
            if (current != null)
            {
                current.Died += OnCurrentDied;
                current.LootSpawned += OnLootSpawned;
                if (current.Corpse != null) current.Corpse.ContentsChanged += SaveCorpse;
            }
        }
    }

    // ── 세이브: 잡은 몬스터는 기지에 돌아가기 전까지 시체와 떨어뜨린 아이템이 그 자리에 남음 ──
    string Id => SaveId.Of(this);
    public bool IsKilled => WorldState.IsKilled(Id);
    readonly List<ItemPickup> drops = new();   // 지금 바닥에 있는 이 몬스터의 드롭

    void OnCurrentDied()
    {
        if (Id == null) return;
        drops.Clear();
        WorldState.SetMonster(new ObjectSave { id = Id, flag = true, position = current.transform.position });
    }

    void OnLootSpawned(ItemPickup p) => TrackDrop(p);

    void TrackDrop(ItemPickup p)
    {
        if (p == null) return;
        // 이 포인트의 씬(구역)에 넣어 둬야 구역이 내려갈 때 같이 내려감 (다시 올라오면 RestoreKilled가 다시 놓음)
        if (gameObject.scene.IsValid() && gameObject.scene.isLoaded && p.gameObject.scene != gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(p.gameObject, gameObject.scene);
        drops.Add(p);
        p.Changed += OnDropChanged;
        SaveDrops();
    }

    void OnDropChanged(ItemPickup p)
    {
        if (p.Count <= 0) { p.Changed -= OnDropChanged; drops.Remove(p); }
        SaveDrops();
    }

    void SaveDrops()
    {
        if (!WorldState.TryGetMonster(Id, out var o)) return;
        o.drops.Clear();
        foreach (var p in drops)
            if (p != null && p.Count > 0 && p.Item != null)
                o.drops.Add(new DropSave { position = p.transform.position, code = p.Item.itemcode, count = p.Count });
    }

    void SaveCorpse()
    {
        if (current == null || !WorldState.TryGetMonster(Id, out var o)) return;
        var c = current.Corpse.Contents;
        o.number = c != null ? 1 : 0;   // 1 = 뒤진 적 있음 (내용 그대로), 0 = 아직 안 뒤짐
        o.items = WorldState.ToCounts(c);
    }

    // MonsterManager.AddPoint가 몬스터를 꺼낸 뒤 부름: 잡은 기록이 있으면 시체와 드롭을 되살림
    public void RestoreKilled()
    {
        if (current == null || !WorldState.TryGetMonster(Id, out var o) || !o.flag) return;
        current.RestoreAsCorpse(o.position, o.number == 1 ? WorldState.FromCounts(o.items) : null);

        ClearDrops();
        var pickupPrefab = current.ItemPickupPrefab;
        if (pickupPrefab == null) return;
        var saved = new List<DropSave>(o.drops);
        foreach (var d in saved)
        {
            if (d.count <= 0 || !ItemManager.TryGet(d.code, out var item)) continue;
            var p = Instantiate(pickupPrefab, d.position, Quaternion.identity);
            p.Setup(item, d.count);
            TrackDrop(p);
        }
    }

    // 기지 귀환 리셋: 바닥에 남은 드롭을 치움 (기록은 WorldState.ClearMonsters가 지움)
    public void ClearDrops()
    {
        foreach (var p in drops)
            if (p != null) { p.Changed -= OnDropChanged; Destroy(p.gameObject); }
        drops.Clear();
    }

    public static bool ActiveAt(SpawnTime t, bool night) => t == SpawnTime.Always || night;
    public bool ActiveAt(bool night) => ActiveAt(spawnTime, night);

    void OnEnable() { MonsterManager.AddPoint(this); }
    void OnDisable() { MonsterManager.RemovePoint(this); }
    // 에디터: OnDrawGizmos로 위치 표시 (씬 뷰에서 보이게)
}
