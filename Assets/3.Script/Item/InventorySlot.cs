using System;

[Serializable]
// === Script Overview ===
// 담당 기능: 인벤토리 한 칸의 아이템 키와 수량을 담는 단순 데이터 구조입니다.
// 사용 이유: UI와 매니저가 같은 형태로 보유 아이템 정보를 주고받도록 사용했습니다.
// 핵심 동작: 아이템 식별자와 Count를 저장해 목록 표시와 사용 가능 여부 판단에 활용됩니다.
// 연결 구조: InventoryManager, EquipmentWindowUI
// =======================

public class InventorySlot
{
    public string ItemKey;
    public int Amount;

    public InventorySlot(string itemKey, int amount)
    {
        ItemKey = itemKey;
        Amount = amount;
    }
}
