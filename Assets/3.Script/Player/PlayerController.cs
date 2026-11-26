using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 입력, 상태 전환, 이동, 조준점 계산, 총알 발사를 총괄합니다.
// 사용 이유: 이동/공격/재장전/수류탄/피격 로직을 상태 머신으로 분리하기 위해 중심 컨트롤러로 작성했습니다.
// 핵심 동작: PlayerState를 Dictionary로 등록하고 ChangeState, Move, TryFire, ReloadAmmo를 제공합니다.
// 연결 구조: PlayerState 계열, PlayerBulletPool, Camera, Animator, GameInputState
// =======================

public class PlayerController : MonoBehaviour
{
    // Animator 파라미터 이름을 매 프레임 문자열로 찾지 않도록 Hash로 캐싱합니다.
    private static readonly int MOVE_X = Animator.StringToHash("MoveX");
    private static readonly int MOVE_Z = Animator.StringToHash("MoveZ");

    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerState[] states;

    [Header("Weapon")]
    [SerializeField] private PlayerBullet bulletPrefab;
    [SerializeField] private PlayerBulletPool bulletPool;
    [SerializeField] private int bulletPoolSize = 20;
    [SerializeField] private bool expandBulletPoolWhenEmpty = true;
    [SerializeField] private ParticleSystem muzzleEffectPrefab;
    [SerializeField] private float fireDelay = 0.3f;
    [SerializeField] private float bulletMaxDistance = 200f;

    [Header("Animation Time")]
    [SerializeField] private float attackDuration = 0.55f;
    [SerializeField] private float reloadDuration = 1.2f;
    [SerializeField] private float dodgeDuration = 0.35f;
    [SerializeField] private float damagedDuration = 0.8f;
    [SerializeField] private float getUpDuration = 0.8f;
    [SerializeField] private string moveAnimationStateName = "Move Blend Tree";
    [SerializeField] private float animationCrossFadeTime = 0.18f;

    // 상태 이름으로 상태 객체를 바로 찾기 위해 Dictionary를 사용합니다.
    // 새 행동을 추가해도 상태 클래스만 늘리면 컨트롤러의 조건문이 커지지 않습니다.
    private readonly Dictionary<PlayerState.StateName, PlayerState> stateMap =
        new Dictionary<PlayerState.StateName, PlayerState>();

    private PlayerState currentState;
    private float fireTimer;
    private Vector3 aimWorldPosition;

    public Player Player => player;
    public CharacterController CharacterController => characterController;
    public Vector3 AimWorldPosition => aimWorldPosition;
    public float AttackDuration => attackDuration;
    public float ReloadDuration => reloadDuration;
    public float DodgeDuration => dodgeDuration;
    public float DamagedDuration => damagedDuration;
    public float GetUpDuration => getUpDuration;
    public float AnimationCrossFadeTime => Mathf.Max(animationCrossFadeTime, 0.12f);

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (player == null) player = GetComponent<Player>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (mainCamera == null) mainCamera = Camera.main;

        // States 오브젝트가 비활성화되어 있어도 자동으로 찾습니다.
        if (states == null || states.Length == 0)
            states = GetComponentsInChildren<PlayerState>(true);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        foreach (PlayerState state in states)
        {
            if (state == null || stateMap.ContainsKey(state.Name)) continue;

            state.Initialize(this);
            stateMap.Add(state.Name, state);
        }

        // 마우스 포인터가 화면 밖으로 나가 조준이 끊기지 않도록 전투 중에는 커서를 잠급니다.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 게임 시작 직후 첫 발이 바로 나가도록 발사 쿨타임을 채워둡니다.
        fireTimer = fireDelay;

        SetupBulletPool();
        ChangeState(PlayerState.StateName.Move);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        fireTimer += Time.deltaTime;
        UpdateAimPointByScreenCenter();

