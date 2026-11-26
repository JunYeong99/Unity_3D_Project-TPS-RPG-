using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 총알의 이동, 충돌, 데미지 발행, 풀 반환을 담당합니다.
// 사용 이유: 총알 로직을 PlayerController에서 분리해 발사체 생명주기와 충돌 처리를 독립시켰습니다.
// 핵심 동작: Initialize로 방향을 받고 이동하다가 충돌/거리 초과 시 DamageSubject에 알린 뒤 비활성화됩니다.
// 연결 구조: PlayerController, PlayerBulletPool, DamageSubject
// =======================

public class PlayerBullet : MonoBehaviour
{
    private const string WALL_TAG = "Wall";
    private const string ENEMY_TAG = "Enemy";

    [Header("Bullet")]
    [SerializeField] private float speed = 40f;
    [SerializeField] private float lifeTime = 5f;
    [SerializeField] private int damage = 1;

    [Header("Effect")]
    [SerializeField] private ParticleSystem hitEffectPrefab;

    private Rigidbody rigid;
    private Collider[] colliders;
    private PlayerBulletPool pool;
    private float lifeTimer;
    private bool isFlying;
    private Vector3 previousPosition;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        rigid = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();

        if (rigid != null)
        {
            rigid.isKinematic = true;
            rigid.useGravity = false;
            rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        foreach (Collider bulletCollider in colliders)
            bulletCollider.isTrigger = true;
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (!isFlying) return;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            ReturnToPool();
            return;
        }

    }

    // 동작 메모: 물리 프레임마다 호출됩니다. Rigidbody 이동이나 물리 기반 위치 갱신처럼 고정 시간 간격이 필요한 작업을 처리합니다.
    private void FixedUpdate()
    {
        if (!isFlying) return;

        previousPosition = transform.position;
        Vector3 nextPosition = transform.position + transform.forward * (speed * Time.fixedDeltaTime);

        if (rigid != null)
            rigid.MovePosition(nextPosition);
        else
            transform.position = nextPosition;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetPool(PlayerBulletPool bulletPool)
    {
        pool = bulletPool;
    }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public void Initialize(Vector3 direction)
    {
        isFlying = true;
        lifeTimer = lifeTime;
        transform.forward = direction.normalized;
        previousPosition = transform.position;

        if (rigid != null)
        {
            if (!rigid.isKinematic)
            {
                rigid.linearVelocity = Vector3.zero;
                rigid.angularVelocity = Vector3.zero;
            }

            rigid.isKinematic = true;
            rigid.useGravity = false;
            rigid.detectCollisions = true;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Stop()
    {
        isFlying = false;

        if (rigid == null) return;

        previousPosition = transform.position;

        if (!rigid.isKinematic)
        {
            rigid.linearVelocity = Vector3.zero;
            rigid.angularVelocity = Vector3.zero;
        }

        rigid.isKinematic = true;
        rigid.useGravity = false;
        rigid.detectCollisions = false;
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        if (!isFlying || !IsReturnTarget(other)) return;

        Vector3 hitPoint = GetSurfacePoint(other);
        Vector3 hitNormal = GetSurfaceNormal(hitPoint);
        Hit(other, hitPoint, hitNormal);
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    private void OnCollisionEnter(Collision collision)
    {
        if (!isFlying || !IsReturnTarget(collision.collider)) return;

        ContactPoint contact = collision.GetContact(0);
        Hit(collision.collider, contact.point, contact.normal);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsReturnTarget(Collider other)
    {
        if (other == null) return false;

        return HasTagInParent(other, WALL_TAG)
            || HasTagInParent(other, ENEMY_TAG)
            || other.GetComponentInParent<Missile>() != null
            || other.GetComponentInParent<MissileBoss>() != null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasTagInParent(Collider other, string tagName)
    {
        if (other == null) return false;

        Transform target = other.transform;
        while (target != null)
        {
            string targetTag = target.gameObject.tag;
            if (targetTag == tagName)
                return true;

            target = target.parent;
        }

        return false;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Vector3 GetSurfacePoint(Collider other)
    {
        if (other == null) return transform.position;

        Vector3 hitPoint = other.ClosestPoint(previousPosition);
        if ((hitPoint - previousPosition).sqrMagnitude <= 0.0001f)
            hitPoint = other.ClosestPoint(transform.position);

        return hitPoint;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Vector3 GetSurfaceNormal(Vector3 hitPoint)
    {
        Vector3 hitNormal = previousPosition - hitPoint;
        if (hitNormal.sqrMagnitude <= 0.0001f)
            hitNormal = -transform.forward;

        return hitNormal.normalized;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Hit(Collider other, Vector3 hitPoint, Vector3 hitNormal)
    {
        bool hitDamageTarget = TryGetDamageTarget(other, out Transform damageTarget);

        if (hitDamageTarget)
        {
            DamageSubject.PlayerDamage.Notify(
                new DamageEventData(damageTarget, gameObject, damage, hitPoint, hitNormal));
        }

        if (hitEffectPrefab != null && hitDamageTarget)
        {
            ParticleSystem hitEffect = Instantiate(
                hitEffectPrefab,
                hitPoint + hitNormal * 0.01f,
                Quaternion.LookRotation(hitNormal));
            Destroy(hitEffect.gameObject, hitEffect.main.duration);
        }

        ReturnToPool();
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private bool TryGetDamageTarget(Collider other, out Transform damageTarget)
    {
        damageTarget = null;
        if (other == null) return false;

        MissileBoss missileBoss = other.GetComponentInParent<MissileBoss>();
        if (missileBoss != null)
        {
            damageTarget = other.transform;
            return true;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            damageTarget = other.transform;
            return true;
        }

        return false;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void ReturnToPool()
    {
        if (!isFlying) return;

        if (pool != null)
            pool.ReturnBullet(this);
        else
        {
            Stop();
            gameObject.SetActive(false);
        }
    }
}
