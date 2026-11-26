// === Script Overview ===
// 담당 기능: 플레이 중인 퀘스트의 현재 진행도와 완료 가능 여부를 보관합니다.
// 사용 이유: QuestData는 고정 정보로 두고, 처치 수 같은 변하는 값은 별도 상태로 관리하기 위해 사용했습니다.
// 핵심 동작: AddProgress로 조건에 맞는 Enemy 처치를 누적하고 IsReadyToComplete를 계산합니다.
// 연결 구조: QuestData, QuestCondition, QuestManager
// =======================

public class QuestRuntimeState
{
    public QuestData Data { get; }
    public QuestStatus Status { get; private set; }
    public int CurrentCount { get; private set; }

    public int RequiredCount => Data != null && Data.Condition != null ? Data.Condition.RequiredCount : 1;
    public bool IsReadyToComplete => Status == QuestStatus.ReadyToComplete || CurrentCount >= RequiredCount;

    public QuestRuntimeState(QuestData data)
    {
        Data = data;
        Status = QuestStatus.Accepted;
        CurrentCount = 0;
    }

    // 동작 메모: 목록이나 수량에 새 데이터를 추가하고 필요한 이벤트를 발생시킵니다.
    public bool AddProgress(Enemy enemy)
    {
        if (Data == null || Data.Condition == null) return false;
        if (Status != QuestStatus.Accepted) return false;
        if (!Data.Condition.MatchesEnemy(enemy)) return false;

        CurrentCount++;
        if (CurrentCount >= RequiredCount)
        {
            CurrentCount = RequiredCount;
            Status = QuestStatus.ReadyToComplete;
        }

        return true;
    }

}
