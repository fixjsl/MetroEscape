using System.Collections.Generic;
using UnityEngine;

// 사망 지점에 남는 잃은 아이템 더미 (상자처럼 열어서 되찾음)
// 하나만 존재: 되찾기 전에 또 죽으면 이전 것은 사라짐. 다 꺼내면 사라짐
// 프리팹의 ContainerObject는 excludeFromCycle을 켜 둬야 사망 리셋 때 내용이 안 지워짐
[RequireComponent(typeof(ContainerObject))]
public class DeathDrop : MonoBehaviour
{
    private static DeathDrop current;
    private ContainerObject container;

    public static void Spawn(DeathDrop prefab, Vector3 position, List<(ItemBase item, int count)> items)
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        if (prefab == null || items == null || items.Count == 0) return;

        current = Instantiate(prefab, position, prefab.transform.rotation);
        current.container.SetContents(items);
    }

    void Awake()
    {
        container = GetComponent<ContainerObject>();
        container.ContentsChanged += OnContentsChanged;
    }

    void OnContentsChanged()
    {
        if (container.Contents.Count > 0) return;
        GameUI.Container?.Close();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    // 도메인 리로드 꺼져 있어서 플레이 시작마다 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => current = null;
}
