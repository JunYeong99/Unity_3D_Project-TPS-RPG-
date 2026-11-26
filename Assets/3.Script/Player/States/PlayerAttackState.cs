using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 공격 상태에서 조준과 발사를 처리합니다.
// 사용 이유: 공격 중 이동/재장전/회피 조건을 명확히 분리해 입력 충돌을 줄이기 위해 사용했습니다.
// 핵심 동작: 공격 입력 동안 FaceAimPoint와 TryFire를 호출하고 종료 조건에 따라 Move로 돌아갑니다.
// 연결 구조: PlayerController, PlayerBulletPool
// =======================

public class PlayerAttackState : PlayerState
{
    private static readonly int ATTACK = Animator.StringToHash("Attack");
    private float attackTimer;

    public override StateName Name => StateName.Attack;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        player.IsAttacking = true;
        attackTimer = 0f;
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        TryShoot();
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (player.IsDead)
        {
            controller.ChangeState(StateName.Dead);
            return;
        }

        controller.FaceAimPoint();

        if (player.status.currentAmmo <= 0)
        {
            controller.ChangeState(StateName.Reloading);
            return;
        }

        if (Input.GetMouseButton(0))
        {
            TryShoot();
            return;
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f) return;

        controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private void TryShoot()
    {
        controller.FaceAimPoint();

        if (!controller.TryFire()) return;

        attackTimer = Mathf.Max(controller.AttackDuration, 0.05f);
        animator.ResetTrigger(ATTACK);
        animator.SetTrigger(ATTACK);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        player.IsAttacking = false;
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        animator.ResetTrigger(ATTACK);
        gameObject.SetActive(false);
    }
}
