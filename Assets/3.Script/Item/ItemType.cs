// === Script Overview ===
// 담당 기능: 아이템 종류를 구분하는 enum입니다.
// 사용 이유: 문자열 비교 대신 타입 안정성이 있는 값으로 아이템 사용 로직을 분기하기 위해 사용했습니다.
// 핵심 동작: 포션, 장비 등 아이템 기능 분류에 사용됩니다.
// 연결 구조: ItemData, ItemDefinition, InventoryManager
// =======================

public enum ItemType
{
    None,
    Consumable,
    Equipment,
    Quest,
}
