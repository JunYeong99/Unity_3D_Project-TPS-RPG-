using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적이 공격 범위 안에서 공격 애니메이션과 데미지 타이밍을 처리하는 상태입니다.
// 사용 이유: 추격 로직과 공격 로직을 분리해 공격 중 이동/전환 조건을 명확히 하기 위해 사용했습니다.
// 핵심 동작: 플레이어 거리와 쿨타임을 확인하고 공격 애니메이션 및 Hitbox 활성화를 제어합니다.
// 연결 구조: Enemy, EnemyKnifeHitbox
// =======================

public class EnemyAttackState : EnemyState
{
    private static readonly int ATTACK = Animator.StringToHash("Attack");
    private float timer;

    public override StateName Name => StateName.Attack;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        if (enemy.IsPlayerDead())
        {
            enemy.ChangeState(StateName.Idle);
            return;
        }

        timer = Mathf.Max(enemy.AttackDuration, 0.1f);
        enemy.SetSpeed(0f);

        if (animator != null)
            animator.SetTrigger(ATTACK);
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

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (enemy.ShouldAttackPlayer())
            enemy.ChangeState(StateName.Attack, true);
        else
            enemy.ChangeState(StateName.Chase);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        if (animator != null)
            animator.ResetTrigger(ATTACK);

        gameObject.SetActive(false);
    }
}
