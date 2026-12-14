using UnityEngine;

public enum SpawnTime { Always, NightOnly }   // 이 포인트에서 언제 나오나

public class MonsterSpawnPoint : MonoBehaviour
{
    [SerializeField] private MonsterStateMachine prefab;
    [SerializeField] private SpawnTime spawnTime = SpawnTime.Always;
    public MonsterStateMachine Prefab => prefab;
    public SpawnTime SpawnTime => spawnTime;
    public MonsterStateMachine Current { get; set; }   // MonsterManager가 채움

    public static bool ActiveAt(SpawnTime t, bool night) => t == SpawnTime.Always || night;
    public bool ActiveAt(bool night) => ActiveAt(spawnTime, night);

    void OnEnable() { MonsterManager.AddPoint(this); }
    void OnDisable() { MonsterManager.RemovePoint(this); }
    // 에디터: OnDrawGizmos로 위치 표시 (씬 뷰에서 보이게)
}
