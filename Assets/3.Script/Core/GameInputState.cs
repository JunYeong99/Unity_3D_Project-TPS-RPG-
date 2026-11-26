using System.Collections.Generic;

// === Script Overview ===
// 담당 기능: 현재 게임플레이 입력을 막아야 하는지 전역으로 알려주는 입력 잠금 상태입니다.
// 사용 이유: 대화창, 인벤토리, 장비창이 열렸을 때 이동/공격 입력이 동시에 실행되는 문제를 막기 위해 사용했습니다.
// 핵심 동작: UI 레이어가 SetGameplayBlocked를 호출하면 PlayerController와 PlayerState가 입력을 무시합니다.
// 연결 구조: PlayerController, PlayerState, DialogueUI, EquipmentWindowUI
// =======================

public static class GameInputState
{
    private static readonly HashSet<object> menuBlockers = new HashSet<object>();
    private static readonly HashSet<object> cutsceneBlockers = new HashSet<object>();

    public static bool IsGameplayBlocked => menuBlockers.Count > 0 || cutsceneBlockers.Count > 0;

    // 컷씬 중에는 메뉴(장비창 등)도 열 수 없도록 별도로 구분합니다.
    public static bool IsCutsceneActive => cutsceneBlockers.Count > 0;

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    public static void SetMenuOpen(object owner, bool isOpen)
    {
        if (owner == null) return;

        if (isOpen)
            menuBlockers.Add(owner);
        else
            menuBlockers.Remove(owner);
    }

    public static void SetCutsceneActive(object owner, bool isActive)
    {
        if (owner == null) return;

        if (isActive)
            cutsceneBlockers.Add(owner);
        else
            cutsceneBlockers.Remove(owner);
    }
}
