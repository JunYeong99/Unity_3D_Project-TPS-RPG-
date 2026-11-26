using UnityEngine;

// === Script Overview ===
// 담당 기능: 수류탄 장착, 조준, 투척 흐름을 담당합니다.
// 사용 이유: 총기 공격과 다른 조준/투척 타이밍을 갖기 때문에 별도 상태로 분리했습니다.
// 핵심 동작: 투척 준비 오브젝트를 표시하고 목표 지점으로 GrenadeProjectile을 발사합니다.
// 연결 구조: PlayerController, GrenadeProjectile, GrenadeDamageHitbox
// =======================

public class PlayerGrenadeState : PlayerState
{
    private static readonly int THROW = Animator.StringToHash("Throw");
    private static readonly int DODGE = Animator.StringToHash("Dodge");

    [Header("Grenade")]
    [SerializeField] private GrenadeProjectile grenadePrefab;
    [SerializeField] private float throwSpeed = 12f;
    [SerializeField] private float upwardPower = 3f;
    [SerializeField] private float throwAnimationDuration = 0.55f;

    [Header("Movement While Holding")]
    [SerializeField] private float dodgeDistance = 3f;

    [Header("Trajectory")]
    [SerializeField] private LineRenderer trajectoryLine;
    [SerializeField] private Material trajectoryMaterial;
    [SerializeField] private Color trajectoryColor = new Color(0.55f, 0.85f, 1f, 1f);
    [SerializeField] private int trajectoryPointCount = 30;
    [SerializeField] private float trajectoryTimeStep = 0.08f;
    [SerializeField] private float trajectoryLineWidth = 0.04f;

    private GrenadeProjectile heldGrenade;
    private bool isThrowing;
    private float throwTimer;

    private bool isDodging;
    private float dodgeTimer;
    private float dodgeDuration;
    private Vector3 dodgeDirection;
    private Material runtimeTrajectoryMaterial;

    public override StateName Name => StateName.Grenade;

    // 동작 메모: 상태에 처음 들어올 때 호출됩니다. 타이머, 애니메이션, 플래그처럼 이 상태에서 필요한 값을 초기화합니다.
    public override void StateEnter()
    {
        player.IsHoldingGrenade = true;
        isThrowing = false;
        isDodging = false;
        throwTimer = 0f;

        EnsureTrajectoryLine();
        SetWeaponActive(false);
        SpawnHeldGrenade();
        SetTrajectoryVisible(true);
    }

    // 동작 메모: 해당 상태가 유지되는 동안 매 프레임 호출됩니다. 상태별 입력, 이동, 전환 조건을 판단합니다.
    public override void StateUpdate()
    {
        if (player.IsDead)
        {
            controller.ChangeState(StateName.Dead);
            return;
        }

        if (isThrowing)
        {
            UpdateThrowing();
            return;
        }

        // 조작키 UI 등으로 입력이 막혀 있는 동안에는 수류탄 입력(던지기/회피/취소)을 받지 않습니다.
        if (GameInputState.IsGameplayBlocked)
        {
            controller.UpdateMoveBlend(Vector2.zero, 1f);
            return;
        }

        UpdateHeldGrenadeTransform();
        DrawTrajectory();

        if (isDodging)
            UpdateDodge();
        else
            UpdateMovementInput();

        if (Input.GetMouseButtonDown(0))
        {
            ThrowGrenade();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Q))
            controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 다른 상태로 넘어가기 직전에 호출됩니다. 상태에서 켰던 플래그, UI, 코루틴, 임시 오브젝트를 정리합니다.
    public override void StateExit()
    {
        player.IsHoldingGrenade = false;
        isThrowing = false;
        isDodging = false;
        SetTrajectoryVisible(false);
        SetWeaponActive(true);

        if (heldGrenade != null && heldGrenade.IsHeld)
            Destroy(heldGrenade.gameObject);

        gameObject.SetActive(false);
    }

