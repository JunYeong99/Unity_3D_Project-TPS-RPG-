using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Serialization;

// === Script Overview ===
// 담당 기능: 퀘스트 완료와 BossRoom 진입 조건을 확인해 보스 조우 Timeline과 보스 생성을 제어합니다.
// 사용 이유: 보스가 바로 나타나는 대신 카메라/애니메이션 인트로 연출 후 전투가 시작되도록 연출과 전투 로직을 분리하기 위해 사용했습니다.
// 핵심 동작: PlayableDirector로 인트로 Timeline을 재생하고, 종료 후 SpawnOnce와 SetBossRoomActive로 보스전을 시작합니다.
// 연결 구조: QuestManager, PlayableDirector, BossMonster, BossHealthUI, Cinemachine Timeline
// =======================

public class BossMonsterSpawner : MonoBehaviour
{
    // 보스를 처치한 순간 한 번 발생합니다. (BossMonster는 QuestKillNotifier를 호출하지 않으므로 별도로 제공합니다.)
    public static event System.Action BossDefeated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        BossDefeated = null;
    }

    [SerializeField] private string requiredQuestKey = "quest_enemy_3";
    [FormerlySerializedAs("bossPrefab")]
    [SerializeField] private BossMonster bossMonsterPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject spawnPointEffect;
    [SerializeField] private Transform player;

    [Header("Intro Timeline")]
    // 보스 등장 카메라 컷과 애니메이션은 코드가 아니라 Timeline 자산에서 편집하기 위해 PlayableDirector로 재생합니다.
    [SerializeField] private PlayableDirector introTimelineDirector;
    [SerializeField] private Object[] objectsToActivateForIntroTimeline;
    [SerializeField] private Object[] objectsToDestroyAfterIntroTimeline;
    [SerializeField] private bool playIntroTimelineOnce = true;
    [SerializeField] private bool rewindIntroTimelineBeforePlay = true;

    [Header("Cutscene HUD")]
    // 비워 두면 씬에서 자동으로 찾습니다. 보스 체력바는 보스룸 활성화 시점에 BossHealthUI가 스스로 표시합니다.
    [SerializeField] private PlayerStatusHUD playerStatusHud;
    [SerializeField] private QuestLogUI questLogUi;

    [Header("Boss Death")]
    [SerializeField] private Object[] objectsToDestroyWhenBossDies;

    private BossMonster spawnedBoss;
    private bool hasSpawned;
    private bool hasPlayedIntroTimeline;
    private bool waitingForIntroTimeline;
    private bool isIntroTimelinePlaying;
    private bool bossDeathObjectsDestroyed;
    private bool cutsceneUiActive;
    private bool inventorySnapshotSaved;
    private bool retreatBlockersHidden;
    private readonly Dictionary<Transform, PoseSnapshot> retreatBlockerPoses = new Dictionary<Transform, PoseSnapshot>();

    private struct PoseSnapshot
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }
    private int playerStayCount;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        SetIntroTimelineObjectsActive(false);
    }

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerStayCount++;
        TryActivateBossRoom();
    }

    // 동작 메모: Trigger Collider가 범위에서 빠져나갈 때 호출됩니다. 방 활성화나 상호작용 상태를 해제합니다.
    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerStayCount = Mathf.Max(0, playerStayCount - 1);
        if (playerStayCount == 0)
            SetBossRoomActive(false);
    }

    // 동작 메모: 첫 프레임 직전에 호출됩니다. 다른 오브젝트의 Awake가 끝난 뒤 필요한 초기 연결과 상태 진입을 처리합니다.
    private void Start()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged += OnQuestsChanged;
    }

    // 동작 메모: 오브젝트가 파괴될 때 호출됩니다. 직접 만든 런타임 리소스나 남은 참조를 정리합니다.
    private void OnDestroy()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged -= OnQuestsChanged;

        if (spawnedBoss != null)
            spawnedBoss.HealthChanged -= OnSpawnedBossHealthChanged;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void OnQuestsChanged()
    {
        if (playerStayCount > 0)
            TryActivateBossRoom();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsPlayer(Collider other)
    {
        if (other == null) return false;

        Transform taggedPlayer = GetTaggedParent(other.transform, "Player");
        if (taggedPlayer == null) return false;

        player = taggedPlayer;

        return true;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private Transform GetTaggedParent(Transform target, string tagName)
    {
        while (target != null)
        {
            if (target.gameObject.tag == tagName)
                return target;

            target = target.parent;
        }

        return null;
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private void TryActivateBossRoom()
    {
        if (isIntroTimelinePlaying) return;

        if (!CanSpawnForQuest())
        {
            SetBossRoomActive(false);
            return;
        }

        // 보스룸에 처음 들어온 시점의 포션 수량을 저장해 두었다가 보스전 재시작 때 복원합니다.
        if (!inventorySnapshotSaved)
        {
            inventorySnapshotSaved = true;
            InventoryManager.Instance?.SaveSnapshot();
        }

        // 첫 조우에서는 보스를 바로 만들지 않고 인트로 Timeline을 먼저 재생합니다.
        if (!hasSpawned && TryPlayIntroTimeline())
        {
            waitingForIntroTimeline = true;
            return;
        }

        // 재시작 후 다시 들어온 경우: 인트로는 생략하고 퇴로를 막는 돌을 떨어진 상태로 되돌린 뒤 전투를 시작합니다.
        RestoreRetreatBlockers();
        SpawnOnce();
        SetBossRoomActive(true);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool CanSpawnForQuest()
    {
        if (string.IsNullOrWhiteSpace(requiredQuestKey))
            return true;

        QuestManager questManager = QuestManager.Instance;
        return questManager != null && questManager.IsQuestCompleted(requiredQuestKey);
    }

    // 동작 메모: 프리팹이나 투사체를 생성하고 위치, 회전, 소유자 정보를 초기화합니다.
    private bool SpawnOnce()
    {
        if (hasSpawned || bossMonsterPrefab == null || spawnPoint == null) return false;

        spawnedBoss = Instantiate(
            bossMonsterPrefab,
            spawnPoint.position,
            spawnPoint.rotation);

        spawnedBoss.SetPlayer(player);
        spawnedBoss.SpawnAt(spawnPoint);
        spawnedBoss.HealthChanged += OnSpawnedBossHealthChanged;

        if (spawnPointEffect != null)
            spawnPointEffect.SetActive(false);

        hasSpawned = true;
        return true;
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private bool TryPlayIntroTimeline()
    {
        if (introTimelineDirector == null) return false;
        if (playIntroTimelineOnce && hasPlayedIntroTimeline) return false;

        hasPlayedIntroTimeline = true;
        isIntroTimelinePlaying = true;
        SetIntroTimelineObjectsActive(true);

        if (rewindIntroTimelineBeforePlay)
            introTimelineDirector.time = 0;

        // Timeline 재생이 끝나는 시점은 Coroutine에서 기다린 뒤 실제 보스전을 시작합니다.
        BeginCutsceneUi();
        introTimelineDirector.Play();
        StartCoroutine(WaitForIntroTimeline());
        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private IEnumerator WaitForIntroTimeline()
    {
        PlayableDirector runningDirector = introTimelineDirector;

        // PlayableDirector 상태를 매 프레임 확인해 연출이 끝난 뒤에만 SpawnOnce를 호출합니다.
        while (runningDirector != null && runningDirector.state == PlayState.Playing)
            yield return null;

        isIntroTimelinePlaying = false;

        // 인트로가 끝난 시점의 돌(퇴로 차단물) 위치를 기록해 두어 재시작 시 같은 상태로 복원합니다.
        CaptureRetreatBlockerPoses();
        DestroyIntroTimelineObjects();

        if (waitingForIntroTimeline)
        {
            waitingForIntroTimeline = false;
            if (playerStayCount > 0)
            {
                SpawnOnce();
                SetBossRoomActive(true);
            }
        }

        // 보스 생성과 보스룸 활성화가 끝난 뒤(또는 보스를 생성하지 않고 끝난 경우에도) HUD를 복구합니다.
        EndCutsceneUi();
    }

    // 컷씬 시작: 플레이어 HUD와 퀘스트창을 숨기고 플레이어 입력을 GameInputState로 막습니다.
    private void BeginCutsceneUi()
    {
        if (cutsceneUiActive) return;
        cutsceneUiActive = true;

        if (playerStatusHud == null) playerStatusHud = FindAnyObjectByType<PlayerStatusHUD>();
        if (questLogUi == null) questLogUi = FindAnyObjectByType<QuestLogUI>();

        if (playerStatusHud != null) playerStatusHud.SetSuppressed(true);
        if (questLogUi != null) questLogUi.SetSuppressed(true);

        GameInputState.SetCutsceneActive(this, true);

        // 수류탄 준비/사격/회피 등 진행 중이던 상태는 기본 이동 상태로 정리합니다.
        PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
        if (controller != null && controller.Player != null && !controller.Player.IsDead)
            controller.ChangeState(PlayerState.StateName.Move);
    }

    // 컷씬 종료: HUD/퀘스트창을 다시 표시하고 입력 잠금을 해제합니다. 보스 체력바는 보스룸 활성화로 자동 표시됩니다.
    private void EndCutsceneUi()
    {
        if (!cutsceneUiActive) return;
        cutsceneUiActive = false;

        GameInputState.SetCutsceneActive(this, false);

        if (playerStatusHud != null) playerStatusHud.SetSuppressed(false);
        if (questLogUi != null) questLogUi.SetSuppressed(false);
    }

    private void OnDisable()
    {
        EndCutsceneUi();
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetIntroTimelineObjectsActive(bool isActive)
    {
        SetObjectsActive(objectsToDestroyAfterIntroTimeline, isActive);
        SetObjectsActive(objectsToActivateForIntroTimeline, isActive);
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetObjectsActive(Object[] targets, bool isActive)
    {
        if (targets == null) return;

        foreach (Object target in targets)
        {
            GameObject targetObject = GetTargetGameObject(target);
            if (targetObject == null || targetObject == gameObject) continue;

            targetObject.SetActive(isActive);
        }
    }

    // 동작 메모: 더 이상 필요하지 않은 런타임 오브젝트나 연출용 오브젝트를 제거합니다.
    private void DestroyIntroTimelineObjects()
    {
        DestroyObjects(objectsToDestroyAfterIntroTimeline);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void OnSpawnedBossHealthChanged()
    {
        if (spawnedBoss == null || !spawnedBoss.IsDead) return;

        spawnedBoss.HealthChanged -= OnSpawnedBossHealthChanged;
        DestroyBossDeathObjects();

        // 보스 처치를 알립니다. 클리어 연출/결과 화면이 이 이벤트를 사용합니다.
        BossDefeated?.Invoke();
    }

    // 동작 메모: 더 이상 필요하지 않은 런타임 오브젝트나 연출용 오브젝트를 제거합니다.
    private void DestroyBossDeathObjects()
    {
        if (bossDeathObjectsDestroyed) return;

        bossDeathObjectsDestroyed = true;
        DestroyObjects(objectsToDestroyWhenBossDies);
    }

    // 동작 메모: 더 이상 필요하지 않은 런타임 오브젝트나 연출용 오브젝트를 제거합니다.
    private void DestroyObjects(Object[] targets)
    {
        if (targets == null) return;

        foreach (Object target in targets)
        {
            if (target == null) continue;

            GameObject targetObject = GetTargetGameObject(target);
            if (targetObject != null)
            {
                if (targetObject == gameObject) continue;

                Destroy(targetObject);
                continue;
            }

            Destroy(target);
        }
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private GameObject GetTargetGameObject(Object target)
    {
        if (target == null) return null;
        if (target is GameObject targetObject) return targetObject;
        if (target is Component component) return component.gameObject;

        return null;
    }


    // 플레이어가 보스룸 안에서 보스와 싸우는 중인지 여부입니다. 사망 시 보스전 재시작 처리 여부를 정하는 데 사용합니다.
    public bool IsBossFightActive => spawnedBoss != null && !spawnedBoss.IsDead && spawnedBoss.PlayerInBossRoom;

    // 보스전 중 사망했을 때 호출됩니다. 보스 HP/패턴을 초기화하고, 퇴로를 막은 돌을 치우고, 포션 수량을 복원합니다.
    public void ResetForRetry()
    {
        if (spawnedBoss != null && !spawnedBoss.IsDead)
        {
            spawnedBoss.SpawnAt(spawnPoint);
            spawnedBoss.SetBossRoomActive(false);
        }

        ClearBossProjectiles();
        HideRetreatBlockers();

        if (inventorySnapshotSaved)
            InventoryManager.Instance?.RestoreSnapshot();
    }

    // 순간이동으로 구역 안/밖이 바뀌므로 체류 카운트를 초기화합니다. 구역 안이라면 Trigger Enter 이벤트가 다시 계산해 줍니다.
    public void OnPlayerRespawned()
    {
        playerStayCount = 0;
        SetBossRoomActive(false);
    }

    private void ClearBossProjectiles()
    {
        Missile[] missiles = FindObjectsByType<Missile>(FindObjectsSortMode.None);
        for (int i = 0; i < missiles.Length; i++)
            Destroy(missiles[i].gameObject);

        MissileBoss[] bigMissiles = FindObjectsByType<MissileBoss>(FindObjectsSortMode.None);
        for (int i = 0; i < bigMissiles.Length; i++)
            Destroy(bigMissiles[i].gameObject);
    }

    private void CaptureRetreatBlockerPoses()
    {
        retreatBlockerPoses.Clear();
        if (objectsToDestroyWhenBossDies == null) return;

        foreach (Object target in objectsToDestroyWhenBossDies)
        {
            GameObject targetObject = GetTargetGameObject(target);
            if (targetObject == null || targetObject == gameObject || !targetObject.activeInHierarchy) continue;

            Transform t = targetObject.transform;
            retreatBlockerPoses[t] = new PoseSnapshot { Position = t.localPosition, Rotation = t.localRotation, Scale = t.localScale };
        }
    }

    // 퇴로를 막은 돌을 비활성화합니다. (보스 처치 시에는 기존대로 Destroy됩니다.)
    private void HideRetreatBlockers()
    {
        foreach (KeyValuePair<Transform, PoseSnapshot> pair in retreatBlockerPoses)
        {
            if (pair.Key != null)
                pair.Key.gameObject.SetActive(false);
        }

        retreatBlockersHidden = retreatBlockerPoses.Count > 0;
    }

    // 치워 둔 돌을 인트로가 끝난 시점의 위치로 되돌리고 다시 활성화합니다.
    private void RestoreRetreatBlockers()
    {
        if (!retreatBlockersHidden) return;
        retreatBlockersHidden = false;

        foreach (KeyValuePair<Transform, PoseSnapshot> pair in retreatBlockerPoses)
        {
            if (pair.Key == null) continue;

            pair.Key.localPosition = pair.Value.Position;
            pair.Key.localRotation = pair.Value.Rotation;
            pair.Key.localScale = pair.Value.Scale;
            pair.Key.gameObject.SetActive(true);
        }
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetBossRoomActive(bool isActive)
    {
        if (spawnedBoss == null) return;

        spawnedBoss.SetBossRoomActive(isActive);
    }
}
