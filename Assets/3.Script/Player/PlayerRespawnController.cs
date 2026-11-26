using System;
using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 사망 후 체크포인트에서 재시작하고, 사망 횟수를 집계합니다.
// 사용 이유: 사망 시 상태가 그대로 멈추던 흐름을 튜토리얼에 맞는 재시작 흐름으로 바꾸기 위해 사용했습니다.
// 핵심 동작: Player.Died를 받아 사망 연출 후 상관 통신을 띄우고, 체크포인트로 이동해 HP/탄약을 회복하며 퀘스트 구역/보스전 상태를 되돌립니다.
// 연결 구조: Player, PlayerController, CheckpointZone, QuestMonsterSpawner, BossMonsterSpawner, DialogueUI
// =======================

public class PlayerRespawnController : MonoBehaviour
{
    // 마지막 단계의 결과 화면에서 사용하는 사망 횟수입니다.
    public static int DeathCount { get; private set; }
    public static event Action<int> DeathCountChanged;

    private static CheckpointZone currentCheckpoint;

    [Header("Timing")]
    // 사망 연출(쓰러지는 애니메이션)을 보여주는 시간입니다.
    [SerializeField] private float deathAnimationSeconds = 2.5f;
    // 상관 통신을 띄운 뒤 실제로 재시작하기까지의 시간입니다.
    [SerializeField] private float rebootDelaySeconds = 1.5f;
    [SerializeField] private float respawnInvincibleSeconds = 2f;

    [Header("Message")]
    [SerializeField] private string rebootMessage = "시뮬레이션 재가동.";

    private Player player;
    private PlayerController controller;
    private CharacterController characterController;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool isRespawning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        DeathCount = 0;
        DeathCountChanged = null;
        currentCheckpoint = null;
    }

    public static void SetCheckpoint(CheckpointZone checkpoint)
    {
        currentCheckpoint = checkpoint;
    }

    private void Awake()
    {
        // 씬을 다시 시작하면 사망 횟수와 체크포인트를 초기화합니다.
        DeathCount = 0;
        currentCheckpoint = null;

        player = GetComponent<Player>();
        controller = GetComponent<PlayerController>();
        characterController = GetComponent<CharacterController>();

        // 체크포인트를 지나기 전에 사망하면 시작 위치에서 재시작합니다.
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    private void OnEnable()
    {
        if (player != null)
            player.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        if (player != null)
            player.Died -= OnPlayerDied;
    }

    private void OnPlayerDied()
    {
        if (isRespawning) return;

        DeathCount++;
        DeathCountChanged?.Invoke(DeathCount);

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;

        yield return new WaitForSeconds(Mathf.Max(deathAnimationSeconds, 0f));

        DialogueUI.ShowCommander(rebootMessage);
        yield return new WaitForSeconds(Mathf.Max(rebootDelaySeconds, 0f));

        // 보스전 중 사망했는지는 이동하기 전에 판단합니다.
        BossMonsterSpawner bossSpawner = FindAnyObjectByType<BossMonsterSpawner>();
        bool bossFight = bossSpawner != null && bossSpawner.IsBossFightActive;

        Vector3 position = startPosition;
        Quaternion rotation = startRotation;

        CheckpointZone checkpoint = currentCheckpoint;
        if (bossFight)
        {
            // 보스전은 보스룸 입구 앞(퇴로가 막히기 전 위치)에서 재시작합니다.
            CheckpointZone bossCheckpoint = CheckpointZone.FindByType(CheckpointZone.CheckpointType.BossRoom);
            if (bossCheckpoint != null)
                checkpoint = bossCheckpoint;

            bossSpawner.ResetForRetry();
        }
        else
        {
            QuestMonsterSpawner[] questSpawners = FindObjectsByType<QuestMonsterSpawner>(FindObjectsSortMode.None);
            for (int i = 0; i < questSpawners.Length; i++)
                questSpawners[i].ResetMonstersForPlayerRespawn();
        }

        if (checkpoint != null)
        {
            position = checkpoint.RespawnPosition;
            rotation = checkpoint.RespawnRotation;
        }

        TeleportTo(position, rotation);
        RestorePlayer();

        // 구역 안/밖 판정은 순간이동 후 Trigger 이벤트로 다시 계산되도록 카운트를 초기화합니다.
        if (bossSpawner != null)
            bossSpawner.OnPlayerRespawned();

        QuestMonsterSpawner[] spawners = FindObjectsByType<QuestMonsterSpawner>(FindObjectsSortMode.None);
        for (int i = 0; i < spawners.Length; i++)
            spawners[i].OnPlayerRespawned();

        isRespawning = false;
    }

    private void TeleportTo(Vector3 position, Quaternion rotation)
    {
        bool controllerWasEnabled = characterController != null && characterController.enabled;
        if (characterController != null)
            characterController.enabled = false;

        transform.SetPositionAndRotation(position, rotation);

        if (characterController != null)
            characterController.enabled = controllerWasEnabled;

        Physics.SyncTransforms();
    }

    // HP와 탄약을 최대치로 회복하고 이동 상태로 복귀시킵니다.
    private void RestorePlayer()
    {
        player.status.hp = player.status.maxHp;
        player.status.currentAmmo = player.status.maxAmmo;
        player.IsDead = false;
        player.IsAttacking = false;
        player.IsReloading = false;
        player.IsHoldingGrenade = false;

        if (player.animator != null)
            player.animator.ResetTrigger("Dead");

        player.NotifyStatusChanged();
        player.SetInvincibleForSeconds(respawnInvincibleSeconds);

        if (controller != null)
            controller.ChangeState(PlayerState.StateName.Move);

        // 사망 상태에서 풀린 커서를 전투용 상태로 되돌립니다. 다른 UI가 입력을 막고 있다면 건드리지 않습니다.
        if (!GameInputState.IsGameplayBlocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
