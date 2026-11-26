using UnityEngine;

// === Script Overview ===
// 담당 기능: 보스 Taunt 패턴의 위험 범위를 플레이어에게 미리 보여주는 경고 표시입니다.
// 사용 이유: 낙하 공격처럼 피해야 하는 패턴은 전조가 있어야 공정하게 대응할 수 있어 시각 피드백으로 사용했습니다.
// 핵심 동작: 경고 오브젝트의 위치와 크기, 표시/숨김 상태를 갱신합니다.
// 연결 구조: BossMonster, BossTauntState
// =======================

public sealed class BossTauntWarningView
{
    private const int FallbackSegmentCount = 72;
    private const float GroundOffset = 0.03f;

    private readonly GameObject warningPrefab;
    private GameObject warningInstance;
    private LineRenderer fallbackLine;
    private Material fallbackMaterial;
    private float fallbackRadius = -1f;

    public BossTauntWarningView(GameObject warningPrefab)
    {
        this.warningPrefab = warningPrefab;
    }

    // 동작 메모: UI나 경고 오브젝트를 화면에 표시하고 필요한 표시 값을 갱신합니다.
    public void Show(Vector3 groundPosition, float radius)
    {
        EnsureInstance();
        if (warningInstance == null)
            return;

        Vector3 warningPosition = groundPosition;
        warningPosition.y += GroundOffset;
        warningInstance.transform.SetPositionAndRotation(warningPosition, Quaternion.identity);

        RebuildFallbackCircleIfNeeded(radius);
    }

    // 동작 메모: UI나 경고 오브젝트를 숨기거나 제거해 화면 상태를 정리합니다.
    public void Hide()
    {
        if (warningInstance != null)
            Object.Destroy(warningInstance);

        warningInstance = null;
        fallbackLine = null;
        fallbackRadius = -1f;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void Dispose()
    {
        Hide();

        if (fallbackMaterial != null)
            Object.Destroy(fallbackMaterial);

        fallbackMaterial = null;
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private void EnsureInstance()
    {
        if (warningInstance != null)
            return;

        if (warningPrefab != null)
        {
            warningInstance = Object.Instantiate(warningPrefab);
            return;
        }

        warningInstance = new GameObject("BossTauntWarningCircle");
        fallbackLine = warningInstance.AddComponent<LineRenderer>();
        fallbackLine.loop = true;
        fallbackLine.useWorldSpace = false;
        fallbackLine.positionCount = FallbackSegmentCount;
        fallbackLine.startWidth = 0.08f;
        fallbackLine.endWidth = 0.08f;
        fallbackLine.startColor = Color.red;
        fallbackLine.endColor = Color.red;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return;

        fallbackMaterial = new Material(shader);
        fallbackMaterial.color = Color.red;
        fallbackLine.material = fallbackMaterial;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void RebuildFallbackCircleIfNeeded(float radius)
    {
        if (fallbackLine == null)
            return;

        radius = Mathf.Max(radius, 0.1f);
        if (Mathf.Approximately(radius, fallbackRadius))
            return;

        fallbackRadius = radius;
        fallbackLine.positionCount = FallbackSegmentCount;
        for (int i = 0; i < FallbackSegmentCount; i++)
        {
            float angle = Mathf.PI * 2f * i / FallbackSegmentCount;
            Vector3 point = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            fallbackLine.SetPosition(i, point);
        }
    }
}