    // 동작 메모: 오브젝트가 파괴될 때 호출됩니다. 직접 만든 런타임 리소스나 남은 참조를 정리합니다.
    private void OnDestroy()
    {
        if (runtimeTrajectoryMaterial == null) return;

        Destroy(runtimeTrajectoryMaterial);
        runtimeTrajectoryMaterial = null;
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateMovementInput()
    {
        Vector2 input = controller.GetMoveInput();
        bool isRunning = Input.GetKey(KeyCode.LeftShift);
        float speed = isRunning ? player.status.runSpeed : player.status.walkSpeed;

        controller.Move(input, speed, false);
        controller.UpdateMoveBlend(input, isRunning ? 2f : 1f);

        if (Input.GetKeyDown(KeyCode.Space))
            StartDodge();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void StartDodge()
    {
        isDodging = true;
        dodgeTimer = 0f;
        dodgeDuration = Mathf.Max(controller.DodgeDuration, 0.01f);
        dodgeDirection = controller.GetPlayerForwardOnPlane();

        if (dodgeDirection.sqrMagnitude > 0.01f)
            controller.transform.rotation = Quaternion.LookRotation(dodgeDirection);

        controller.UpdateMoveBlend(Vector2.zero, 1f);
        animator.ResetTrigger(DODGE);
        animator.SetTrigger(DODGE);
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateDodge()
    {
        dodgeTimer += Time.deltaTime;

        float moveAmount = dodgeDistance / dodgeDuration * Time.deltaTime;
        controller.MoveByWorldDirection(dodgeDirection, moveAmount);
        controller.UpdateMoveBlend(Vector2.zero, 1f);

        if (dodgeTimer >= dodgeDuration)
            isDodging = false;
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateThrowing()
    {
        controller.UpdateMoveBlend(Vector2.zero, 1f);

        throwTimer -= Time.deltaTime;
        if (throwTimer > 0f) return;

        controller.ChangeState(StateName.Move);
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    private void SpawnHeldGrenade()
    {
        if (grenadePrefab == null || player.grenadePoint == null) return;

        heldGrenade = Instantiate(grenadePrefab, player.grenadePoint.position, player.grenadePoint.rotation);
        heldGrenade.transform.SetParent(player.grenadePoint);
        heldGrenade.transform.localPosition = Vector3.zero;
        heldGrenade.transform.localRotation = Quaternion.identity;
        heldGrenade.SetHeld(true);
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateHeldGrenadeTransform()
    {
        if (heldGrenade == null || player.grenadePoint == null) return;

        heldGrenade.transform.position = player.grenadePoint.position;
        heldGrenade.transform.rotation = player.grenadePoint.rotation;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void ThrowGrenade()
    {
        if (heldGrenade == null || player.grenadePoint == null) return;

        isThrowing = true;
        isDodging = false;
        throwTimer = throwAnimationDuration;
        SetTrajectoryVisible(false);
        controller.FaceAimPoint();
        animator.ResetTrigger(THROW);
        animator.SetTrigger(THROW);

        Vector3 velocity = GetThrowVelocity();
        heldGrenade.transform.position = player.grenadePoint.position;
        heldGrenade.transform.SetParent(null);
        heldGrenade.Throw(velocity);
        heldGrenade.IgnoreCollisionsWith(player.GetComponentsInChildren<Collider>());
        heldGrenade = null;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Vector3 GetThrowVelocity()
    {
        Vector3 direction = controller.GetCameraForward();
        return direction * throwSpeed + Vector3.up * upwardPower;
    }

    // 동작 메모: 시각적으로 보여줄 선, 궤적, 표시 요소를 현재 값 기준으로 다시 그립니다.
    private void DrawTrajectory()
    {
        if (trajectoryLine == null || player.grenadePoint == null) return;

        Vector3 startPosition = player.grenadePoint.position;
        Vector3 velocity = GetThrowVelocity();
        trajectoryLine.positionCount = trajectoryPointCount;

        for (int i = 0; i < trajectoryPointCount; i++)
        {
            float time = i * trajectoryTimeStep;
            Vector3 point = startPosition + velocity * time + 0.5f * Physics.gravity * time * time;
            trajectoryLine.SetPosition(i, point);
        }
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetTrajectoryVisible(bool visible)
    {
        if (trajectoryLine == null) return;

        trajectoryLine.enabled = visible;
        if (!visible) trajectoryLine.positionCount = 0;
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private void EnsureTrajectoryLine()
    {
        if (trajectoryLine == null)
        {
            GameObject lineObject = new GameObject("GrenadeTrajectoryLine");
            lineObject.transform.SetParent(transform);
            trajectoryLine = lineObject.AddComponent<LineRenderer>();
        }

        trajectoryLine.useWorldSpace = true;
        trajectoryLine.alignment = LineAlignment.View;
        trajectoryLine.widthMultiplier = trajectoryLineWidth;
        trajectoryLine.startWidth = trajectoryLineWidth;
        trajectoryLine.endWidth = trajectoryLineWidth;
        trajectoryLine.startColor = trajectoryColor;
        trajectoryLine.endColor = trajectoryColor;
        trajectoryLine.numCapVertices = 6;
        trajectoryLine.sortingOrder = 100;
        trajectoryLine.positionCount = 0;
        trajectoryLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trajectoryLine.receiveShadows = false;

        trajectoryLine.sharedMaterial = trajectoryMaterial != null
            ? trajectoryMaterial
            : GetOrCreateTrajectoryMaterial();
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Material GetOrCreateTrajectoryMaterial()
    {
        if (runtimeTrajectoryMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) return null;

            runtimeTrajectoryMaterial = new Material(shader);
        }

        runtimeTrajectoryMaterial.color = trajectoryColor;
        runtimeTrajectoryMaterial.renderQueue = 3000;
        return runtimeTrajectoryMaterial;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetWeaponActive(bool active)
    {
        if (player.equippedWeapon != null)
            player.equippedWeapon.SetActive(active);
    }
}
