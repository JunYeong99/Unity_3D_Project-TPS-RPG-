using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 플레이어 HP와 탄약 상태를 화면 HUD에 표시합니다.
// 사용 이유: 전투 중 필요한 핵심 상태를 Player 로직과 분리된 UI에서 갱신하기 위해 사용했습니다.
// 핵심 동작: Player.StatusChanged를 구독해 HP 슬라이더와 현재/최대 탄약 텍스트를 갱신합니다.
// 연결 구조: Player, PlayerController, RuntimeUiFactory
// =======================

public class PlayerStatusHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Text bulletText;
    [SerializeField] private Player player;
    [SerializeField] private Text hpText;
    [SerializeField] private Image ammoIcon;

    [Header("Ammo Icon")]
    [SerializeField] private Sprite ammoIconSprite;
    [SerializeField] private Color ammoIconColor = Color.white;

    [Header("Runtime Layout (HpText / AmmoIcon을 코드로 만들 때만 적용)")]
    [SerializeField] private float hpTextWidth = 120f;
    [SerializeField] private float ammoIconSize = 36f;
    [SerializeField] private float elementSpacing = 8f;
    [SerializeField] private int hpTextFontSize = 20;

    [SerializeField] private float playerSearchInterval = 0.5f;

    private float playerSearchTimer;
    private int lastHp = int.MinValue;
    private int lastMaxHp = int.MinValue;
    private int lastAmmo = int.MinValue;
    private int lastMaxAmmo = int.MinValue;
    private bool layoutApplied;
    private bool suppressed;
    private Player subscribedPlayer;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        ResolveReferences();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        BindPlayer(player != null ? player : FindAnyObjectByType<Player>());
        Refresh();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        BindPlayer(null);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (player != null)
            return;

        playerSearchTimer -= Time.deltaTime;
        if (playerSearchTimer > 0f)
            return;

        playerSearchTimer = Mathf.Max(playerSearchInterval, 0.1f);
        BindPlayer(FindAnyObjectByType<Player>());
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void BindPlayer(Player targetPlayer)
    {
        if (subscribedPlayer == targetPlayer && player == targetPlayer)
        {
            Refresh();
            return;
        }

        if (subscribedPlayer != null)
            subscribedPlayer.StatusChanged -= Refresh;

        player = targetPlayer;
        subscribedPlayer = targetPlayer;

        if (subscribedPlayer != null)
            subscribedPlayer.StatusChanged += Refresh;

        ResetCachedValues();
        Refresh();
    }

    // 동작 메모: 현재 데이터 상태를 다시 읽어 UI나 캐시 값을 최신 상태로 맞춥니다.
    private void Refresh()
    {
        if (player == null)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        UpdateHealth();
        UpdateBulletCount();
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateHealth()
    {
        if (hpSlider == null) return;

        int maxHp = Mathf.Max(player.status.maxHp, 1);
        int hp = Mathf.Clamp(player.status.hp, 0, maxHp);
        if (hp == lastHp && maxHp == lastMaxHp)
            return;

        hpSlider.minValue = 0f;
        hpSlider.maxValue = maxHp;
        hpSlider.value = hp;
        if (hpText != null)
            hpText.text = $"HP {hp} / {maxHp}";
        lastHp = hp;
        lastMaxHp = maxHp;
    }

    // 동작 메모: 현재 프레임의 입력, 시간, 상태 값을 반영해 내부 값이나 UI를 갱신합니다.
    private void UpdateBulletCount()
    {
        if (bulletText == null) return;

        int currentAmmo = Mathf.Max(player.status.currentAmmo, 0);
        int maxAmmo = Mathf.Max(player.status.maxAmmo, 0);
        if (currentAmmo == lastAmmo && maxAmmo == lastMaxAmmo)
            return;

        bulletText.text = $"{currentAmmo} / {maxAmmo}";
        lastAmmo = currentAmmo;
        lastMaxAmmo = maxAmmo;
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetVisible(bool isVisible)
    {
        isVisible = isVisible && !suppressed;
        if (root != null && root.activeSelf != isVisible)
            root.SetActive(isVisible);
    }

    // 컷씬 등으로 HUD를 강제로 숨길 때 사용합니다. 해제하면 현재 상태에 맞게 다시 표시됩니다.
    public void SetSuppressed(bool isSuppressed)
    {
        suppressed = isSuppressed;
        Refresh();
    }

    // 동작 메모: UI나 컴포넌트 참조가 비어 있을 때 하이어라키에서 찾아 연결합니다.
    private void ResolveReferences()
    {
        if (root == null)
        {
            GameObject panel = GameObject.Find("PlayerStatusPanel");
            if (panel != null)
                root = panel;
        }

        if (hpSlider == null)
        {
            Transform sliderTransform = root != null ? root.transform.Find("PlayerHealthSlider") : null;
            if (sliderTransform != null)
                hpSlider = sliderTransform.GetComponent<Slider>();
        }

        if (bulletText == null)
        {
            Transform bulletTextTransform = root != null ? root.transform.Find("BulletCountText") : null;
            if (bulletTextTransform != null)
                bulletText = bulletTextTransform.GetComponent<Text>();
        }

        if (hpText == null && root != null)
        {
            Transform hpTextTransform = root.transform.Find("HpValueText");
            if (hpTextTransform != null)
                hpText = hpTextTransform.GetComponent<Text>();
        }

        if (ammoIcon == null && root != null)
        {
            Transform iconTransform = root.transform.Find("AmmoIcon");
            if (iconTransform != null)
                ammoIcon = iconTransform.GetComponent<Image>();
        }

        EnsureRuntimeElements();
    }

    // 씬에 HpValueText / AmmoIcon 오브젝트가 없으면 RuntimeUiFactory로 만들고 패널 폭에 맞춰 배치합니다.
    // 씬에서 직접 배치해 둔 경우에는 위치를 건드리지 않습니다.
    private void EnsureRuntimeElements()
    {
        if (root == null || hpSlider == null || bulletText == null) return;

        bool created = false;
        RectTransform sliderRect = hpSlider.GetComponent<RectTransform>();
        RectTransform bulletRect = bulletText.GetComponent<RectTransform>();

        if (hpText == null)
        {
            hpText = RuntimeUiFactory.CreateText("HpValueText", root.transform, string.Empty, hpTextFontSize, TextAnchor.MiddleLeft, Color.white);
            hpText.raycastTarget = false;
            created = true;
        }

        if (ammoIcon == null)
        {
            GameObject iconObject = new GameObject("AmmoIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(root.transform, false);
            ammoIcon = iconObject.GetComponent<Image>();
            ammoIcon.raycastTarget = false;
            ammoIcon.preserveAspect = true;
            created = true;
        }

        ammoIcon.sprite = ammoIconSprite;
        ammoIcon.color = ammoIconColor;
        ammoIcon.enabled = ammoIconSprite != null;

        if (!created || layoutApplied) return;
        layoutApplied = true;

        RectTransform hpTextRect = hpText.rectTransform;
        RectTransform iconRect = ammoIcon.rectTransform;
        RectTransform panelRect = root.GetComponent<RectTransform>();

        float x = sliderRect.anchoredPosition.x + sliderRect.sizeDelta.x + elementSpacing;
        SetLeftMiddle(hpTextRect, x, hpTextWidth, bulletRect.sizeDelta.y);
        x += hpTextWidth + elementSpacing;

        SetLeftMiddle(iconRect, x, ammoIconSize, ammoIconSize);
        x += ammoIconSize + elementSpacing;

        SetLeftMiddle(bulletRect, x, bulletRect.sizeDelta.x, bulletRect.sizeDelta.y);
        x += bulletRect.sizeDelta.x + sliderRect.anchoredPosition.x;

        if (panelRect != null)
            panelRect.sizeDelta = new Vector2(Mathf.Max(panelRect.sizeDelta.x, x), panelRect.sizeDelta.y);
    }

    private static void SetLeftMiddle(RectTransform rect, float x, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }

    // 동작 메모: 캐시나 트리거, 임시 값을 초기 상태로 되돌립니다.
    private void ResetCachedValues()
    {
        lastHp = int.MinValue;
        lastMaxHp = int.MinValue;
        lastAmmo = int.MinValue;
        lastMaxAmmo = int.MinValue;
    }

#if UNITY_EDITOR
    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    // 인스펙터에서 아이콘 스프라이트가 비어 있으면 기본 경로의 에셋을 자동으로 연결합니다.
    private void OnValidate()
    {
        if (ammoIconSprite != null) return;

        ammoIconSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/4.Sprite/UI/ammo_icon_white.png");
    }

    public void Configure(GameObject statusRoot, Slider healthSlider, Text ammoText)
    {
        root = statusRoot;
        hpSlider = healthSlider;
        bulletText = ammoText;
    }
#endif
}
