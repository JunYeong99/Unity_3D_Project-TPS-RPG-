using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 씬 안의 적에게 HP 바 UI를 자동으로 생성하고 연결합니다.
// 사용 이유: 적 프리팹마다 UI를 직접 배치하지 않아도 전투 테스트 중 체력 표시가 보장되도록 사용했습니다.
// 핵심 동작: Enemy를 탐색해 HP viewer 프리팹을 만들고 대상 Enemy와 Canvas 위치 추적을 연결합니다.
// 연결 구조: Enemy, Enemy_HPviewer, Enemy_HPPosition, RuntimeUiFactory
// =======================

public class EnemyHealthBarSpawner : MonoBehaviour
{
    [SerializeField] private Enemy enemy;
    [SerializeField] private Vector2 size = new Vector2(120f, 14f);
    [SerializeField] private Color backgroundColor = new Color(0.14f, 0.03f, 0.03f, 0.9f);
    [SerializeField] private Color fillColor = new Color(0.92f, 0.14f, 0.16f, 1f);

    private GameObject healthBarObject;

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        if (enemy == null)
            enemy = GetComponent<Enemy>();

        CreateHealthBar();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        if (healthBarObject != null)
            Destroy(healthBarObject);
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private void CreateHealthBar()
    {
        if (healthBarObject != null || enemy == null)
            return;

        Canvas canvas = FindHudCanvas();
        if (canvas == null)
            return;

        healthBarObject = new GameObject(
            $"{gameObject.name}_HP",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(Enemy_HPPosition),
            typeof(Enemy_HPviewer));
        healthBarObject.transform.SetParent(canvas.transform, false);

        RectTransform rectTransform = healthBarObject.GetComponent<RectTransform>();
        rectTransform.sizeDelta = size;

        Slider slider = CreateSlider(healthBarObject.transform);

        Enemy_HPPosition position = healthBarObject.GetComponent<Enemy_HPPosition>();
        position.Initialize(gameObject);

        Enemy_HPviewer viewer = healthBarObject.GetComponent<Enemy_HPviewer>();
        viewer.Initialize(enemy, slider);
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private Canvas FindHudCanvas()
    {
        GameObject hudCanvasObject = GameObject.Find("GameHUDCanvas");
        if (hudCanvasObject != null && hudCanvasObject.TryGetComponent(out Canvas hudCanvas))
            return hudCanvas;

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return canvas;
        }

        return null;
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private Slider CreateSlider(Transform parent)
    {
        GameObject sliderObject = new GameObject("HealthSlider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Stretch(sliderRect, Vector2.zero);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        Image background = CreateImage("Background", sliderObject.transform, backgroundColor);
        Stretch(background.rectTransform, Vector2.zero);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        Stretch(fillArea.GetComponent<RectTransform>(), new Vector2(1f, 1f));

        Image fill = CreateImage("Fill", fillArea.transform, fillColor);
        Stretch(fill.rectTransform, Vector2.zero);

        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = null;
        return slider;
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private Image CreateImage(string imageName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(imageName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Stretch(RectTransform rectTransform, Vector2 padding)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = padding;
        rectTransform.offsetMax = -padding;
    }
}
