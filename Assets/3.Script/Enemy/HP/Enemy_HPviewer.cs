using UnityEngine;
using UnityEngine.UI;

// === Script Overview ===
// 담당 기능: Enemy의 체력 변경 이벤트를 받아 HP 바 표시를 갱신합니다.
// 사용 이유: 전투 로직과 UI 갱신을 분리해 Enemy가 직접 Slider를 알지 않아도 되게 하기 위해 사용했습니다.
// 핵심 동작: Enemy.HealthChanged를 구독하고 현재 HP 비율을 Slider/Image에 반영합니다.
// 연결 구조: Enemy, Enemy_HPPosition, EnemyHealthBarSpawner
// =======================

public class Enemy_HPviewer : MonoBehaviour
{
    [SerializeField] private Enemy enemy;
    [SerializeField] private Slider slider;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (slider == null)
            slider = GetComponentInChildren<Slider>(true);
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        Subscribe(false);
    }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public void Initialize(Enemy targetEnemy, Slider targetSlider)
    {
        Subscribe(false);
        enemy = targetEnemy;
        slider = targetSlider;
        Subscribe(true);
        Refresh();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void Subscribe(bool subscribe)
    {
        if (enemy == null)
            return;

        enemy.HealthChanged -= Refresh;
        if (subscribe)
            enemy.HealthChanged += Refresh;
    }

    // 동작 메모: 현재 데이터 상태를 다시 읽어 UI나 캐시 값을 최신 상태로 맞춥니다.
    private void Refresh()
    {
        if (enemy == null || slider == null)
            return;

        float maxHp = Mathf.Max(enemy.MaxHp, 1);
        slider.value = Mathf.Clamp01(enemy.CurrentHp / maxHp);

        if (enemy.IsDead || enemy.CurrentHp <= 0)
            gameObject.SetActive(false);
    }
}
