using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public int hp;
    public AudioClip hitClip;

    SpriteRenderer sr;
    EnemyStats stats;
    bool dying;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        stats = GetComponent<EnemyBase>().stats;
        hp = stats.maxHp;
    }

    public void TakeDamage(int dmg)
    {
        if (dying) return;
        hp -= dmg;
        JuicePass.Impact(sr, transform.position, false);

        if (hitClip != null)
            AudioSource.PlayClipAtPoint(hitClip, Camera.main.transform.position);

        if (hp <= 0)
        {
            dying = true;
            JuicePass.Burst(JuicePass.Moment.Death, transform.position);
            Destroy(gameObject);
            return;
        }

    }
}
