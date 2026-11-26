using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 인벤토리/장비 창을 표시하고 아이템 사용 버튼을 연결합니다.
// 사용 이유: InventoryManager의 데이터를 플레이어가 확인하고 사용할 수 있게 하는 런타임 UI로 사용했습니다.
// 핵심 동작: InventoryChanged 이벤트를 받아 슬롯을 다시 그리고 아이템 사용 요청을 InventoryManager에 전달합니다.
// 연결 구조: InventoryManager, ItemManager, GameInputState
// =======================

public class EquipmentWindowUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform contentRoot;

    [Header("Use Result")]
    [SerializeField] private float resultMessageSeconds = 2f;

    private bool isOpen;
    private bool wasCutsceneActive;
    private readonly List<CooldownSlotView> cooldownViews = new List<CooldownSlotView>();

    private struct CooldownSlotView
    {
        public string ItemKey;
        public Text Label;
    }

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        ResolveReferences();
        SetOpen(false);
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        Subscribe(false);
        GameInputState.SetMenuOpen(this, false);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (GameInputState.IsCutsceneActive)
        {
            if (isOpen) SetOpen(false);
            wasCutsceneActive = true;
            return;
        }

        if (wasCutsceneActive)
        {
            // 컷씬 도중 장비창이 강제로 닫혔다면 전투용 커서 잠금을 복구합니다.
            wasCutsceneActive = false;
            if (!isOpen && !GameInputState.IsGameplayBlocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        if ((TutorialControlsUI.Instance != null && TutorialControlsUI.Instance.IsOpen)
            || (TutorialResultUI.Instance != null && TutorialResultUI.Instance.IsOpen))
            return;

        if (Input.GetKeyDown(KeyCode.Tab))
            SetOpen(!isOpen);

        if (isOpen)
            UpdateCooldownLabels();
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetOpen(bool open)
    {
        ResolveReferences();

        isOpen = open;
        if (root != null)
            root.SetActive(isOpen);

        GameInputState.SetMenuOpen(this, isOpen);

        if (isOpen)
        {
            Refresh();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!GameInputState.IsGameplayBlocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Subscribe(bool subscribe)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return;

        inventory.InventoryChanged -= Refresh;
        if (subscribe)
            inventory.InventoryChanged += Refresh;
    }

    // 동작 메모: 현재 데이터 상태를 다시 읽어 UI나 캐시 값을 최신 상태로 맞춥니다.
    private void Refresh()
    {
        ResolveReferences();
        if (contentRoot == null) return;

        cooldownViews.Clear();
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);

        InventoryManager inventory = InventoryManager.Instance;
        ItemManager itemManager = ItemManager.Instance;
        if (inventory == null || itemManager == null || inventory.Slots.Count == 0)
        {
            Text emptyText = RuntimeUiFactory.CreateText("EmptyItemText", contentRoot, "아이템 없음", 18, TextAnchor.MiddleCenter, Color.white);
            LayoutElement emptyLayout = emptyText.gameObject.AddComponent<LayoutElement>();
            emptyLayout.preferredHeight = 72f;
            return;
        }

        for (int i = 0; i < inventory.Slots.Count; i++)
        {
            InventorySlot slot = inventory.Slots[i];
            if (slot == null || slot.Amount <= 0) continue;

            itemManager.TryGetItem(slot.ItemKey, out ItemData item);
            CreateSlot(slot, item);
        }
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private void CreateSlot(InventorySlot slot, ItemData item)
    {
        string itemKey = slot.ItemKey;
        string itemName = item != null && !string.IsNullOrWhiteSpace(item.DisplayName) ? item.DisplayName : itemKey;
        string description = item != null ? item.Description : string.Empty;

        Button button = RuntimeUiFactory.CreateButton("ItemSlot_" + itemKey, contentRoot, new Color(0.11f, 0.13f, 0.14f, 0.95f));
        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 78f;

        Text nameText = RuntimeUiFactory.CreateText("ItemName", button.transform, $"{itemName} x{slot.Amount}", 18, TextAnchor.UpperLeft, Color.white);
        RectTransform nameRect = nameText.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.offsetMin = new Vector2(16f, -34f);
        nameRect.offsetMax = new Vector2(-16f, -8f);

        Text descText = RuntimeUiFactory.CreateText("ItemDescription", button.transform, description, 14, TextAnchor.UpperLeft, new Color(0.78f, 0.84f, 0.86f));
        RectTransform descRect = descText.GetComponent<RectTransform>();
        descRect.anchorMin = new Vector2(0f, 0f);
        descRect.anchorMax = new Vector2(1f, 1f);
        descRect.offsetMin = new Vector2(16f, 10f);
        descRect.offsetMax = new Vector2(-16f, -38f);

        Text cooldownText = RuntimeUiFactory.CreateText("ItemCooldown", button.transform, string.Empty, 18, TextAnchor.UpperRight, new Color(1f, 0.72f, 0.3f));
        cooldownText.raycastTarget = false;
        RectTransform cooldownRect = cooldownText.GetComponent<RectTransform>();
        cooldownRect.anchorMin = new Vector2(1f, 1f);
        cooldownRect.anchorMax = new Vector2(1f, 1f);
        cooldownRect.pivot = new Vector2(1f, 1f);
        cooldownRect.sizeDelta = new Vector2(100f, 26f);
        cooldownRect.anchoredPosition = new Vector2(-16f, -8f);
        cooldownViews.Add(new CooldownSlotView { ItemKey = itemKey, Label = cooldownText });

        button.onClick.AddListener(() => UseItem(itemKey));
    }

    // 동작 메모: 아이템이나 기능 사용을 처리하고 성공 여부에 따라 후속 상태를 갱신합니다.
    private void UseItem(string itemKey)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return;

        ItemUseResult result = inventory.TryUseItem(itemKey);
        DialogueUI.Instance?.Show("장비창", GetResultMessage(result), resultMessageSeconds);
    }

    private static string GetResultMessage(ItemUseResult result)
    {
        switch (result.Type)
        {
            case ItemUseResultType.Success:
                if (result.Item != null && result.Item.HealAmount > 0)
                    return $"HP를 {result.Item.HealAmount} 회복했습니다.";
                return "아이템을 사용했습니다.";
            case ItemUseResultType.HpFull:
                return "HP가 가득 차 있어 사용할 수 없습니다.";
            case ItemUseResultType.CooldownActive:
                return $"재사용 대기 중입니다 ({Mathf.CeilToInt(result.RemainingCooldown)}초).";
            default:
                return "지금은 사용할 수 없습니다.";
        }
    }

    // 열려 있는 동안 슬롯별 남은 재사용 대기 시간을 갱신합니다. 슬롯을 다시 만들지 않고 텍스트만 바꿉니다.
    private void UpdateCooldownLabels()
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return;

        for (int i = 0; i < cooldownViews.Count; i++)
        {
            CooldownSlotView view = cooldownViews[i];
            if (view.Label == null) continue;

            float remaining = inventory.GetCooldownRemaining(view.ItemKey);
            view.Label.text = remaining > 0f ? $"{Mathf.CeilToInt(remaining)}초" : string.Empty;
        }
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (HasReferences()) return;

        Transform rootTransform = transform.Find("EquipmentWindow");
        if (rootTransform == null) return;

        root = rootTransform.gameObject;
        Transform contentTransform = rootTransform.Find("EquipmentContent");
        contentRoot = contentTransform != null ? contentTransform.GetComponent<RectTransform>() : null;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasReferences()
    {
        return root != null && contentRoot != null;
    }
}
