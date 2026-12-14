using UnityEngine;
using UnityEngine.SceneManagement;

// 자동 저장: 저장 요청을 받아, 저장해도 될 때 지금 슬롯에 저장. 안 되는 때면 기억했다가 풀리면 한 번 저장
// 요청: 구역 입장(GameSceneLoadManager), 방 경계·보스전 직전(AutoSaveTrigger), 주기(GameManager)
public static class AutoSave
{
    static bool pending;
    static float retryTimer;
    static float periodicTimer;
    const float RetryInterval = 1f;   // 저장이 막혀 있을 때 다시 확인하는 간격(초)

    public static bool Pending => pending;
    public static event System.Action Saved;   // 저장 아이콘 등 (아직 쓰는 곳 없음)

    public static void Request()
    {
        pending = true;
        TrySave();
    }

    // GameManager.Update에서 매 프레임. interval이 0 이하면 주기 저장 끔 (미정)
    public static void Tick(float dt, float interval)
    {
        if (interval > 0f)
        {
            periodicTimer += dt;
            if (periodicTimer >= interval) { periodicTimer = 0f; pending = true; }
        }
        if (!pending) return;
        retryTimer += dt;
        if (retryTimer < RetryInterval) return;
        retryTimer = 0f;
        TrySave();
    }

    // 메인 메뉴로 나갈 때: 저장할 수 있으면 지금 저장 (전투 중 등이면 마지막 자동 저장이 남음). 그리고 이 판의 저장을 끝냄
    public static bool SaveAndEnd()
    {
        bool saved = TrySave();
        End();
        return saved;
    }

    // 메뉴에 있는 동안 저장 안 되게 슬롯을 놓음
    public static void End()
    {
        SaveSystem.CurrentSlot = -1;
        ResetStatics();
    }

    static bool TrySave()
    {
        if (!CanSave(out _)) return false;
        var p = PlayerStateMachine.Instance;
        var clock = GameManager.Instance != null ? GameManager.Instance.clock : null;
        var data = SaveSystem.Capture(p, clock, SceneManager.GetActiveScene().name, GameSceneLoadManager.CurrentZone);
        if (!SaveSystem.Write(SaveSystem.CurrentSlot, data)) return false;
        pending = false;
        periodicTimer = 0f;
        Saved?.Invoke();
        return true;
    }

    // 저장 못 하는 때: 슬롯 안 고름, 씬 바꾸는 중, 불러오는 중, 죽음, 보스전, 플레이어를 발각한 몬스터가 있음
    public static bool CanSave(out string reason)
    {
        reason = null;
        if (SaveSystem.CurrentSlot < 0) { reason = "슬롯 없음"; return false; }
        if (SceneFlow.IsBusy) { reason = "씬 전환 중"; return false; }
        if (SaveSystem.Loaded != null) { reason = "불러오는 중"; return false; }
        var p = PlayerStateMachine.Instance;
        if (p == null || p.status.Hp <= 0) { reason = "플레이어 없음/죽음"; return false; }
        foreach (var m in Object.FindObjectsByType<MonsterStateMachine>(FindObjectsSortMode.None))
            if (BlocksSave(m)) { reason = m is BossStateMachine ? "보스전" : "발각됨"; return false; }
        return true;
    }

    // 보스는 타깃을 잡고 있으면(보스전), 일반 몬스터는 플레이어를 발각했으면 저장 막음
    public static bool BlocksSave(MonsterStateMachine m)
    {
        if (m == null || !m.isActiveAndEnabled || m.ActiveState is MonsterStates.Die) return false;
        if (m.Targetplayer == null) return false;
        if (m is BossStateMachine) return true;
        return m.status.detection_gauge >= MonsterStateMachine.MaxDetectionGauge;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { pending = false; retryTimer = 0f; periodicTimer = 0f; }
}
