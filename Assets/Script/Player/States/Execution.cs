using UnityEngine;

namespace PlayerStates
{
    public class Execution : PlayerState
    {
        private MonsterStateMachine target;
        private float damage;
        private bool dealt;   // OnDamage(애니메이션 이벤트)로 데미지를 줬나
        public Execution(PlayerStateMachine player) : base(player)
        {
            canChanged = false;
        }

        public void setTarget(MonsterStateMachine monster)
        {
            target = monster;
        }
        public override void Enter()
        {
            canChanged = false;
            dealt = false;
            damage = player.equip.CurrentWeapon.status.attack * player.equip.CurrentWeapon.status.execution_m;
            player.animator.CrossFade(PlayerAnim.execution, 0.15f);
            player.animator.CrossFade(PlayerAnim.idle, 0.15f, 0);
            player.gameObject.layer = LayerCache.Dodge;
            player.Rb.linearVelocity = Vector3.zero;

            if (target != null)
            {
                float offset = target.status.minSeparation;
                Vector3 execPos = player.transform.position + player.transform.forward * offset;
                execPos.y = target.Rb.position.y;
                target.Rb.position = execPos;
                target.Rb.linearVelocity = Vector3.zero;
                target.Freeze();
            }
        }
        public override void Exit()
        {
            // 클립에 OnDamage 이벤트가 없거나(도끼) 그 전에 끊겨도 데미지는 들어가게 → 안 그러면 적이 기절한 채로 남아 처형이 또 됨
            if (!dealt) OnDamage();
            player.gameObject.layer = LayerCache.Player;
            if (target != null)
                target.Unfreeze();
        }

        public void OnDamage()
        {
            if (dealt) return;
            dealt = true;
            if (target != null)
            {
                target.OnExeHit(damage);
            }
        }


    }
}
