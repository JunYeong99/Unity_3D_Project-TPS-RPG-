using UnityEngine;

[DisallowMultipleComponent]
// === Script Overview ===
// 담당 기능: 보스가 발사하는 일반 미사일의 이동, 충돌, 데미지 처리를 담당합니다.
// 사용 이유: 패턴 상태는 발사 타이밍만 결정하고, 투사체 자체의 생명주기는 미사일이 책임지도록 분리했습니다.
// 핵심 동작: 방향으로 이동하다가 충돌하거나 수명이 끝나면 DamageSubject로 피해를 알리고 제거됩니다.
// 연결 구조: BossShotState, BossMonster, DamageSubject
// =======================

public class Missile : MonoBehaviour
{
    private const string BULLET_TAG = "Bullet";
    private const string PLAYER_TAG = "Player";
    private const string WALL_TAG = "Wall";

    [Header("Movement")]
    [SerializeField] private float speed = 8f;
    [SerializeField] private float rotateSpeed = 8f;
    [SerializeField] private Vector3 facingLocalAxis = Vector3.forward;
    [SerializeField] private float bezierArcHeight = 3f;
    [SerializeField] private float minBezierDuration = 0.4f;

    [Header("Life Time")]
    [SerializeField] private float lifeTime = 10f;

    [Header("Damage")]
    [SerializeField] private int damage = 10;
    [SerializeField] private bool destroyOnPlayerHit = true;

    private GameObject source;
    private Vector3 startPosition;
    private Vector3 controlPoint;
    private Vector3 endPosition;
    private float lifeTimer;
    private float bezierTimer;
    private float bezierDuration;
    private Quaternion launchRotation;
    private bool isFlying;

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

        MoveAlongBezier();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void InitializeFixed(Vector3 targetPosition, GameObject missileSource)
    {
        source = missileSource;
        endPosition = targetPosition;
        endPosition.y = 0f;
        lifeTimer = Mathf.Max(lifeTime, 0.01f);
        launchRotation = transform.rotation;
        isFlying = true;
        StartBezierPath();
        FaceDirection(endPosition - transform.position, true);
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    private void MoveAlongBezier()
    {
        bezierTimer += Time.deltaTime;
        float t = Mathf.Clamp01(bezierTimer / bezierDuration);
        Vector3 nextPosition = EvaluateQuadraticBezier(t);
        MoveTo(nextPosition);

        if (t >= 1f)
            DestroyMissile();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void StartBezierPath()
    {
        startPosition = transform.position;
        controlPoint = (startPosition + endPosition) * 0.5f + Vector3.up * bezierArcHeight;

        float distance = Vector3.Distance(startPosition, endPosition);
        bezierDuration = Mathf.Max(distance / Mathf.Max(speed, 0.01f), minBezierDuration);
        bezierTimer = 0f;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private Vector3 EvaluateQuadraticBezier(float t)
    {
        float oneMinusT = 1f - t;
        return oneMinusT * oneMinusT * startPosition
            + 2f * oneMinusT * t * controlPoint
            + t * t * endPosition;
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    private void MoveTo(Vector3 nextPosition)
    {
        Vector3 direction = nextPosition - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            FaceDirection(direction, false);

        transform.position = nextPosition;
    }

    // 동작 메모: 대상 방향을 바라보도록 회전 값을 계산하고 적용합니다.
    private void FaceDirection(Vector3 direction, bool instant)
    {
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
        Vector3 defaultForward = launchRotation * localAxis;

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

        if (HasTagInParent(other.transform, PLAYER_TAG))
        {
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

            return;
        }

        if (HasTagInParent(other.transform, WALL_TAG))
            DestroyMissile();
    }

    // 동작 메모: 더 이상 필요하지 않은 런타임 오브젝트나 연출용 오브젝트를 제거합니다.
    private void DestroyMissile()
    {
        if (!isFlying) return;

        isFlying = false;
            Destroy(gameObject);
    }

    // 동작 메모: Player가 이미 사망한 뒤에는 투사체 데미지 이벤트를 보내지 않습니다.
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
