// === Script Overview ===
// 담당 기능: 퀘스트 조건의 종류를 나타내는 enum입니다.
// 사용 이유: 처치, 대화, 수집 같은 조건 타입을 문자열이 아닌 안정적인 값으로 구분하기 위해 사용했습니다.
// 핵심 동작: QuestCondition.Parse 결과와 QuestRuntimeState 진행도 갱신에 사용됩니다.
// 연결 구조: QuestCondition, QuestRuntimeState
// =======================

public enum QuestConditionType
{
    Kill,
}
