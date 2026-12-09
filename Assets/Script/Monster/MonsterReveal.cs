using System.Collections.Generic;
using UnityEngine;

// 손전등으로 감지(Sense.IsSensed)된 동안 몸이 스스로 희미하게 빛나서 어둠 속에서도 보이게 함.
// 몸 머티리얼의 Emission을 MaterialPropertyBlock으로 켜고 끔 (머티리얼 에셋은 안 바뀜).
// 발광에 몸 텍스처(_BaseMap)를 써서 단색 실루엣이 아니라 원래 무늬가 어둡게 보임
[RequireComponent(typeof(MonsterStateMachine))]
public class MonsterReveal : MonoBehaviour
{
    [SerializeField] private Renderer bodyRenderer;          // 몸 메시. 비우면 자식의 첫 SkinnedMeshRenderer
    [SerializeField] private float revealBrightness = 0.15f; // 감지됐을 때 발광 밝기 (0~1, 클수록 밝음)
    [SerializeField] private float fadeSpeed = 2f;           // 켜지고 꺼지는 속도 (초당)

    private MonsterStateMachine   _m;
    private MaterialPropertyBlock _mpb;
    private readonly List<(int index, Texture baseMap)> _slots = new();   // 발광을 넣을 몸 머티리얼 칸
    private float _shown = -1f;                              // 지금 밝기 비율 (-1 = 아직 한 번도 안 넣음)

    static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");
    static readonly int EmissionMapID   = Shader.PropertyToID("_EmissionMap");
    static readonly int BaseMapID       = Shader.PropertyToID("_BaseMap");

    void Awake()
    {
        _m   = GetComponent<MonsterStateMachine>();
        _mpb = new MaterialPropertyBlock();
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (bodyRenderer == null) { enabled = false; return; }

        // MonsterOutline이 Awake에서 칸을 늘리기 전의 원래 몸 머티리얼만 대상
        var mats = bodyRenderer.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            var mat = mats[i];
            if (mat == null || !mat.HasProperty(EmissionColorID)) continue;
            if (!mat.IsKeywordEnabled("_EMISSION"))
                Debug.LogWarning($"{name}: 몸 머티리얼 '{mat.name}'의 Emission이 꺼져 있어 발광이 안 보임 (머티리얼에서 Emission 체크)", this);
            _slots.Add((i, mat.HasProperty(BaseMapID) ? mat.GetTexture(BaseMapID) : null));
        }
    }

    void LateUpdate()
    {
        bool reveal = _m.Sense.IsSensed && !(_m.ActiveState is MonsterStates.Die);
        float target = reveal ? 1f : 0f;
        float next = _shown < 0f ? target : Mathf.MoveTowards(_shown, target, fadeSpeed * Time.deltaTime);
        if (Mathf.Approximately(next, _shown)) return;   // 바뀔 때만 넣음
        _shown = next;

        Color emission = Color.white * (revealBrightness * _shown);
        foreach (var (index, baseMap) in _slots)
        {
            bodyRenderer.GetPropertyBlock(_mpb, index);
            _mpb.SetColor(EmissionColorID, emission);
            if (baseMap != null) _mpb.SetTexture(EmissionMapID, baseMap);
            bodyRenderer.SetPropertyBlock(_mpb, index);
        }
    }
}
