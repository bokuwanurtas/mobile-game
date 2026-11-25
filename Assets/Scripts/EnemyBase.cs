using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    [Header("Vision")]
    public EnemyStats stats;                     
    public float eyeHeight = 0.3f;

    [Header("Look")]
    public bool artFacesRight = true;              
    public Color telegraphColor = Color.red;       
    public AudioClip windupClip;                   

    protected Rigidbody2D rb;
    protected SpriteRenderer sr;
    protected Transform player;
    protected Health playerHealth;
    protected int facing = 1;                      

    AudioSource src;
    Color normalColor;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        src = GetComponent<AudioSource>();
        normalColor = sr.color;

        // ищем игрока один раз, не в Update
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
        }
    }

    protected bool CanSeePlayer()
    {
        if (player == null || !sr.isVisible) return false;

        Vector2 eye = (Vector2)transform.position + Vector2.up * eyeHeight;
        Vector2 toPlayer = (Vector2)player.position - eye;

        if (toPlayer.magnitude > stats.visionRange) return false;
        if (Vector2.Angle(Vector2.right * facing, toPlayer) > stats.visionAngle / 2f) return false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(eye, toPlayer, stats.visionRange);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.isTrigger) continue;                    // монеты, пули
            if (hit.collider.gameObject == gameObject) continue;     // сам враг
            return hit.collider.CompareTag("Player");                // первое препятствие: игрок или стена
        }
        return false;
    }

    protected void Face(int dir)
    {
        if (dir == 0) return;
        facing = dir;
        sr.flipX = artFacesRight ? dir < 0 : dir > 0;
    }

    protected void FaceTowards(float x)
    {
        Face(x >= transform.position.x ? 1 : -1);
    }

    protected void Stop()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    protected void Telegraph(bool on)
    {
        sr.color = on ? telegraphColor : normalColor;
        if (on) Play(windupClip);
    }

    protected void Play(AudioClip clip)
    {
    if (AudioManager.instance != null)
        AudioManager.instance.PlaySound(clip);
    }   

    protected void DamagePlayer(int dmg)
    {
        if (playerHealth != null) playerHealth.TakeDamage(dmg);
    }

    void OnDrawGizmosSelected()
    {
        if (stats == null) return;

        Gizmos.color = Color.yellow;
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 forward = Vector3.right * facing;
        float half = stats.visionAngle / 2f;
        Gizmos.DrawLine(eye, eye + Quaternion.Euler(0, 0, half) * forward * stats.visionRange);
        Gizmos.DrawLine(eye, eye + Quaternion.Euler(0, 0, -half) * forward * stats.visionRange);
    }
}
