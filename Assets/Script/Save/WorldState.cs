using System.Collections.Generic;
using UnityEngine;

// 지금 플레이 중인 월드 상태 (상자·바닥 아이템·열쇠 문·모닥불·정수기·처치 몬스터·사망 아이템·진행 플래그)
// 오브젝트는 바뀔 때마다 여기에 바로 써 두고, 씬이 올라올 때 여기서 읽어 되돌림
// → 구역(씬)이 내려가도 상태가 남고, 저장할 때는 이걸 통째로 SaveData에 옮김
public static class WorldState
{
    static readonly HashSet<string> flags = new();
    static readonly Dictionary<string, ObjectSave> objects = new();
    static readonly Dictionary<string, ObjectSave> monsters = new();   // 잡은 스폰포인트 (시체·떨어뜨린 아이템). 기지에 돌아가면 비움
    public static DeathDropSave DeathDrop { get; set; }   // 사망 아이템 더미는 하나뿐

    // ── 진행 플래그 ──
    public const string TutorialDone = "tutorial_done";
    public static string Visited(string zone) => "visited:" + zone;
    public static string Unlocked(string unlockId) => "unlock:" + unlockId;
    public static string BossKilled(string id) => "boss:" + id;

    public static bool HasFlag(string f) => !string.IsNullOrEmpty(f) && flags.Contains(f);
    public static void SetFlag(string f) { if (!string.IsNullOrEmpty(f)) flags.Add(f); }
    public static bool IsUnlocked(string unlockId) => !string.IsNullOrEmpty(unlockId) && flags.Contains(Unlocked(unlockId));

    // ── 오브젝트 상태 (SaveId 기준) ──
    public static bool TryGet(string id, out ObjectSave o)
    {
        o = null;
        return !string.IsNullOrEmpty(id) && objects.TryGetValue(id, out o);
    }
    public static void Set(ObjectSave o) { if (o != null && !string.IsNullOrEmpty(o.id)) objects[o.id] = o; }
    public static void Remove(string id) { if (!string.IsNullOrEmpty(id)) objects.Remove(id); }

    // ── 잡은 몬스터 (스폰포인트 SaveId). 기지에 돌아가면(사망 포함) 비움 ──
    public static bool TryGetMonster(string id, out ObjectSave o)
    {
        o = null;
        return !string.IsNullOrEmpty(id) && monsters.TryGetValue(id, out o);
    }
    public static bool IsKilled(string id) => TryGetMonster(id, out var o) && o.flag;
    public static void SetMonster(ObjectSave o) { if (o != null && !string.IsNullOrEmpty(o.id)) monsters[o.id] = o; }
    public static void ClearMonsters() => monsters.Clear();

    // ── 아이템 목록 변환 ──
    public static List<ItemCount> ToCounts(IEnumerable<(ItemBase item, int count)> items)
    {
        var list = new List<ItemCount>();
        if (items != null)
            foreach (var (item, count) in items)
                if (item != null && count > 0) list.Add(new ItemCount(item.itemcode, count));
        return list;
    }
    public static List<(ItemBase item, int count)> FromCounts(List<ItemCount> counts)
    {
        var list = new List<(ItemBase, int)>();
        if (counts != null)
            foreach (var c in counts)
                if (c.count > 0 && ItemManager.TryGet(c.code, out var item)) list.Add((item, c.count));
        return list;
    }

    // ── 세이브와 주고받기 ──
    public static void CaptureTo(SaveData d)
    {
        d.flags = new List<string>(flags);
        d.objects = new List<ObjectSave>(objects.Values);
        d.monsters = new List<ObjectSave>(monsters.Values);
        d.deathDrops = DeathDrop != null ? new List<DeathDropSave> { DeathDrop } : new List<DeathDropSave>();
    }

    public static void LoadFrom(SaveData d)
    {
        Clear();
        if (d == null) return;
        if (d.flags != null) flags.UnionWith(d.flags);
        if (d.objects != null) foreach (var o in d.objects) Set(o);
        if (d.monsters != null) foreach (var m in d.monsters) SetMonster(m);
        DeathDrop = d.deathDrops != null && d.deathDrops.Count > 0 ? d.deathDrops[0] : null;
    }

    public static void Clear()
    {
        flags.Clear(); objects.Clear(); monsters.Clear(); DeathDrop = null;
    }

    // 도메인 리로드가 꺼져 있어서 플레이 시작마다 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Clear();
}
