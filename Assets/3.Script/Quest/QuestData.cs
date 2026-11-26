using System;

[Serializable]
// === Script Overview ===
// 담당 기능: 퀘스트의 고정 데이터와 대사, 보상, 조건을 담는 클래스입니다.
// 사용 이유: 퀘스트 정의와 런타임 진행 상태를 분리해 같은 퀘스트 데이터를 안전하게 재사용하기 위해 사용했습니다.
// 핵심 동작: QuestManager가 TSV를 읽어 생성하고 QuestRuntimeState가 진행 상태와 함께 참조합니다.
// 연결 구조: QuestManager, QuestRuntimeState, NpcQuestGiver
// =======================

public class QuestData
{
    public string Key;
    public string Title;
    public string Description;
    public string Greeting;
    public string AcceptedText;
    public string InProgressText;
    public string CompleteText;
    public string CompletedText;
    public string RewardItemKey;
    public int RewardAmount = 1;
    public QuestCondition Condition;
}
