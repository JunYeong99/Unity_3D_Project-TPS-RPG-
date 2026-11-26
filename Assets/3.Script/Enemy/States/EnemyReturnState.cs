using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적이 추격을 포기하고 원래 위치로 돌아가는 상태입니다.
// 사용 이유: 플레이어가 전투 구역을 벗어났을 때 적이 무한 추격하지 않도록 사용했습니다.
// 핵심 동작: 스폰 위치로 이동하고 도착하면 Idle 상태로 돌아갑니다.
// 연결 구조: Enemy, EnemyIdleState
// =======================

public class EnemyReturnState : EnemyState
{
    [SerializeField] private float arriveDistance = 0.4f;

    public override StateName Name => StateName.Return;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (enemy.IsDead)
        {
            enemy.ChangeState(StateName.Dead);
            return;
        }

        Vector3 offset = enemy.SpawnPosition - enemy.transform.position;
        offset.y = 0f;

        if (offset.sqrMagnitude <= arriveDistance * arriveDistance)
        {
            enemy.MovePosition(enemy.SpawnPosition);
            enemy.ChangeState(StateName.Idle);
            return;
        }

        enemy.MoveTo(enemy.SpawnPosition);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        enemy.SetSpeed(0f);
        gameObject.SetActive(false);
    }
}
