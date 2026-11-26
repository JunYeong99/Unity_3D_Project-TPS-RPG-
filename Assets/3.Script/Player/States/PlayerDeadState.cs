using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 사망 상태를 담당합니다.
// 사용 이유: 사망 후 입력과 전투 로직을 중단하고 명확한 최종 상태를 유지하기 위해 사용했습니다.
// 핵심 동작: 사망 애니메이션/상태를 유지하며 다른 행동 상태로 돌아가지 않게 합니다.
// 연결 구조: PlayerController, Player
// =======================

public class PlayerDeadState : PlayerState
{
    private static readonly int DEAD = Animator.StringToHash("Dead");

    public override StateName Name => StateName.Dead;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        player.IsDead = true;
        player.IsAttacking = false;
        player.IsReloading = false;
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        animator.SetTrigger(DEAD);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
    }
}
