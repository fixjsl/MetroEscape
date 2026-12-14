
using System.Security;
using UnityEngine;

namespace PlayerStates
{
    public class Dodge : PlayerState
    {
        private float lastTime;

        private Vector3 dodgeVelocity;

        public Dodge(PlayerStateMachine stateMachine) : base(stateMachine)
        {
            lastTime = -99f;
            isBlock = true;
        }

        public override bool CanEnter()
        {
            if (player.status.isTired) return false;
            return Time.time >= lastTime + Cooldown(player.status.DodgeCooldown, player.armor.Get(ArmorEffect.DodgeCooldown)) && player.status.Stamina >= player.status.DodgeCost;
        }
        public static float Cooldown(float baseCooldown, float reduction) => baseCooldown * (1f - Mathf.Clamp01(reduction));
        public override StateType BufferKey => StateType.Dodge;
        public override void EnterFromBuffer()
        {
            if (CanEnter()) player.ChangeState<Dodge>();
            else player.ChangeState<Idle>();
        }
        public override void Enter()
        {
            lastTime = Time.time;
            canChanged = false;
            player.gameObject.layer = LayerCache.Dodge;
            Physics.IgnoreLayerCollision(LayerCache.Dodge, LayerCache.Monster, true);
            player.status.UseStamina(player.status.DodgeCost);
            player.animator.SetLayerWeight(1, 0f);
            player.animator.CrossFade(PlayerAnim.dodge, 0.15f);
            player.PlaySFX(player.dodgeSound);
            dodgeVelocity = new Vector3(player.transform.forward.x * 60f, 0f, 0f);
        }

        public override void Exit()
        {
            player.gameObject.layer = LayerCache.Player;
            Physics.IgnoreLayerCollision(LayerCache.Dodge, LayerCache.Monster, false);
            player.animator.SetLayerWeight(1, 1f);
            player.Rb.linearVelocity = new Vector3(0f, player.Rb.linearVelocity.y, 0f);
        }


        public override void LogicUpdate()
        {
        }

        public override void PhysicalUpdate()
        {
            player.Rb.linearVelocity = new Vector3(dodgeVelocity.x, player.Rb.linearVelocity.y, 0f);
        }
        public override void OnAnimationFinished()
        {
            canChanged = true;
        }
    }
}