        if (currentState != null)
            currentState.StateUpdate();
    }

    // 동작 메모: 현재 상태에서 다른 상태로 전환하고 Enter/Exit 흐름을 맞춥니다.
    public void ChangeState(PlayerState.StateName stateName)
    {
        if (!stateMap.TryGetValue(stateName, out PlayerState nextState)) return;

        if (currentState != null)
            currentState.StateExit();

        currentState = nextState;
        currentState.gameObject.SetActive(true);
        currentState.StateEnter();
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public Vector2 GetMoveInput()
    {
        if (GameInputState.IsGameplayBlocked)
            return Vector2.zero;

        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    public void Move(Vector2 input, float speed, bool faceCameraForward)
    {
        if (input.sqrMagnitude <= 0.01f) return;

        // 카메라 기준 이동을 위해 카메라의 forward/right를 XZ 평면으로 투영합니다.
        Vector3 cameraForward = mainCamera.transform.forward;
        Vector3 cameraRight = mainCamera.transform.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection = (cameraForward * input.y + cameraRight * input.x).normalized;
        characterController.Move(moveDirection * (speed * Time.deltaTime));

        Vector3 lookDirection = faceCameraForward ? cameraForward : moveDirection;
        if (lookDirection.sqrMagnitude <= 0.01f) return;

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public Vector3 GetCameraForward()
    {
        if (mainCamera == null) return transform.forward;
        return mainCamera.transform.forward.normalized;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public Vector3 GetPlayerForwardOnPlane()
    {
        Vector3 direction = transform.forward;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f)
            direction = Vector3.forward;

        return direction.normalized;
    }

    // 동작 메모: 캐릭터나 투사체의 위치를 갱신합니다. 이동 방향과 속도 계산이 이 흐름에 들어갑니다.
    public void MoveByWorldDirection(Vector3 direction, float distance)
    {
        if (direction.sqrMagnitude <= 0.01f || characterController == null) return;
        characterController.Move(direction.normalized * distance);
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    public void UpdateMoveBlend(Vector2 input, float blendScale)
    {
        player.animator.SetFloat(MOVE_X, input.x * blendScale, 0.08f, Time.deltaTime);
        player.animator.SetFloat(MOVE_Z, input.y * blendScale, 0.08f, Time.deltaTime);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void PlayMoveAnimation()
    {
        if (player.animator == null || string.IsNullOrEmpty(moveAnimationStateName)) return;

        int stateHash = Animator.StringToHash(moveAnimationStateName);
        if (!player.animator.HasState(0, stateHash)) return;

        player.animator.CrossFade(stateHash, AnimationCrossFadeTime, 0);
    }

    // 동작 메모: 대상 방향을 바라보도록 회전 값을 계산하고 적용합니다.
    public void FaceAimPoint()
    {
        if (player == null) return;

        Vector3 lookDirection = aimWorldPosition - transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude <= 0.01f) return;

        transform.rotation = Quaternion.LookRotation(lookDirection.normalized);
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    public bool TryFire()
    {
        if (GameInputState.IsGameplayBlocked) return false;
        if (fireTimer < fireDelay) return false;
        if (player.status.currentAmmo <= 0) return false;
        if (bulletPrefab == null || bulletPool == null || player.firePoint == null) return false;

        Vector3 direction = (aimWorldPosition - player.firePoint.position).normalized;
        // 총알은 매번 생성하지 않고 풀에서 꺼내 사용해 연속 사격 중 메모리 할당을 줄입니다.
        PlayerBullet bullet = bulletPool.GetBullet(player.firePoint.position, Quaternion.LookRotation(direction));
        if (bullet == null) return false;

        fireTimer = 0f;
        player.status.currentAmmo--;
        player.NotifyStatusChanged();

        if (muzzleEffectPrefab != null)
        {
            ParticleSystem muzzleEffect = Instantiate(muzzleEffectPrefab, player.firePoint.position, player.firePoint.rotation);
            ParticleSystem.MainModule main = muzzleEffect.main;
            Destroy(muzzleEffect.gameObject, main.duration + main.startLifetime.constantMax);
        }

        bullet.Initialize(direction);

        return true;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetupBulletPool()
    {
        if (bulletPrefab == null) return;

        if (bulletPool == null)
            bulletPool = GetComponent<PlayerBulletPool>();

        if (bulletPool == null)
            bulletPool = gameObject.AddComponent<PlayerBulletPool>();

        bulletPool.Initialize(bulletPrefab, bulletPoolSize, expandBulletPoolWhenEmpty);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void ReloadAmmo()
    {
        player.status.currentAmmo = player.status.maxAmmo;
        player.NotifyStatusChanged();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void EnterDamagedState()
    {
        if (player.IsDead || player.IsInvincible) return;
        ChangeState(PlayerState.StateName.Damaged);
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateAimPointByScreenCenter()
    {
        if (mainCamera == null) return;

        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, bulletMaxDistance))
            aimWorldPosition = hit.point;
        else
            aimWorldPosition = ray.origin + ray.direction * bulletMaxDistance;

        UpdateOptionalWorldAimPoint();
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateOptionalWorldAimPoint()
    {
        // PlayerCanvas 안의 UI Aim Point는 RectTransform입니다.
        // UI 조준점은 화면 중앙에 고정되어야 하므로 월드 좌표로 이동시키지 않습니다.
        if (player.aimPoint == null || player.aimPoint is RectTransform) return;

        // 씬에 별도 월드 aimPoint 오브젝트를 만든 경우에만 위치를 갱신합니다.
        player.aimPoint.position = aimWorldPosition;
    }
}
