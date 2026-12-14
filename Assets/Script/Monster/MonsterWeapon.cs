using UnityEngine;

public class MonsterWeapon : MonoBehaviour
{
    private MonsterStateMachine monster;
    private Collider hitbox;

    private bool hitDealt = false;
    private bool prevHitboxEnabled = false;

    private void Awake()
    {
        monster = GetComponentInParent<MonsterStateMachine>();
        hitbox = monster.AttackCollider as Collider;
        hitbox.enabled = false;
    }

    private void FixedUpdate()
    {
        bool enabled = hitbox != null && hitbox.enabled;
        if (!prevHitboxEnabled && enabled)
            hitDealt = false;
        prevHitboxEnabled = enabled;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerCache.PlayerHitbox) return;
        if (hitbox == null || !hitbox.enabled || hitDealt) return;
        ProcessHit(other);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.layer == LayerCache.PlayerHitbox) return;
        if (hitbox == null || !hitbox.enabled || hitDealt) return;
        ProcessHit(other);
    }

    private void ProcessHit(Collider other)
    {
        var player = other.GetComponentInParent<PlayerStateMachine>();
        if (player == null) return;
        hitDealt = true;
        if (player.isParrying)
        {
            monster.ChangeStun();
            player.combat.InvokeParrySuccess();
            return;
        }
        player.OnHit(monster.status.atk);
        if (CanBleedPlayer(player.ActiveState) && BleedEffect.Roll(ResistedChance(monster.status.bleedChance, player.armor.Get(ArmorEffect.BleedResist)), Random.value))
            player.effects.Apply(BleedEffect.Shared, monster);
    }

    // 패링·회피 중엔 출혈 안 걸림. 방어는 데미지가 줄어도 맞은 거라 걸림
    public static float ResistedChance(float chance, float resist) => chance * (1f - Mathf.Clamp01(resist));
    public static bool CanBleedPlayer(PlayerState state) => state is not PlayerStates.Parry && state is not PlayerStates.Dodge;
}
