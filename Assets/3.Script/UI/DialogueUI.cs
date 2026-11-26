using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: NPC 대화창과 선택 버튼을 표시하는 UI 컨트롤러입니다.
// 사용 이유: 대화가 열려 있을 때 게임 입력을 막고, NPC 스크립트는 UI 표시 요청만 하도록 분리하기 위해 사용했습니다.
// 핵심 동작: 대사 텍스트와 선택지를 표시하고 닫힐 때 GameInputState 잠금을 해제합니다.
// 연결 구조: NpcQuestGiver, GameInputState
// =======================

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private Text speakerText;
    [SerializeField] private Text messageText;
    [SerializeField] private float defaultVisibleSeconds = 4f;

    [Header("Commander Message")]
    [SerializeField] private string commanderSpeaker = "상관";
    [SerializeField] private float commanderVisibleSeconds = 2.5f;

    public float CommanderVisibleSeconds => commanderVisibleSeconds;

    private Coroutine hideCoroutine;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        Instance = this;
        ResolveReferences();
        HideImmediate();
    }

    // 동작 메모: UI나 경고 오브젝트를 화면에 표시하고 필요한 표시 값을 갱신합니다.
    public void Show(string speaker, string message, float visibleSeconds = -1f)
    {
        ResolveReferences();
        if (!HasReferences()) return;

        speakerText.text = speaker;
        messageText.text = message;
        root.SetActive(true);

        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        hideCoroutine = StartCoroutine(HideAfter(visibleSeconds > 0f ? visibleSeconds : defaultVisibleSeconds));
    }

    // 상관 통신 공용 표시입니다. F 입력 없이 자동으로 사라지며 기존 Show를 재사용합니다.
    public void ShowCommanderMessage(string message, float visibleSeconds = -1f)
    {
        Show(commanderSpeaker, message, visibleSeconds > 0f ? visibleSeconds : commanderVisibleSeconds);
    }

    // 어디서든 DialogueUI 참조 없이 호출할 수 있는 상관 통신 단축 메서드입니다.
    public static void ShowCommander(string message, float visibleSeconds = -1f)
    {
        if (Instance != null)
            Instance.ShowCommanderMessage(message, visibleSeconds);
    }

    // 현재 표시 중인 화자가 speaker일 때만 닫습니다. 다른 화자의 메시지를 실수로 닫지 않기 위함입니다.
    public void Hide(string speaker)
    {
        if (root == null || !root.activeSelf) return;
        if (speakerText != null && speakerText.text != speaker) return;

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        HideImmediate();
    }

    // 동작 메모: UI나 경고 오브젝트를 숨기거나 제거해 화면 상태를 정리합니다.
    private IEnumerator HideAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        HideImmediate();
        hideCoroutine = null;
    }

    // 동작 메모: UI나 경고 오브젝트를 숨기거나 제거해 화면 상태를 정리합니다.
    private void HideImmediate()
    {
        if (root != null)
            root.SetActive(false);
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (HasReferences()) return;

        Transform rootTransform = transform.Find("DialoguePanel");
        if (rootTransform == null) return;

        root = rootTransform.gameObject;
        speakerText = FindText(rootTransform, "SpeakerText");
        messageText = FindText(rootTransform, "MessageText");
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasReferences()
    {
        return root != null && speakerText != null && messageText != null;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private static Text FindText(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        return child != null ? child.GetComponent<Text>() : null;
    }
}
