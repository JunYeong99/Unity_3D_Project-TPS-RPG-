using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 퀘스트 진행 상태에 따라 퀘스트 몬스터를 생성하고 전투 구역을 관리합니다.
// 사용 이유: 퀘스트가 활성화되었을 때만 관련 몬스터가 등장하도록 스폰 조건을 분리하기 위해 사용했습니다.
// 핵심 동작: QuestManager 상태와 플레이어 진입 여부를 확인해 몬스터를 생성하거나 비활성화합니다.
// 연결 구조: QuestManager, QuestMonster, NpcQuestGiver
// =======================

public class QuestMonsterSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Wave
    {
        [Tooltip("이 웨이브에서 몬스터를 생성할 위치입니다. 한 곳당 한 마리가 생성됩니다.")]
        public Transform[] spawnPoints;

        [Tooltip("웨이브 시작 시 상관 통신으로 표시할 문구입니다. 비워 두면 표시하지 않습니다. 첫 웨이브는 즉시 생성되므로 사용되지 않습니다.")]
        public string announcement;
    }

    [SerializeField] private string questKey = "quest_enemy_3";
    [SerializeField] private QuestMonster questMonsterPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform player;

    [Header("Waves")]
    // 비워 두면 spawnPoints로 기본 웨이브(1차: [0] 1마리, 2차: [1],[2] 2마리)를 만듭니다.
    [SerializeField] private Wave[] waves;
    [SerializeField] private GameObject spawnEffectPrefab;
    [SerializeField] private float effectLifetime = 2f;
    // 다음 웨이브 시작 후 몬스터가 생성되기까지의 지연 시간(초)입니다.
    [SerializeField] private float spawnDelaySeconds = 1f;

    [Header("Not Accepted Yet")]
    [SerializeField] private string notAcceptedMessage = "아직 과제를 받지 않았다. 먼저 내게 오라.";

    private readonly List<QuestMonster> spawnedMonsters = new List<QuestMonster>();
    // 웨이브 단계: 0 미생성, 1 1차 생성됨, 2 2차 생성됨
    private int waveStage;
    private bool nextWavePending;
    private bool spawningWave;
    private List<Wave> resolvedWaves;
    private readonly HashSet<QuestMonster> currentWaveAlive = new HashSet<QuestMonster>();
    private readonly Dictionary<QuestMonster, Transform> spawnPointOf = new Dictionary<QuestMonster, Transform>();
    private int playerStayCount;

    // 동작 메모: Trigger Collider가 처음 겹쳤을 때 호출됩니다. 진입 순간에 필요한 상호작용이나 데미지 판정을 처리합니다.
    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerStayCount++;

        // 구역에 들어온 순간(나갔다 다시 들어올 때마다) 퀘스트 수락 전이면 상관 통신으로 안내합니다.
        if (playerStayCount == 1 && IsQuestNotAcceptedYet())
            DialogueUI.ShowCommander(notAcceptedMessage);

        TryActivateQuestRoom();
    }

    // 동작 메모: Trigger Collider가 범위에서 빠져나갈 때 호출됩니다. 방 활성화나 상호작용 상태를 해제합니다.
    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerStayCount = Mathf.Max(0, playerStayCount - 1);
        if (playerStayCount == 0)
            SetQuestRoomActive(false);
    }

    private void OnEnable()
    {
        QuestKillNotifier.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        QuestKillNotifier.EnemyKilled -= OnEnemyKilled;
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
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private void OnQuestsChanged()
    {
        if (playerStayCount > 0)
            TryActivateQuestRoom();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsPlayer(Collider other)
    {
        if (other == null || !HasTagInParent(other.transform, "Player")) return false;

        if (player == null)
            player = GetTaggedParent(other.transform, "Player");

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

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool HasTagInParent(Transform target, string tagName)
    {
        return GetTaggedParent(target, tagName) != null;
    }

    // 동작 메모: 성공 여부가 필요한 작업을 시도하고 bool 결과로 호출자에게 알려줍니다.
    private void TryActivateQuestRoom()
    {
        if (!CanSpawnForQuest())
        {
            SetQuestRoomActive(false);
            return;
        }

        SpawnFirstWave();
        TryStartNextWave();
        SetQuestRoomActive(true);
    }

    // 퀘스트를 아직 수락하지 않았고 이미 완료한 것도 아닌 상태입니다.
    private bool IsQuestNotAcceptedYet()
    {
        if (string.IsNullOrWhiteSpace(questKey)) return false;

        QuestManager questManager = QuestManager.Instance;
        if (questManager == null) return false;

        return questManager.GetQuestState(questKey) == null && !questManager.IsQuestCompleted(questKey);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool CanSpawnForQuest()
    {
        if (string.IsNullOrWhiteSpace(questKey))
            return true;

        QuestManager questManager = QuestManager.Instance;
        if (questManager == null)
            return false;

        QuestRuntimeState state = questManager.GetQuestState(questKey);
        return state != null && state.Status == QuestStatus.Accepted;
    }

    // 웨이브 단계 값(waveStage)을 기준으로 첫 웨이브를 즉시 생성합니다. 이후 웨이브는 처치 이벤트로 이어집니다.
    private void SpawnFirstWave()
    {
        if (waveStage != 0 || spawningWave || questMonsterPrefab == null) return;

        List<Wave> activeWaves = GetWaves();
        if (activeWaves.Count == 0) return;

        SpawnWaveMonsters(activeWaves[0]);
        waveStage = 1;
    }

    // 현재 웨이브를 모두 처치해 다음 웨이브가 대기 중이면 시작을 시도합니다.
    // 플레이어가 구역 밖이거나 퀘스트 조건이 맞지 않으면 보류하고, 다시 구역에 들어올 때 이어서 시작합니다.
    private void TryStartNextWave()
    {
        if (!nextWavePending || spawningWave) return;
        if (playerStayCount <= 0) return;
        if (!CanSpawnForQuest()) return;

        List<Wave> activeWaves = GetWaves();
        if (waveStage >= activeWaves.Count)
        {
            nextWavePending = false;
            return;
        }

        StartCoroutine(SpawnNextWaveRoutine(activeWaves[waveStage]));
    }

    // 이펙트 표시 -> 상관 통신 -> 지연 -> 몬스터 생성 순서로 다음 웨이브를 시작합니다.
    private IEnumerator SpawnNextWaveRoutine(Wave wave)
    {
        spawningWave = true;
        nextWavePending = false;

        SpawnEffects(wave);

        if (!string.IsNullOrWhiteSpace(wave.announcement))
            DialogueUI.ShowCommander(wave.announcement);

        yield return new WaitForSeconds(Mathf.Max(spawnDelaySeconds, 0f));

        SpawnWaveMonsters(wave);
        waveStage++;
        spawningWave = false;
    }

    private void SpawnEffects(Wave wave)
    {
        if (spawnEffectPrefab == null || wave.spawnPoints == null) return;

        for (int i = 0; i < wave.spawnPoints.Length; i++)
        {
            Transform point = wave.spawnPoints[i];
            if (point == null) continue;

            GameObject effect = Instantiate(spawnEffectPrefab, point.position, point.rotation);
            Destroy(effect, Mathf.Max(effectLifetime, 0.1f));
        }
    }

    private void SpawnWaveMonsters(Wave wave)
    {
        if (questMonsterPrefab == null || wave.spawnPoints == null) return;

        currentWaveAlive.Clear();

        for (int i = 0; i < wave.spawnPoints.Length; i++)
        {
            Transform point = wave.spawnPoints[i];
            if (point == null) continue;

            QuestMonster monster = Instantiate(questMonsterPrefab, point.position, point.rotation);
            monster.SetPlayer(player);
            monster.SpawnAt(point);

            // 구역 이탈 시 복귀 처리가 첫 웨이브와 똑같이 적용되도록 같은 목록에 추가합니다.
            spawnedMonsters.Add(monster);
            currentWaveAlive.Add(monster);
            spawnPointOf[monster] = point;

            // 지연 중에 플레이어가 구역을 벗어났다면 처음부터 대기(복귀) 상태로 둡니다.
            monster.SetQuestRoomActive(playerStayCount > 0);
        }
    }

    // 처치된 적이 현재 웨이브 목록에 있으면 남은 수를 확인하고, 0이 되면 다음 웨이브를 예약합니다.
    // 퀘스트 처치 카운트는 QuestManager가 처리하므로 여기서는 웨이브 진행만 다룹니다.
    private void OnEnemyKilled(Enemy enemy)
    {
        QuestMonster monster = enemy as QuestMonster;
        if (monster == null || !currentWaveAlive.Remove(monster)) return;
        if (currentWaveAlive.Count > 0) return;

        if (waveStage < GetWaves().Count)
        {
            nextWavePending = true;
            TryStartNextWave();
        }
    }

    // 인스펙터에 웨이브가 설정되어 있으면 그대로 쓰고, 비어 있으면 spawnPoints로 기본 웨이브를 만듭니다.
    // 기본값: 1차 spawnPoints[0] 1마리, 2차 spawnPoints[1], [2] 2마리.
    private List<Wave> GetWaves()
    {
        if (resolvedWaves != null) return resolvedWaves;

        resolvedWaves = new List<Wave>();
        if (waves != null && waves.Length > 0)
        {
            resolvedWaves.AddRange(waves);
            return resolvedWaves;
        }

        if (spawnPoints == null || spawnPoints.Length == 0) return resolvedWaves;

        resolvedWaves.Add(new Wave { spawnPoints = new[] { spawnPoints[0] } });

        if (spawnPoints.Length > 1)
        {
            Transform[] second = spawnPoints.Length > 2
                ? new[] { spawnPoints[1], spawnPoints[2] }
                : new[] { spawnPoints[1] };

            resolvedWaves.Add(new Wave { spawnPoints = second, announcement = "1차 제압 확인. 2개체 추가 투입한다." });
        }

        return resolvedWaves;
    }

    // 플레이어 사망 후 재시작할 때 호출됩니다. 이미 처치한 몬스터는 그대로 두고(처치 수 유지),
    // 살아 있는 몬스터는 체력을 채워 자신의 스폰 위치로 되돌립니다.
    public void ResetMonstersForPlayerRespawn()
    {
        for (int i = 0; i < spawnedMonsters.Count; i++)
        {
            QuestMonster monster = spawnedMonsters[i];
            if (monster == null || monster.IsDead) continue;
            if (!spawnPointOf.TryGetValue(monster, out Transform point) || point == null) continue;

            monster.SpawnAt(point);
            monster.SetQuestRoomActive(false);
        }
    }

    // 순간이동으로 구역 안/밖이 바뀌므로 체류 카운트를 초기화합니다. 구역 안이라면 Trigger Enter 이벤트가 다시 계산해 줍니다.
    public void OnPlayerRespawned()
    {
        playerStayCount = 0;
        SetQuestRoomActive(false);
    }

    // 동작 메모: 외부에서 전달받은 값으로 내부 상태나 표시 상태를 변경합니다.
    private void SetQuestRoomActive(bool isActive)
    {
        for (int i = 0; i < spawnedMonsters.Count; i++)
        {
            QuestMonster monster = spawnedMonsters[i];
            if (monster == null) continue;

            monster.SetQuestRoomActive(isActive);
        }
    }
}
