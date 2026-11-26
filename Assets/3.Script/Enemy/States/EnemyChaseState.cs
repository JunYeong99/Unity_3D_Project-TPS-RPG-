using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적이 플레이어를 추격하는 상태입니다.
// 사용 이유: 감지 후 이동, 공격 범위 도달, 복귀 조건을 독립적으로 관리하기 위해 사용했습니다.
// 핵심 동작: 플레이어 방향으로 이동하다가 공격 거리면 Attack, 너무 멀어지면 Return으로 전환합니다.
// 연결 구조: Enemy, EnemyAttackState, EnemyReturnState
// =======================

public class EnemyChaseState : EnemyState
{
    public override StateName Name => StateName.Chase;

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

        if (enemy.IsPlayerDead())
        {
            enemy.ChangeState(StateName.Idle);
            return;
        }

        QuestMonster questMonster = enemy as QuestMonster;
        if (questMonster != null && !questMonster.PlayerInQuestRoom)
        {
            enemy.ChangeState(StateName.Return);
            return;
        }

        if (enemy.Player == null)
        {
            enemy.ChangeState(StateName.Idle);
            return;
        }

        if (enemy.ShouldAttackPlayer())
        {
            enemy.ChangeState(StateName.Attack);
            return;
        }

        enemy.MoveTo(enemy.Player.position);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        enemy.SetSpeed(0f);
        gameObject.SetActive(false);
    }
}
