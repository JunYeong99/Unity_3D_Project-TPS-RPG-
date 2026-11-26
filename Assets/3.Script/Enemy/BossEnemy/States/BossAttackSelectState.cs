// === Script Overview ===
// 담당 기능: 보스가 다음에 실행할 공격 패턴을 고르는 상태입니다.
// 사용 이유: 패턴 선택 조건을 보스 본체 Update에 직접 넣지 않고 전투 흐름의 한 단계로 분리하기 위해 사용했습니다.
// 핵심 동작: 쿨타임과 실행 가능 여부를 확인한 뒤 Shot, BigShot, Taunt 중 다음 상태로 전환합니다.
// 연결 구조: BossMonster, BossShotState, BossBigShotState, BossTauntState
// =======================

public class BossAttackSelectState : EnemyState
{
    public override StateName Name => StateName.Attack;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        BossMonster boss = enemy as BossMonster;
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

        if (boss == null || !boss.PlayerInBossRoom || !boss.CanStartPattern())
        {
            enemy.ChangeState(StateName.Idle);
            return;
        }

        enemy.ChangeState(boss.SelectNextPattern(), true);
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        gameObject.SetActive(false);
    }
}
