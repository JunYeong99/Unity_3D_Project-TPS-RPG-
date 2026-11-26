using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: 씬에 필요한 기본 UI 프리팹/오브젝트를 런타임에 생성하는 보조 클래스입니다.
// 사용 이유: 프로토타입 씬에서 UI 배치 누락으로 테스트가 막히지 않도록 자동 생성 루트를 마련하기 위해 사용했습니다.
// 핵심 동작: Canvas, HUD, QuestLog, Dialogue, InteractionPrompt, BossHealth UI를 필요 시 구성합니다.
// 연결 구조: GameRuntimeBootstrap, PlayerStatusHUD, QuestLogUI, DialogueUI, BossHealthUI
// =======================

public static class RuntimeUiFactory
{
    private static Font cachedFont;

    public static Font DefaultFont
    {
        get
        {
            if (cachedFont != null) return cachedFont;

            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null)
                cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return cachedFont;
        }
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    public static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        gameObject.transform.SetParent(parent, false);

        Text text = gameObject.GetComponent<Text>();
        text.font = DefaultFont;
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    public static Button CreateButton(string name, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        gameObject.transform.SetParent(parent, false);

        Image image = gameObject.GetComponent<Image>();
        image.color = color;

        Button button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

}
