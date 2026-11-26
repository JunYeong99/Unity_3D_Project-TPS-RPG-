using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적과 보스 상태가 공통으로 따르는 상태 클래스 기반입니다.
// 사용 이유: 대기, 추격, 공격, 복귀, 사망 같은 행동을 조건문 덩어리 대신 독립 클래스로 분리하기 위해 사용했습니다.
// 핵심 동작: Initialize로 소유 Enemy를 받고 StateEnter/StateUpdate/StateExit 생명주기를 제공합니다.
// 연결 구조: Enemy, BossMonster, Enemy 상태 클래스, Boss 상태 클래스
// =======================

public abstract class EnemyState : MonoBehaviour
{
    public enum StateName
    {
        Idle,
        Chase,
        Attack,
        Shot,
        BigShot,
        Taunt,
        Return,
        Dead,
    }

    protected Enemy enemy;
    protected Animator animator;

    public abstract StateName Name { get; }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public virtual void Initialize(Enemy owner)
    {
        enemy = owner;
        animator = enemy.Animator;
        gameObject.SetActive(false);
    }

    public abstract void StateEnter();
    public abstract void StateUpdate();
    public abstract void StateExit();
}
