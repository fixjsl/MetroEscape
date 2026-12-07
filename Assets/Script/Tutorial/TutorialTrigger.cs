using UnityEngine;
public enum TutorialTriggerType
{
    ShowMoveKeyNdialogue,//게임 시작시 첫 대사 및 이동키 튜토리얼
    WolfFearNdialogue,//늑대가 플레이어 발견하고 쫓아옴, 그리고 대사
    ShowSprintKey,//달리기 키 튜토리얼
    DialogueNShowInteractKey,//대사 및 상호작용키 튜토리얼
    WeaponRoom,// 문 닫힘, 탁자 위 중식도 줍기 대기
    // 5는 예전 WeaponSelected(무기 카드) 자리. 씬에 저장된 값이 밀리지 않게 아래는 번호 고정
    CombatStart = 6,// 중식도를 주우면 적이 문 부수고 나옴 및 전투 튜토리얼 시작
    GetItem = 7,
    DialogueNShowCrouchKey = 8, //웅크리기 키 튜토리얼
    AppearBear = 9, // 흉포한 곰 등장
    CollapseWall = 10, // 벽이 무너지거나 부셔져서 길이 막히는 이벤트
    TutorialEnd = 11// 임시기지로 쓰일 수 있는 안전지대 도착
}



public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] private TutorialTriggerType triggerType;

    private void OnTriggerEnter(Collider other)
    {
        TutorialManager.Instance.OnTrigger(triggerType);
    }
}