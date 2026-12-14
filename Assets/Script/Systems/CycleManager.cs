using UnityEngine;

// 기지 귀환 리셋: 몬스터(시체·드롭 포함)·상자 초기화. 사망하면 플레이어를 기지로 옮기고 리셋, 걸어서 기지에 들어와도 리셋 (BaseReturnTrigger)
public class CycleManager : SingletonBehaviour<CycleManager>
{

    [SerializeField] private Transform playerBasePosition;

    public void ExecuteCycleReset()
    {
        TeleportPlayerToBase();
        ResetWorld();
    }

    public void ResetWorld()
    {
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
