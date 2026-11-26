using UnityEngine;

// === Script Overview ===
// 담당 기능: 월드 공간의 적 위치를 화면 UI 좌표로 변환해 HP 바를 따라가게 합니다.
// 사용 이유: HP 바를 월드 오브젝트가 아니라 Canvas UI로 관리하면서도 적 머리 위에 붙어 보이게 하기 위해 사용했습니다.
// 핵심 동작: 카메라 좌표 변환 후 RectTransform 위치를 갱신하고, 대상이 사라지면 UI도 숨기거나 정리합니다.
// 연결 구조: Enemy_HPviewer, EnemyHealthBarSpawner, Camera, Canvas
// =======================

public class Enemy_HPPosition : MonoBehaviour
{
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.2f, 0f);
    [SerializeField] private Vector3 screenOffset = Vector3.up * 35f;
    [SerializeField] private GameObject target;
    [SerializeField] private RectTransform uiTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float cameraSearchInterval = 0.5f;

    private Camera mainCamera;
    private float cameraSearchTimer;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (uiTransform == null)
            uiTransform = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    // 동작 메모: 일반 Update가 끝난 뒤 호출됩니다. 카메라 추적이나 대상 바라보기처럼 다른 이동 결과를 따라가는 작업에 사용합니다.
    private void LateUpdate()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        if (mainCamera == null)
        {
            cameraSearchTimer -= Time.deltaTime;
            if (cameraSearchTimer <= 0f)
            {
                mainCamera = Camera.main;
                cameraSearchTimer = Mathf.Max(cameraSearchInterval, 0.1f);
            }

            if (mainCamera == null)
            {
                SetVisible(false);
                return;
            }
        }

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(target.transform.position + worldOffset);
        bool isVisible = screenPosition.z > 0f;
        SetVisible(isVisible);

        if (!isVisible || uiTransform == null)
            return;

        uiTransform.position = screenPosition + screenOffset;
    }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public void Initialize(GameObject followTarget)
    {
        target = followTarget;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetVisible(bool isVisible)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = isVisible ? 1f : 0f;
    }
}
