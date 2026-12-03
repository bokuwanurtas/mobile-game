using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;

    public void Pause()
    {
        JuicePass.CancelHitStop();
        pausePanel.SetActive(true);
        Time.timeScale = 0f;

        if (AudioManager.instance != null) AudioManager.instance.PauseMusic();
    }

    public void Resume()
    {
        pausePanel.SetActive(false);
        JuicePass.CancelHitStop();
        Time.timeScale = 1f;

        if (AudioManager.instance != null) AudioManager.instance.ResumeMusic();
    }

    public void Restart()
    {
        JuicePass.CancelHitStop();
        Time.timeScale = 1f;

        if (AudioManager.instance != null) AudioManager.instance.ResumeMusic();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    public void Menu()
    {
        JuicePass.CancelHitStop();
        Time.timeScale = 1f;

        if (AudioManager.instance != null) AudioManager.instance.ResumeMusic();

        SceneManager.LoadScene("MainMenu");
    }
}
