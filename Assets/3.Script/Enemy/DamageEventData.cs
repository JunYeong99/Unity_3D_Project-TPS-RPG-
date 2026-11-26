// === Script Overview ===
// 담당 기능: 데미지 이벤트에 필요한 공격자, 피격 대상, 수치, 위치 정보를 담는 전달 객체입니다.
// 사용 이유: 총알, 수류탄, 적 공격이 서로 다른 방식으로 발생해도 같은 형태로 피해 정보를 전달하기 위해 사용했습니다.
// 핵심 동작: DamageSubject가 Observer에게 이 데이터를 넘기면 각 대상이 자신에게 해당하는 피해인지 판단합니다.
// 연결 구조: DamageSubject, IDamageObserver, PlayerBullet, GrenadeDamageHitbox, Enemy
// =======================

using UnityEngine;

public readonly struct DamageEventData
{
    public readonly Transform Target;
    public readonly GameObject Source;
    public readonly int Amount;
    public readonly Vector3 HitPoint;
    public readonly Vector3 HitNormal;

    public DamageEventData(Transform target, GameObject source, int amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        Target = target;
        Source = source;
        Amount = amount;
        HitPoint = hitPoint;
        HitNormal = hitNormal;
    }
}
