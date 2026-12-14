using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 사망 지점에 남는 잃은 아이템 더미 (상자처럼 열어서 되찾음)
// 하나만 존재: 되찾기 전에 또 죽으면 이전 것은 사라짐. 다 꺼내면 사라짐
// 프리팹의 ContainerObject는 excludeFromCycle을 켜 둬야 사망 리셋 때 내용이 안 지워짐
// 세이브: 구역 + 좌표 + 아이템을 WorldState에 남기고, 그 구역이 다시 올라오면 그 자리에 다시 놓음
[RequireComponent(typeof(ContainerObject))]
public class DeathDrop : MonoBehaviour
{
    private static DeathDrop current;
    private ContainerObject container;
    private string zone;

    public static void Spawn(DeathDrop prefab, Vector3 position, List<(ItemBase item, int count)> items)
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        WorldState.DeathDrop = null;
        if (prefab == null || items == null || items.Count == 0) return;
        Place(prefab, GameSceneLoadManager.CurrentZone, position, items);
    }

    static void Place(DeathDrop prefab, string zone, Vector3 position, List<(ItemBase item, int count)> items)
    {
        current = Instantiate(prefab, position, prefab.transform.rotation);
        current.zone = zone;
        // 구역 씬에 넣어 둬야 구역이 내려갈 때 같이 내려감 (다시 올라오면 OnSceneLoaded가 다시 놓음)
        var scene = string.IsNullOrEmpty(zone) ? default : SceneManager.GetSceneByName(zone);
        if (scene.IsValid() && scene.isLoaded) SceneManager.MoveGameObjectToScene(current.gameObject, scene);
        current.container.SetContents(items);
    }

    void Awake()
    {
        container = GetComponent<ContainerObject>();
        container.ContentsChanged += OnContentsChanged;
    }

    void OnContentsChanged()
    {
        if (container.Contents.Count > 0)
        {
            WorldState.DeathDrop = new DeathDropSave { zone = zone, position = transform.position, items = WorldState.ToCounts(container.Contents) };
            return;
        }
        WorldState.DeathDrop = null;   // 다 되찾음
        GameUI.Container?.Close();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    // 구역 씬이 올라올 때, 그 구역에 남긴 사망 아이템이 있으면 다시 놓음
    static void OnSceneLoaded(Scene scene)
    {
        var d = WorldState.DeathDrop;
        if (d == null || current != null || d.zone != scene.name) return;
        var prefab = PlayerStateMachine.Instance != null ? PlayerStateMachine.Instance.DeathDropPrefab : null;
        if (prefab == null) return;
        Place(prefab, d.zone, d.position, WorldState.FromCounts(d.items));
    }

    // 도메인 리로드 꺼져 있어서 플레이 시작마다 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        current = null;
        SceneFlow.SceneLoaded -= OnSceneLoaded;
        SceneFlow.SceneLoaded += OnSceneLoaded;
    }
}
