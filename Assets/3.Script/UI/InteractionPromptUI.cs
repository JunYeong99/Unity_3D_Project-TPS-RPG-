using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 상호작용 가능한 대상이 있을 때 화면 프롬프트를 표시합니다.
// 사용 이유: 플레이어가 현재 상호작용할 수 있는 NPC/오브젝트를 직관적으로 알 수 있도록 사용했습니다.
// 핵심 동작: PlayerInteractionController가 전달한 텍스트에 따라 프롬프트를 표시하거나 숨깁니다.
// 연결 구조: PlayerInteractionController, NpcQuestGiver
// =======================

public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private Text promptText;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        Instance = this;
        ResolveReferences();
        Hide();
    }

    // 동작 메모: UI나 경고 오브젝트를 화면에 표시하고 필요한 표시 값을 갱신합니다.
    public void Show(string prompt)
    {
        ResolveReferences();
        if (!HasReferences()) return;

        promptText.text = prompt;
        root.SetActive(true);
    }

    // 동작 메모: UI나 경고 오브젝트를 숨기거나 제거해 화면 상태를 정리합니다.
    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (HasReferences()) return;

        Transform rootTransform = transform.Find("InteractionPrompt");
        if (rootTransform == null) return;

        root = rootTransform.gameObject;
        Transform promptTransform = rootTransform.Find("PromptText");
        promptText = promptTransform != null ? promptTransform.GetComponent<Text>() : null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasReferences()
    {
        return root != null && promptText != null;
    }
}
