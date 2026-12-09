using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target Settings")]
    public Transform target; // 따라다닐 대상 (플레이어)

    [Header("Position Settings")]
    public Vector3 offset  = new  Vector3(0,14,-65);// 카메라 위치 오프셋

    [Header("Inertia")]
    public float followInertia = 0.5f;  // 카메라 속도가 플레이어 속도를 따라잡는 데 걸리는 시간(초). 클수록 출발 때 더 늦고 멈출 때 더 미끄러짐
    public float catchUpSpeed = 1.5f;   // 밀리거나 지나친 만큼을 원래 시점으로 되돌리는 세기(초당). 클수록 빨리 제자리
    public float snapDistance = 100f;   // 한 프레임에 이보다 멀리 이동하면(순간이동·리스폰) 바로 붙음

    [Header("Rotation Settings")]
    public bool lookAtTarget = true; // 대상 바라보기 여부
    public float rotationSpeed = 5f; // 회전 속도

    [Header("Look Ahead")]
    [Range(0f, 1f)]
    public float screenThird = 0.333f;    // 0.333 = 1/3 지점, 0 = 중앙
    public float lookAheadSpeed = 3f;     // 오프셋 전환 속도

    private float currentLookAhead = 0f;
    private Vector3 velocity;             // 카메라 자신의 속도 (관성)
    private Vector3 lastDesired;          // 지난 프레임의 원래 시점 위치
    private bool hasLastDesired;
    private Camera cam;

    void Awake() => cam = GetComponent<Camera>();
    void Start(){
        if (target == null) return;
        currentLookAhead = Mathf.Sign(target.forward.x) * CalcLookAhead();
        transform.position = new Vector3(
        target.position.x + offset.x + currentLookAhead,
        target.position.y + offset.y,
        transform.position.z);
        ResetInertia();
    }
    float CalcLookAhead()
    {
        float dist = Mathf.Abs(transform.position.z - target.position.z);
        float halfWidth = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist * cam.aspect;
        return halfWidth * screenThird * 2f;
    }

    void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float facingSign = Mathf.Sign(target.forward.x);
        float targetLookAhead = facingSign * CalcLookAhead();
        currentLookAhead = Mathf.Lerp(currentLookAhead, targetLookAhead, lookAheadSpeed * dt);

        // 원래 시점: 지연 없이 있어야 할 위치
        Vector3 desiredPosition = new Vector3(
            target.position.x + offset.x + currentLookAhead,
            target.position.y + offset.y,
            transform.position.z
        );

        // 순간이동(리스폰 등)은 관성 없이 바로 붙음
        if (!hasLastDesired || (desiredPosition - lastDesired).sqrMagnitude > snapDistance * snapDistance)
        {
            transform.position = desiredPosition;
            ResetInertia();
            lastDesired = desiredPosition;
            hasLastDesired = true;
            return;
        }

        // 관성: 카메라 속도가 원래 시점의 속도를 천천히 따라감
        //  - 출발: 카메라가 늦게 가속해서 살짝 밀림
        //  - 멈춤: 카메라가 늦게 감속해서 살짝 더 미끄러짐
        Vector3 desiredVelocity = (desiredPosition - lastDesired) / dt;
        lastDesired = desiredPosition;
        velocity = Vector3.Lerp(velocity, desiredVelocity, 1f - Mathf.Exp(-dt / Mathf.Max(followInertia, 0.01f)));
        Vector3 pos = transform.position + velocity * dt;

        // 되돌리기: 밀리거나 지나친 만큼을 원래 시점으로 천천히 당김 (같은 속도로 걷는 동안엔 원래 시점에 맞춰짐)
        pos = Vector3.Lerp(pos, desiredPosition, 1f - Mathf.Exp(-catchUpSpeed * dt));
        transform.position = pos;
    }

    void ResetInertia()
    {
        velocity = Vector3.zero;
        hasLastDesired = false;
    }

    // 런타임에 대상 설정
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        ResetInertia();   // 이전 대상의 속도는 버림 (새 대상에 바로 붙음)
    }
}
