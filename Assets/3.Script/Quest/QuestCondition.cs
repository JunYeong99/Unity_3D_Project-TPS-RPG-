using System;
using UnityEngine;

[Serializable]
// === Script Overview ===
// 담당 기능: 퀘스트 완료 조건을 파싱하고 진행도 계산에 사용할 데이터로 보관합니다.
// 사용 이유: 문자열 조건을 런타임에서 반복 해석하지 않고 구조화된 조건 객체로 쓰기 위해 사용했습니다.
// 핵심 동작: 예: kill:enemyKey:count 같은 텍스트를 QuestConditionType과 목표 수량으로 변환합니다.
// 연결 구조: QuestData, QuestRuntimeState, QuestManager
// =======================

public class QuestCondition
{
    public QuestConditionType Type;
    public string TargetKey;
    public int RequiredCount;
    public string Raw;

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    public static QuestCondition Parse(string rawCondition)
    {
        QuestCondition condition = new QuestCondition
        {
            Type = QuestConditionType.Kill,
            RequiredCount = 1,
            Raw = rawCondition,
        };

        if (string.IsNullOrWhiteSpace(rawCondition))
            return condition;

        string[] parts = rawCondition.Split('_');
        if (parts.Length == 1)
        {
            condition.TargetKey = parts[0];
            return condition;
        }

        int lastIndex = parts.Length - 1;
        if (int.TryParse(parts[lastIndex], out int requiredCount))
            condition.RequiredCount = Mathf.Max(1, requiredCount);
        else
            lastIndex = parts.Length;

        int targetStartIndex = 0;
        if (Enum.TryParse(parts[0], true, out QuestConditionType conditionType))
        {
            condition.Type = conditionType;
            targetStartIndex = 1;
        }

        int targetLength = Mathf.Max(0, lastIndex - targetStartIndex);
        condition.TargetKey = targetLength > 0
            ? string.Join("_", parts, targetStartIndex, targetLength)
            : rawCondition;

        return condition;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public bool MatchesEnemy(Enemy enemy)
    {
        if (enemy == null || Type != QuestConditionType.Kill) return false;
        if (string.IsNullOrWhiteSpace(TargetKey)) return true;

        string target = Normalize(TargetKey);
        if (target == Normalize(enemy.GetType().Name)) return true;
        if (target == Normalize(enemy.Type.ToString())) return true;

        if (enemy is QuestMonster && (target == "questenemy" || target == "questmonster"))
            return true;

        string objectName = enemy.name.Replace("(Clone)", string.Empty);
        return target == Normalize(objectName);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private static string Normalize(string value)
    {
        return (value ?? string.Empty)
            .Replace(" ", string.Empty)
            .Replace("_", string.Empty)
            .Trim()
            .ToLowerInvariant();
    }
}
