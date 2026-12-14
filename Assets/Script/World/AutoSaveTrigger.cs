using UnityEngine;

// 방 경계·보스 구역 앞에 놓는 저장 지점. 플레이어가 들어오면 자동 저장 요청
// 한 번 저장 요청한 뒤엔 플레이어가 나갔다 다시 들어와야 또 요청 (경계에 서 있는 동안 계속 저장 안 함)
[RequireComponent(typeof(Collider))]
public class AutoSaveTrigger : MonoBehaviour
{
    bool inside;

    void OnTriggerEnter(Collider other)
    {
        if (inside || other.GetComponentInParent<PlayerStateMachine>() == null) return;
        inside = true;
        AutoSave.Request();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerStateMachine>() != null) inside = false;
    }
}
