using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 회피 이동과 일시 무적 처리를 담당합니다.
// 사용 이유: 회피는 이동보다 우선순위가 높고 피격 판정도 달라서 독립 상태로 분리했습니다.
// 핵심 동작: 입력 방향 또는 전방으로 짧게 이동하고 회피 시간 동안 무적 상태를 적용합니다.
// 연결 구조: PlayerController, Player
// =======================

public class PlayerDodgeState : PlayerState
{
    private static readonly int DODGE = Animator.StringToHash("Dodge");

    [Header("Dodge")]
    [SerializeField] private float dodgeDistance = 3f;

    private Vector3 dodgeDirection;
    private float dodgeTimer;
    private float dodgeDuration;

    public override StateName Name => StateName.Dodge;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        dodgeDuration = Mathf.Max(controller.DodgeDuration, 0.01f);
        dodgeTimer = 0f;

        dodgeDirection = controller.GetPlayerForwardOnPlane();

        // Make the character face the dodge direction before playing the animation.
        if (dodgeDirection.sqrMagnitude > 0.01f)
            controller.transform.rotation = Quaternion.LookRotation(dodgeDirection);

        controller.UpdateMoveBlend(Vector2.zero, 1f);
        animator.ResetTrigger(DODGE);
        animator.SetTrigger(DODGE);
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (player.IsDead)
        {
            controller.ChangeState(StateName.Dead);
            return;
        }

        dodgeTimer += Time.deltaTime;

        float moveAmount = dodgeDistance / dodgeDuration * Time.deltaTime;
        controller.MoveByWorldDirection(dodgeDirection, moveAmount);
        controller.UpdateMoveBlend(Vector2.zero, 1f);

        if (dodgeTimer < dodgeDuration) return;

        controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        animator.ResetTrigger(DODGE);
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        gameObject.SetActive(false);
    }
}
