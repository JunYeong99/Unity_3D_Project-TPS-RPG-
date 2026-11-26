using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 보스 체력바 UI를 표시하고 HealthChanged 이벤트에 맞춰 갱신합니다.
// 사용 이유: 보스 본체가 UI 구현을 직접 알지 않도록 전투 로직과 화면 표시를 분리하기 위해 사용했습니다.
// 핵심 동작: BossMonster를 바인딩하고 보스룸 활성/비활성 상태에 따라 체력바 표시를 제어합니다.
// 연결 구조: BossMonster, BossMonsterSpawner, RuntimeUiFactory
// =======================

public class BossHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private BossMonster boss;

    [Header("Style")]
    [SerializeField] private Color fillColor = new Color(0.92f, 0.14f, 0.16f, 1f);

    [Header("Shield (BigShot Protection)")]
    [SerializeField] private Color shieldFillColor = new Color(0.55f, 0.55f, 0.58f, 1f);
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private Vector2 lockIconSize = new Vector2(28f, 32f);
    [SerializeField] private float lockIconSpacing = 10f;
    [SerializeField] private Color lockIconColor = new Color(0.9f, 0.9f, 0.92f, 1f);

    [SerializeField] private float bossSearchInterval = 0.5f;

    private float bossSearchTimer;
    private int lastHp = int.MinValue;
    private int lastMaxHp = int.MinValue;
    private BossMonster subscribedBoss;
    private bool shieldVisualActive;
    private Image fillImage;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        ResolveReferences();
        ApplyFillColor();
        SetVisible(false);
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        BindBoss(boss != null ? boss : FindAnyObjectByType<BossMonster>());
        Refresh();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        BindBoss(null);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (boss != null && !boss.IsDead)
            return;

        bossSearchTimer -= Time.deltaTime;
        if (bossSearchTimer > 0f)
            return;

        bossSearchTimer = Mathf.Max(bossSearchInterval, 0.1f);
        BindBoss(FindAnyObjectByType<BossMonster>());
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void BindBoss(BossMonster targetBoss)
    {
        if (subscribedBoss == targetBoss && boss == targetBoss)
        {
            Refresh();
            return;
        }

        if (subscribedBoss != null)
        {
            subscribedBoss.HealthChanged -= Refresh;
            subscribedBoss.BossStateChanged -= Refresh;
        }

        boss = targetBoss;
        subscribedBoss = targetBoss;

        if (subscribedBoss != null)
        {
            subscribedBoss.HealthChanged += Refresh;
            subscribedBoss.BossStateChanged += Refresh;
        }

        ResetCachedValues();
        Refresh();
    }

    // 동작 메모: 현재 데이터 상태를 다시 읽어 UI나 캐시 값을 최신 상태로 맞춥니다.
    private void Refresh()
    {
        bool shouldShow = boss != null && boss.PlayerInBossRoom && !boss.IsDead;
        SetVisible(shouldShow);

        if (!shouldShow)
            return;

        if (healthSlider == null)
            return;

        UpdateShieldVisual(boss.IsBigShotShieldActive);

        int maxHp = Mathf.Max(boss.MaxHp, 1);
        int hp = Mathf.Clamp(boss.CurrentHp, 0, maxHp);
        if (hp == lastHp && maxHp == lastMaxHp)
            return;

        healthSlider.minValue = 0f;
        healthSlider.maxValue = maxHp;
        healthSlider.value = hp;
        lastHp = hp;
        lastMaxHp = maxHp;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetVisible(bool isVisible)
    {
        if (root != null && root.activeSelf != isVisible)
            root.SetActive(isVisible);
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (root == null)
        {
            GameObject panel = GameObject.Find("BossHealthPanel");
            if (panel != null)
                root = panel;
        }

        if (healthSlider == null)
        {
            Transform sliderTransform = root != null ? root.transform.Find("BossHealthSlider") : null;
            if (sliderTransform != null)
                healthSlider = sliderTransform.GetComponent<Slider>();
        }
    }

    // 동작 메모: 계산된 값, 아이템 효과, 스타일 같은 결과를 실제 대상에 반영합니다.
    private void ApplyFillColor()
    {
        if (fillImage == null && healthSlider != null && healthSlider.fillRect != null)
            fillImage = healthSlider.fillRect.GetComponent<Image>();

        if (fillImage != null)
            fillImage.color = shieldVisualActive ? shieldFillColor : fillColor;
    }

    // BigShot 보호 상태 동안 체력바를 회색으로 바꾸고 잠금 아이콘을 표시합니다.
    private void UpdateShieldVisual(bool shieldActive)
    {
        if (shieldVisualActive == shieldActive && (!shieldActive || lockIcon != null)) return;

        shieldVisualActive = shieldActive;
        ApplyFillColor();

        if (shieldActive && lockIcon == null)
            lockIcon = CreateLockIcon();

        if (lockIcon != null)
            lockIcon.SetActive(shieldActive);
    }

    // 간단한 이미지 조합(몸체 + 고리)으로 만든 잠금 아이콘입니다. 씬에 lockIcon을 직접 연결하면 그것을 사용합니다.
    private GameObject CreateLockIcon()
    {
        if (healthSlider == null) return null;

        GameObject iconRoot = new GameObject("ShieldLockIcon", typeof(RectTransform));
        iconRoot.transform.SetParent(healthSlider.transform, false);

        RectTransform rootRect = iconRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(1f, 0.5f);
        rootRect.anchorMax = new Vector2(1f, 0.5f);
        rootRect.pivot = new Vector2(0f, 0.5f);
        rootRect.anchoredPosition = new Vector2(lockIconSpacing, 0f);
        rootRect.sizeDelta = lockIconSize;

        float shackleThickness = 0.14f;
        CreateIconPart("Body", rootRect, new Vector2(0f, 0f), new Vector2(1f, 0.58f));
        CreateIconPart("ShackleLeft", rootRect, new Vector2(0.18f, 0.58f), new Vector2(0.18f + shackleThickness, 1f));
        CreateIconPart("ShackleRight", rootRect, new Vector2(0.82f - shackleThickness, 0.58f), new Vector2(0.82f, 1f));
        CreateIconPart("ShackleTop", rootRect, new Vector2(0.18f, 1f - shackleThickness * 0.8f), new Vector2(0.82f, 1f));
        return iconRoot;
    }

    private void CreateIconPart(string partName, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject part = new GameObject(partName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        part.transform.SetParent(parent, false);

        RectTransform rect = part.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = part.GetComponent<Image>();
        image.color = lockIconColor;
        image.raycastTarget = false;
    }

    // 동작 메모: 캐시나 트리거, 임시 값을 초기 상태로 되돌립니다.
    private void ResetCachedValues()
    {
        lastHp = int.MinValue;
        lastMaxHp = int.MinValue;
    }

#if UNITY_EDITOR
    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Configure(GameObject statusRoot, Slider slider)
    {
        root = statusRoot;
        healthSlider = slider;
    }
#endif
}
