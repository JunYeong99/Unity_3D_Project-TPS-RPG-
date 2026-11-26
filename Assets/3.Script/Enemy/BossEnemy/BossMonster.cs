using System;
using UnityEngine;
using UnityEngine.Serialization;

// === Script Overview ===
// 담당 기능: 보스의 HP, 상태 패턴, 피격 가능 여부, 미사일/낙하 공격, 보스 UI 이벤트를 관리합니다.
// 사용 이유: 일반 적보다 복잡한 패턴과 보스룸 조건을 독립적으로 다루기 위해 별도 보스 컨트롤러로 작성했습니다.
// 핵심 동작: AttackSelect, Shot, BigShot, Taunt 상태를 전환하고 BossStateChanged/HealthChanged 이벤트를 발행합니다.
// 연결 구조: Boss 상태 클래스, Missile, MissileBoss, BossHealthUI, BossMonsterSpawner
// =======================

public class BossMonster : Enemy
{
    private static readonly int SHOT = Animator.StringToHash("Shot");
    private static readonly int BIG_SHOT = Animator.StringToHash("BigShot");
    private static readonly int TAUNT = Animator.StringToHash("Taunt");

    [SerializeField] private bool playerInBossRoom;

    [Header("Animation")]
    [SerializeField] private Transform animatedModelRoot;

    [Header("Pattern")]
    [SerializeField] private float patternCooldown = 2f;
    [SerializeField] private bool useRandomPattern;

    [Header("Shot")]
    [FormerlySerializedAs("shotMissilePrefab")]
    [SerializeField] private Missile missilePrefab;
    [FormerlySerializedAs("shotMissileSpawnPoints")]
    [SerializeField] private Transform[] missileSpawnPoints;
    [SerializeField] private float shotInterval = 2f;
    [SerializeField] private float shotStateEndDelay = 0.5f;

    [Header("Big Shot")]
    [FormerlySerializedAs("bigShotMissilePrefab")]
    [SerializeField] private MissileBoss missileBossPrefab;
    [FormerlySerializedAs("bigShotMissileSpawnPoint")]
    [SerializeField] private Transform missileBossSpawnPoint;
    [SerializeField] private float bigShotStateEndDelay = 1f;

    [Header("Taunt")]
    [SerializeField] private GameObject tauntWarningPrefab;
    [SerializeField] private float tauntHoverHeight = 7f;
    [SerializeField] private float tauntTrackDuration = 8f;
    [SerializeField] private float tauntFallDuration = 2f;
    [SerializeField] private float tauntFollowSpeed = 6f;
    [SerializeField] private float tauntRiseSpeed = 30f;
    [SerializeField] private float tauntWarningRadius = 2.5f;
    [SerializeField] private int tauntImpactDamage = 30;
    [SerializeField] private LayerMask playerHitMask = ~0;

    private int nextPatternIndex;
    private float nextPatternTime;
    private BossTauntWarningView tauntWarningView;
    private bool isBigShotShieldActive;
    private bool isPatternActive;
    private EnemyState.StateName activePattern;
    private Rigidbody rigid;
    private bool initialRigidbodyKinematic;

