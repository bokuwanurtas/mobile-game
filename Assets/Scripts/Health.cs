using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class Health : MonoBehaviour
{
    public int hp;
    PlayerStats stats;

    bool invincible;
    bool dying;
    SpriteRenderer sr;

    public AudioClip hurtClip;
    AudioSource src;

    public TextMeshProUGUI hpText;

    public Image[] hearts;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        src = GetComponent<AudioSource>();
        stats = GetComponent<Player2D>().stats;
        hp = stats.maxHp;
        UpdateHearts();
    }

    public void TakeDamage(int dmg)
    {
        if (invincible || dying || GetComponent<Player2D>().IsExiting) return;
        var save = SaveManager.instance;
        if (dmg > 0 && save.data.hasShield)
        {
            save.data.hasShield = false;
            save.Save();
            JuicePass.Burst(JuicePass.Moment.Pickup, transform.position);
            StartCoroutine(Invincibility());
            return;
        }

        hp = Mathf.Max(0, hp - dmg);
        JuicePass.Impact(sr, transform.position, true);
        UpdateHearts();
        if (AudioManager.instance != null)
            AudioManager.instance.PlaySound(hurtClip);

        if (hp <= 0) GameOver();
        else StartCoroutine(Invincibility());
    }

    public void Heal(int amount)
    {
        if (dying) return;
        hp = Mathf.Clamp(hp + amount, 0, stats.maxHp);
        UpdateHearts();
    }

    IEnumerator Invincibility()
    {
        invincible = true;
        yield return new WaitForSecondsRealtime(.12f);

        for (int i = 0; i < stats.blinkCount; i++)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(stats.blinkDelay);
        }

        sr.enabled = true;
        invincible = false;
    }

    public void ForceDeath()
    {
        if (dying) return;
        hp = 0; UpdateHearts();
        GameOver();
    }

    void GameOver()
    {
        if (dying) return;
        dying = true;
        StopAllCoroutines();
        if (sr != null) sr.enabled = true;
        JuicePass.Burst(JuicePass.Moment.Death, transform.position);
        var player = GetComponent<Player2D>(); if (player != null) player.enabled = false;
        var shooter = GetComponent<Shooter>(); if (shooter != null) shooter.enabled = false;
        StartCoroutine(Death());
    }

    IEnumerator Death()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayDeath();
            AudioManager.instance.PlayLose();
        }

        yield return new WaitForSecondsRealtime(1.5f);

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].enabled = i < hp;
        }
    }
}
