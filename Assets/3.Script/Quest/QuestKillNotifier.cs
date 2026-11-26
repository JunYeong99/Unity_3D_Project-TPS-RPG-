using System;

// === Script Overview ===
// 담당 기능: 적 처치 이벤트를 퀘스트 시스템에 전달하는 정적 알림 허브입니다.
// 사용 이유: Enemy가 QuestManager를 직접 참조하지 않아도 처치 사실을 알릴 수 있도록 결합도를 낮추기 위해 사용했습니다.
// 핵심 동작: NotifyEnemyKilled를 호출하면 EnemyKilled 이벤트를 통해 QuestManager가 진행도를 갱신합니다.
// 연결 구조: Enemy, QuestMonster, QuestManager
// =======================

public static class QuestKillNotifier
{
    public static event Action<Enemy> EnemyKilled;

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public static void NotifyEnemyKilled(Enemy enemy)
    {
        EnemyKilled?.Invoke(enemy);
    }
}
