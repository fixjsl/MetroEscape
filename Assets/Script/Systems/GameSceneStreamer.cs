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
    bool IsUnlocked(string unlockId)
    {
        if (string.IsNullOrEmpty(unlockId)) return false;
        return false;
    }

}
