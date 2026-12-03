using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class BossHealth : MonoBehaviour
{
    public BossStats stats;   // BossStats.asset
    public int hp;
    public TextMeshProUGUI hpText;
    bool defeated;
    Image hpBar;
    Sprite[] hpSprites = new Sprite[6];

    void CreateHealthBar()
    {
        if (hpText == null) return;
        for (int i = 0; i < 6; i++) { var sprites = Resources.LoadAll<Sprite>("PolishUI/hp" + i); if (sprites.Length > 0) hpSprites[i] = sprites[0]; }
        var go = new GameObject("Boss Health Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(hpText.transform, false);
        go.transform.SetAsFirstSibling();
        hpBar = go.GetComponent<Image>();
        hpBar.raycastTarget = false;
        var r = hpBar.rectTransform;
        r.anchorMin = new Vector2(0.08f, 0.05f);
        r.anchorMax = new Vector2(0.92f, 0.30f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        hpText.raycastTarget = false;
    }

    public void Start(){
        hp = stats.maxHp;
        CreateHealthBar();
        UpdateHP();
    }
    public void TakeDamage(int damage)
    {
        if (defeated) return;
        hp = Mathf.Max(0, hp - damage);
        JuicePass.Impact(GetComponent<SpriteRenderer>(), transform.position, true);
        UpdateHP();


        if (hp <= 0)
        {
            defeated = true;
            JuicePass.Burst(JuicePass.Moment.Death, transform.position);
            JuicePass.Burst(JuicePass.Moment.Win, transform.position + Vector3.up * .5f);
            var attack = GetComponent<BossAttack>();
            if (attack != null) { attack.CancelInvoke(); attack.enabled = false; }
            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlayWin();
            }

            LevelController.instance.CompleteLevel(stats.killScore);
            StartCoroutine(ShowWin());
        }


    }
    IEnumerator ShowWin()
    {
        yield return new WaitForSecondsRealtime(.85f);
        SceneManager.LoadScene("WinScreen");
    }
    public void UpdateHP(){
        if (hpBar != null) hpBar.sprite = hpSprites[Mathf.Clamp(Mathf.CeilToInt(5f * hp / Mathf.Max(1, stats.maxHp)), 0, 5)];
        if (hpText != null) hpText.text = "Boss HP: " + hp + "/" + stats.maxHp;
    }
}
