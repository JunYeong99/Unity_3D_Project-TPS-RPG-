using UnityEngine;
using System.Collections.Generic;

// === Script Overview ===
// 담당 기능: 플레이어 주변의 상호작용 대상을 감지하고 입력 시 상호작용을 실행합니다.
// 사용 이유: NPC나 오브젝트가 늘어나도 플레이어 입력 처리는 한 곳에서 관리하기 위해 사용했습니다.
// 핵심 동작: Trigger 범위의 대상 목록을 관리하고 가장 가까운 대상의 프롬프트와 Interact 호출을 처리합니다.
// 연결 구조: NpcQuestGiver, InteractionPromptUI, GameInputState
// =======================

public class PlayerInteractionController : MonoBehaviour
{
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float scanInterval = 0.12f;

    private NpcQuestGiver currentNpc;
    private float scanTimer;

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        if (GameInputState.IsGameplayBlocked)
        {
            currentNpc = null;
            InteractionPromptUI.Instance?.Hide();
            return;
        }

        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            currentNpc = FindNearestNpc();
            scanTimer = scanInterval;
        }

        if (currentNpc != null)
        {
            InteractionPromptUI.Instance?.Show(currentNpc.PromptText);

            if (Input.GetKeyDown(KeyCode.F))
                currentNpc.Interact(transform);
        }
        else
        {
            InteractionPromptUI.Instance?.Hide();
        }
    }

    // 동작 메모: 필요한 오브젝트나 컴포넌트를 찾아 캐시합니다. 인스펙터 참조가 비어 있을 때의 보조 경로입니다.
    private NpcQuestGiver FindNearestNpc()
    {
        IReadOnlyList<NpcQuestGiver> npcs = NpcQuestGiver.ActiveNpcs;
        NpcQuestGiver nearest = null;
        float nearestSqrDistance = interactDistance * interactDistance;

        for (int i = 0; i < npcs.Count; i++)
        {
            NpcQuestGiver npc = npcs[i];
            if (npc == null || !npc.isActiveAndEnabled) continue;
            if (!npc.CanInteract(transform, interactDistance)) continue;

            Vector3 offset = npc.transform.position - transform.position;
            offset.y = 0f;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > nearestSqrDistance) continue;

            nearestSqrDistance = sqrDistance;
            nearest = npc;
        }

        return nearest;
    }
}
