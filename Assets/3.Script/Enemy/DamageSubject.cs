using System.Collections.Generic;

// === Script Overview ===
// 담당 기능: 데미지 이벤트를 발행하고 Observer에게 전달하는 Subject 역할입니다.
// 사용 이유: 공격 오브젝트가 Player나 Enemy 구현을 직접 알 필요 없도록 결합도를 낮추기 위해 Observer 패턴을 사용했습니다.
// 핵심 동작: PlayerDamage와 EnemyDamage 채널을 나누고 Register/Unregister/Notify로 피해 흐름을 관리합니다.
// 연결 구조: IDamageObserver, Enemy, BossMonster, PlayerBullet, GrenadeDamageHitbox
// =======================

public class DamageSubject
{
    private readonly List<IDamageObserver> observers = new List<IDamageObserver>();

    public static DamageSubject EnemyDamage { get; } = new DamageSubject();
    // 공격 주체별로 채널을 나누면 Player와 Enemy가 필요한 이벤트만 구독할 수 있습니다.
    public static DamageSubject PlayerDamage { get; } = new DamageSubject();

    // 동작 메모: 관찰자나 대상을 목록에 등록합니다. 같은 대상이 중복 등록되지 않도록 방어합니다.
    public void Register(IDamageObserver observer)
    {
        if (observer == null || observers.Contains(observer)) return;
        observers.Add(observer);
    }

    // 동작 메모: 등록했던 관찰자나 대상을 목록에서 제거합니다. 비활성화 이후에도 이벤트가 전달되는 것을 막습니다.
    public void Unregister(IDamageObserver observer)
    {
        if (observer == null) return;
        observers.Remove(observer);
    }

    // 동작 메모: 등록된 관찰자에게 이벤트 데이터를 전달합니다. null 대상은 정리하며 뒤에서 앞으로 순회합니다.
    public void Notify(DamageEventData damageEvent)
    {
        // 알림 중 Observer가 해제되어도 인덱스가 밀리지 않도록 뒤에서부터 순회합니다.
        for (int i = observers.Count - 1; i >= 0; i--)
        {
            IDamageObserver observer = observers[i];
            if (observer == null)
            {
                observers.RemoveAt(i);
                continue;
            }

            observer.OnDamageNotified(damageEvent);
        }
    }
}
