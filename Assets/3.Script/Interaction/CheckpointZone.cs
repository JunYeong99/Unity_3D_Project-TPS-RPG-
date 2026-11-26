using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어가 지나가면 현재 체크포인트로 등록되는 구역입니다.
// 사용 이유: 사망 후 재시작 위치를 씬에서 직접 배치해 정할 수 있게 하기 위해 사용했습니다.
// 핵심 동작: Trigger에 플레이어가 들어오면 PlayerRespawnController에 자신을 현재 체크포인트로 등록합니다.
// 연결 구조: PlayerRespawnController, BossMonsterSpawner(보스 재시작 위치), QuestMonsterSpawner
// =======================

public class CheckpointZone : MonoBehaviour
{
    public enum CheckpointType
    {
        QuestArea,
        BossRoom,
    }

    private static readonly List<CheckpointZone> allZones = new List<CheckpointZone>();

    [Header("Checkpoint")]
    [SerializeField] private CheckpointType type = CheckpointType.QuestArea;
    // 비워 두면 이 오브젝트의 위치/방향에서 재시작합니다.
    [SerializeField] private Transform respawnPoint;

    [Header("Trigger")]
    // 이 오브젝트에 Collider가 없을 때 자동으로 만드는 Trigger 크기입니다.
    [SerializeField] private Vector3 triggerCenter = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private Vector3 triggerSize = new Vector3(4f, 3f, 4f);

    public static IReadOnlyList<CheckpointZone> AllZones => allZones;
    public CheckpointType Type => type;
    public Vector3 RespawnPosition => respawnPoint != null ? respawnPoint.position : transform.position;
    public Quaternion RespawnRotation => respawnPoint != null ? respawnPoint.rotation : transform.rotation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        allZones.Clear();
    }

    private void Awake()
    {
        Collider zoneCollider = GetComponent<Collider>();
        if (zoneCollider == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = triggerCenter;
            box.size = triggerSize;
            zoneCollider = box;
        }

        zoneCollider.isTrigger = true;
    }

    private void OnEnable()
    {
        if (!allZones.Contains(this))
            allZones.Add(this);
    }

    private void OnDisable()
    {
        allZones.Remove(this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        PlayerRespawnController.SetCheckpoint(this);
    }

    private static bool IsPlayer(Collider other)
    {
        Transform target = other != null ? other.transform : null;
        while (target != null)
        {
            if (target.gameObject.tag == "Player")
                return true;

            target = target.parent;
        }

        return false;
    }

    // 지정한 타입의 체크포인트를 반환합니다. 없으면 null입니다.
    public static CheckpointZone FindByType(CheckpointType checkpointType)
    {
        for (int i = 0; i < allZones.Count; i++)
        {
            if (allZones[i] != null && allZones[i].type == checkpointType)
                return allZones[i];
        }

        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = type == CheckpointType.BossRoom ? new Color(1f, 0.5f, 0.1f, 0.9f) : new Color(0.2f, 0.9f, 0.4f, 0.9f);

        Gizmos.matrix = transform.localToWorldMatrix;
        if (GetComponent<Collider>() == null)
            Gizmos.DrawWireCube(triggerCenter, triggerSize);

        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawSphere(RespawnPosition + Vector3.up * 0.1f, 0.3f);
        Gizmos.DrawLine(RespawnPosition, RespawnPosition + RespawnRotation * Vector3.forward * 1.2f);
    }
}
