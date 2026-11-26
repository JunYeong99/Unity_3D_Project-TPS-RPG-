using System.Text;
using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 진행 중인 퀘스트 목록과 진행도를 표시합니다.
// 사용 이유: QuestManager 상태를 화면에서 확인할 수 있게 하면서 퀘스트 로직과 UI를 분리하기 위해 사용했습니다.
// 핵심 동작: QuestsChanged 이벤트를 받아 활성 퀘스트 텍스트를 갱신합니다.
// 연결 구조: QuestManager, QuestRuntimeState
// =======================

public class QuestLogUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Text bodyText;

    private bool suppressed;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        ResolveReferences();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        Subscribe(false);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Subscribe(bool subscribe)
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager == null) return;

        questManager.QuestsChanged -= Refresh;
        if (subscribe)
            questManager.QuestsChanged += Refresh;
    }

    // 동작 메모: 현재 데이터 상태를 다시 읽어 UI나 캐시 값을 최신 상태로 맞춥니다.
    private void Refresh()
    {
        ResolveReferences();
        if (bodyText == null) return;

        QuestManager questManager = QuestManager.Instance;
        if (questManager == null)
        {
            bodyText.text = "퀘스트 없음";
            return;
        }

        StringBuilder builder = new StringBuilder();
        foreach (QuestRuntimeState state in questManager.ActiveQuests)
        {
            if (state == null || state.Data == null) continue;

            string statusText = GetStatusText(state);
            builder.AppendLine(state.Data.Title);
            builder.AppendLine($"{statusText} {state.CurrentCount}/{state.RequiredCount}");
            builder.AppendLine();
        }

        bodyText.text = builder.Length > 0 ? builder.ToString().TrimEnd() : "퀘스트 없음";
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private static string GetStatusText(QuestRuntimeState state)
    {
        if (state.IsReadyToComplete)
            return "[클리어]";

        return "[진행]";
    }

    // 컷씬 등으로 퀘스트창을 강제로 숨기거나 다시 표시합니다.
    public void SetSuppressed(bool isSuppressed)
    {
        suppressed = isSuppressed;
        ResolveReferences();
        if (root != null)
            root.SetActive(!suppressed);
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (HasReferences()) return;

        Transform rootTransform = transform.Find("QuestLogPanel");
        if (rootTransform == null) return;

        root = rootTransform.gameObject;
        Transform bodyTransform = rootTransform.Find("QuestLogBody");
        bodyText = bodyTransform != null ? bodyTransform.GetComponent<Text>() : null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasReferences()
    {
        return root != null && bodyText != null;
    }
}
