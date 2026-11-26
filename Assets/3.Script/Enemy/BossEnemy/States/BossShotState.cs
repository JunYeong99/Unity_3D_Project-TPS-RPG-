using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 보스의 일반 미사일 연속 발사 패턴을 실행하는 상태입니다.
// 사용 이유: 반복 발사 간격과 발사 지점을 별도 상태에서 관리해 다른 패턴과 섞이지 않게 하기 위해 사용했습니다.
// 핵심 동작: 여러 SpawnPoint에서 미사일을 생성하고 정해진 횟수/시간 후 선택 상태로 돌아갑니다.
// 연결 구조: BossMonster, Missile
// =======================

public class BossShotState : EnemyState
{
    private static readonly int SHOT = Animator.StringToHash("Shot");
    private Coroutine shotCoroutine;

    public override StateName Name => StateName.Shot;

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

        boss.SetPatternTrigger(SHOT);

        shotCoroutine = StartCoroutine(ShotRoutine());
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
        if (shotCoroutine != null)
            StopCoroutine(shotCoroutine);

        if (boss != null)
            boss.EndPattern(Name);

        shotCoroutine = null;
        gameObject.SetActive(false);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator ShotRoutine()
    {
        BossMonster boss = enemy as BossMonster;
        if (boss == null)
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        int spawnCount = Mathf.Min(5, boss.ShotSpawnPointCount());
        for (int i = 0; i < spawnCount; i++)
        {
            if (enemy.IsDead) yield break;
            if (enemy.IsPlayerDead())
            {
                enemy.ChangeState(StateName.Idle);
                yield break;
            }

            boss.SpawnShotMissile(i);
            yield return new WaitForSeconds(boss.ShotInterval);
        }

        yield return new WaitForSeconds(boss.ShotStateEndDelay);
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
