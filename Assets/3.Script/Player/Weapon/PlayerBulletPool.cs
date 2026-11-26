using System.Collections.Generic;
using UnityEngine;

// === Script Overview ===
// 담당 기능: 플레이어 총알을 미리 만들어 재사용하는 오브젝트 풀입니다.
// 사용 이유: 연속 사격 중 Instantiate/Destroy 비용과 GC 발생을 줄이기 위해 사용했습니다.
// 핵심 동작: 초기 크기만큼 총알을 생성하고, 비활성 총알을 꺼내거나 필요 시 확장합니다.
// 연결 구조: PlayerController, PlayerBullet
// =======================

public class PlayerBulletPool : MonoBehaviour
{
    [Header("Pool")]
    [SerializeField] private PlayerBullet bulletPrefab;
    [SerializeField] private int initialPoolSize = 20;
    [SerializeField] private bool expandWhenEmpty = true;
    [SerializeField] private Transform poolParent;

    private readonly Stack<PlayerBullet> bulletStack = new Stack<PlayerBullet>();
    private bool isInitialized;

    // 동작 메모: 외부에서 필요한 참조와 초기 값을 주입할 때 호출됩니다. 생성 직후 런타임 상태를 맞춥니다.
    public void Initialize(PlayerBullet prefab, int poolSize, bool canExpand)
    {
        if (isInitialized) return;

        bulletPrefab = prefab;
        initialPoolSize = Mathf.Max(1, poolSize);
        expandWhenEmpty = canExpand;

        if (bulletPrefab == null) return;

        if (poolParent == null)
        {
            GameObject parentObject = new GameObject("Bullet Pool");
            parentObject.transform.SetParent(transform);
            poolParent = parentObject.transform;
        }

        for (int i = 0; i < initialPoolSize; i++)
            ReturnBullet(CreateBullet());

        isInitialized = true;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    public PlayerBullet GetBullet(Vector3 position, Quaternion rotation)
    {
        if (bulletStack.Count == 0)
        {
            if (!expandWhenEmpty) return null;

            ReturnBullet(CreateBullet());
        }

        PlayerBullet bullet = bulletStack.Pop();
        bullet.transform.SetParent(null);
        bullet.transform.SetPositionAndRotation(position, rotation);
        bullet.gameObject.SetActive(true);
        return bullet;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public void ReturnBullet(PlayerBullet bullet)
    {
        if (bullet == null) return;

        bullet.SetPool(this);
        bullet.Stop();
        bullet.transform.SetParent(poolParent);
        bullet.gameObject.SetActive(false);

        if (!bulletStack.Contains(bullet))
            bulletStack.Push(bullet);
    }

    // 동작 메모: 런타임에 필요한 데이터, UI, 오브젝트를 생성하고 기본 설정을 적용합니다.
    private PlayerBullet CreateBullet()
    {
        PlayerBullet bullet = Instantiate(bulletPrefab, poolParent);
        bullet.SetPool(this);
        bullet.gameObject.SetActive(false);
        return bullet;
    }
}
