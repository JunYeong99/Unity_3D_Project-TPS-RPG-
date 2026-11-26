using System;
using UnityEngine;

[DisallowMultipleComponent]
// === Script Overview ===
// 담당 기능: 보스 BigShot 패턴에서 사용하는 대형 미사일과 폭발 처리를 담당합니다.
// 사용 이유: 일반 미사일보다 오래 유지되고 보스 보호 상태와 연결되므로 별도 클래스로 분리했습니다.
// 핵심 동작: 목표 지점으로 이동/낙하한 뒤 폭발 데미지를 발행하고 보스에게 패턴 종료를 알립니다.
// 연결 구조: BossBigShotState, BossMonster, DamageSubject
// =======================

public class MissileBoss : MonoBehaviour, IDamageObserver
{
    private const string BULLET_TAG = "Bullet";
    private const string PLAYER_TAG = "Player";

    [Header("Movement")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private float rotateSpeed = 3f;
    [SerializeField] private float minFlightY = 2f;
    [SerializeField] private Vector3 facingLocalAxis = Vector3.forward;

    [Header("Life Time")]
    [SerializeField] private float lifeTime = 10f;

    [Header("Damage")]
    [SerializeField] private int damage = 10;
    [SerializeField] private bool destroyOnPlayerHit = true;

    [Header("Health")]
    [SerializeField] private int maxHp = 500;
    [SerializeField] private int currentHp;

    public event Action HealthChanged;
    public int MaxHp => maxHp;
    public int CurrentHp => currentHp;

    private Transform target;
    private GameObject source;
    private float lifeTimer;
    private Quaternion launchRotation;
    private bool isFlying;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        currentHp = maxHp;

        if (GetComponent<MissileBossHealthBar>() == null)
            gameObject.AddComponent<MissileBossHealthBar>();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        DamageSubject.PlayerDamage.Register(this);
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        DamageSubject.PlayerDamage.Unregister(this);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (!isFlying) return;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DestroyMissile();
            return;
        }

        if (target == null)
        {
            DestroyMissile();
            return;
        }

        if (IsDeadTarget())
        {
            DestroyMissile();
            return;
        }

        MoveTo(ClampMinFlightY(target.position));
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void InitializeHoming(Transform target, GameObject missileSource)
    {
        this.target = target;
        source = missileSource;
        currentHp = maxHp;
        HealthChanged?.Invoke();
        lifeTimer = Mathf.Max(lifeTime, 0.01f);
        launchRotation = transform.rotation;
        transform.position = ClampMinFlightY(transform.position);
        isFlying = true;

        if (target != null)
            FaceDirection(ClampMinFlightY(target.position) - transform.position, true);
    }

    // 동작 메모: DamageSubject가 보낸 데미지 이벤트를 받습니다. Target이 자기 자신일 때만 실제 피해를 적용합니다.
    public void OnDamageNotified(DamageEventData damageEvent)
    {
        if (!isFlying || damageEvent.Target == null) return;
        if (!IsTargetSelf(damageEvent.Target)) return;

        currentHp -= Mathf.Max(damageEvent.Amount, 0);
        HealthChanged?.Invoke();
        if (currentHp > 0) return;

        currentHp = 0;
        DestroyMissile();
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    private void MoveTo(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude <= 0.04f)
        {
            DestroyMissile();
            return;
        }

        Vector3 moveDirection = direction.normalized;
        FaceDirection(moveDirection, false);
        transform.position += moveDirection * (speed * Time.deltaTime);
        transform.position = ClampMinFlightY(transform.position);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private Vector3 ClampMinFlightY(Vector3 position)
    {
        position.y = Mathf.Max(position.y, minFlightY);
        return position;
    }

    // 동작 메모: 대상 방향을 바라보도록 회전 값을 계산하고 적용합니다.
    private void FaceDirection(Vector3 direction, bool instant)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f) return;

        Quaternion targetRotation = GetRotationFacingDirection(direction.normalized);
        transform.rotation = instant
            ? targetRotation
            : Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Quaternion GetRotationFacingDirection(Vector3 direction)
    {
        Vector3 localAxis = facingLocalAxis.sqrMagnitude > 0.0001f
            ? facingLocalAxis.normalized
            : Vector3.forward;
        Vector3 defaultForward = Vector3.ProjectOnPlane(launchRotation * localAxis, Vector3.up);

        if (defaultForward.sqrMagnitude <= 0.0001f)
            return Quaternion.LookRotation(direction, Vector3.up);

        return Quaternion.FromToRotation(defaultForward.normalized, direction) * launchRotation;
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null) return;
        HandleHit(collision.collider);
    }

    // 동작 메모: Trigger나 Collision에서 들어온 이벤트를 공통 처리로 모아 중복을 줄입니다.
    private void HandleHit(Collider other)
    {
        if (!isFlying || other == null) return;
        if (HasTagInParent(other.transform, BULLET_TAG)) return;
        if (other.GetComponentInParent<PlayerBullet>() != null) return;

        if (!HasTagInParent(other.transform, PLAYER_TAG)) return;
        if (IsDeadPlayer(other))
        {
            if (destroyOnPlayerHit)
                DestroyMissile();

            return;
        }

        Vector3 hitNormal = other.transform.position - transform.position;
        if (hitNormal.sqrMagnitude <= 0.0001f)
            hitNormal = -transform.forward;

        DamageSubject.EnemyDamage.Notify(
            new DamageEventData(other.transform, source != null ? source : gameObject, damage, transform.position, hitNormal.normalized));

        if (destroyOnPlayerHit)
            DestroyMissile();
    }

    // 동작 메모: 더 이상 필요하지 않은 런타임 오브젝트나 연출용 오브젝트를 제거합니다.
    private void DestroyMissile()
    {
        if (!isFlying) return;

        isFlying = false;
        Destroy(gameObject);
    }

    // 동작 메모: 추적 대상 Player가 사망하면 큰 미사일도 공격을 중단합니다.
    private bool IsDeadTarget()
    {
        if (target == null) return false;

        Player targetPlayer = target.GetComponent<Player>();
        if (targetPlayer == null)
            targetPlayer = target.GetComponentInParent<Player>();

        return targetPlayer != null && (targetPlayer.IsDead || targetPlayer.status.hp <= 0);
    }

    // 동작 메모: 이미 사망한 Player에게는 투사체 데미지 이벤트를 보내지 않습니다.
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

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsTargetSelf(Transform target)
    {
        while (target != null)
        {
            if (target == transform)
                return true;

            target = target.parent;
        }

        return false;
    }
}
