using UnityEngine;

[CreateAssetMenu(menuName = "Game Data/Item Definition", fileName = "ItemDefinition")]
// === Script Overview ===
// 담당 기능: 에디터에서 설정 가능한 아이템 한 개의 정의 데이터입니다.
// 사용 이유: ScriptableObject 데이터베이스 안에서 아이템 속성을 직렬화하기 위해 사용했습니다.
// 핵심 동작: 아이템 키, 표시 이름, 타입, 회복량 등 런타임 변환에 필요한 값을 저장합니다.
// 연결 구조: ItemDatabase, ItemManager, InventoryManager
// =======================

public class ItemDefinition : ScriptableObject
{
    [SerializeField] private string itemKey;
    [SerializeField] private string displayName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private ItemType type = ItemType.None;
    [SerializeField] private int healAmount;
    [Min(0f)]
    [SerializeField] private float cooldown;
    [SerializeField] private Sprite icon;

    public string ItemKey => itemKey;
    public string DisplayName => displayName;
    public string Description => description;
    public ItemType Type => type;
    public int HealAmount => healAmount;
    public float Cooldown => cooldown;
    public Sprite Icon => icon;

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public ItemData MergeWith(ItemData csvData)
    {
        ItemData merged = csvData != null ? csvData.Clone() : new ItemData();
        merged.Definition = this;

        if (!string.IsNullOrWhiteSpace(itemKey))
            merged.Key = itemKey;

        if (!string.IsNullOrWhiteSpace(displayName))
            merged.DisplayName = displayName;

        if (!string.IsNullOrWhiteSpace(description))
            merged.Description = description;

        if (type != ItemType.None)
            merged.Type = type;

        if (healAmount > 0)
            merged.HealAmount = healAmount;

        if (cooldown > 0f)
            merged.Cooldown = cooldown;

        if (icon != null)
            merged.Icon = icon;

        if (string.IsNullOrWhiteSpace(merged.DisplayName))
            merged.DisplayName = merged.Key;

        return merged;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public void SetDefaults(string key, string itemName, ItemType itemType, int itemHealAmount, float itemCooldown, string itemDescription)
    {
        itemKey = key;
        displayName = itemName;
        type = itemType;
        healAmount = itemHealAmount;
        cooldown = Mathf.Max(0f, itemCooldown);
        description = itemDescription;
    }
}
