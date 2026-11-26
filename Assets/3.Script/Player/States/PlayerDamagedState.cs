using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 피격 반응과 회복 상태 전환을 담당합니다.
// 사용 이유: 피격 중 다른 행동이 동시에 실행되지 않도록 짧은 제어 잠금 상태로 사용했습니다.
// 핵심 동작: Damaged/GetUp 애니메이션 시간에 맞춰 이동 상태로 복귀하거나 사망 상태로 전환합니다.
// 연결 구조: PlayerController, Player
// =======================

public class PlayerDamagedState : PlayerState
{
    private static readonly int DAMAGED = Animator.StringToHash("Damaged");

    [Header("Invincible")]
    [Min(0f)]
    [SerializeField] private float extraInvincibleSeconds = 1f;

    private Coroutine damagedCoroutine;

    public override StateName Name => StateName.Damaged;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        // Damaged와 Get Up, 그리고 추가 무적 시간이 끝날 때까지 피격을 무시합니다.
        player.ClearInvincible();
        player.IsInvincible = true;
        player.IsAttacking = false;
        player.IsReloading = false;
        animator.SetTrigger(DAMAGED);

        damagedCoroutine = StartCoroutine(DamagedCoroutine());
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator DamagedCoroutine()
    {
        yield return new WaitForSeconds(controller.DamagedDuration);

        // 사진 속 Animator 상태 이름이 "Get Up"이므로 상태 이름으로 직접 전환합니다.
        animator.CrossFade("Get Up", 0.05f, 0);
        yield return new WaitForSeconds(controller.GetUpDuration);

        damagedCoroutine = null;
        player.SetInvincibleForSeconds(Mathf.Max(extraInvincibleSeconds, 1f));
        controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        bool wasInterrupted = damagedCoroutine != null;

        if (damagedCoroutine != null)
        {
            StopCoroutine(damagedCoroutine);
            damagedCoroutine = null;
        }

        if (wasInterrupted)
            player.ClearInvincible();

        gameObject.SetActive(false);
    }
}
