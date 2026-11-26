using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 기본 이동과 다른 행동으로의 전환 입력을 처리합니다.
// 사용 이유: 가장 자주 실행되는 기본 상태에서 공격/재장전/회피/수류탄 진입 조건을 관리하기 위해 사용했습니다.
// 핵심 동작: 카메라 기준 이동, 애니메이션 블렌드, 상태 전환 입력 검사를 수행합니다.
// 연결 구조: PlayerController, GameInputState
// =======================

public class PlayerMoveState : PlayerState
{
    public override StateName Name => StateName.Move;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        player.IsAttacking = false;
        player.IsReloading = false;
        player.IsHoldingGrenade = false;
        controller.PlayMoveAnimation();
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (player.IsDead)
        {
            controller.ChangeState(StateName.Dead);
            return;
        }

        if (GameInputState.IsGameplayBlocked)
        {
            controller.UpdateMoveBlend(Vector2.zero, 1f);
            return;
        }

        Vector2 input = controller.GetMoveInput();
        bool isRunning = Input.GetKey(KeyCode.LeftShift);
        float speed = isRunning ? player.status.runSpeed : player.status.walkSpeed;

        controller.Move(input, speed, false);
        controller.UpdateMoveBlend(input, isRunning ? 2f : 1f);

        if (Input.GetKeyDown(KeyCode.Space))
        {
            controller.ChangeState(StateName.Dodge);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            controller.ChangeState(StateName.Grenade);
            return;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            controller.ChangeState(StateName.Reloading);
            return;
        }

        if (Input.GetMouseButton(0))
        {
            if (player.status.currentAmmo <= 0)
                controller.ChangeState(StateName.Reloading);
            else
                controller.ChangeState(StateName.Attack);
        }
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        gameObject.SetActive(false);
    }
}
