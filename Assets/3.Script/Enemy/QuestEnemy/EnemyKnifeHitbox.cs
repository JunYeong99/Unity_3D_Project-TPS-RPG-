using UnityEngine;

// === Script Overview ===
// 담당 기능: 근접 적의 칼 공격 범위가 플레이어에게 닿았는지 판정합니다.
// 사용 이유: 애니메이션 공격 타이밍과 데미지 판정을 분리해 필요한 순간에만 Hitbox를 켜기 위해 사용했습니다.
// 핵심 동작: Trigger에 들어온 Player를 확인하고 DamageSubject.PlayerDamage로 피해 이벤트를 발행합니다.
// 연결 구조: EnemyAttackState, QuestMonster, DamageSubject
// =======================

public class EnemyKnifeHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private Enemy owner;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (owner == null)
            owner = GetComponentInParent<Enemy>();
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        if (owner != null && (owner.IsDead || owner.IsPlayerDead())) return;
        if (other == null || !HasTagInParent(other.transform, "Player")) return;
        if (IsDeadPlayer(other)) return;

        Vector3 hitPoint = other.ClosestPoint(transform.position);
        Vector3 hitNormal = other.transform.position - transform.position;
        if (hitNormal.sqrMagnitude <= 0.0001f)
            hitNormal = transform.forward;

        DamageSubject.EnemyDamage.Notify(
            new DamageEventData(other.transform, gameObject, damage, hitPoint, hitNormal.normalized));
    }

    // 동작 메모: 이미 사망한 Player에게는 공격 판정 이벤트를 보내지 않습니다.
    private bool IsDeadPlayer(Collider other)
    {
        Player targetPlayer = other.GetComponentInParent<Player>();
        return targetPlayer != null && (targetPlayer.IsDead || targetPlayer.status.hp <= 0);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasTagInParent(Transform target, string tagName)
    {
        while (target != null)
        {
            if (target.gameObject.tag == tagName)
                return true;

            target = target.parent;
        }

        return false;
    }
}
