using UnityEngine;
[RequireComponent(typeof(Collider))]
public class ZoneLoadTrigger : MonoBehaviour
{
    [Tooltip("비우면 이 트리거가 들어 있는 씬 이름")]
    [SerializeField] private string zoneName;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerStateMachine>() == null) return;
        GameSceneLoadManager.Request(string.IsNullOrEmpty(zoneName) ? gameObject.scene.name : zoneName);
    }
}
