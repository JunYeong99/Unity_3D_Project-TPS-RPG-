using System;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 인벤토리 수량, 아이템 획득, 사용, 변경 이벤트를 관리합니다.
// 사용 이유: 퀘스트 보상과 아이템 사용 UI가 같은 보유 데이터를 보도록 중앙 매니저로 사용했습니다.
// 핵심 동작: AddItem, RemoveItem, UseItem을 제공하고 성공 시 InventoryChanged 이벤트를 발행합니다.
// 연결 구조: ItemManager, QuestManager, EquipmentWindowUI, Player
// =======================

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [SerializeField] private Player player;
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

    private readonly Dictionary<string, float> cooldownReadyTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
    private readonly List<InventorySlot> snapshot = new List<InventorySlot>();
    private bool hasSnapshot;

    public event Action InventoryChanged;

    public IReadOnlyList<InventorySlot> Slots => slots;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // 동작 메모: 목록이나 수량에 새 데이터를 추가하고 필요한 이벤트를 발생시킵니다.
    public void AddItem(string itemKey, int amount)
    {
        if (string.IsNullOrWhiteSpace(itemKey) || amount <= 0) return;

        InventorySlot slot = FindSlot(itemKey);
        if (slot == null)
        {
            slot = new InventorySlot(itemKey, 0);
            slots.Add(slot);
        }

        slot.Amount += amount;
        InventoryChanged?.Invoke();
    }

    // 동작 메모: 아이템 사용을 시도하고 성공 여부와 실패 사유를 함께 반환합니다.
    public ItemUseResult TryUseItem(string itemKey)
    {
        InventorySlot slot = FindSlot(itemKey);
        if (slot == null || slot.Amount <= 0)
            return new ItemUseResult(ItemUseResultType.NotOwned);

        ItemManager itemManager = ItemManager.Instance;
        if (itemManager == null || !itemManager.TryGetItem(itemKey, out ItemData item) || item == null)
            return new ItemUseResult(ItemUseResultType.Failed);

        if (!item.CanUse)
            return new ItemUseResult(ItemUseResultType.NotUsable, item);

        float remaining = GetCooldownRemaining(item.Key);
        if (remaining > 0f)
            return new ItemUseResult(ItemUseResultType.CooldownActive, item, remaining);

        if (item.HealAmount > 0)
        {
            Player target = GetPlayer();
            if (target == null)
                return new ItemUseResult(ItemUseResultType.Failed, item);

            if (target.status.hp >= target.status.maxHp)
                return new ItemUseResult(ItemUseResultType.HpFull, item);
        }

        if (!ApplyItem(item))
            return new ItemUseResult(ItemUseResultType.Failed, item);

        slot.Amount--;
        if (slot.Amount <= 0)
            slots.Remove(slot);

        // 대기 시간은 Time.time 기준이라 Time.timeScale이 0인 동안에는 줄어들지 않습니다.
        if (item.Cooldown > 0f)
            cooldownReadyTimes[item.Key] = Time.time + item.Cooldown;

        InventoryChanged?.Invoke();
        return new ItemUseResult(ItemUseResultType.Success, item);
    }

    public bool UseItem(string itemKey)
    {
        return TryUseItem(itemKey).IsSuccess;
    }

    // 아이템 Key별 남은 재사용 대기 시간(초)입니다. 대기 중이 아니면 0입니다.
    public float GetCooldownRemaining(string itemKey)
    {
        if (string.IsNullOrWhiteSpace(itemKey)) return 0f;
        if (!cooldownReadyTimes.TryGetValue(itemKey, out float readyTime)) return 0f;

        float remaining = readyTime - Time.time;
        if (remaining > 0f) return remaining;

        cooldownReadyTimes.Remove(itemKey);
        return 0f;
    }

    // 현재 보유 수량을 저장해 둡니다. 보스전 재시작 시 포션 수량을 복원하는 데 사용합니다.
    public void SaveSnapshot()
    {
        snapshot.Clear();
        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];
            if (slot == null || slot.Amount <= 0) continue;

            snapshot.Add(new InventorySlot(slot.ItemKey, slot.Amount));
        }

        hasSnapshot = true;
    }

    // 저장해 둔 수량으로 되돌리고 재사용 대기 시간도 초기화합니다. 저장된 스냅샷이 없으면 아무것도 하지 않습니다.
    public void RestoreSnapshot()
    {
        if (!hasSnapshot) return;

        slots.Clear();
        for (int i = 0; i < snapshot.Count; i++)
            slots.Add(new InventorySlot(snapshot[i].ItemKey, snapshot[i].Amount));

        cooldownReadyTimes.Clear();
        InventoryChanged?.Invoke();
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public int GetAmount(string itemKey)
    {
        InventorySlot slot = FindSlot(itemKey);
        return slot != null ? slot.Amount : 0;
    }

    // 동작 메모: 계산된 값, 아이템 효과, 스타일 같은 결과를 실제 대상에 반영합니다.
    private bool ApplyItem(ItemData item)
    {
        if (item.HealAmount > 0)
        {
            Player target = GetPlayer();
            return target != null && target.Heal(item.HealAmount);
        }

        return item.Type == ItemType.Consumable;
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private InventorySlot FindSlot(string itemKey)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];
            if (slot == null) continue;

            if (string.Equals(slot.ItemKey, itemKey, StringComparison.OrdinalIgnoreCase))
                return slot;
        }

        return null;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Player GetPlayer()
    {
        if (player != null) return player;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.GetComponent<Player>();

        if (player == null)
            player = FindAnyObjectByType<Player>();

        return player;
    }
}
