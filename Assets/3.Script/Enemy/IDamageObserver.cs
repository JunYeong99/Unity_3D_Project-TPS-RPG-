// === Script Overview ===
// 담당 기능: 데미지 이벤트를 받을 수 있는 대상이 구현해야 하는 공통 인터페이스입니다.
// 사용 이유: Enemy, Boss, Player처럼 서로 다른 객체가 같은 데미지 시스템에 참여하도록 계약을 통일하기 위해 사용했습니다.
// 핵심 동작: OnDamageEvent를 통해 DamageEventData를 받고, 대상 여부와 실제 피해 적용은 각 클래스가 판단합니다.
// 연결 구조: DamageSubject, DamageEventData, Enemy, BossMonster, Player
// =======================

public interface IDamageObserver
{
    void OnDamageNotified(DamageEventData damageEvent);
}
