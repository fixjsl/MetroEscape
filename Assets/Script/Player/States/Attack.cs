using UnityEngine;

namespace PlayerStates
{
    public class Attack : PlayerState
    {
        private int ComboIndex = 0;
        private float lastCombo3FinishTime = float.MinValue;
        private float comboTimer;        // 이번 타 시작 후 지난 시간
        private bool windowOpened;       // 이번 타의 캔슬·콤보 구간을 열었나

        // 무기 배율 + 팔 방어구 보너스
        float Speed => PlayerCombat.AttackSpeed(player.equip.CurrentWeapon.status.attackSpeed, player.armor.Get(ArmorEffect.AttackSpeed));

        public Attack(PlayerStateMachine stateMachine) : base(stateMachine)
        {
            canChanged = false;
        }

        // 3타 이후 쿨다운 체크 (BufferState에서 신규 공격 진입 시 사용)
        public override bool CanEnter()
        {
            if (player.equip.CurrentWeapon == null) return false;
            if (player.status.isTired) return false;
            return Time.time - lastCombo3FinishTime >= PlayerCombat.Scaled(player.equip.CurrentWeapon.status.comboCooldown, Speed);
        }

        public override StateType BufferKey => StateType.Attack;
        // 처형할 적이 있으면 처형, 없으면 공격
        public override void EnterFromBuffer()
        {
            if (!CanEnter()) return;
            var target = player.FindExecutionTarget();
            if (target != null)
            {
                player.fsm.Get<Execution>().setTarget(target);
                player.ChangeState<Execution>();
            }
            else player.ChangeState<Attack>();
        }

        public override void Enter()
        {

            canChanged = false;
            player.Rb.linearVelocity = Vector3.zero;
            player.combat.OffAttackCollider();
            // 마지막 인자 0f: 상체 레이어가 이미 같은 공격 상태에 멈춰 있어도(공격 중 피격 등) 처음부터 다시 재생
            // → 안 그러면 OnAnimationFinishedAt이 안 와서 canChanged가 false로 남아 먹통
            player.animator.CrossFade(PlayerAnim.attackHashes[ComboIndex], 0.15f, 1, 0f);
            player.PlaySFX(player.equip.CurrentWeapon.status.attackSound);
            player.status.UseStamina(player.equip.CurrentWeapon.status.attackStamina);
            StartComboTimer();
        }

        void StartComboTimer()
        {
            comboTimer = 0f;
            windowOpened = false;
        }

        // 캔슬·콤보 구간: 애니메이션 이벤트 대신 시간으로 연다 (공격속도가 높을수록 빨리 열림 → 다음 타가 빨리 나감)
        public override void LogicUpdate()
        {
            if (windowOpened) return;
            comboTimer += Time.deltaTime;
            if (ShouldOpenWindow(comboTimer, ComboDelay(player.equip.CurrentWeapon.status, ComboIndex), Speed))
            {
                windowOpened = true;
                player.combat.OpenAttackCancelWindow(withCombo: ComboIndex < 2);
            }
        }

        public static float ComboDelay(WeaponStatus w, int index)
            => w.comboDelay != null && index < w.comboDelay.Length ? w.comboDelay[index] : 0f;
        public static bool ShouldOpenWindow(float elapsed, float delay, float attackSpeed)
            => elapsed >= PlayerCombat.Scaled(delay, attackSpeed);

        public override void Exit()
        {
            ComboIndex = 0;
            player.combat.CloseAllAttackWindows();
        }

        // PlayerStateMachine의 콤보 윈도우에서 호출
        public void DoCombo()
        {
            ComboIndex++;
            if(ComboIndex >2) return;
            canChanged = false;
            player.Rb.linearVelocity = Vector3.zero;
            player.animator.CrossFade(PlayerAnim.attackHashes[ComboIndex], 0.15f, 1, 0f);
            player.PlaySFX(player.equip.CurrentWeapon.status.attackSound);
            player.status.UseStamina(player.equip.CurrentWeapon.status.attackStamina);
            StartComboTimer();
        }

        public override void PhysicalUpdate()
        {
            player.Rb.linearVelocity = new Vector3(
                player.input.MoveInput * player.status.currentspeed,
                player.Rb.linearVelocity.y,
                0f);
        }

        // OnAnimationFinished 기본 구현(canChanged=true)을 막음 - OnAnimationFinishedAt만 사용
        public override void OnAnimationFinished()
        {
            Debug.LogWarning($"[Attack] OnAnimationFinished 차단됨 (ComboIndex: {ComboIndex}) - 애니메이터 이벤트를 OnAnimationFinishedAt으로 교체하세요");
        }

        // 애니메이션 이벤트: 현재 공격 애니메이션 종료 (파라미터로 어떤 어택인지 식별)
        public override void OnAnimationFinishedAt(int attackIndex)
        {
            if (attackIndex != ComboIndex)
            {
                return;
            }


            if (ComboIndex >= 2)
                lastCombo3FinishTime = Time.time;
            // 콤보 시점(comboDelay)이 모션 끝보다 늦게 잡혀 있어도 끝날 때는 열어 줌 → 끝난 뒤 유예 시간에 콤보 가능
            if (!windowOpened)
            {
                windowOpened = true;
                player.combat.OpenAttackCancelWindow(withCombo: ComboIndex < 2);
            }

            player.combat.OnAttackAnimFinished(ComboIndex);
            canChanged = true;
        }
    }
}
