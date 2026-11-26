using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 보스 처치 후 튜토리얼 클리어 연출과 결과 화면을 처리합니다.
// 사용 이유: 소요 시간과 사망 횟수를 집계해튜토리얼 종료 시 한 번에 보여주기 위해 사용했습니다.
// 핵심 동작: 보스 처치 2초 뒤 상관 통신을 띄우고, 통신이 끝나면 timeScale 0의 결과 모달을 열며, 확인 버튼으로 다음 씬(또는 현재 씬 재시작)으로 이동합니다.
// 연결 구조: BossMonsterSpawner(BossDefeated), TutorialControlsUI(FirstClosed), PlayerRespawnController(DeathCount), DialogueUI, GameInputState
// =======================

public class TutorialResultUI : MonoBehaviour
{
    public static TutorialResultUI Instance { get; private set; }

    [Header("Flow")]
    [SerializeField] private float clearMessageDelaySeconds = 2f;
    [SerializeField] private string clearMessage = "특수 개체 제압 확인. 적응 테스트 통과다. 탐사 자격을 부여한다.";
    // 비어 있으면 현재 씬을 다시 시작합니다.
    [SerializeField] private string nextSceneName = "";

    [Header("Texts")]
    [SerializeField] private string titleText = "튜토리얼 클리어";
    [SerializeField] private string qualificationText = "탐사 자격 획득";
    [SerializeField] private string confirmButtonText = "확인";

    [Header("Style")]
    [SerializeField] private Vector2 panelSize = new Vector2(720f, 490f);
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Color panelColor = new Color(0.08f, 0.1f, 0.12f, 0.97f);
    [SerializeField] private Color accentColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.2f, 0.45f, 0.75f, 1f);

    private GameObject modalRoot;
    private Text timeValueText;
    private Text deathValueText;
    private bool isOpen;
    private bool clearSequenceStarted;
    private float startTime;
    private bool hasStartTime;
    private float clearElapsedSeconds;
    private float previousTimeScale = 1f;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildUi();
    }

    private void OnEnable()
    {
        TutorialControlsUI.FirstClosed += OnControlsFirstClosed;
        BossMonsterSpawner.BossDefeated += OnBossDefeated;
    }

    private void OnDisable()
    {
        TutorialControlsUI.FirstClosed -= OnControlsFirstClosed;
        BossMonsterSpawner.BossDefeated -= OnBossDefeated;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (isOpen)
            Restore();
    }

    // 소요 시간은 조작키 UI를 처음 닫은 시점부터 잽니다. Time.time은 timeScale이 0인 동안 흐르지 않아
    // 조작키 UI를 다시 연 시간과 결과 화면 시간이 자동으로 제외됩니다.
    private void OnControlsFirstClosed()
    {
        startTime = Time.time;
        hasStartTime = true;
    }

    private void OnBossDefeated()
    {
        if (clearSequenceStarted) return;
        clearSequenceStarted = true;

        // 소요 시간은 보스를 처치한 순간까지로 확정합니다.
        clearElapsedSeconds = hasStartTime ? Mathf.Max(0f, Time.time - startTime) : 0f;
        StartCoroutine(ClearRoutine());
    }

    private IEnumerator ClearRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(clearMessageDelaySeconds, 0f));

        DialogueUI.ShowCommander(clearMessage);

        // 상관 통신이 끝날 때까지 기다립니다.
        float messageSeconds = DialogueUI.Instance != null ? DialogueUI.Instance.CommanderVisibleSeconds : 2.5f;
        yield return new WaitForSeconds(messageSeconds);

        // 조작키 UI가 열려 있다면 닫힐 때까지 기다립니다.
        while (TutorialControlsUI.Instance != null && TutorialControlsUI.Instance.IsOpen)
            yield return null;

        Open();
    }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        RefreshValues();

        Time.timeScale = 0f;
        GameInputState.SetMenuOpen(this, true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        modalRoot.SetActive(true);
    }

    private void RefreshValues()
    {
        int totalSeconds = Mathf.FloorToInt(clearElapsedSeconds);
        timeValueText.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        deathValueText.text = $"{PlayerRespawnController.DeathCount}회";
    }

    private void Restore()
    {
        isOpen = false;
        Time.timeScale = previousTimeScale;
        GameInputState.SetMenuOpen(this, false);
        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;

        if (modalRoot != null)
            modalRoot.SetActive(false);
    }

    private void OnConfirm()
    {
        if (!isOpen) return;

        Restore();

        string target = nextSceneName;
        if (string.IsNullOrWhiteSpace(target))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogWarning($"TutorialResultUI: 씬 '{target}'을(를) 불러올 수 없습니다. Build Settings에 추가했는지 확인하세요. 현재 씬을 다시 시작합니다.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        SceneManager.LoadScene(target);
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("TutorialResultCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        modalRoot = new GameObject("ResultModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        modalRoot.transform.SetParent(canvasObject.transform, false);
        Stretch(modalRoot.GetComponent<RectTransform>());
        modalRoot.GetComponent<Image>().color = dimColor;

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(modalRoot.transform, false);
        panel.GetComponent<Image>().color = panelColor;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = panelSize;

        float top = panelSize.y * 0.5f;
        CreateLabel(panel.transform, "Title", titleText, 44, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, top - 70f), new Vector2(panelSize.x - 80f, 70f));

        float rowY = top - 170f;
        timeValueText = CreateRow(panel.transform, "소요 시간", rowY);
        deathValueText = CreateRow(panel.transform, "사망 횟수", rowY - 70f);

        CreateLabel(panel.transform, "Qualification", qualificationText, 36, TextAnchor.MiddleCenter, accentColor, new Vector2(0f, rowY - 160f),new Vector2(panelSize.x - 80f, 60f));

        Button button = RuntimeUiFactory.CreateButton("ConfirmButton", panel.transform, buttonColor);
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(220f, 64f);
        buttonRect.anchoredPosition = new Vector2(0f, -top + 60f);

        Text buttonLabel = RuntimeUiFactory.CreateText("Label", button.transform, confirmButtonText, 30, TextAnchor.MiddleCenter, Color.white);
        buttonLabel.raycastTarget = false;
        Stretch(buttonLabel.rectTransform);

        button.onClick.AddListener(OnConfirm);
        modalRoot.SetActive(false);
    }

    private Text CreateRow(Transform parent, string label, float y)
    {
        float half = (panelSize.x - 160f) * 0.5f;
        CreateLabel(parent, label + "Label", label, 30, TextAnchor.MiddleLeft, new Color(0.8f, 0.85f, 0.88f), new Vector2(-half * 0.5f, y), new Vector2(half, 56f));
        return CreateLabel(parent, label + "Value", string.Empty, 34, TextAnchor.MiddleRight, Color.white, new Vector2(half * 0.5f, y), new Vector2(half, 56f));
    }

    private static Text CreateLabel(Transform parent, string objectName, string value, int fontSize, TextAnchor alignment, Color color, Vector2 anchoredPosition, Vector2 size)
    {
        Text text = RuntimeUiFactory.CreateText(objectName, parent, value, fontSize, alignment, color);
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
