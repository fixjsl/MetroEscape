using UnityEngine;

namespace PlayerStates
{
    public class Interact : PlayerState
    {

        private Object interactObject;
        public Interact(PlayerStateMachine stateMachine) : base(stateMachine) {
        }
        public override StateType BufferKey => StateType.interact;
        public override void EnterFromBuffer() => player.ChangeState<Interact>();
        public override void Enter()
        {
            if (player.interact.Closest == null)
            {
                Debug.LogWarning("Interact: 상호작용 대상이 없습니다.");
                canChanged = true;
                return;
            }
            player.interact.Closest.OnInteract(player.transform.position);
        }

        public override void Exit()
        {
            canChanged = true;
        }

    }
}
