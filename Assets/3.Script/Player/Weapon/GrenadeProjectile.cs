using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 수류탄 투사체의 포물선 이동, 착탄, 폭발 연출을 담당합니다.
// 사용 이유: 투척 궤적과 폭발 판정을 PlayerGrenadeState에서 분리해 재사용 가능하게 만들기 위해 사용했습니다.
// 핵심 동작: 목표 지점까지 이동한 뒤 폭발 이펙트와 GrenadeDamageHitbox를 실행합니다.
// 연결 구조: PlayerGrenadeState, GrenadeDamageHitbox
// =======================

public class GrenadeProjectile : MonoBehaviour
{
    private const string ENEMY_TAG = "Enemy";

    [Header("Explosion")]
    [SerializeField] private float explosionDelay = 3f;
    [SerializeField] private int explosionDamage = 100;
    [SerializeField] private ParticleSystem explosionEffectPrefab;

    [Header("Bounce")]
    [SerializeField] private float bounceDamping = 0.65f;
    [SerializeField] private int maxBounceCount = 3;
    [SerializeField] private float minimumBounceSpeed = 1.2f;
    [SerializeField] private float rollingVelocityMultiplier = 0.45f;
    [SerializeField] private float rollingLinearDamping = 2.5f;
    [SerializeField] private float rollingAngularDamping = 3.5f;
    [SerializeField] private float stopSpeed = 0.2f;

    private Rigidbody rigid;
    private Collider[] colliders;
    private bool hasExploded;
    private bool isHeld = true;
    private bool isRolling;
    private int bounceCount;
    private float defaultLinearDamping;
    private float defaultAngularDamping;
    private Vector3 previousVelocity;

    public bool IsHeld => isHeld;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        rigid = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();

        if (rigid != null)
        {
            defaultLinearDamping = rigid.linearDamping;
            defaultAngularDamping = rigid.angularDamping;
            rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    // 동작 메모: 물리 프레임마다 호출됩니다. Rigidbody 이동이나 물리 기반 위치 갱신처럼 고정 시간 간격이 필요한 작업을 처리합니다.
    private void FixedUpdate()
    {
        if (rigid == null || isHeld || hasExploded) return;

        previousVelocity = rigid.linearVelocity;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetHeld(bool held)
    {
        isHeld = held;

        if (rigid != null)
        {
            if (held)
            {
                // Stop movement before disabling physics.
                // Unity warns if velocity is changed while the Rigidbody is already kinematic.
                if (!rigid.isKinematic)
                {
                    rigid.linearVelocity = Vector3.zero;
                    rigid.angularVelocity = Vector3.zero;
                }

                rigid.isKinematic = true;
                rigid.useGravity = false;
            }
            else
            {
                // Enable Rigidbody physics again when the grenade is thrown.
                rigid.isKinematic = false;
                rigid.useGravity = true;
                rigid.linearVelocity = Vector3.zero;
                rigid.angularVelocity = Vector3.zero;
            }

            rigid.linearDamping = defaultLinearDamping;
            rigid.angularDamping = defaultAngularDamping;
        }

        foreach (Collider grenadeCollider in colliders)
            grenadeCollider.enabled = !held;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Throw(Vector3 velocity)
    {
        SetHeld(false);
        isRolling = false;
        bounceCount = 0;
        previousVelocity = velocity;

        if (rigid != null)
        {
            rigid.linearDamping = defaultLinearDamping;
            rigid.angularDamping = defaultAngularDamping;
            rigid.linearVelocity = velocity;
            rigid.angularVelocity = Random.insideUnitSphere * 8f;
        }

        StartCoroutine(ExplodeAfterDelay());
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void IgnoreCollisionsWith(Collider[] ownerColliders)
    {
        if (ownerColliders == null || colliders == null) return;

        foreach (Collider grenadeCollider in colliders)
        {
            if (grenadeCollider == null) continue;

            foreach (Collider ownerCollider in ownerColliders)
            {
                if (ownerCollider == null || ownerCollider == grenadeCollider) continue;
                Physics.IgnoreCollision(grenadeCollider, ownerCollider, true);
            }
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator ExplodeAfterDelay()
    {
        yield return new WaitForSeconds(explosionDelay);
        Explode(null);
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    private void OnCollisionEnter(Collision collision)
    {
        if (hasExploded || isHeld) return;

        if (collision.gameObject.tag == ENEMY_TAG)
        {
            Explode(collision.GetContact(0).point);
            return;
        }

        ReduceBounce(collision);
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        if (hasExploded || isHeld) return;

        if (other.gameObject.tag != ENEMY_TAG) return;

        Explode(transform.position);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void ReduceBounce(Collision collision)
    {
        if (rigid == null) return;

        ContactPoint contact = collision.GetContact(0);
        Vector3 incomingVelocity = previousVelocity;
        if (incomingVelocity.sqrMagnitude <= 0.01f)
            incomingVelocity = rigid.linearVelocity;

        if (isRolling || bounceCount >= maxBounceCount || incomingVelocity.magnitude <= minimumBounceSpeed)
        {
            StartRolling(incomingVelocity, contact.normal);
            return;
        }

        bounceCount++;

        Vector3 reflectedVelocity = Vector3.Reflect(incomingVelocity, contact.normal);
        rigid.linearVelocity = reflectedVelocity * bounceDamping;
        rigid.angularVelocity *= bounceDamping;

        if (rigid.linearVelocity.magnitude <= stopSpeed)
        {
            rigid.linearVelocity = Vector3.zero;
            rigid.angularVelocity = Vector3.zero;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void StartRolling(Vector3 incomingVelocity, Vector3 surfaceNormal)
    {
        isRolling = true;

        Vector3 rollVelocity = Vector3.ProjectOnPlane(incomingVelocity, surfaceNormal) * rollingVelocityMultiplier;
        rigid.linearVelocity = rollVelocity;
        rigid.angularVelocity *= rollingVelocityMultiplier;
        rigid.linearDamping = rollingLinearDamping;
        rigid.angularDamping = rollingAngularDamping;

        if (rigid.linearVelocity.magnitude <= stopSpeed)
        {
            rigid.linearVelocity = Vector3.zero;
            rigid.angularVelocity = Vector3.zero;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Explode(Vector3? explosionPoint)
    {
        if (hasExploded) return;
        hasExploded = true;

        if (explosionEffectPrefab != null)
        {
            Vector3 position = explosionPoint ?? transform.position;
            ParticleSystem effect = Instantiate(explosionEffectPrefab, position, Quaternion.identity);
            ConfigureExplosionDamage(effect);
            Destroy(effect.gameObject, effect.main.duration);
        }

        Destroy(gameObject);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void ConfigureExplosionDamage(ParticleSystem effect)
    {
        if (effect == null) return;

        GrenadeDamageHitbox damageHitbox = effect.GetComponentInChildren<GrenadeDamageHitbox>();
        if (damageHitbox == null)
            damageHitbox = effect.gameObject.AddComponent<GrenadeDamageHitbox>();

        damageHitbox.Initialize(explosionDamage);
    }
}
