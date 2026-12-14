using System;
using UnityEngine;

public class PlayerEquipment
{
    private readonly Animator animator;
    private readonly Transform weaponSlot;
    private readonly AttackHitbox attackHitbox;
    private readonly Inventory inventory;   // 무기 칸이 넘치거나 가방에서 꺼내 장착할 때 씀
    public PlayerEquipment(Animator animator, Transform weaponSlot, AttackHitbox attackHitbox, Inventory inventory = null) {
        this.animator = animator;
        this.weaponSlot = weaponSlot;
        this.attackHitbox = attackHitbox;
        this.inventory = inventory;
    }
    public Weapon CurrentWeapon { get; private set; }          // 밖에서 바꾸지 못하게. 지금 손에 든 칸의 무기
    public Light CurrentLight { get; private set; }            // 손전등(헤드램프 Spot Light). 감지 판정이 읽음
    private GameObject[] lightParts = Array.Empty<GameObject>();   // 손전등과 같이 켜고 끄는 것 (빛 원뿔, 주변 Point Light)
    public bool IsLightOn { get; private set; } = true;
    public event Action<bool> OnLightToggle;

    // 무기 2칸. 손에 든 칸만 보이고 나머지는 숨김
    public const int WeaponSlotCount = 2;
    private readonly Weapon[] weaponSlots = new Weapon[WeaponSlotCount];
    public int ActiveSlot { get; private set; }
    public Weapon GetWeapon(int slot) => slot >= 0 && slot < WeaponSlotCount ? weaponSlots[slot] : null;
    public bool CanSwitchWeapon => weaponSlots[OtherSlot] != null;   // 다른 칸에 무기가 있어야 교체
    private int OtherSlot => (ActiveSlot + 1) % WeaponSlotCount;
    public event Action OnWeaponsChanged;

    // 바닥에서 주운 무기: 빈 칸에 넣고 듦. 두 칸이 다 찼으면 손에 든 무기를 가방에 넣고 바꿈
    // 가방에 자리가 없으면 줍지 않음 (false)
    public bool EquipWeapon(Weapon weapon)
    {
        if (weapon == null) return false;
        int slot = Array.IndexOf(weaponSlots, null);
        if (slot < 0)
        {
            slot = ActiveSlot;
            if (!StoreInBag(weaponSlots[slot])) return false;
        }
        PlaceInSlot(slot, weapon);
        ActivateSlot(slot);
        return true;
    }

    // 가방의 무기를 slot 칸에 장착. 그 칸에 있던 무기는 가방으로. 가방에 못 넣으면 되돌리고 false
    public bool EquipFromBag(WeaponItem item, int slot)
    {
        if (inventory == null || item == null || item.weaponPrefab == null) return false;
        if (slot < 0 || slot >= WeaponSlotCount) return false;
        if (!inventory.RemoveItem(item)) return false;
        if (!StoreInBag(weaponSlots[slot]))
        {
            inventory.RestoreItem(item);
            return false;
        }
        PlaceInSlot(slot, UnityEngine.Object.Instantiate(item.weaponPrefab));
        if (slot == ActiveSlot || CurrentWeapon == null) ActivateSlot(slot);
        else OnWeaponsChanged?.Invoke();
        return true;
    }

    // 손에 든 무기와 다른 칸의 무기를 바꿈 (교체 시간은 WeaponSwap 상태가 잼)
    public void SwitchWeapon()
    {
        if (!CanSwitchWeapon) return;
        ActivateSlot(OtherSlot);
    }

