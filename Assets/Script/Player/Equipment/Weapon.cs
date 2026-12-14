using UnityEngine;
public class Weapon : MonoBehaviour
{
    public WeaponStatus status;
    [SerializeField] private ItemBase _iteminfo;
    public ItemBase iteminfo => _iteminfo;
    public Transform primaryGrip;
    public Transform secondaryGrip;

    private void Awake()
    {
        status = Instantiate(status);
    }

    public virtual void OnHit(MonsterStateMachine monster)
    {
        monster.OnHit(status.attack, status.stunStrength, status.knockback);
        if (monster.status.Hp > 0 && BleedEffect.Roll(status.bloodStrenth, Random.value))
            monster.effects.Apply(BleedEffect.Shared, this);
    }

}
