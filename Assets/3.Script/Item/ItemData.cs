using System;
using UnityEngine;

[Serializable]
// === Script Overview ===
// 담당 기능: 런타임에서 사용할 아이템 정보를 담는 데이터 클래스입니다.
// 사용 이유: CSV와 ScriptableObject에서 읽은 값을 게임 로직이 쓰기 쉬운 형태로 통일하기 위해 사용했습니다.
// 핵심 동작: 키, 이름, 타입, 회복량 같은 속성을 보관하고 ItemManager가 조회 결과로 반환합니다.
// 연결 구조: ItemManager, InventoryManager
// =======================

public class ItemData
{
    public string Key;
    public string DisplayName;
    public string Description;
    public ItemType Type;
    public int HealAmount;
    public float Cooldown;
    public Sprite Icon;
    public ItemDefinition Definition;

    public bool CanUse => Type == ItemType.Consumable || HealAmount > 0;

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public ItemData Clone()
    {
        return new ItemData
        {
            Key = Key,
            DisplayName = DisplayName,
            Description = Description,
            Type = Type,
            HealAmount = HealAmount,
            Cooldown = Cooldown,
            Icon = Icon,
            Definition = Definition,
        };
    }
}