    // 무기를 가방 아이템으로 되돌리고 무기 오브젝트는 없앰. 빈 칸이면 할 일 없음
    private bool StoreInBag(Weapon weapon)
    {
        if (weapon == null) return true;
        if (weapon.iteminfo != null)
        {
            if (inventory == null || !inventory.AddItem(weapon.iteminfo)) return false;   // 못 넣으면 가방이 안내를 띄움
        }
        else Debug.LogWarning($"[PlayerEquipment] {weapon.name}에 iteminfo가 없어 가방에 못 넣고 없앰");

        int slot = Array.IndexOf(weaponSlots, weapon);
        if (slot >= 0) weaponSlots[slot] = null;
        if (CurrentWeapon == weapon) CurrentWeapon = null;
        if (Application.isPlaying) UnityEngine.Object.Destroy(weapon.gameObject);
        else UnityEngine.Object.DestroyImmediate(weapon.gameObject);   // 에디터 테스트
        return true;
    }

    private void PlaceInSlot(int slot, Weapon weapon)
    {
        weaponSlots[slot] = weapon;
        weapon.gameObject.SetActive(false);
        if (weaponSlot == null) return;
        weapon.transform.SetParent(weaponSlot, true);
        if (weapon.primaryGrip != null)
        {
            weapon.transform.rotation = weaponSlot.rotation * Quaternion.Inverse(weapon.primaryGrip.localRotation);
            weapon.transform.position += weaponSlot.position - weapon.transform.TransformPoint(weapon.primaryGrip.localPosition);
        }
    }

    private void ActivateSlot(int slot)
    {
        if (CurrentWeapon != null) CurrentWeapon.gameObject.SetActive(false);
        ActiveSlot = slot;
        CurrentWeapon = weaponSlots[slot];
        if (CurrentWeapon != null)
        {
            CurrentWeapon.gameObject.SetActive(true);
            if (animator != null)
            {
                animator.SetLayerWeight(1, 1f);
                if (CurrentWeapon.status.WeaponAnimations != null)
                    animator.runtimeAnimatorController = CurrentWeapon.status.WeaponAnimations;
            }
            if (attackHitbox != null) attackHitbox.SetupRange(CurrentWeapon.status.attackRange);
        }
        OnWeaponsChanged?.Invoke();
    }
    public void OnAnimatorIK(int layerIndex)   // PlayerStateMachine.OnAnimatorIK에서 호출
    {
        if (CurrentWeapon != null && CurrentWeapon.secondaryGrip != null)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1f);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, CurrentWeapon.secondaryGrip.position);
            animator.SetIKRotation(AvatarIKGoal.LeftHand, CurrentWeapon.secondaryGrip.rotation);
        }
        else
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
        }
    }
    // 세이브에서 불러오기: 무기 칸을 통째로 바꿈 (지금 든 무기는 가방에 안 넣고 없앰)
    public void RestoreWeapons(WeaponItem[] items, int activeSlot)
    {
        for (int i = 0; i < WeaponSlotCount; i++)
        {
            var old = weaponSlots[i];
            weaponSlots[i] = null;
            if (old == null) continue;
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject);
            else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        CurrentWeapon = null;
        for (int i = 0; i < WeaponSlotCount && items != null && i < items.Length; i++)
            if (items[i] != null && items[i].weaponPrefab != null)
                PlaceInSlot(i, UnityEngine.Object.Instantiate(items[i].weaponPrefab));
        int slot = activeSlot >= 0 && activeSlot < WeaponSlotCount && weaponSlots[activeSlot] != null
            ? activeSlot : Math.Max(0, Array.FindIndex(weaponSlots, w => w != null));
        ActivateSlot(slot);
    }

    public void SetLight(bool on)
    {
        if (IsLightOn != on) ToggleLight();
    }

    public void EquipLight(Light newLight, params GameObject[] parts)
    {
        CurrentLight = newLight;
        lightParts = parts ?? Array.Empty<GameObject>();
    }
    public void ToggleLight()
    {
        bool next = !IsLightOn;
        if (CurrentLight != null) CurrentLight.enabled = next;
        foreach (var part in lightParts)
            if (part != null) part.SetActive(next);
        IsLightOn = next;
        OnLightToggle?.Invoke(next);
    }
}
