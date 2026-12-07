using UnityEngine;

// 사망 시 리셋: 플레이어를 기지로, 몬스터·상자 초기화
public class CycleManager : SingletonBehaviour<CycleManager>
{

    [SerializeField] private Transform playerBasePosition;

    public void ExecuteCycleReset()
    {
        TeleportPlayerToBase();
        MonsterManager.ResetAll();
        ResetContainers();
    }

    private void TeleportPlayerToBase()
    {
        if (playerBasePosition == null) return;
        var player = PlayerStateMachine.Instance;
        if (player == null) return;
        player.Rb.position = playerBasePosition.position;
        player.Rb.linearVelocity = Vector3.zero;
    }
    private void ResetContainers()
    {
        // SetActive(false)로 숨겨진 컨테이너도 포함
        var containers = FindObjectsByType<ContainerObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in containers)
            c.CycleReset();
    }

}
