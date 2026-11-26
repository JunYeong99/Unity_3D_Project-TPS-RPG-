using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 재장전 시간과 탄약 회복을 처리합니다.
// 사용 이유: 재장전 중 공격 입력을 제한하고 애니메이션 시간과 탄약 회복 타이밍을 맞추기 위해 사용했습니다.
// 핵심 동작: 정해진 시간이 지나면 ReloadAmmo를 호출하고 Move 상태로 돌아갑니다.
// 연결 구조: PlayerController, Player
// =======================

public class PlayerReloadingState : PlayerState
{
    private static readonly int RELOADING = Animator.StringToHash("Reloading");
    private Coroutine reloadCoroutine;

    public override StateName Name => StateName.Reloading;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        player.IsReloading = true;
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        animator.SetTrigger(RELOADING);
        reloadCoroutine = StartCoroutine(ReloadCoroutine());
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (player.IsDead)
        {
            controller.ChangeState(StateName.Dead);
            return;
        }

        controller.UpdateMoveBlend(Vector2.zero, 1f);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator ReloadCoroutine()
    {
        yield return new WaitForSeconds(controller.ReloadDuration);

        controller.ReloadAmmo();
        reloadCoroutine = null;
        controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        if (reloadCoroutine != null)
            StopCoroutine(reloadCoroutine);

        player.IsReloading = false;
        controller.UpdateMoveBlend(Vector2.zero, 1f);
        gameObject.SetActive(false);
    }
}
