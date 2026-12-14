using UnityEngine;

public abstract class PlayerState : State
{
    protected PlayerStateMachine player;

    protected PlayerState(PlayerStateMachine player) 
    {
        this.player = player;
    }

    public override  void Enter()
    {
        
    }

    public override void Exit()
    {
        
    }
    public virtual void OnAnimationFinished()
    {
        canChanged = true;
    }
    public virtual void OnTurnAnimationFinished() { }
    public virtual void OncanCombo() { }
    public virtual void OnAnimationFinishedAt(int attackIndex) { }

    // 진입 규칙: 어떤 버퍼 입력으로 들어오고, 들어올 때 무엇을 판단하나 (전환 순서는 PlayerStateMachine.CheckStateChange)
    public virtual StateType BufferKey => StateType.None;
    public virtual void EnterFromBuffer() { }   // 못 들어가면 다른 상태로 보내거나 아무것도 안 함

}
