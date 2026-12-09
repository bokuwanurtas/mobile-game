using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

public class Shooter : MonoBehaviour
{
    public GameObject bulletPrefab; // перетащи префаб пули в инспекторе
    PlayerStats stats;
    float nextShot;                 // время, когда можно стрелять снова

    SpriteRenderer sr;

    public AudioClip shootClip;
    AudioSource src;

    private PlayerInput playerInput;
    private InputAction fireAction;
    private ObjectPool<Bullet> bullets;

    void Start()
    {
        stats = GetComponent<Player2D>().stats;
        sr = GetComponent<SpriteRenderer>();
        src = GetComponent<AudioSource>();
        playerInput = GetComponent<PlayerInput>();
        fireAction = playerInput.actions["Fire"];
        bullets = new ObjectPool<Bullet>(
            () => Instantiate(bulletPrefab).GetComponent<Bullet>(),
            actionOnRelease: bullet => bullet.gameObject.SetActive(false),
            actionOnDestroy: bullet =>
            {
                if (bullet != null) Destroy(bullet.gameObject);
            });
    }

    void Update()
    {
        if (Time.timeScale > 0f && fireAction.WasPressedThisFrame() && Time.time >= nextShot){
            nextShot = Time.time + stats.shootCooldown;

            Quaternion rotation = sr.flipX
                ? Quaternion.Euler(0, 0, 180)
                : Quaternion.identity;

            bullets.Get().Launch(bullets, stats, transform.position, rotation);
            src.PlayOneShot(shootClip);
        }
    }

    void OnDestroy() => bullets?.Clear();
}



