// === Script Overview ===
// 담당 기능: 아이템 사용 시도의 결과(성공/실패 사유)를 호출자에게 전달하는 데이터입니다.
// 사용 이유: 사용 실패 사유별로 다른 안내 문구를 표시하기 위해 bool 대신 사유를 구분합니다.
// 핵심 동작: InventoryManager.TryUseItem이 반환하고 EquipmentWindowUI가 문구로 변환합니다.
// 연결 구조: InventoryManager, EquipmentWindowUI
// =======================

public enum ItemUseResultType
{
    Success,
    NotOwned,
    NotUsable,
    CooldownActive,
    HpFull,
    Failed,
}

public readonly struct ItemUseResult
{
    public ItemUseResultType Type { get; }
    public ItemData Item { get; }
    public float RemainingCooldown { get; }

    public bool IsSuccess => Type == ItemUseResultType.Success;

    public ItemUseResult(ItemUseResultType type, ItemData item = null, float remainingCooldown = 0f)
    {
        Type = type;
        Item = item;
        RemainingCooldown = remainingCooldown;
    }
}
