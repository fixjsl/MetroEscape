using UnityEngine;

namespace PlayerStates
{
    // 무기 교체: 제자리에서 SwapTime 동안 아무것도 못 하고, 시간이 다 되면 무기가 바뀜
    // 중간에 맞아서 Hit로 넘어가면 교체는 취소됨 (Exit에서 바꾸지 않음)
    public class WeaponSwap : PlayerState
    {
        public const float SwapTime = 1f;   // 교체 모션이 생기면 그 길이에 맞춤
        private float elapsed;

        public WeaponSwap(PlayerStateMachine stateMachine) : base(stateMachine)
        {
            canChanged = false;
        }

        public override StateType BufferKey => StateType.WeaponSwap;
        public override void EnterFromBuffer() => player.ChangeState<WeaponSwap>();

        public override void Enter()
        {
            canChanged = false;
            elapsed = 0f;
            player.Rb.linearVelocity = new Vector3(0f, player.Rb.linearVelocity.y, 0f);
            player.animator.CrossFade(PlayerAnim.idle, 0.2f);
        }

        public override void LogicUpdate()
        {
            player.status.TickStamina(false, Time.deltaTime);
            if (canChanged) return;
            elapsed += Time.deltaTime;
            if (IsDone(elapsed))
            {
                player.equip.SwitchWeapon();
                canChanged = true;
            }
        }

        public override void PhysicalUpdate()
        {
            player.Rb.linearVelocity = new Vector3(0f, player.Rb.linearVelocity.y, 0f);
        }

        public static bool IsDone(float elapsed) => elapsed >= SwapTime;
    }
}
