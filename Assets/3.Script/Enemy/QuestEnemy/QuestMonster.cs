using UnityEngine;

// === Script Overview ===
// 담당 기능: 퀘스트 목표로 처치 수가 집계되는 일반 몬스터입니다.
// 사용 이유: 모든 Enemy가 퀘스트 대상은 아니므로 퀘스트용 식별자와 알림 처리를 분리하기 위해 사용했습니다.
// 핵심 동작: 사망 시 QuestKillNotifier에 자신을 전달해 진행 중 퀘스트 조건을 갱신합니다.
// 연결 구조: Enemy, QuestKillNotifier, QuestManager
// =======================

public class QuestMonster : Enemy
{
    [SerializeField] private bool playerInQuestRoom;

    public override EnemyType Type => EnemyType.Quest;
    public bool PlayerInQuestRoom => playerInQuestRoom;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    protected override void Awake()
    {
        base.Awake();
        EnsureHealthBarSpawner();
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetQuestRoomActive(bool isActive)
    {
        playerInQuestRoom = isActive;

        if (!playerInQuestRoom && !IsDead)
            ChangeState(EnemyState.StateName.Return);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected override bool CanTakeDamage()
    {
        return playerInQuestRoom;
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    protected override void OnTriggerEnter(Collider other)
    {
        if (!playerInQuestRoom) return;
        base.OnTriggerEnter(other);
    }

    // 동작 메모: Trigger Collider가 겹쳐 있는 동안 호출됩니다. 범위 안에 머무는 동안 계속 필요한 판정을 처리합니다.
    protected override void OnTriggerStay(Collider other)
    {
        if (!playerInQuestRoom) return;
        base.OnTriggerStay(other);
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    protected override void OnCollisionEnter(Collision collision)
    {
        if (!playerInQuestRoom) return;
        base.OnCollisionEnter(collision);
    }

    // 동작 메모: 물리 충돌이 유지되는 동안 호출됩니다. 접촉 중 계속 필요한 공격/상태 판정을 처리합니다.
    protected override void OnCollisionStay(Collision collision)
    {
        if (!playerInQuestRoom) return;
        base.OnCollisionStay(collision);
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private void EnsureHealthBarSpawner()
    {
        if (GetComponent<EnemyHealthBarSpawner>() == null)
            gameObject.AddComponent<EnemyHealthBarSpawner>();
    }
}
