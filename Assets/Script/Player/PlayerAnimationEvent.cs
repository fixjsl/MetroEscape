using UnityEngine;
using PlayerStates;

public class PlayerAnimationEvent : MonoBehaviour
{
    public PlayerStateMachine player;

    private void Awake()
    {
        player = GetComponent<PlayerStateMachine>();
    }
    public void OnAnimationFinished()
    {
        player.ActiveState?.OnAnimationFinished();
    }

    public void OnTurnAnimationFinished()
    {
        player.ActiveState?.OnTurnAnimationFinished();
    }
    // 콤보 구간은 Attack이 시간(comboDelay ÷ 공격속도)으로 연다. 공격 클립에 이벤트가 남아 있어서 받는 함수만 둠
    public void OncanCombo() { }
    public void OnAnimationFinishedAt(int attackIndex)
    {
        player.ActiveState?.OnAnimationFinishedAt(attackIndex);
    }
    public void OnFootstep()
    {
        var clip = (player.input.IsSprint && !player.status.isTired) ? player.footstepSprint : player.footstepWalk;
        player.PlaySFX(clip);
    }

    public void OnAttackCollider() => player.combat.OnAttackCollider();
    public void OffAttackCollider() => player.combat.OffAttackCollider();
    public void OnEndInvincible()
    {
        player.gameObject.layer = LayerCache.Player;
    }
    public void OnDamage()
    {
        if(player.ActiveState is Execution)
        {
            ((Execution)player.ActiveState).OnDamage();
        }
    }
}
