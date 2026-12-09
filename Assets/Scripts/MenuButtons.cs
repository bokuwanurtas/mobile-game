using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuButtons : MonoBehaviour
{
    [SerializeField] Button playButton;
    Button rewardButton;
    TMP_Text rewardLabel;
    const string PrivacyUrl = "https://github.com/bokuwanurtas/mobile-game/blob/master/PRIVACY.md";

    void Start()
    {
        if (playButton != null)
        {
            rewardButton = AddMenuButton("Shield", 70, ReleaseAds.ShowReward);
            rewardLabel = rewardButton.GetComponentInChildren<TMP_Text>(true);
            AddMenuButton("Privacy policy", -44, () => Application.OpenURL(PrivacyUrl));
            ReleaseAds.AvailabilityChanged += RefreshReward;
            RefreshReward();
        }
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayMenuMusic();
        }
    }

    Button AddMenuButton(string label, float y, UnityEngine.Events.UnityAction action)
    {
        var button = Instantiate(playButton, playButton.transform.parent);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(360, y);
        rect.sizeDelta = new Vector2(350, 90);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        var image = button.GetComponent<Image>();
        image.sprite = null;
        image.color = new Color(.12f, .17f, .25f, .95f);
        var text = button.GetComponentInChildren<TMP_Text>(true);
        text.gameObject.SetActive(true);
        text.enabled = true;
        text.color = Color.white;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18;
        text.fontSizeMax = 32;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(8, 4);
        text.rectTransform.offsetMax = new Vector2(-8, -4);
        text.text = label;
        return button;
    }

    public void RefreshReward()
    {
        if (rewardButton == null) return;
        bool shield = SaveManager.instance.data.hasShield;
        rewardButton.interactable = !shield && ReleaseAds.RewardReady;
        rewardLabel.text = shield ? "Shield equipped" :
            (ReleaseAds.RewardReady ? "Watch ad for shield" : "Shield ad unavailable");
    }

    void OnDestroy() => ReleaseAds.AvailabilityChanged -= RefreshReward;

    public void Play()
    {
        SceneManager.LoadScene("Level1");
    }

    public void Quit()
    {
        Application.Quit();
        Debug.Log("Quitting the game");
    }

    public void MainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
