using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game Data/Item Database", fileName = "ItemDatabase")]
// === Script Overview ===
// 담당 기능: ItemDefinition 목록을 담는 ScriptableObject 데이터베이스입니다.
// 사용 이유: 아이템 정보를 Unity 에디터 자산으로 관리하고 빌드에 포함하기 위해 사용했습니다.
// 핵심 동작: 여러 ItemDefinition을 보관하며 ItemManager가 런타임 조회용 Dictionary로 변환합니다.
// 연결 구조: ItemDefinition, ItemManager, ItemDatabaseAssetBuilder
// =======================

public class ItemDatabase : ScriptableObject
{
    [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

    private Dictionary<string, ItemDefinition> itemMap;

    public IReadOnlyList<ItemDefinition> Items => items;

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    public bool TryGetDefinition(string key, out ItemDefinition definition)
    {
        BuildMapIfNeeded();
        return itemMap.TryGetValue(key, out definition);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Clear()
    {
        items.Clear();
        itemMap = null;
    }

    // 동작 메모: 목록이나 수량에 새 데이터를 추가하고 필요한 이벤트를 발생시킵니다.
    public void AddOrReplace(ItemDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.ItemKey)) return;

        for (int i = 0; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            if (item == null) continue;

            if (string.Equals(item.ItemKey, definition.ItemKey, System.StringComparison.OrdinalIgnoreCase))
            {
                items[i] = definition;
                itemMap = null;
                return;
            }
        }

        items.Add(definition);
        itemMap = null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void BuildMapIfNeeded()
    {
        if (itemMap != null) return;

        itemMap = new Dictionary<string, ItemDefinition>(System.StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            if (item == null || string.IsNullOrWhiteSpace(item.ItemKey)) continue;

            itemMap[item.ItemKey] = item;
        }
    }
}
