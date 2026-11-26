using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-1000)]
// === Script Overview ===
// 담당 기능: 씬 실행에 필요한 매니저와 기본 UI 오브젝트를 런타임에 보장합니다.
// 사용 이유: 테스트 씬에서 매니저 배치가 빠져도 프로젝트 기능이 동작하도록 초기화 실패 가능성을 줄이기 위해 사용했습니다.
// 핵심 동작: Awake/Start 시점에 ItemManager, InventoryManager, QuestManager, EventSystem, 상호작용 컨트롤러를 확인하고 없으면 생성합니다.
// 연결 구조: ItemManager, InventoryManager, QuestManager, RuntimeUiFactory, PlayerInteractionController
// =======================

public class GameRuntimeBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private static void CreateBootstrap()
    {
        if (FindAnyObjectByType<GameRuntimeBootstrap>() != null) return;

        GameObject bootstrap = new GameObject("GameRuntimeBootstrap");
        bootstrap.AddComponent<GameRuntimeBootstrap>();
    }

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        EnsureManager<ItemManager>("ItemManager");
        EnsureManager<InventoryManager>("InventoryManager");
        EnsureManager<QuestManager>("QuestManager");
        EnsureManager<TutorialControlsUI>("TutorialControlsUI");
        EnsureManager<TutorialResultUI>("TutorialResultUI");
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        EnsureEventSystem();
        EnsurePlayerInteractionController();
        EnsurePlayerRespawnController();
    }

    private static T EnsureManager<T>(string objectName) where T : Component
    {
        T existing = FindAnyObjectByType<T>();
        if (existing != null)
            return existing;

        GameObject managerObject = new GameObject(objectName);
        return managerObject.AddComponent<T>();
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    // 사망 시 체크포인트 재시작을 담당하는 컨트롤러를 Player에 보장합니다.
    private static void EnsurePlayerRespawnController()
    {
        Player player = FindAnyObjectByType<Player>();
        if (player == null) return;

        if (player.GetComponent<PlayerRespawnController>() == null)
            player.gameObject.AddComponent<PlayerRespawnController>();
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private static void EnsurePlayerInteractionController()
    {
        Player player = FindAnyObjectByType<Player>();
        if (player == null) return;

        if (player.GetComponent<PlayerInteractionController>() == null)
            player.gameObject.AddComponent<PlayerInteractionController>();
    }
}
