using System.Collections.Generic;
using UnityEngine;

public static class MonsterManager 
{
    static readonly Dictionary<MonsterStateMachine, Stack<MonsterStateMachine>> pools = new();
    static readonly HashSet<MonsterSpawnPoint> points = new();
    static readonly HashSet<MonsterStateMachine> placed = new();   // 풀 밖에서 씬에 직접 놓인 몬스터 (옮기는 동안 + 튜토리얼 늑대)
    static readonly HashSet<MonsterSpawnPoint> waitSpawn = new();    // 밤이 됨: 화면 밖이 되면 스폰
    static readonly HashSet<MonsterSpawnPoint> waitDespawn = new();  // 아침이 됨: 전투가 끝나고 화면 밖이면 치움
    static bool isNight;
    public static float Power { get; private set; } = 1f;           // 밤이면 밤 배율, 낮이면 1
    static float tickTimer;
    const float TickInterval = 0.5f;
    static Transform root;                                          // 꺼진 몬스터를 모아 둘 부모 (없으면 만듦)
    private static Transform Root
    {
        get
        {
            if (root == null) root = new GameObject("[MonsterPool]").transform;
            return root;
        }
    }
    private static MonsterStateMachine Take(MonsterStateMachine prefab)
    {
        if(pools.TryGetValue(prefab, out var stack))
        {
            while (stack.Count > 0)
            {
                var m = stack.Pop();
                if (m != null) return m;
            }
        }
        var created = Object.Instantiate(prefab, Root);
        Unregister(created);
        return created;
    }
    // 잡은 포인트는 시간과 상관없이 시체로 놓음, 아니면 지금 시간에 맞는 포인트만 스폰
    public static void AddPoint(MonsterSpawnPoint p)
    {
        points.Add(p);
        if (p.IsKilled) { Spawn(p); p.RestoreKilled(); }
        else if (p.ActiveAt(isNight)) Spawn(p);
    }
    public static void RemovePoint(MonsterSpawnPoint p)
    {
        // 씬이 내려가는 중(플레이 종료·씬 전환)이면 몬스터도 같이 파괴되므로 풀로 옮기지 않음
        // → 파괴 중인 오브젝트를 SetParent하면 'GetParent() == nullptr' Assertion이 남
        if (p.gameObject.scene.isLoaded) Despawn(p);
        else p.Current = null;
        points.Remove(p);
        waitSpawn.Remove(p);
        waitDespawn.Remove(p);
    }  // Despawn(p) + points.Remove
    public static void Spawn(MonsterSpawnPoint p)
    {
        var m = Take(p.Prefab);
        m.transform.SetParent(null);
        m.spawnpoint = p.transform;
        m.CycleRespawn();
        p.Current = m;
    }         // Take(p.Prefab) → 위치·spawnpoint 지정 → CycleRespawn() → p.Current
    public static void Despawn(MonsterSpawnPoint p)
    {
        var m = p.Current;
        if (m == null) return;

        m.HideUI();
        m.gameObject.SetActive(false);
        m.transform.SetParent(root);
        if (!pools.TryGetValue(p.Prefab, out var s)) pools[p.Prefab] = s = new Stack<MonsterStateMachine>(); s.Push(m);
        p.Current = null;
    }// p.Current 끄고 root 아래로 → pools[원본]에 Push → p.Current = null
    public static void ResetAll()
    { 
        waitSpawn.Clear();
        waitDespawn.Clear();
        WorldState.ClearMonsters();   // 기지 귀환 리셋: 잡은 몬스터도 다시 나옴, 시체·드롭도 사라짐
        foreach(var p in points)
        {
            p.ClearDrops();
            Despawn(p);
            if (p.ActiveAt(isNight)) Spawn(p);
        }
        foreach(var m in placed)
        {
            if(m != null)
                m.CycleRespawn();
        }
    }// points 복사본마다 Despawn → Spawn, placed는 CycleRespawn

    // 밤/낮이 바뀔 때 (GameManager가 clock.ChangeNight에서 부름)
    // 밤: 밤 전용 포인트는 화면 밖이 되면 스폰 / 낮: 밤 몬스터는 전투가 끝나고 화면 밖이면 치움
    // 나와 있는 모든 몬스터의 능력치에 배율 적용 (HP는 비율 유지)
    public static void SetNight(bool night, float nightPower)
    {
        isNight = night;
        Power = night ? nightPower : 1f;
        waitSpawn.Clear();
        waitDespawn.Clear();
        foreach (var p in points)
        {
            if (p.SpawnTime == SpawnTime.Always) continue;
            if (night) { if ((p.Current == null || !p.Current.gameObject.activeSelf) && !p.IsKilled) waitSpawn.Add(p); }
            else if (p.Current != null && !p.IsKilled) waitDespawn.Add(p);   // 시체는 아침에도 남음
        }
        foreach (var p in points)
            if (p.Current != null && p.Current.gameObject.activeSelf) p.Current.ApplyPower(Power);
        foreach (var m in placed)
            if (m != null && m.gameObject.activeSelf) m.ApplyPower(Power);
    }

    // GameManager.Update에서 매 프레임. 0.5초마다 기다리는 포인트를 확인
    public static void Tick(float dt)
    {
        tickTimer += dt;
        if (tickTimer < TickInterval) return;
        tickTimer = 0f;
        var cam = Camera.main;

        waitSpawn.RemoveWhere(p => p == null);
        foreach (var p in new List<MonsterSpawnPoint>(waitSpawn))
        {
            if (OnScreen(cam, p.transform.position)) continue;
            Spawn(p);
            waitSpawn.Remove(p);
        }

        waitDespawn.RemoveWhere(p => p == null);
        foreach (var p in new List<MonsterSpawnPoint>(waitDespawn))
        {
            var m = p.Current;
            if (m == null) { waitDespawn.Remove(p); continue; }
            if (m.IsInCombatState || OnScreen(cam, m.transform.position)) continue;
            Despawn(p);
            waitDespawn.Remove(p);
        }
    }

    // 화면(카메라 뷰) 안인지. 카메라가 없으면 화면 밖으로 봄
    public static bool OnScreen(Camera cam, Vector3 pos)
    {
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(pos);
        return v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1;
    }

    public static void Register(MonsterStateMachine m)
    {
        if (m.RespawnsOnCycle) placed.Add(m);
    }// Awake에서: RespawnsOnCycle이면 placed.Add
    public static void Unregister(MonsterStateMachine m)
    {
        placed.Remove(m);
    }// OnDestroy에서: placed.Remove

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { pools.Clear(); points.Clear(); placed.Clear(); waitSpawn.Clear(); waitDespawn.Clear(); isNight = false; Power = 1f; tickTimer = 0f; }
}
