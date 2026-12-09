using UnityEngine;
using UnityEngine.Pool;

public class Bullet : MonoBehaviour
{
    IObjectPool<Bullet> pool;
    PlayerStats stats;
    Rigidbody2D body;
    float expiresAt;

    void Awake() => body = GetComponent<Rigidbody2D>();

    public void Launch(IObjectPool<Bullet> owner, PlayerStats shot, Vector3 position, Quaternion rotation)
    {
        pool = owner;
        stats = shot;
        expiresAt = Time.time + stats.bulletLifetime;
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
        body.position = position;
        body.rotation = rotation.eulerAngles.z;
        body.angularVelocity = 0f;
        body.linearVelocity = rotation * Vector3.right * stats.bulletSpeed;
    }

    void Update()
    {
        if (Time.time >= expiresAt) ReturnToPool();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (pool == null) return;
        if (other.TryGetComponent(out BossHealth boss)) boss.TakeDamage(stats.bulletDamage);
        else if (other.TryGetComponent(out EnemyHealth enemy)) enemy.TakeDamage(stats.bulletDamage);
        else return;
        ReturnToPool();
    }

    void ReturnToPool()
    {
        var owner = pool;
        pool = null;
        owner?.Release(this);
    }
}
