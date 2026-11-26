using System;
using System.Collections;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어의 체력, 탄약, 무적, 피격/회복 이벤트를 관리하는 캐릭터 데이터 허브입니다.
// 사용 이유: PlayerController와 UI가 같은 상태 값을 공유하고 변경 이벤트를 받을 수 있도록 분리했습니다.
// 핵심 동작: 데미지 수신, 회복, 사망 판정, StatusChanged 이벤트 발행을 담당합니다.
// 연결 구조: PlayerController, PlayerStatusHUD, DamageSubject
// =======================

public class Player : MonoBehaviour, IDamageObserver
{
    [System.Serializable]
    public class PlayerStatus
    {
        [Header("기본 스탯")]
        public int hp = 100;
        public int maxHp = 100;
        public float walkSpeed = 2f;
        public float runSpeed = 3f;

        [Header("총알")]
        public int currentAmmo = 30;
        public int maxAmmo = 30;
    }

    [Header("Status")]
    public PlayerStatus status = new PlayerStatus();

    [Header("Animator")]
    public Animator animator;

    [Header("Weapon Points")]
    public Transform firePoint;
    public Transform aimPoint;

    [Header("Grenade")]
    public Transform grenadePoint;
    public GameObject equippedWeapon;

    public bool IsDead { get; set; }
    public bool IsReloading { get; set; }
    public bool IsAttacking { get; set; }
    public bool IsHoldingGrenade { get; set; }
    public bool IsInvincible { get; set; }

    private PlayerController controller;
    private Coroutine invincibleCoroutine;

    public event Action StatusChanged;
    // HP가 0이 되어 사망 처리되는 순간 한 번 발생합니다.
    public event Action Died;

    // 동작 메모: Unity가 오브젝트 생성 직후 호출합니다. 여기서는 컴포넌트 참조를 확보하고 초기 상태를 준비합니다.
    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        controller = GetComponent<PlayerController>();

        status.hp = status.maxHp;
        status.currentAmmo = status.maxAmmo;
        NotifyStatusChanged();
    }

    // 동작 메모: 오브젝트가 활성화될 때 호출됩니다. 이벤트 구독이나 런타임 목록 등록처럼 활성 상태에서만 필요한 연결을 시작합니다.
    private void OnEnable()
    {
        DamageSubject.EnemyDamage.Register(this);
    }

    // 동작 메모: 오브젝트가 비활성화될 때 호출됩니다. 이벤트 구독 해제나 런타임 목록 제거로 중복 호출과 누수를 막습니다.
    private void OnDisable()
    {
        DamageSubject.EnemyDamage.Unregister(this);
    }

    // 동작 메모: 매 프레임 호출됩니다. 입력, 타이머, 현재 상태처럼 프레임마다 변하는 값을 갱신합니다.
    private void Update()
    {
        transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
    }

    // 동작 메모: 데미지를 실제 HP 감소로 반영합니다. 사망 조건과 상태 전환도 이곳에서 함께 처리합니다.
    public void TakeDamage(int damage)
    {
        // Damaged/Get Up 상태와 추가 무적 시간에는 체력이 감소하지 않습니다.
        if (IsDead || IsInvincible) return;

        status.hp -= damage;
        if (status.hp > 0)
        {
            NotifyStatusChanged();
            return;
        }

        status.hp = 0;
        IsDead = true;
        NotifyStatusChanged();

        if (controller != null)
            controller.ChangeState(PlayerState.StateName.Dead);

        Died?.Invoke();
    }

    // 동작 메모: 쓰러짐 애니메이션이 끝난 뒤에도 잠깐 무적을 유지할 때 사용합니다.
    public void SetInvincibleForSeconds(float seconds)
    {
        if (invincibleCoroutine != null)
            StopCoroutine(invincibleCoroutine);

        if (seconds <= 0f)
        {
            IsInvincible = false;
            invincibleCoroutine = null;
            return;
        }

        IsInvincible = true;
        invincibleCoroutine = StartCoroutine(InvincibleRoutine(seconds));
    }

    // 동작 메모: 상태가 강제로 끊겼을 때 진행 중인 무적 타이머를 정리합니다.
    public void ClearInvincible()
    {
        if (invincibleCoroutine != null)
        {
            StopCoroutine(invincibleCoroutine);
            invincibleCoroutine = null;
        }

        IsInvincible = false;
    }

    // 동작 메모: Player 본체에서 실행되어 상태 오브젝트가 꺼져도 무적 시간이 유지됩니다.
    private IEnumerator InvincibleRoutine(float seconds)
    {
        yield return new WaitForSeconds(seconds);

        IsInvincible = false;
        invincibleCoroutine = null;
    }

    // 동작 메모: 회복 아이템 효과를 HP에 반영합니다. 사망 상태나 이미 최대 HP인 경우에는 실패를 반환합니다.
    public bool Heal(int amount)
    {
        if (IsDead || amount <= 0) return false;
        if (status.hp >= status.maxHp) return false;

        status.hp = Mathf.Min(status.hp + amount, status.maxHp);
        NotifyStatusChanged();
        return true;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void NotifyStatusChanged()
    {
        StatusChanged?.Invoke();
    }

    // 동작 메모: DamageSubject가 보낸 데미지 이벤트를 받습니다. Target이 자기 자신일 때만 실제 피해를 적용합니다.
    public void OnDamageNotified(DamageEventData damageEvent)
    {
        if (damageEvent.Target == null) return;
        if (!IsTargetSelf(damageEvent.Target)) return;

        int hpBeforeDamage = status.hp;
        TakeDamage(damageEvent.Amount);

        if (!IsDead && status.hp < hpBeforeDamage && controller != null)
            controller.EnterDamagedState();
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private bool IsTargetSelf(Transform target)
    {
        while (target != null)
        {
            if (target == transform)
                return true;

            target = target.parent;
        }

        return false;
    }

}
