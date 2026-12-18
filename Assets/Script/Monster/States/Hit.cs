using UnityEngine;

namespace MonsterStates
{
    public class Hit : MonsterState
    {
        private float hitduration;
        private float knockback;     // 무기 넉백 힘
        private float pushSpeed;     // 밀리는 시작 속도 (방향 포함)
        private float pushElapsed;
        private IntervalTimer Timer = new IntervalTimer();
        public Hit(MonsterStateMachine monster) : base(monster)
        {
        }
        public override bool IsCombat => true;
        public override void Enter()
        {
            Timer.Reset();
            Monster.animator.speed = Monster.HitAnimLength / Mathf.Max(hitduration, 0.01f);
            Monster.animator.CrossFade(MonsterAnim.hit, 0.01f);

            pushElapsed = 0f;
            pushSpeed = 0f;
            if (Monster.Targetplayer != null)
            {
                float dir = Monster.transform.position.x >= Monster.Targetplayer.transform.position.x ? 1f : -1f;
                pushSpeed = dir * KnockbackStartSpeed(knockback, Monster.Rb.mass);
                Monster.Rb.linearVelocity = new Vector3(pushSpeed, Monster.Rb.linearVelocity.y, 0f);
            }
        }
        public override void Exit()
        {
            Monster.animator.speed = 1f;
            Monster.Rb.linearVelocity = new Vector3(0f, Monster.Rb.linearVelocity.y, 0f);
        }

        public void SetHitDuration(float duration)
        {
            hitduration = duration;
        }
        public void SetKnockback(float force)
        {
            knockback = force;
        }
        public override void LogicUpdate()
        {
            if (Timer.Timer(hitduration))
            {
                 if (Monster.KeepsBattleTimer) Monster.PreserveBattleTimer = true;
                if (Monster.Targetplayer != null) Monster.ChangeState<Battle>();
                else Monster.ChangeState<Return>();
            }
        }
        public override void PhysicalUpdate()
        {
            pushElapsed += Time.fixedDeltaTime;
            Monster.Rb.linearVelocity = new Vector3(
                KnockbackSpeed(pushSpeed, pushElapsed, hitduration),
                Monster.Rb.linearVelocity.y,
                0f);
        }
        public override void OnAnimationFinished()
        {

        }

        // 무거운 적일수록 덜 밀림
        public static float KnockbackStartSpeed(float knockback, float mass) => knockback / Mathf.Max(mass, 0.01f);

        // 처음에 확 밀리고 경직이 끝날 때 0 (제곱으로 줄어듦). 밀리는 거리 ≈ 시작 속도 × 경직 시간 ÷ 3
        public static float KnockbackSpeed(float startSpeed, float elapsed, float duration)
        {
            float left = 1f - Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));
            return startSpeed * left * left;
        }
    }

}
