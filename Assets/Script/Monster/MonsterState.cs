using UnityEngine;

namespace MonsterStates{
public abstract class MonsterState : State
{

    protected MonsterStateMachine Monster;
    protected bool HasTarget => Monster.Targetplayer != null;
    protected MonsterState(MonsterStateMachine monster)
    {
        Monster = monster;      
    }



    public override void Enter()
    {
        
    }

    public override void Exit()
    {
        
    }

    public override void HandleDamage(float Damage)
    {
            //슈퍼아머용 데미지 함수
            Monster.status.Hp -= Damage;

        }
        public virtual void OnAnimationFinished() {}
        public virtual void OnTurnAnimationFinished() { }

        // 전투 중인 상태면 true (기습 불가·밤 몬스터 정리 보류). 전투 상태를 새로 만들면 그 클래스에서 override
        public virtual bool IsCombat => false;
    }


}

