using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: NPC 대화, 퀘스트 수락, 완료, 보상 지급 흐름을 담당합니다.
// 사용 이유: QuestManager 데이터와 DialogueUI를 연결해 플레이어가 NPC와 자연스럽게 퀘스트를 진행하도록 사용했습니다.
// 핵심 동작: 플레이어 상호작용 시 현재 퀘스트 상태에 맞는 대사를 보여주고 Accept/Complete를 호출합니다.
// 연결 구조: QuestManager, DialogueUI, PlayerInteractionController
// =======================

public class NpcQuestGiver : MonoBehaviour
{
    private static readonly List<NpcQuestGiver> activeNpcs = new List<NpcQuestGiver>();

    [Header("Quest")]
    [SerializeField] private string questKey = "quest_enemy_3";
    [SerializeField] private string npcName = "NPC";

    [Header("Interaction")]
    [SerializeField] private string promptText = "F : 대화";
    [SerializeField] private float interactDistance = 3f;

    [Header("Look")]
    [SerializeField] private Transform player;
    [SerializeField] private float lookSpeed = 8f;

    [Header("Dialogue")]
    [SerializeField] private float pagedHoldSeconds = 60f;

    private bool greeted;
    private string[] pages;
    private int pageIndex;
    private System.Action afterPages;
    private bool dialogueOpen;

    public static IReadOnlyList<NpcQuestGiver> ActiveNpcs => activeNpcs;
    public string PromptText => promptText;
    public string QuestKey => questKey;

    // 새 대화를 시작할 때(페이지 넘기기 제외) 발생합니다. 위치 마커 숨김 등에 사용합니다.
    public event System.Action InteractionStarted;

    private void Awake()
    {
        if (GetComponent<NpcQuestMarker>() == null)
            gameObject.AddComponent<NpcQuestMarker>();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        if (!activeNpcs.Contains(this))
            activeNpcs.Add(this);
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        activeNpcs.Remove(this);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        FindPlayerIfNeeded();
    }

    // 동작 메모: 일반 Update가 끝난 뒤 호출됩니다. 카메라 추적이나 대상 바라보기처럼 다른 이동 결과를 따라가는 작업에 사용합니다.
    private void LateUpdate()
    {
        FindPlayerIfNeeded();
        FacePlayer();
        CloseDialogueIfOutOfRange();
    }

