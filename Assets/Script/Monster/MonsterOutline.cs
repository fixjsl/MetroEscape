using UnityEngine;

// 손전등 감지 진행도(Sense.Progress)만큼 윤곽선을 발끝→머리로 채움.
// 몸 렌더러에 윤곽선 머티리얼 슬롯을 하나 더 붙여서 그림 (서브메시가 하나인 메시 기준)
[RequireComponent(typeof(MonsterStateMachine))]
public class MonsterOutline : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;   // MonsterOutline.mat
    [SerializeField] private Renderer bodyRenderer;      // 몸 메시. 비우면 자식의 첫 SkinnedMeshRenderer
    [SerializeField] private Collider heightSource;      // 발끝·머리 높이를 잴 콜라이더. 비우면 루트의 몸 콜라이더
    [SerializeField] private float fillSpeed = 4f;       // 0.1초 단위로 오르는 진행도를 화면에서 부드럽게

    private MonsterStateMachine   _m;
    private MaterialPropertyBlock _mpb;
    private int                   _outlineIndex;         // 윤곽선 머티리얼 슬롯 번호
    private float                 _shown;                // 화면에 보이는 진행도

    static readonly int FillID = Shader.PropertyToID("_FillHeight");

    void Awake()
    {
        _m   = GetComponent<MonsterStateMachine>();
        _mpb = new MaterialPropertyBlock();
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (heightSource == null) heightSource = GetComponent<Collider>();

        if (bodyRenderer == null || outlineMaterial == null)
        {
            Debug.LogWarning($"{name}: MonsterOutline에 렌더러나 머티리얼이 없어 윤곽선을 끔", this);
            enabled = false;
            return;
        }

        // 머티리얼 슬롯을 하나 늘려 윤곽선 추가 (플레이 중 인스턴스만 바뀜, 프리팹은 그대로)
        var mats = bodyRenderer.sharedMaterials;
        System.Array.Resize(ref mats, mats.Length + 1);
        _outlineIndex = mats.Length - 1;
        mats[_outlineIndex] = outlineMaterial;
        bodyRenderer.sharedMaterials = mats;
    }

    void LateUpdate()
    {
        float target = _m.ActiveState is MonsterStates.Die ? 0f : _m.Sense.Progress;
        // 줄어들 때(빛이 빠짐)는 바로, 늘 때만 보간
        _shown = target < _shown ? target : Mathf.MoveTowards(_shown, target, fillSpeed * Time.deltaTime);

        float h;
        if (_shown <= 0f) h = -10000f;        // 아무것도 안 그림
        else if (_shown >= 1f) h = 10000f;    // 다 참: 콜라이더 밖으로 나온 부분(귀·꼬리)까지 전부
        else
        {
            // 스킨드 메시 bounds는 자세를 따르지 않고 부정확해서, 몸 콜라이더로 높이를 잼
            Bounds b = heightSource != null && heightSource.enabled ? heightSource.bounds : bodyRenderer.bounds;
            h = Mathf.Lerp(b.min.y, b.max.y, _shown);
        }

        // 윤곽선 슬롯에만 넣음 (몸 머티리얼은 건드리지 않음)
        bodyRenderer.GetPropertyBlock(_mpb, _outlineIndex);
        _mpb.SetFloat(FillID, h);
        bodyRenderer.SetPropertyBlock(_mpb, _outlineIndex);
    }
}
