using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSceneLoadManager : MonoBehaviour
{
    public static event Action<string> LoadScene;
    public static void Request(string zone) => LoadScene?.Invoke(zone);
    [SerializeField]private ZoneGraph zonegraph;

    private readonly HashSet<string> Last_Scenes = new();
    private string currentZone;
    public static string CurrentZone { get; private set; }   // 플레이어가 서 있는 구역 (세이브·사망 아이템이 씀)

    void OnEnable()
    {
        LoadScene += LoadingMap;
        SceneFlow.Arrived += OnArrived;
    }

    void OnDisable()
    {
        LoadScene -= LoadingMap;
        SceneFlow.Arrived -= OnArrived;
    }
    void OnArrived(Scene scene) 
    {
        Last_Scenes.Clear();
        Last_Scenes.Add(scene.name);
        currentZone = null;
        LoadingMap(scene.name);

    }
    private void LoadingMap(string zone)
    {
        if (zone == currentZone) return;
        currentZone = zone;
        CurrentZone = zone;
        WorldState.SetFlag(WorldState.Visited(zone));
        AutoSave.Request();   // 구역에 들어갈 때 저장

        var wanted = new HashSet<string> { zone };
        foreach(var n in zonegraph.NeighborsOf(zone,IsUnlocked))
            wanted.Add(n);
        foreach(var i in wanted)
        {
            if(!Last_Scenes.Contains(i))
            SceneFlow.LoadAdditive(i);
        }
        foreach (var i in Last_Scenes)
            if (!wanted.Contains(i))
                SceneFlow.Unload(i);
        Last_Scenes.Clear();
        Last_Scenes.UnionWith(wanted);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => CurrentZone = null;

    bool IsUnlocked(string unlockId)
    {
        return WorldState.IsUnlocked(unlockId);
    }

}
