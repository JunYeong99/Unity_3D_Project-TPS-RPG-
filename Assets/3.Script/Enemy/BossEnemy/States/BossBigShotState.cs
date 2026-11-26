using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 보스의 대형 투사체 공격 패턴을 실행하는 상태입니다.
// 사용 이유: 강한 공격 패턴을 일반 Shot과 분리해 준비, 발사, 종료 타이밍을 독립적으로 조절하기 위해 사용했습니다.
// 핵심 동작: BigShot 미사일을 생성하고 보스 보호 상태와 패턴 종료 흐름을 관리합니다.
// 연결 구조: BossMonster, MissileBoss
// =======================

public class BossBigShotState : EnemyState
{
    private static readonly int BIG_SHOT = Animator.StringToHash("BigShot");
    private Coroutine bigShotCoroutine;

    public override StateName Name => StateName.BigShot;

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

        if (boss == null || !boss.TryBeginPattern(Name))
        {
            enemy.ChangeState(StateName.Idle);
            return;
        }

        enemy.SetSpeed(0f);

        boss.SetPatternTrigger(BIG_SHOT);

        bigShotCoroutine = StartCoroutine(BigShotRoutine());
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
            enemy.ChangeState(StateName.Idle);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        BossMonster boss = enemy as BossMonster;
        if (bigShotCoroutine != null)
            StopCoroutine(bigShotCoroutine);

        if (boss != null)
        {
            boss.SetBigShotShieldActive(false);
            boss.EndPattern(Name);
        }

        bigShotCoroutine = null;
        gameObject.SetActive(false);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator BigShotRoutine()
    {
        BossMonster boss = enemy as BossMonster;
        if (boss == null)
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        MissileBoss missile = boss.SpawnBigShotMissile();
        boss.SetBigShotShieldActive(missile != null);

        if (missile != null)
            yield return new WaitUntil(() => missile == null || enemy.IsPlayerDead());

        boss.SetBigShotShieldActive(false);
        if (enemy.IsDead) yield break;
        if (enemy.IsPlayerDead())
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        yield return new WaitForSeconds(boss.BigShotStateEndDelay);
        if (enemy.IsDead) yield break;
        if (enemy.IsPlayerDead())
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        boss.StartPatternCooldown();
        enemy.ChangeState(StateName.Idle);
    }
}