    public event Action BossStateChanged;
    public override EnemyType Type => EnemyType.Boss;
    public bool PlayerInBossRoom => playerInBossRoom;
    public float ShotInterval => Mathf.Max(shotInterval, 0.1f);
    public float ShotStateEndDelay => Mathf.Max(shotStateEndDelay, 0f);
    public float BigShotStateEndDelay => Mathf.Max(bigShotStateEndDelay, 0f);
    public float TauntHoverHeight => tauntHoverHeight;
    public float TauntTrackDuration => Mathf.Max(tauntTrackDuration, 0.1f);
    public float TauntFallDuration => Mathf.Max(tauntFallDuration, 0.1f);
    public float TauntFollowSpeed => Mathf.Max(tauntFollowSpeed, 0.1f);
    public float TauntRiseSpeed => tauntRiseSpeed > 0f ? tauntRiseSpeed : TauntFollowSpeed * 5f;
    public bool IsBigShotShieldActive => isBigShotShieldActive;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    protected override void Awake()
    {
        UseModelChildAnimator();
        base.Awake();

        rigid = GetComponent<Rigidbody>();
        if (rigid != null)
            initialRigidbodyKinematic = rigid.isKinematic;
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    protected override void Update()
    {
        base.Update();
    }

    // 동작 메모: 일반 Update가 끝난 뒤 호출됩니다. 카메라 추적이나 대상 바라보기처럼 다른 이동 결과를 따라가는 작업에 사용합니다.
    private void LateUpdate()
    {
        if (IsDead || IsPlayerDead())
        {
            return;
        }
        
        FacePlayer();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public override bool ShouldAttackPlayer()
    {
        return playerInBossRoom && !IsPlayerDead() && CanStartPattern();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool CanStartPattern()
    {
        return !IsDead && !IsPlayerDead() && !isPatternActive && playerInBossRoom && Time.time >= nextPatternTime && Player != null;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetBossRoomActive(bool isActive)
    {
        if (playerInBossRoom == isActive)
        {
            if (playerInBossRoom)
                FacePlayer();

            return;
        }

        playerInBossRoom = isActive;

        if (playerInBossRoom)
            FacePlayer();

        if (!playerInBossRoom && !IsDead)
            ChangeState(EnemyState.StateName.Idle);

        NotifyBossStateChanged();
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    public override void SpawnAt(Transform spawnPoint)
    {
        if (spawnPoint != null)
        {
            spawnPosition = spawnPoint.position;
            MovePosition(spawnPosition);
        }

        currentHp = maxHp;
        IsDead = false;
        isBigShotShieldActive = false;
        isPatternActive = false;
        if (rigid != null)
        {
            rigid.isKinematic = initialRigidbodyKinematic;
        }

        gameObject.SetActive(true);
        NotifyHealthChanged();
        NotifyBossStateChanged();
        ChangeState(EnemyState.StateName.Idle);
        FacePlayer();
    }

    // 동작 메모: 대상 방향을 바라보도록 회전 값을 계산하고 적용합니다.
    public void FacePlayer()
    {
        if (Player == null) return;

        Vector3 lookVec = Player.position - transform.position;
        lookVec.y = 0f;

        if (lookVec.sqrMagnitude <= 0.01f) return;

        transform.LookAt(Player.position + lookVec);

        Vector3 eulerAngles = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, eulerAngles.y, 0f);
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetStationaryPosition(Vector3 position)
    {
        spawnPosition = position;
    }

    // 동작 메모: 현재 설정에 맞는 다음 선택지를 결정해 호출자에게 반환합니다.
    public EnemyState.StateName SelectNextPattern()
    {
        if (useRandomPattern)
        {
            int randomIndex = UnityEngine.Random.Range(0, 3);
            return GetPatternByIndex(randomIndex);
        }

        EnemyState.StateName pattern = GetPatternByIndex(nextPatternIndex);
        nextPatternIndex = (nextPatternIndex + 1) % 3;
        return pattern;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void StartPatternCooldown()
    {
        nextPatternTime = Time.time + Mathf.Max(patternCooldown, 0f);
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    public bool TryBeginPattern(EnemyState.StateName pattern)
    {
        if (IsDead || IsPlayerDead() || isPatternActive) return false;

        activePattern = pattern;
        isPatternActive = true;
        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void EndPattern(EnemyState.StateName pattern)
    {
        if (!isPatternActive || activePattern != pattern) return;

        isPatternActive = false;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetPatternTrigger(int triggerHash)
    {
        if (animator == null) return;

        ResetPatternTrigger(SHOT);
        ResetPatternTrigger(BIG_SHOT);
        ResetPatternTrigger(TAUNT);

        if (HasAnimatorParameter(triggerHash, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(triggerHash);
    }

    // 동작 메모: 데미지를 실제 HP 감소로 반영합니다. 사망 조건과 상태 전환도 이곳에서 함께 처리합니다.
    public override void TakeDamage(int damage)
    {
        if (!CanTakeDamage() || IsDead) return;

        currentHp -= Mathf.Max(damage, 0);
        if (currentHp > 0)
        {
            NotifyHealthChanged();
            return;
        }

        currentHp = 0;
        IsDead = true;
        NotifyHealthChanged();
        NotifyBossStateChanged();
        
        isPatternActive = false;
        isBigShotShieldActive = false;

        ChangeState(EnemyState.StateName.Dead);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected override bool CanTakeDamage()
    {
        return playerInBossRoom && !isBigShotShieldActive;
    }

    // 동작 메모: Trigger나 Collision에서 들어온 이벤트를 공통 처리로 모아 중복을 줄입니다.
    protected override void HandleTrigger(Collider other)
    {
        CachePlayerFromCollider(other);
    }

    // 동작 메모: Trigger나 Collision에서 들어온 이벤트를 공통 처리로 모아 중복을 줄입니다.
    protected override void HandleCollision(Collision collision)
    {
        if (collision == null) return;
        CachePlayerFromCollider(collision.collider);
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    protected override void OnTriggerEnter(Collider other)
    {
        if (!playerInBossRoom) return;
        base.OnTriggerEnter(other);
    }

    // 동작 메모: Trigger Collider가 겹쳐 있는 동안 호출됩니다. 범위 안에 머무는 동안 계속 필요한 판정을 처리합니다.
    protected override void OnTriggerStay(Collider other)
    {
        if (!playerInBossRoom) return;
        base.OnTriggerStay(other);
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    protected override void OnCollisionEnter(Collision collision)
    {
        if (!playerInBossRoom) return;
        base.OnCollisionEnter(collision);
    }

    // 동작 메모: 물리 충돌이 유지되는 동안 호출됩니다. 접촉 중 계속 필요한 공격/상태 판정을 처리합니다.
    protected override void OnCollisionStay(Collision collision)
    {
        if (!playerInBossRoom) return;
        base.OnCollisionStay(collision);
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    public void SpawnShotMissile(int spawnPointIndex)
    {
        if (IsPlayerDead()) return;
        if (missilePrefab == null || missileSpawnPoints == null) return;
        if (spawnPointIndex < 0 || spawnPointIndex >= missileSpawnPoints.Length) return;

        Transform spawnPoint = missileSpawnPoints[spawnPointIndex];
        if (spawnPoint == null) return;

        Missile missile = Instantiate(missilePrefab, spawnPoint.position, spawnPoint.rotation);
        missile.InitializeFixed(GetPlayerGroundPosition(), gameObject);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public int ShotSpawnPointCount()
    {
        return missileSpawnPoints == null ? 0 : missileSpawnPoints.Length;
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    public MissileBoss SpawnBigShotMissile()
    {
        if (IsPlayerDead()) return null;
        if (missileBossPrefab == null || missileBossSpawnPoint == null) return null;

        MissileBoss missile = Instantiate(
            missileBossPrefab,
            missileBossSpawnPoint.position,
            missileBossSpawnPoint.rotation);
        missile.InitializeHoming(Player, gameObject);
        return missile;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetBigShotShieldActive(bool isActive)
    {
        bool next = isActive && !IsDead;
        if (isBigShotShieldActive == next) return;

        isBigShotShieldActive = next;
        NotifyBossStateChanged();
    }

    // 동작 메모: 반복 검색 비용을 줄이기 위해 필요한 참조나 파라미터 정보를 미리 저장합니다.
    private void CachePlayerFromCollider(Collider other)
    {
        if (other == null) return;

        Transform taggedPlayer = GetTaggedParent(other.transform, "Player");
        if (taggedPlayer != null)
            SetPlayer(taggedPlayer);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public Vector3 GetPlayerGroundPosition()
    {
        if (Player == null)
            return transform.position;

        Vector3 position = Player.position;
        position.y = 0f;
        return position;
    }

    // 동작 메모: UI나 경고 오브젝트를 화면에 표시하고 필요한 표시 값을 갱신합니다.
    public void ShowTauntWarning(Vector3 groundPosition)
    {
        if (tauntWarningView == null)
            tauntWarningView = new BossTauntWarningView(tauntWarningPrefab);

        tauntWarningView.Show(groundPosition, tauntWarningRadius);
    }

    // 동작 메모: UI나 경고 오브젝트를 숨기거나 제거해 화면 상태를 정리합니다.
    public void HideTauntWarning()
    {
        tauntWarningView?.Hide();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void DealTauntImpactDamage(Vector3 impactPosition)
    {
        if (IsPlayerDead()) return;

        Collider[] hits = Physics.OverlapSphere(impactPosition, tauntWarningRadius, playerHitMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];
            if (hit == null || !HasTagInParent(hit.transform, "Player")) continue;

            Vector3 hitNormal = hit.transform.position - impactPosition;
            if (hitNormal.sqrMagnitude <= 0.0001f)
                hitNormal = Vector3.up;

            DamageSubject.EnemyDamage.Notify(
                new DamageEventData(hit.transform, gameObject, tauntImpactDamage, impactPosition, hitNormal.normalized));
            return;
        }
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private EnemyState.StateName GetPatternByIndex(int index)
    {
        switch (index)
        {
            case 0:
                return EnemyState.StateName.Shot;
            case 1:
                return EnemyState.StateName.BigShot;
            default:
                return EnemyState.StateName.Taunt;
        }
    }

    // 동작 메모: 오브젝트가 파괴될 때 호출됩니다. 직접 만든 런타임 리소스나 남은 참조를 정리합니다.
    private void OnDestroy()
    {
        tauntWarningView?.Dispose();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void NotifyBossStateChanged()
    {
        BossStateChanged?.Invoke();
    }

    // 동작 메모: 아이템이나 기능 사용을 처리하고 성공 여부에 따라 후속 상태를 갱신합니다.
    private void UseModelChildAnimator()
    {
        Animator rootAnimator = GetComponent<Animator>();
        if (rootAnimator == null || rootAnimator.transform != transform)
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);

            return;
        }

        Animator modelAnimator = FindChildAnimator();
        if (modelAnimator == null)
        {
            Transform animatorHost = FindAnimatorHost();
            if (animatorHost != null)
                modelAnimator = animatorHost.gameObject.AddComponent<Animator>();
        }

        if (modelAnimator == null || modelAnimator == rootAnimator)
            return;

        CopyAnimatorSettings(rootAnimator, modelAnimator);
        rootAnimator.enabled = false;
        animator = modelAnimator;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private Animator FindChildAnimator()
    {
        Animator[] animators = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            Animator targetAnimator = animators[i];
            if (targetAnimator != null && targetAnimator.transform != transform)
                return targetAnimator;
        }

        return null;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private Transform FindAnimatorHost()
    {
        if (animatedModelRoot != null && animatedModelRoot != transform)
            return animatedModelRoot;

        SkinnedMeshRenderer[] skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skinnedRenderers.Length; i++)
        {
            Transform rendererTransform = skinnedRenderers[i].transform;
            if (!IsUtilityChild(rendererTransform))
                return rendererTransform;
        }

        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            Transform rendererTransform = meshRenderers[i].transform;
            if (!IsUtilityChild(rendererTransform))
                return rendererTransform;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (!IsUtilityChild(child))
                return child;
        }

        return null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsUtilityChild(Transform target)
    {
        if (target == null || target == transform)
            return true;

        Transform rootChild = target;
        while (rootChild.parent != null && rootChild.parent != transform)
            rootChild = rootChild.parent;

        string childName = rootChild.name;
        return childName == "States" ||
               childName.Contains("SpawnPoint") ||
               childName.Contains("SpawnPoints");
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void CopyAnimatorSettings(Animator source, Animator target)
    {
        target.runtimeAnimatorController = source.runtimeAnimatorController;
        target.avatar = source.avatar;
        target.applyRootMotion = false;
        target.updateMode = source.updateMode;
        target.cullingMode = source.cullingMode;
        target.enabled = true;
    }

    // 동작 메모: 캐시나 트리거, 임시 값을 초기 상태로 되돌립니다.
    private void ResetPatternTrigger(int triggerHash)
    {
        if (HasAnimatorParameter(triggerHash, AnimatorControllerParameterType.Trigger))
            animator.ResetTrigger(triggerHash);
    }
}