    // 동작 메모: 마우스로 오브젝트를 클릭했을 때 호출됩니다. NPC 같은 오브젝트 직접 클릭 상호작용을 처리합니다.
    private void OnMouseDown()
    {
        if (GameInputState.IsGameplayBlocked) return;
        if (!CanInteract(GetPlayerTransform(), interactDistance)) return;

        Interact(GetPlayerTransform());
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool CanInteract(Transform interactor, float distance)
    {
        if (interactor == null) return false;

        Vector3 offset = interactor.position - transform.position;
        offset.y = 0f;
        float allowedDistance = Mathf.Max(distance, interactDistance);
        return offset.sqrMagnitude <= allowedDistance * allowedDistance;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Interact(Transform interactor)
    {
        if (!CanInteract(interactor, interactDistance)) return;

        // 페이지가 남아 있는 대사 중이면 F는 다음 페이지 / 다음 단계 진행으로 사용합니다.
        if (pages != null)
        {
            AdvanceDialogue();
            return;
        }

        InteractionStarted?.Invoke();

        QuestManager questManager = QuestManager.Instance;
        if (questManager == null)
        {
            ShowDialogue("안녕.");
            return;
        }

        QuestData data = questManager.GetQuestData(questKey);
        if (data == null)
        {
            ShowDialogue("아직 부탁할 일이 준비되지 않았어.");
            return;
        }

        QuestRuntimeState state = questManager.GetQuestState(questKey);
        if (state == null)
        {
            if (questManager.IsQuestCompleted(questKey))
            {
                BeginDialogue(data.CompletedText, null);
                return;
            }

            if (!greeted)
            {
                // 인사 대사의 마지막 페이지에서 F를 누르면 수락 단계로 넘어갑니다.
                BeginDialogue(data.Greeting, () =>
                {
                    greeted = true;
                    AcceptQuest(questManager, data);
                });
                return;
            }

            AcceptQuest(questManager, data);
            return;
        }

        if (state.IsReadyToComplete)
        {
            // 보상 지급 시점은 기존과 동일하게 완료 대사의 첫 표시 시점입니다.
            if (questManager.TryCompleteQuest(questKey))
                BeginDialogue(data.CompleteText, null);

            return;
        }

        BeginDialogue(FormatProgressText(data.InProgressText, state), null);
    }

    private void AcceptQuest(QuestManager questManager, QuestData data)
    {
        if (questManager.AcceptQuest(questKey))
            BeginDialogue(data.AcceptedText, null);
    }

    // 대사를 '/' 기준 페이지로 나눠 첫 페이지를 표시합니다. afterPages는 마지막 페이지에서 F를 눌렀을 때 실행됩니다.
    private void BeginDialogue(string text, System.Action afterPages)
    {
        pages = SplitPages(text);
        pageIndex = 0;
        this.afterPages = afterPages;
        ShowCurrentPage();
    }

    private void AdvanceDialogue()
    {
        if (pageIndex + 1 < pages.Length)
        {
            pageIndex++;
            ShowCurrentPage();
            return;
        }

        System.Action next = afterPages;
        ClearPages();
        next?.Invoke();
    }

    private void ShowCurrentPage()
    {
        bool hasNext = pageIndex + 1 < pages.Length || afterPages != null;
        ShowDialogue(pages[pageIndex], hasNext ? pagedHoldSeconds : -1f);

        // 더 진행할 단계가 없으면 페이지 상태를 비워 다음 F가 현재 퀘스트 단계부터 다시 시작되게 합니다.
        if (!hasNext)
            ClearPages();
    }

    private void ClearPages()
    {
        pages = null;
        pageIndex = 0;
        afterPages = null;
    }

    private static string[] SplitPages(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new[] { string.Empty };

        string[] split = text.Split('/');
        List<string> result = new List<string>(split.Length);
        for (int i = 0; i < split.Length; i++)
        {
            string page = split[i].Trim();
            if (page.Length > 0)
                result.Add(page);
        }

        return result.Count > 0 ? result.ToArray() : new[] { string.Empty };
    }

    // 대화 중 상호작용 범위를 벗어나면 대화창을 닫고 대화 단계를 처음 페이지부터 다시 시작할 수 있게 합니다.
    private void CloseDialogueIfOutOfRange()
    {
        if (!dialogueOpen) return;
        if (CanInteract(GetPlayerTransform(), interactDistance)) return;

        dialogueOpen = false;
        ClearPages();
        DialogueUI.Instance?.Hide(npcName);
    }

    // 동작 메모: 대상 방향을 바라보도록 회전 값을 계산하고 적용합니다.
    private void FacePlayer()
    {
        Transform target = GetPlayerTransform();
        if (target == null) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * lookSpeed);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Transform GetPlayerTransform()
    {
        FindPlayerIfNeeded();
        return player;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private void FindPlayerIfNeeded()
    {
        if (player != null) return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;
    }

    // 동작 메모: UI나 경고 오브젝트를 화면에 표시하고 필요한 표시 값을 갱신합니다.
    private void ShowDialogue(string message, float visibleSeconds = -1f)
    {
        DialogueUI dialogue = DialogueUI.Instance;
        if (dialogue == null) return;

        dialogue.Show(npcName, message, visibleSeconds);
        dialogueOpen = true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private static string FormatProgressText(string template, QuestRuntimeState state)
    {
        string text = string.IsNullOrWhiteSpace(template) ? "아직 일이 끝나지 않았어." : template;
        return text
            .Replace("{current}", state.CurrentCount.ToString())
            .Replace("{required}", state.RequiredCount.ToString())
            .Replace("{title}", state.Data != null ? state.Data.Title : string.Empty);
    }
}
