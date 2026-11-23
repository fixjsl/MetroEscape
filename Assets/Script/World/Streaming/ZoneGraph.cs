using System;
using System.Collections.Generic;
using UnityEngine;


public enum LinkCondition { Always,Hidden,KeyShortcut}
[Serializable]
public class ZoneLink
{
    public string from;
    public string to;
    public LinkCondition condition;
    public string unlockid;
    public bool oneWay;
}

[CreateAssetMenu(fileName = "ZoneGraph", menuName = "Scriptable Objects/ZoneGraph")]
public class ZoneGraph : ScriptableObject
{
    [SerializeField] private List<ZoneLink> link = new();

    private Dictionary<string, List<ZoneLink>> byzone;

    void Build()
    {
        byzone = new Dictionary<string, List<ZoneLink>>();
        foreach (var l in link)
        {
            Add(l.from, l);
            if (l.oneWay) continue;
            Add(l.to, l);
        }

    }

    void Add(string zone, ZoneLink link)
    {
        if (!byzone.TryGetValue(zone, out var list)) byzone[zone] = list = new List<ZoneLink>();
        list.Add(link);
    }

    public IEnumerable<string> NeighborsOf(string zone, Func<string,bool> isUnlocked)
    {
        if (byzone == null) Build();
        if (!byzone.TryGetValue(zone, out var list)) yield break;

        foreach (var l in list)
        {
            if (l.condition == LinkCondition.Always || isUnlocked(l.unlockid))
                yield return l.from == zone ? l.to : l.from;
        }
    }
    void OnValidate() => byzone = null;
}
