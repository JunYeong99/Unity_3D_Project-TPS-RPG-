using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적의 기본 대기와 플레이어 감지를 담당하는 상태입니다.
// 사용 이유: 전투가 시작되기 전의 가벼운 감시 로직을 추격 상태와 분리하기 위해 사용했습니다.
// 핵심 동작: 감지 거리 안에 플레이어가 들어오면 Chase 상태로 전환합니다.
// 연결 구조: Enemy, EnemyChaseState
// =======================

public class EnemyIdleState : EnemyState
{
    public override StateName Name => StateName.Idle;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        enemy.SetSpeed(0f);
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (enemy.IsDead)
        {
            enemy.ChangeState(StateName.Dead);
            return;
        }

        if (enemy.IsPlayerDead()) return;

        QuestMonster questMonster = enemy as QuestMonster;
        if (questMonster != null && !questMonster.PlayerInQuestRoom) return;

        BossMonster bossMonster = enemy as BossMonster;
        if (bossMonster != null)
        {
            if (bossMonster.CanStartPattern())
                enemy.ChangeState(StateName.Attack);

            return;
        }

        if (enemy.IsPlayerInRange(enemy.DetectDistance))
            enemy.ChangeState(StateName.Chase);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        gameObject.SetActive(false);
    }
}
