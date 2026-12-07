using UnityEngine;

public class WeaponPickup : InteractableBase
{
    [SerializeField] private Weapon weapon;   // 탁자 위에 놓인 무기 (씬에서 연결)

    public override string InteractMessage => Prompt("줍기");

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (weapon == null) return;
        PlayerStateMachine.Instance.equip.EquipWeapon(weapon);
        GetComponent<Collider>().enabled = false;
        if (TutorialManager.Instance != null)
            TutorialManager.Instance.OnTrigger(TutorialTriggerType.CombatStart);
    }
}
