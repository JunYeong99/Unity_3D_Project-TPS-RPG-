using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 상관 NPC 머리 위에 월드 공간 위치 마커를 표시합니다.
// 사용 이유: 플레이어가 다음에 말을 걸어야 할 NPC를 놓치지 않도록 안내하기 위해 사용했습니다.
// 핵심 동작: 조작키 UI를 처음 닫으면 표시, NPC와 대화를 시작하면 숨김, 퀘스트 처치 수가 완료 조건을 채우면 다시 표시합니다. 항상 카메라를 바라보며 가볍게 위아래로 움직입니다.
// 연결 구조: NpcQuestGiver, TutorialControlsUI(FirstClosed), QuestManager(QuestsChanged), QuestRuntimeState
// =======================

[DisallowMultipleComponent]
public class NpcQuestMarker : MonoBehaviour
{
    [Header("Position")]
    [SerializeField] private Vector3 headOffset = new Vector3(0f, 2.4f, 0f);
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2.5f;

    [Header("Look")]
    // 비워 두면 노란 마름모 + 느낌표 마커를 코드로 만듭니다.
    [SerializeField] private Sprite markerSprite;
    [SerializeField] private float markerWorldSize = 0.6f;
    [SerializeField] private float pixelsPerUnit = 100f;
    [SerializeField] private Color markerColor = new Color(1f, 0.85f, 0.1f, 1f);

    private NpcQuestGiver npc;
    private GameObject markerRoot;
    private Camera targetCamera;
    private bool visible;
    private bool wasReadyToComplete;

    private void Awake()
    {
        npc = GetComponent<NpcQuestGiver>();
        BuildMarker();
        SetVisible(false);
    }

    private void OnEnable()
    {
        TutorialControlsUI.FirstClosed += OnTutorialControlsFirstClosed;

        if (npc != null)
            npc.InteractionStarted += OnInteractionStarted;

        // 이미 조작키 UI를 닫은 뒤에 활성화된 경우를 대비합니다.
        if (TutorialControlsUI.HasBeenClosedOnce && !HasTalked())
            SetVisible(true);
    }

    private void Start()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged += OnQuestsChanged;
    }

    private void OnDisable()
    {
        TutorialControlsUI.FirstClosed -= OnTutorialControlsFirstClosed;

        if (npc != null)
            npc.InteractionStarted -= OnInteractionStarted;

        SetVisible(false);
    }

    private void OnDestroy()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged -= OnQuestsChanged;

        if (markerRoot != null)
            Destroy(markerRoot);
    }

    private void LateUpdate()
    {
        if (!visible || markerRoot == null) return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        markerRoot.transform.position = transform.position + headOffset + Vector3.up * bob;

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera != null)
            markerRoot.transform.rotation = targetCamera.transform.rotation;
    }

    private void OnTutorialControlsFirstClosed()
    {
        SetVisible(true);
    }

    private void OnInteractionStarted()
    {
        SetVisible(false);
    }

    // 처치 수가 완료 조건을 채운 순간(준비 상태로 바뀐 순간)에만 다시 표시합니다.
    private void OnQuestsChanged()
    {
        if (npc == null) return;

        QuestManager questManager = QuestManager.Instance;
        QuestRuntimeState state = questManager != null ? questManager.GetQuestState(npc.QuestKey) : null;
        bool ready = state != null && state.IsReadyToComplete;

        if (ready && !wasReadyToComplete)
            SetVisible(true);

        wasReadyToComplete = ready;
    }

    private bool HasTalked()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager == null || npc == null) return false;

        return questManager.GetQuestState(npc.QuestKey) != null || questManager.IsQuestCompleted(npc.QuestKey);
    }

    private void SetVisible(bool isVisible)
    {
        visible = isVisible;
        if (markerRoot != null)
            markerRoot.SetActive(isVisible);
    }

    private void BuildMarker()
    {
        markerRoot = new GameObject(gameObject.name + "_QuestMarker", typeof(RectTransform), typeof(Canvas));

        Canvas canvas = markerRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 40;

        float units = Mathf.Max(pixelsPerUnit, 1f);
        float pixelSize = markerWorldSize * units;
        RectTransform rootRect = markerRoot.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(pixelSize, pixelSize);
        rootRect.localScale = Vector3.one / units;

        if (markerSprite != null)
        {
            Image icon = CreateImage("Icon", markerRoot.transform, Color.white);
            icon.sprite = markerSprite;
            icon.preserveAspect = true;
            Stretch(icon.rectTransform, 0f);
            return;
        }

        // 기본 마커: 노란 마름모 위에 느낌표.
        Image diamond = CreateImage("Diamond", markerRoot.transform, markerColor);
        Stretch(diamond.rectTransform, pixelSize * 0.15f);
        diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Text mark = RuntimeUiFactory.CreateText("Mark", markerRoot.transform, "!", Mathf.RoundToInt(pixelSize * 0.6f), TextAnchor.MiddleCenter, new Color(0.1f, 0.08f, 0.02f, 1f));
        mark.fontStyle = FontStyle.Bold;
        mark.raycastTarget = false;
        Stretch(mark.rectTransform, 0f);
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

    private static void Stretch(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }
}
