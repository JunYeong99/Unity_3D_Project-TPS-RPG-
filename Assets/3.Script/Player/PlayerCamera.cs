using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어를 따라가는 카메라 위치와 회전을 제어합니다.
// 사용 이유: 쿼터뷰 전투에서 플레이어 기준 시야를 안정적으로 유지하기 위해 별도 카메라 스크립트로 사용했습니다.
// 핵심 동작: 타겟 위치를 따라가고 입력/설정에 맞춰 카메라 방향을 갱신합니다.
// 연결 구조: PlayerController, Camera
// =======================

public class PlayerCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 250f;
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 60f;

    private float yaw;
    private float pitch;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        FindPlayerIfMissing();

        Vector3 startRotation = transform.eulerAngles;
        yaw = startRotation.y;
        pitch = NormalizeAngle(startRotation.x);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 동작 메모: 일반 Update가 끝난 뒤 호출됩니다. 카메라 추적이나 대상 바라보기처럼 다른 이동 결과를 따라가는 작업에 사용합니다.
    private void LateUpdate()
    {
        if (player == null)
        {
            FindPlayerIfMissing();
            if (player == null) return;
        }

        // CameraTarget object follows the player's upper body position.
        transform.position = player.position + targetOffset;

        // Cinemachine reads this object's rotation and places the camera around it.
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private void FindPlayerIfMissing()
    {
        if (player != null) return;

        Player playerComponent = FindFirstObjectByType<Player>();
        if (playerComponent != null)
        {
            player = playerComponent.transform;
            return;
        }

        Debug.LogWarning("PlayerCamera needs a Player reference. Assign the Player object to the Player field.");
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private float NormalizeAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }
}
