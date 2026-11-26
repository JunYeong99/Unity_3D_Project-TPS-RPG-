using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: BigShot 대형 미사일(MissileBoss) 위에 월드 공간 체력바를 표시합니다.
// 사용 이유: 플레이어가 보호 상태를 풀기 위해 미사일을 파괴해야 한다는 것을 체력바로 알려주기 위해 사용했습니다.
// 핵심 동작: 월드 공간 Canvas를 만들어 미사일을 따라다니고 카메라를 바라보며, 미사일 피해에 맞춰 줄어듭니다. 미사일이 사라지면 함께 제거됩니다.
// 연결 구조: MissileBoss(HealthChanged), Camera
// =======================

[DisallowMultipleComponent]
public class MissileBossHealthBar : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private Vector2 barWorldSize = new Vector2(1.6f, 0.2f);
    [SerializeField] private float pixelsPerUnit = 100f;

    [Header("Style")]
    [SerializeField] private Color backgroundColor = new Color(0.14f, 0.03f, 0.03f, 0.9f);
    [SerializeField] private Color fillColor = new Color(0.92f, 0.14f, 0.16f, 1f);

    private MissileBoss missile;
    private Transform barRoot;
    private RectTransform fillRect;
    private Camera targetCamera;

    private void Awake()
    {
        missile = GetComponent<MissileBoss>();
        CreateBar();
    }

    private void OnEnable()
    {
        if (missile != null)
            missile.HealthChanged += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (missile != null)
            missile.HealthChanged -= Refresh;
    }

    // 체력바는 미사일의 자식이 아니라 독립 오브젝트라 미사일 스케일/회전의 영향을 받지 않습니다.
    private void OnDestroy()
    {
        if (barRoot != null)
            Destroy(barRoot.gameObject);
    }

    private void LateUpdate()
    {
        if (barRoot == null) return;

        barRoot.position = transform.position + worldOffset;

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera != null)
            barRoot.rotation = targetCamera.transform.rotation;
    }

    private void Refresh()
    {
        if (missile == null || fillRect == null) return;

        float ratio = Mathf.Clamp01((float)missile.CurrentHp / Mathf.Max(missile.MaxHp, 1));
        fillRect.anchorMax = new Vector2(ratio, 1f);
    }

    private void CreateBar()
    {
        GameObject root = new GameObject(gameObject.name + "_HP", typeof(RectTransform), typeof(Canvas));
        barRoot = root.transform;

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        float units = Mathf.Max(pixelsPerUnit, 1f);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = barWorldSize * units;
        rootRect.localScale = Vector3.one / units;

        Image background = CreateImage("Background", barRoot, backgroundColor);
        Stretch(background.rectTransform);

        Image fill = CreateImage("Fill", barRoot, fillColor);
        fillRect = fill.rectTransform;
        Stretch(fillRect);
    }

    private static Image CreateImage(string imageName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(imageName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
