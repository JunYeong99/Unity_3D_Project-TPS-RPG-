using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적의 사망 애니메이션과 후처리를 담당하는 상태입니다.
// 사용 이유: HP가 0이 된 뒤 더 이상 다른 상태로 움직이지 않도록 사망 흐름을 분리하기 위해 사용했습니다.
// 핵심 동작: 충돌/이동을 멈추고 사망 애니메이션 이후 제거 또는 비활성화 흐름을 처리합니다.
// 연결 구조: Enemy, QuestKillNotifier
// =======================

public class EnemyDeadState : EnemyState
{
    private const string DEAD_TRIGGER = "Dead";

    public override StateName Name => StateName.Dead;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        if (animator != null)
        {
            animator.SetTrigger(DEAD_TRIGGER);
            Destroy(enemy.gameObject, 5f);
        }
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
