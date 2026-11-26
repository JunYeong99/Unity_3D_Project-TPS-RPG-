using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 행동 상태들이 공통으로 따르는 기반 클래스입니다.
// 사용 이유: 각 행동의 Enter/Update/Exit 흐름을 통일해 상태 추가와 유지보수를 쉽게 하기 위해 사용했습니다.
// 핵심 동작: Initialize로 PlayerController를 받고 StateName으로 상태 맵에 등록됩니다.
// 연결 구조: PlayerController, Player 상태 클래스
// =======================

public abstract class PlayerState : MonoBehaviour
{
    public enum StateName
    {
        Move,
        Attack,
        Reloading,
        Dodge,
        Grenade,
        Damaged,
        Dead,
    }

    protected Player player;
    protected PlayerController controller;
    protected Animator animator;

    public abstract StateName Name { get; }

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public virtual void Initialize(PlayerController playerController)
    {
        controller = playerController;
        player = controller.Player;
        animator = player.animator;
        gameObject.SetActive(false);
    }

    public abstract void StateEnter();
    public abstract void StateUpdate();
    public abstract void StateExit();
}
