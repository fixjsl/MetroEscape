using UnityEngine;

// 플레이어 윤곽선: 늘 켜져 있어서 광원을 꺼도 플레이어 위치가 보임.
// 늑대와 같은 MonsterOutline 셰이더를 씀. 머티리얼(PlayerOutline.mat)의 _FillHeight가 크게 잡혀 있어 처음부터 다 차 있음
public class PlayerOutline : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;   // PlayerOutline.mat
    [SerializeField] private Renderer bodyRenderer;      // 몸 메시. 비우면 자식의 첫 SkinnedMeshRenderer

    void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (outlineMaterial == null || bodyRenderer == null)
        {
            Debug.LogWarning($"{name}: PlayerOutline에 머티리얼 또는 몸 렌더러가 없음", this);
            enabled = false;
            return;
        }
        // 몸 머티리얼 뒤에 칸을 하나 붙여 같은 메시를 윤곽선으로 한 번 더 그림
        var mats = bodyRenderer.sharedMaterials;
        System.Array.Resize(ref mats, mats.Length + 1);
        mats[^1] = outlineMaterial;
        bodyRenderer.sharedMaterials = mats;
    }
}
