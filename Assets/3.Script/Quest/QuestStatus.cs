// === Script Overview ===
// 담당 기능: 퀘스트의 현재 상태를 나타내는 enum입니다.
// 사용 이유: 수락 전, 진행 중, 완료 가능, 완료됨 같은 흐름을 명확한 값으로 표현하기 위해 사용했습니다.
// 핵심 동작: NPC 대사 선택과 UI 표시 상태를 구분하는 기준으로 사용됩니다.
// 연결 구조: NpcQuestGiver, QuestManager, QuestLogUI
// =======================

public enum QuestStatus
{
    Accepted,
    ReadyToComplete,
}
