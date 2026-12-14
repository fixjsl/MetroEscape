using UnityEngine;

// 기지 입구에 놓는 트리거. 살아서 걸어 들어와도 기지 귀환 리셋 (몬스터·시체·드롭·상자 초기화)
[RequireComponent(typeof(Collider))]
public class BaseReturnTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerStateMachine>() == null) return;
        if (CycleManager.Instance != null) CycleManager.Instance.ResetWorld();
    }
}
