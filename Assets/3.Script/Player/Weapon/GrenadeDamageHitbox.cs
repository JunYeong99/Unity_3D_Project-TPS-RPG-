using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 수류탄 폭발 범위 안의 대상에게 데미지를 전달합니다.
// 사용 이유: 폭발 시점과 피해 판정을 투사체 이동 로직과 분리하기 위해 사용했습니다.
// 핵심 동작: Overlap/Trigger로 범위 내 대상을 찾고 DamageSubject로 피해 이벤트를 보냅니다.
// 연결 구조: GrenadeProjectile, DamageSubject, Enemy
// =======================

public class GrenadeDamageHitbox : MonoBehaviour
{
    private const string GRENADE_TAG = "Grenade";

    [SerializeField] private int damage = 100;
    [SerializeField] private LayerMask targetMask = ~0;
    [SerializeField] private bool damageOnlyOncePerTarget = true;

    private readonly HashSet<Transform> damagedTargets = new HashSet<Transform>();
    private Collider[] hitboxColliders;
    private Rigidbody rigid;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        CacheComponents();
        EnsurePhysicsCallbacks();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        damagedTargets.Clear();
        CacheComponents();
        EnsurePhysicsCallbacks();
        DamageCurrentOverlaps();
        StartCoroutine(DamageCurrentOverlapsNextFixedUpdate());
    }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public void Initialize(int hitDamage)
    {
        damage = Mathf.Max(hitDamage, 0);
        damagedTargets.Clear();
        DamageCurrentOverlaps();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator DamageCurrentOverlapsNextFixedUpdate()
    {
        yield return new WaitForFixedUpdate();
        DamageCurrentOverlaps();
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        TryDamage(other, GetHitPoint(other), GetHitNormal(other));
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null || collision.collider == null) return;

        ContactPoint contact = collision.contactCount > 0
            ? collision.GetContact(0)
            : default;
        Vector3 hitPoint = collision.contactCount > 0
            ? contact.point
            : GetHitPoint(collision.collider);
        Vector3 hitNormal = collision.contactCount > 0
            ? contact.normal
            : GetHitNormal(collision.collider);

        TryDamage(collision.collider, hitPoint, hitNormal);
    }

    // 동작 메모: 반복 검색 비용을 줄이기 위해 필요한 참조나 파라미터 정보를 미리 저장합니다.
    private void CacheComponents()
    {
        Collider[] allColliders = GetComponentsInChildren<Collider>();
        List<Collider> grenadeTaggedColliders = new List<Collider>();

        foreach (Collider candidate in allColliders)
        {
            if (candidate == null) continue;
            if (GetTaggedParent(candidate.transform, GRENADE_TAG) != null)
                grenadeTaggedColliders.Add(candidate);
        }

        hitboxColliders = grenadeTaggedColliders.Count > 0
            ? grenadeTaggedColliders.ToArray()
            : allColliders;
        rigid = GetComponent<Rigidbody>();
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private void EnsurePhysicsCallbacks()
    {
        if (rigid == null)
            rigid = gameObject.AddComponent<Rigidbody>();

        rigid.isKinematic = true;
        rigid.useGravity = false;
        rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (hitboxColliders == null) return;

        foreach (Collider hitboxCollider in hitboxColliders)
        {
            if (hitboxCollider == null) continue;
            hitboxCollider.isTrigger = true;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void DamageCurrentOverlaps()
    {
        if (hitboxColliders == null) return;

        foreach (Collider hitboxCollider in hitboxColliders)
        {
            if (hitboxCollider == null || !hitboxCollider.enabled) continue;

            Bounds bounds = hitboxCollider.bounds;
            Collider[] overlaps = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                hitboxCollider.transform.rotation,
                targetMask,
                QueryTriggerInteraction.Collide);

            foreach (Collider other in overlaps)
            {
                if (other == null || IsOwnCollider(other)) continue;
                TryDamage(other, GetHitPoint(other), GetHitNormal(other));
            }
        }
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private void TryDamage(Collider other, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (other == null || IsOwnCollider(other)) return;

        if (!TryGetDamageTarget(other, out Transform damageTarget))
            return;

        if (damageOnlyOncePerTarget && damagedTargets.Contains(damageTarget))
            return;

        damagedTargets.Add(damageTarget);
        DamageSubject.PlayerDamage.Notify(
            new DamageEventData(damageTarget, gameObject, damage, hitPoint, hitNormal));
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private bool TryGetDamageTarget(Collider other, out Transform damageTarget)
    {
        damageTarget = null;
        if (other == null) return false;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            damageTarget = enemy.transform;
            return true;
        }

        return false;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsOwnCollider(Collider other)
    {
        return other.transform == transform || other.transform.IsChildOf(transform);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Vector3 GetHitPoint(Collider other)
    {
        return other == null ? transform.position : other.ClosestPoint(transform.position);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Vector3 GetHitNormal(Collider other)
    {
        if (other == null) return transform.forward;

        Vector3 normal = other.transform.position - transform.position;
        if (normal.sqrMagnitude <= 0.0001f)
            normal = transform.forward;

        return normal.normalized;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Transform GetTaggedParent(Transform target, string tagName)
    {
        while (target != null)
        {
            if (target.gameObject.tag == tagName)
                return target;

            target = target.parent;
        }

        return null;
    }
}
