using System;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 아이템 데이터를 CSV와 ScriptableObject에서 읽어 Key 기준으로 제공하는 매니저입니다.
// 사용 이유: 아이템 추가/사용/퀘스트 보상 로직이 같은 데이터 소스를 참조하도록 중앙 조회 지점을 만들기 위해 사용했습니다.
// 핵심 동작: Resources의 items.csv와 ItemDatabase를 로드하고 ItemData Dictionary를 구성합니다.
// 연결 구조: InventoryManager, QuestManager, EquipmentWindowUI, DelimitedTextParser
// =======================

public class ItemManager : MonoBehaviour
{
    public static ItemManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private TextAsset itemCsv;
    [SerializeField] private string itemCsvResourcesPath = "Data/items";
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private string itemDatabaseResourcesPath = "Data/ItemDatabase";

    private readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, ItemData> Items => items;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadItems();
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    public bool TryGetItem(string itemKey, out ItemData item)
    {
        if (string.IsNullOrWhiteSpace(itemKey))
        {
            item = null;
            return false;
        }

        return items.TryGetValue(itemKey, out item);
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public ItemData GetItem(string itemKey)
    {
        TryGetItem(itemKey, out ItemData item);
        return item;
    }

    // 동작 메모: 외부 데이터나 런타임 상태를 다시 읽어 현재 매니저의 캐시를 갱신합니다.
    public void Reload()
    {
        LoadItems();
    }

    // 동작 메모: 외부 리소스나 데이터 파일을 읽어 런타임에서 사용할 캐시로 만듭니다.
    private void LoadItems()
    {
        items.Clear();

        if (itemDatabase == null && !string.IsNullOrWhiteSpace(itemDatabaseResourcesPath))
            itemDatabase = Resources.Load<ItemDatabase>(itemDatabaseResourcesPath);

        TextAsset source = itemCsv;
        if (source == null && !string.IsNullOrWhiteSpace(itemCsvResourcesPath))
            source = Resources.Load<TextAsset>(itemCsvResourcesPath);

        if (source != null)
            LoadCsv(source.text);

        MergeScriptableObjectItems();
    }

    // 동작 메모: 외부 리소스나 데이터 파일을 읽어 런타임에서 사용할 캐시로 만듭니다.
    private void LoadCsv(string csvText)
    {
        List<Dictionary<string, string>> records = DelimitedTextParser.Parse(csvText, ',');
        for (int i = 0; i < records.Count; i++)
        {
            ItemData item = CreateItemData(records[i]);
            if (item == null || string.IsNullOrWhiteSpace(item.Key)) continue;

            items[item.Key] = item;
        }
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private ItemData CreateItemData(Dictionary<string, string> record)
    {
        string key = GetValue(record, "Key");
        if (string.IsNullOrWhiteSpace(key))
            return null;

        ItemType type = ParseItemType(GetValue(record, "Type"));
        int healAmount = ParseInt(GetValue(record, "HealAmount"), 0);
        if (type == ItemType.None && healAmount > 0)
            type = ItemType.Consumable;

        return new ItemData
        {
            Key = key,
            DisplayName = GetValue(record, "Name", key),
            Description = GetValue(record, "Description"),
            Type = type,
            HealAmount = healAmount,
            Cooldown = Mathf.Max(0f, ParseFloat(GetValue(record, "Cooldown"), 0f)),
        };
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void MergeScriptableObjectItems()
    {
        if (itemDatabase == null) return;

        foreach (ItemDefinition definition in itemDatabase.Items)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.ItemKey)) continue;

            items.TryGetValue(definition.ItemKey, out ItemData csvData);
            ItemData merged = definition.MergeWith(csvData);
            if (merged == null || string.IsNullOrWhiteSpace(merged.Key)) continue;

            items[merged.Key] = merged;
        }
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

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    private static float ParseFloat(string value, float fallback)
    {
        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float result))
            return result;

        return fallback;
    }

    private static ItemType ParseItemType(string value)
    {
        if (Enum.TryParse(value, true, out ItemType result))
            return result;

        return ItemType.None;
    }
}
