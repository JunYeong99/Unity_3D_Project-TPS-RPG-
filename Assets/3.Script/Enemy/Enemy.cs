using System;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 일반 적의 HP, 상태 전환, 이동, 감지, 피격, 사망 처리를 담당하는 베이스 클래스입니다.
// 사용 이유: QuestMonster와 다른 적들이 공통 전투 규칙을 공유하도록 중복 코드를 줄이기 위해 사용했습니다.
// 핵심 동작: EnemyState를 등록하고 Idle/Chase/Attack/Return/Dead 흐름과 DamageSubject 피격 처리를 연결합니다.
// 연결 구조: EnemyState 계열, QuestMonster, DamageSubject, QuestKillNotifier, EnemyHealthBarSpawner
// =======================

public abstract class Enemy : MonoBehaviour, IDamageObserver
{
    public enum EnemyType
    {
        Quest,
        Boss,
    }

    private static readonly int SPEED = Animator.StringToHash("Speed");

    [Header("References")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected CharacterController characterController;
    [SerializeField] protected EnemyState[] states;
    [SerializeField] protected Transform player;

    [Header("Status")]
    [SerializeField] protected int maxHp = 3;
    [SerializeField] protected int currentHp;
    [SerializeField] protected float moveSpeed = 2.2f;
    [SerializeField] protected float detectDistance = 8f;
    [SerializeField] protected float attackDistance = 1.1f;
    [SerializeField] protected float attackDuration = 0.8f;
    [SerializeField] protected float deadAnimationDuration = 2f;

    [Header("Debug")]
    [SerializeField] private string currentStateName;
    private readonly Dictionary<EnemyState.StateName, EnemyState> stateMap =
        new Dictionary<EnemyState.StateName, EnemyState>();
    private readonly Dictionary<int, AnimatorControllerParameterType> animatorParameterTypes =
        new Dictionary<int, AnimatorControllerParameterType>();

    protected EnemyState currentState;
    protected Vector3 spawnPosition;
    protected Quaternion spawnRotation;
    private RuntimeAnimatorController cachedAnimatorController;
    private Player cachedPlayer;
    private bool animatorParametersCached;

    public event Action HealthChanged;
    public Animator Animator => animator;
    public Transform Player => player;
    public Vector3 SpawnPosition => spawnPosition;
    public float MoveSpeed => moveSpeed;
    public float DetectDistance => detectDistance;
    public float AttackDistance => attackDistance;
    public float AttackDuration => attackDuration;
    public float DeadAnimationDuration => deadAnimationDuration;
    public int MaxHp => maxHp;
    public int CurrentHp => currentHp;
    public bool IsDead { get; protected set; }
    public abstract EnemyType Type { get; }

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    protected virtual void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (states == null || states.Length == 0)
            states = GetComponentsInChildren<EnemyState>(true);

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        currentHp = maxHp;
        CacheAnimatorParameters();
        FindPlayerIfNeeded();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    protected virtual void OnEnable()
    {
        DamageSubject.PlayerDamage.Register(this);
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    protected virtual void OnDisable()
    {
        DamageSubject.PlayerDamage.Unregister(this);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    protected virtual void Start()
    {
        foreach (EnemyState state in states)
        {
            if (state == null || stateMap.ContainsKey(state.Name)) continue;

            state.Initialize(this);
            stateMap.Add(state.Name, state);
        }

        ChangeState(EnemyState.StateName.Idle);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    protected virtual void Update()
    {
        FindPlayerIfNeeded();
        if (StopCombatIfPlayerDead()) return;

        currentState?.StateUpdate();
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    public virtual void SpawnAt(Transform spawnPoint)
    {
        if (spawnPoint != null)
        {
            spawnPosition = spawnPoint.position;
            spawnRotation = spawnPoint.rotation;
            MovePosition(spawnPosition);
            transform.rotation = spawnRotation;
        }

        currentHp = maxHp;
        IsDead = false;
        gameObject.SetActive(true);
        NotifyHealthChanged();
        ChangeState(EnemyState.StateName.Idle);
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetPlayer(Transform target)
    {
        player = target;
        cachedPlayer = null;
        CachePlayerComponent();
    }

    // 동작 메모: 현재 상태에서 다른 상태로 전환하고 Enter/Exit 흐름을 맞춥니다.
    public void ChangeState(EnemyState.StateName stateName, bool forceRestart = false)
    {
        if (IsDead && stateName != EnemyState.StateName.Dead) return;
        if (!stateMap.TryGetValue(stateName, out EnemyState nextState)) return;
        if (!forceRestart && currentState == nextState) return;

        currentState?.StateExit();
        currentState = nextState;
        currentStateName = currentState.Name.ToString();
        currentState.gameObject.SetActive(true);
        currentState.StateEnter();
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    public virtual void MoveTo(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        float step = moveSpeed * Time.deltaTime;
        if (direction.sqrMagnitude <= step * step)
        {
            MovePosition(targetPosition);
            SetSpeed(0f);
            return;
        }

        Vector3 moveDirection = direction.normalized;

        if (characterController != null)
            characterController.Move(moveDirection * step);
        else
            transform.position += moveDirection * step;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(moveDirection),
            Time.deltaTime * 10f);

        SetSpeed(moveSpeed);
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    public void MovePosition(Vector3 targetPosition)
    {
        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.position = targetPosition;
            characterController.enabled = wasEnabled;
            return;
        }

        transform.position = targetPosition;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetSpeed(float value)
    {
        if (animator == null) return;
        if (!HasAnimatorParameter(SPEED, AnimatorControllerParameterType.Float)) return;

        animator.SetFloat(SPEED, value);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected bool HasAnimatorParameter(int parameterHash, AnimatorControllerParameterType parameterType)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        if (!animatorParametersCached || cachedAnimatorController != animator.runtimeAnimatorController)
            CacheAnimatorParameters();

        return animatorParameterTypes.TryGetValue(parameterHash, out AnimatorControllerParameterType cachedType)
            && cachedType == parameterType;
    }

    // 동작 메모: 반복 검색 비용을 줄이기 위해 필요한 참조나 파라미터 정보를 미리 저장합니다.
    private void CacheAnimatorParameters()
    {
        animatorParameterTypes.Clear();
        cachedAnimatorController = animator != null ? animator.runtimeAnimatorController : null;
        animatorParametersCached = cachedAnimatorController != null;

        if (!animatorParametersCached)
            return;

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            animatorParameterTypes[parameter.nameHash] = parameter.type;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool IsPlayerInRange(float range)
    {
        FindPlayerIfNeeded();
        if (player == null) return false;

        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range;
    }

    // 동작 메모: Player가 사망했는지 확인해 적 AI가 더 이상 추적/공격하지 않도록 합니다.
    public bool IsPlayerDead()
    {
        Player targetPlayer = CachePlayerComponent();
        if (targetPlayer == null) return false;

        return targetPlayer.IsDead || targetPlayer.status.hp <= 0;
    }

    // 동작 메모: Player 사망 시 진행 중인 공격/추적 상태를 끊고 Idle 상태를 유지합니다.
    protected bool StopCombatIfPlayerDead()
    {
        if (IsDead || !IsPlayerDead()) return false;

        SetSpeed(0f);
        if (currentState == null || currentState.Name != EnemyState.StateName.Idle)
            ChangeState(EnemyState.StateName.Idle);

        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public virtual bool ShouldAttackPlayer()
    {
        return !IsPlayerDead() && IsPlayerInRange(attackDistance);
    }

    // 동작 메모: 데미지를 실제 HP 감소로 반영합니다. 사망 조건과 상태 전환도 이곳에서 함께 처리합니다.
    public virtual void TakeDamage(int damage)
    {
        if (!CanTakeDamage() || IsDead) return;

        currentHp -= Mathf.Max(damage, 0);
        if (currentHp <= 0)
        {
            currentHp = 0;
            IsDead = true;
            NotifyHealthChanged();
            QuestKillNotifier.NotifyEnemyKilled(this);
            ChangeState(EnemyState.StateName.Dead);
            return;
        }

        NotifyHealthChanged();
        ChangeState(EnemyState.StateName.Chase);
    }

    // 동작 메모: DamageSubject가 보낸 데미지 이벤트를 받습니다. Target이 자기 자신일 때만 실제 피해를 적용합니다.
    public virtual void OnDamageNotified(DamageEventData damageEvent)
    {
        if (damageEvent.Target == null) return;
        if (!IsTargetSelf(damageEvent.Target)) return;

        TakeDamage(damageEvent.Amount);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected virtual bool CanTakeDamage()
    {
        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected void NotifyHealthChanged()
    {
        HealthChanged?.Invoke();
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    protected virtual void OnTriggerEnter(Collider other)
    {
        HandleTrigger(other);
    }

    // 동작 메모: Trigger Collider가 겹쳐 있는 동안 호출됩니다. 범위 안에 머무는 동안 계속 필요한 판정을 처리합니다.
    protected virtual void OnTriggerStay(Collider other)
    {
        HandleTrigger(other);
    }

    // 동작 메모: Trigger나 Collision에서 들어온 이벤트를 공통 처리로 모아 중복을 줄입니다.
    protected virtual void HandleTrigger(Collider other)
    {
        if (other == null) return;

        if (HasTagInParent(other.transform, "Player") && !IsDead)
        {
            SetPlayer(GetTaggedParent(other.transform, "Player"));
            if (IsPlayerDead()) return;

            ChangeState(EnemyState.StateName.Attack);
            return;
        }
    }

    // 동작 메모: 물리 충돌이 처음 발생했을 때 호출됩니다. 충돌 지점, 충돌 방향, 피격 처리를 계산합니다.
    protected virtual void OnCollisionEnter(Collision collision)
    {
        HandleCollision(collision);
    }

    // 동작 메모: 물리 충돌이 유지되는 동안 호출됩니다. 접촉 중 계속 필요한 공격/상태 판정을 처리합니다.
    protected virtual void OnCollisionStay(Collision collision)
    {
        HandleCollision(collision);
    }

    // 동작 메모: Trigger나 Collision에서 들어온 이벤트를 공통 처리로 모아 중복을 줄입니다.
    protected virtual void HandleCollision(Collision collision)
    {
        if (collision == null || !HasTagInParent(collision.transform, "Player") || IsDead) return;

        SetPlayer(GetTaggedParent(collision.transform, "Player"));
        if (IsPlayerDead()) return;

        ChangeState(EnemyState.StateName.Attack);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected bool HasTagInParent(Transform target, string tagName)
    {
        return GetTaggedParent(target, tagName) != null;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    protected Transform GetTaggedParent(Transform target, string tagName)
    {
        while (target != null)
        {
            if (target.gameObject.tag == tagName)
                return target;

            target = target.parent;
        }

        return null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    protected bool IsTargetSelf(Transform target)
    {
        while (target != null)
        {
            if (target == transform)
                return true;

            target = target.parent;
        }

        return false;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private void FindPlayerIfNeeded()
    {
        if (player != null) return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            SetPlayer(playerObject.transform);
    }

    // 동작 메모: Transform 참조에서 Player 컴포넌트를 찾아 캐시해 매 프레임 GetComponent 비용을 줄입니다.
    private Player CachePlayerComponent()
    {
        if (cachedPlayer != null) return cachedPlayer;
        if (player == null) return null;

        cachedPlayer = player.GetComponent<Player>();
        if (cachedPlayer == null)
            cachedPlayer = player.GetComponentInParent<Player>();

        return cachedPlayer;
    }
}
