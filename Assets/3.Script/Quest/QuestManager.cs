using System;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 퀘스트 데이터 로딩, 수락, 진행도 갱신, 완료 보상 지급을 담당하는 중앙 매니저입니다.
// 사용 이유: NPC, 스포너, UI, 보상 시스템이 모두 퀘스트 상태를 필요로 하므로 단일 관리 지점으로 사용했습니다.
// 핵심 동작: quests.tsv를 읽고 Active/Completed 컬렉션을 관리하며 QuestsChanged 이벤트로 UI와 스포너에 변경을 알립니다.
// 연결 구조: NpcQuestGiver, QuestLogUI, QuestMonsterSpawner, BossMonsterSpawner, InventoryManager
// =======================

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private TextAsset questTsv;
    [SerializeField] private string questTsvResourcesPath = "Data/quests.tsv";

    // 퀘스트 Key 대소문자 차이로 조회가 실패하지 않도록 OrdinalIgnoreCase Dictionary를 사용합니다.
    private readonly Dictionary<string, QuestData> questMap = new Dictionary<string, QuestData>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestRuntimeState> activeQuests = new Dictionary<string, QuestRuntimeState>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> completedQuests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public event Action QuestsChanged;

    public IEnumerable<QuestRuntimeState> ActiveQuests => activeQuests.Values;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadQuests();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        // 적이 QuestManager를 직접 알지 않도록 처치 알림 이벤트만 구독합니다.
        QuestKillNotifier.EnemyKilled += NotifyEnemyKilled;
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        QuestKillNotifier.EnemyKilled -= NotifyEnemyKilled;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public QuestData GetQuestData(string questKey)
    {
        questMap.TryGetValue(questKey, out QuestData data);
        return data;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public QuestRuntimeState GetQuestState(string questKey)
    {
        activeQuests.TryGetValue(questKey, out QuestRuntimeState state);
        return state;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool IsQuestCompleted(string questKey)
    {
        return !string.IsNullOrWhiteSpace(questKey) && completedQuests.Contains(questKey);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool AcceptQuest(string questKey)
    {
        if (string.IsNullOrWhiteSpace(questKey)) return false;
        if (completedQuests.Contains(questKey)) return false;
        if (activeQuests.ContainsKey(questKey)) return false;
        if (!questMap.TryGetValue(questKey, out QuestData data)) return false;

        activeQuests.Add(questKey, new QuestRuntimeState(data));
        QuestsChanged?.Invoke();
        return true;
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    public bool TryCompleteQuest(string questKey)
    {
        if (!activeQuests.TryGetValue(questKey, out QuestRuntimeState state)) return false;
        if (!state.IsReadyToComplete) return false;

        QuestData data = state.Data;
        if (data != null && !string.IsNullOrWhiteSpace(data.RewardItemKey))
        {
                // 퀘스트 완료 보상은 인벤토리 시스템에 위임해 수량 변경과 UI 갱신 흐름을 재사용합니다.
            InventoryManager inventory = InventoryManager.Instance;
            if (inventory != null)
                inventory.AddItem(data.RewardItemKey, Mathf.Max(1, data.RewardAmount));
        }

        activeQuests.Remove(questKey);
        completedQuests.Add(questKey);
        QuestsChanged?.Invoke();
        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void NotifyEnemyKilled(Enemy enemy)
    {
        bool changed = false;
        foreach (QuestRuntimeState state in activeQuests.Values)
        {
            if (state.AddProgress(enemy))
                changed = true;
        }

        if (changed)
            QuestsChanged?.Invoke();
    }

    // 동작 메모: 외부 데이터나 런타임 상태를 다시 읽어 현재 매니저의 캐시를 갱신합니다.
    public void Reload()
    {
        LoadQuests();
        QuestsChanged?.Invoke();
    }

    // 동작 메모: 외부 리소스나 데이터 파일을 읽어 런타임에서 사용할 캐시로 만듭니다.
    private void LoadQuests()
    {
        questMap.Clear();

        TextAsset source = LoadQuestTextAsset();

        if (source == null) return;

        List<Dictionary<string, string>> records = DelimitedTextParser.Parse(source.text, '\t');
        for (int i = 0; i < records.Count; i++)
        {
            QuestData data = CreateQuestData(records[i]);
            if (data == null || string.IsNullOrWhiteSpace(data.Key)) continue;

            questMap[data.Key] = data;
        }
    }

    // 동작 메모: 외부 리소스나 데이터 파일을 읽어 런타임에서 사용할 캐시로 만듭니다.
    private TextAsset LoadQuestTextAsset()
    {
        if (questTsv != null)
            return questTsv;

        TextAsset source = LoadQuestTextAssetAt(questTsvResourcesPath);
        if (source != null)
            return source;

        string[] fallbackPaths =
        {
            "Data/quests.tsv",
            "Data/quests",
        };

        for (int i = 0; i < fallbackPaths.Length; i++)
        {
            if (string.Equals(fallbackPaths[i], questTsvResourcesPath, StringComparison.OrdinalIgnoreCase))
                continue;

            source = LoadQuestTextAssetAt(fallbackPaths[i]);
            if (source != null)
                return source;
        }

        return null;
    }

    // 동작 메모: 외부 리소스나 데이터 파일을 읽어 런타임에서 사용할 캐시로 만듭니다.
    private static TextAsset LoadQuestTextAssetAt(string resourcesPath)
    {
        if (string.IsNullOrWhiteSpace(resourcesPath))
            return null;

        return Resources.Load<TextAsset>(resourcesPath);
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private QuestData CreateQuestData(Dictionary<string, string> record)
    {
        string key = GetValue(record, "Key");
        if (string.IsNullOrWhiteSpace(key))
            return null;

        string condition = GetValue(record, "Condition");
        return new QuestData
        {
            Key = key,
            Title = GetValue(record, "Title", key),
            Description = GetValue(record, "Description"),
            Greeting = GetValue(record, "Greeting", "안녕. 잠깐 도와줄 수 있어?"),
            AcceptedText = GetValue(record, "AcceptedText", "좋아. 부탁할게."),
            InProgressText = GetValue(record, "InProgressText", "아직 일이 끝나지 않았어."),
            CompleteText = GetValue(record, "CompleteText", "고마워. 보상을 받아."),
            CompletedText = GetValue(record, "CompletedText", "이미 충분히 도와줬어. 고마워."),
            RewardItemKey = GetValue(record, "Reward"),
            RewardAmount = ParseInt(GetValue(record, "RewardAmount"), 1),
            Condition = QuestCondition.Parse(condition),
        };
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private static string GetValue(Dictionary<string, string> record, string key, string fallback = "")
    {
        if (record != null && record.TryGetValue(key, out string value))
            return value;

        return fallback;
    }

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    private static int ParseInt(string value, int fallback)
    {
        if (int.TryParse(value, out int result))
            return result;

        return fallback;
    }
}
