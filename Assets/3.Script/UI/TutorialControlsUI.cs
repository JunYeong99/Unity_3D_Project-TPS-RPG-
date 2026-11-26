using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 튜토리얼 조작키 안내 이미지를 모달로 표시하고, 하단 ESC 안내 문구를 상시 표시합니다.
// 사용 이유: 게임 시작과 ESC 입력 시 같은 안내 UI를 일시정지 상태로 보여주기 위해 사용했습니다.
// 핵심 동작: 열린 동안 Time.timeScale을 0으로 만들고 GameInputState로 입력을 막으며, X 버튼으로 닫으면 원래 상태로 복구합니다.
// 연결 구조: GameRuntimeBootstrap(씬에 없으면 자동 생성), GameInputState, RuntimeUiFactory
// =======================

public class TutorialControlsUI : MonoBehaviour
{
    public static TutorialControlsUI Instance { get; private set; }

    // 조작키 UI를 처음 닫은 순간에 한 번 발생합니다. 상관 마커와 결과 화면의 소요 시간 측정 시작 시점으로 사용합니다.
    public static event Action FirstClosed;
    public static bool HasBeenClosedOnce { get; private set; }

    [Header("Image")]
    [SerializeField] private Sprite controlsSprite;
    [SerializeField] private Vector2 imageSize = new Vector2(1440f, 810f);
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.7f);

    [Header("Close Button")]
    [SerializeField] private Vector2 closeButtonSize = new Vector2(56f, 56f);
    [SerializeField] private Vector2 closeButtonInset = new Vector2(12f, 12f);
    [SerializeField] private Color closeButtonColor = new Color(0.75f, 0.12f, 0.12f, 0.95f);

    [Header("Hint")]
    [SerializeField] private string hintMessage = "ESC 키 입력 시 조작키를 보여줍니다.";
    [SerializeField] private int hintFontSize = 20;
    // 화면 하단 중앙 기준 여백입니다. (x는 중앙에서의 가로 오프셋, y는 아래쪽 여백)
    [SerializeField] private Vector2 hintMargin = new Vector2(0f, 0f);
    [SerializeField] private Color hintTextColor = Color.white;
    [SerializeField] private Color hintBoxColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Vector2 hintBoxPadding = new Vector2(20f, 4f);

    [Header("Behaviour")]
    [SerializeField] private bool openOnStart = true;
    [SerializeField] private KeyCode reopenKey = KeyCode.Escape;

    private GameObject modalRoot;
    private bool isOpen;
    private float previousTimeScale = 1f;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;

    public bool IsOpen => isOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        HasBeenClosedOnce = false;
        FirstClosed = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬을 다시 시작해도 정적 상태가 남지 않도록 초기화합니다. (이벤트 구독자는 건드리지 않습니다.)
        HasBeenClosedOnce = false;

        if (controlsSprite == null)
            Debug.LogWarning("TutorialControlsUI: controlsSprite가 비어 있습니다. 씬의 TutorialControlsUI 컴포넌트에 tutorial_controls 스프라이트를 연결하세요.");

        BuildUi();
    }

    private IEnumerator Start()
    {
        // PlayerController.Start가 커서를 잠그므로 한 프레임 뒤에 열어 원래 커서 상태를 정확히 저장합니다.
        yield return null;

        if (openOnStart)
            Open();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (isOpen)
            Restore();
    }

    private void Update()
    {
        if (isOpen) return;
        if (!Input.GetKeyDown(reopenKey)) return;
        if (GameInputState.IsCutsceneActive) return;

        // 다른 UI(결과 화면 등)가 게임을 멈춘 상태에서는 열지 않습니다.
        if (Time.timeScale <= 0f) return;

        Open();
    }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Time.timeScale = 0f;
        GameInputState.SetMenuOpen(this, true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (modalRoot != null)
            modalRoot.SetActive(true);
    }

    public void Close()
    {
        if (!isOpen) return;

        Restore();

        if (!HasBeenClosedOnce)
        {
            HasBeenClosedOnce = true;
            FirstClosed?.Invoke();
        }
    }

    private void Restore()
    {
        isOpen = false;

        if (modalRoot != null)
            modalRoot.SetActive(false);

        Time.timeScale = previousTimeScale;
        GameInputState.SetMenuOpen(this, false);

        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("TutorialControlsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        BuildHint(canvasObject.transform);
        BuildModal(canvasObject.transform);
    }

    private void BuildHint(Transform parent)
    {
        // 반투명 검은 박스 안에 흰 글씨를 넣습니다. 박스 크기는 텍스트 길이에 맞춰 자동으로 조절됩니다.
        GameObject boxObject = new GameObject("EscHintBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        boxObject.transform.SetParent(parent, false);

        Image box = boxObject.GetComponent<Image>();
        box.color = hintBoxColor;
        box.raycastTarget = false;

        RectTransform boxRect = boxObject.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0f);
        boxRect.anchorMax = new Vector2(0.5f, 0f);
        boxRect.pivot = new Vector2(0.5f, 0f);
        boxRect.anchoredPosition = new Vector2(hintMargin.x, hintMargin.y);

        HorizontalLayoutGroup layout = boxObject.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(Mathf.RoundToInt(hintBoxPadding.x), Mathf.RoundToInt(hintBoxPadding.x), Mathf.RoundToInt(hintBoxPadding.y), Mathf.RoundToInt(hintBoxPadding.y));
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = boxObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Text hint = RuntimeUiFactory.CreateText("EscHintText", boxObject.transform, hintMessage, hintFontSize, TextAnchor.MiddleCenter, hintTextColor);
        hint.raycastTarget = false;
        hint.horizontalOverflow = HorizontalWrapMode.Overflow;
        hint.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private void BuildModal(Transform parent)
    {
        modalRoot = new GameObject("ControlsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        modalRoot.transform.SetParent(parent, false);

        RectTransform modalRect = modalRoot.GetComponent<RectTransform>();
        modalRect.anchorMin = Vector2.zero;
        modalRect.anchorMax = Vector2.one;
        modalRect.offsetMin = Vector2.zero;
        modalRect.offsetMax = Vector2.zero;

        // 전체 화면 딤은 뒤쪽 UI 클릭을 막는 역할도 합니다.
        modalRoot.GetComponent<Image>().color = dimColor;

        GameObject imageObject = new GameObject("ControlsImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(modalRoot.transform, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = controlsSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = controlsSprite != null ? Color.white : new Color(0.15f, 0.15f, 0.18f, 0.95f);

        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0.5f, 0.5f);
        imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.sizeDelta = imageSize;
        imageRect.anchoredPosition = Vector2.zero;

        // X 버튼은 이미지와 분리된 별도 UI이며 이미지 우측 상단에 얹습니다.
        Button closeButton = RuntimeUiFactory.CreateButton("CloseButton", modalRoot.transform, closeButtonColor);
        RectTransform buttonRect = closeButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.sizeDelta = closeButtonSize;
        buttonRect.anchoredPosition = new Vector2(imageSize.x * 0.5f - closeButtonInset.x, imageSize.y * 0.5f - closeButtonInset.y);

        Text label = RuntimeUiFactory.CreateText("Label", closeButton.transform, "X", 32, TextAnchor.MiddleCenter, Color.white);
        label.raycastTarget = false;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        closeButton.onClick.AddListener(Close);
        modalRoot.SetActive(false);
    }

#if UNITY_EDITOR
    // 인스펙터에서 이미지가 비어 있으면 기본 경로의 에셋을 자동으로 연결합니다.
    private void OnValidate()
    {
        if (controlsSprite != null) return;

        controlsSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/4.Sprite/UI/tutorial_controls.png");
    }
#endif
}
