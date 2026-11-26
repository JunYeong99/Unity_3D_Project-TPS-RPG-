using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 보스가 점프/낙하 공격을 준비하고 경고 범위를 표시하는 상태입니다.
// 사용 이유: 플레이어가 피할 수 있는 전조와 공격 판정을 같은 상태 안에서 관리하기 위해 사용했습니다.
// 핵심 동작: 경고 표시를 플레이어 위치에 맞추고 일정 시간 뒤 낙하 데미지를 적용합니다.
// 연결 구조: BossMonster, BossTauntWarningView, DamageSubject
// =======================

public class BossTauntState : EnemyState
{
    private static readonly int TAUNT = Animator.StringToHash("Taunt");
    private Coroutine tauntCoroutine;

    public override StateName Name => StateName.Taunt;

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

        boss.SetPatternTrigger(TAUNT);

        tauntCoroutine = StartCoroutine(TauntRoutine());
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
        if (tauntCoroutine != null)
            StopCoroutine(tauntCoroutine);

        if (boss != null)
        {
            boss.HideTauntWarning();
            boss.EndPattern(Name);
        }

        tauntCoroutine = null;
        gameObject.SetActive(false);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator TauntRoutine()
    {
        BossMonster boss = enemy as BossMonster;
        if (boss == null)
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        Vector3 targetGroundPosition = boss.GetPlayerGroundPosition();
        float timer = 0f;

        while (timer < boss.TauntTrackDuration)
        {
            if (enemy.IsDead) yield break;
            if (enemy.IsPlayerDead())
            {
                enemy.ChangeState(StateName.Idle);
                yield break;
            }

            targetGroundPosition = boss.GetPlayerGroundPosition();
            boss.ShowTauntWarning(targetGroundPosition);

            Vector3 currentPosition = enemy.transform.position;
            Vector3 horizontalTarget = new Vector3(
                targetGroundPosition.x,
                currentPosition.y,
                targetGroundPosition.z);
            Vector3 nextPosition = Vector3.MoveTowards(
                currentPosition,
                horizontalTarget,
                boss.TauntFollowSpeed * Time.deltaTime);
            nextPosition.y = Mathf.MoveTowards(
                currentPosition.y,
                targetGroundPosition.y + boss.TauntHoverHeight,
                boss.TauntRiseSpeed * Time.deltaTime);

            enemy.MovePosition(nextPosition);

            timer += Time.deltaTime;
            yield return null;
        }

        targetGroundPosition = boss.GetPlayerGroundPosition();
        boss.ShowTauntWarning(targetGroundPosition);

        Vector3 fallStartPosition = enemy.transform.position;
        Vector3 fallEndPosition = targetGroundPosition;
        timer = 0f;

        while (timer < boss.TauntFallDuration)
        {
            if (enemy.IsDead) yield break;
            if (enemy.IsPlayerDead())
            {
                enemy.ChangeState(StateName.Idle);
                yield break;
            }

            float t = timer / boss.TauntFallDuration;
            enemy.MovePosition(Vector3.Lerp(fallStartPosition, fallEndPosition, t));
            boss.ShowTauntWarning(fallEndPosition);

            timer += Time.deltaTime;
            yield return null;
        }

        enemy.MovePosition(fallEndPosition);
        if (enemy.IsDead) yield break;
        if (enemy.IsPlayerDead())
        {
            enemy.ChangeState(StateName.Idle);
            yield break;
        }

        boss.SetStationaryPosition(fallEndPosition);
        boss.DealTauntImpactDamage(fallEndPosition);
        boss.HideTauntWarning();
        boss.StartPatternCooldown();

        enemy.ChangeState(StateName.Idle);
    }
}
