using UnityEngine;

public class WeaponPickup : InteractableBase
{
    [SerializeField] private Weapon weapon;   // 탁자 위에 놓인 무기 (씬에서 연결)

    public override string InteractMessage => Prompt("줍기");

    // 세이브: 주운 무기는 장비로 저장되므로, 다시 들어오면 탁자 위 무기와 줍기 자리를 치움
    protected override void Start()
    {
        base.Start();
        if (!WorldState.TryGet(SaveId.Of(this), out var o) || !o.flag) return;
        if (weapon != null) weapon.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (weapon == null) return;
        if (!PlayerStateMachine.Instance.equip.EquipWeapon(weapon)) return;   // 두 칸이 차 있고 가방도 꽉 차면 못 주움
        GetComponent<Collider>().enabled = false;
        string id = SaveId.Of(this);
        if (id != null) WorldState.Set(new ObjectSave { id = id, flag = true });
        if (TutorialManager.Instance != null)
            TutorialManager.Instance.OnTrigger(TutorialTriggerType.CombatStart);
    }
}
