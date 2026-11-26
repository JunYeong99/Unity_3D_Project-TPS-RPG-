using UnityEngine;

// === Script Overview ===
// 담당 기능: 선행 퀘스트를 완료하기 전까지 보스룸 입구를 보이지 않는 벽으로 막고, 접근 시 상관 통신으로 안내합니다.
// 사용 이유: 튜토리얼 순서를 건너뛰고 보스룸에 들어가는 것을 막기 위해 사용했습니다.
// 핵심 동작: 벽 Collider를 켜 두고 플레이어가 가까이 오면 안내 문구를 한 번 표시하며, 퀘스트를 완료하면 벽을 비활성화합니다.
// 연결 구조: QuestManager(IsQuestCompleted, QuestsChanged), DialogueUI(ShowCommander), BossMonsterSpawner
// =======================

public class BossRoomGate : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField] private string requiredQuestKey = "quest_enemy_3";

    [Header("Wall")]
    // 비워 두면 이 오브젝트에 BoxCollider를 만들어 사용합니다. 오브젝트의 위치/회전/스케일로 입구를 맞춥니다.
    [SerializeField] private Collider wallCollider;
    [SerializeField] private Vector3 wallCenter = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private Vector3 wallSize = new Vector3(4f, 3f, 0.5f);

    [Header("Message")]
    [SerializeField] private string blockedMessage = "아직 1차 과제가 끝나지 않았다.";
    [SerializeField] private float messageDistance = 3f;
    [SerializeField] private Transform player;

    private bool wasPlayerNear;
    private bool opened;

    private void Awake()
    {
        if (wallCollider == null)
        {
            wallCollider = GetComponent<Collider>();

            if (wallCollider == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = wallCenter;
                box.size = wallSize;
                wallCollider = box;
            }
        }

        // 벽은 플레이어를 막아야 하므로 Trigger가 아니어야 합니다.
        wallCollider.isTrigger = false;
    }

    private void Start()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged += Refresh;

        Refresh();
    }

    private void OnDestroy()
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager != null)
            questManager.QuestsChanged -= Refresh;
    }

    private void Update()
    {
        if (opened || wallCollider == null) return;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null) return;

            player = playerObject.transform;
        }

        // 벽 표면과 플레이어의 수평 거리로 접근 여부를 판단합니다. 가까워지는 순간에만 한 번 표시합니다.
        Vector3 closest = wallCollider.ClosestPoint(player.position);
        Vector3 offset = player.position - closest;
        offset.y = 0f;
        bool isNear = offset.sqrMagnitude <= messageDistance * messageDistance;

        if (isNear && !wasPlayerNear)
            DialogueUI.ShowCommander(blockedMessage);

        wasPlayerNear = isNear;
    }

    // 선행 퀘스트를 완료하면 벽을 영구히 비활성화합니다.
    private void Refresh()
    {
        if (opened) return;

        // 퀘스트 키가 비어 있으면 막을 이유가 없으므로 바로 엽니다.
        if (!string.IsNullOrWhiteSpace(requiredQuestKey))
        {
            QuestManager questManager = QuestManager.Instance;
            if (questManager == null || !questManager.IsQuestCompleted(requiredQuestKey)) return;
        }

        opened = true;
        if (wallCollider != null)
            wallCollider.enabled = false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(wallCenter, wallSize);
    }
}
