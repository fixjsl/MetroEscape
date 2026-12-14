using UnityEngine;

[CreateAssetMenu(fileName = "WeaponStatus", menuName = "Scriptable Objects/WeaponStatus")]
public class WeaponStatus : ScriptableObject
{
    [Header("공격 스탯")]
    public int attack; //공격력
    public float attackSpeed = 1f; //공격속도 배율. 높을수록 다음 공격이 빨리 나감 (방어구 보너스 합쳐 최대 PlayerCombat.MaxAttackSpeed)
    public float[] comboDelay = new float[3]; //1·2·3타 시작 후 몇 초 뒤에 캔슬·콤보 구간이 열리나 (공격속도 1 기준). 3타는 캔슬만
    public float comboCooldown; //3타가 끝나고 새 공격까지 대기 (초, 공격속도 1 기준)
    public float attackRange; //공격범위
    public float executionRange; //처형 범위
    public float execution_m; //처형 배율
    [Header("상태이상 및 특수효과")]
    public int bloodStrenth; //출혈 확률 (%). 0이면 출혈 없음
    public float stunStrength;//기절 강도
    public float knockback;//넉백 힘. 적이 밀리는 시작 속도 = knockback ÷ 적 Rigidbody.mass
    public float GuardStrength;//가드 경감율

    [Header("스테미나")]
    public int attackStamina; //공격 스태미나
    public int guardStamina;//가드 스태미나
    public int parryStamina;//패링 스태미나

    [Header("애니메이션")]
    public AnimatorOverrideController WeaponAnimations; // 애니메이션

    public Vector3 holdPosition; // 잡는 위치
    public Quaternion holdRotation; // 잡는 회전

    [Header("SFX")]
    public AudioClip attackSound;//공격 사운드
    public AudioClip parrySound;//패링 사운드
}
