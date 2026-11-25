using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;

    public void Pause()
    {
        pausePanel.SetActive(true);
        Time.timeScale = 0f;

        AudioManager.instance.PauseMusic();
    }

    public void Resume()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;

        AudioManager.instance.ResumeMusic();
    }

    public void Restart()
    {
        Time.timeScale = 1f;

        AudioManager.instance.ResumeMusic();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    public void Menu()
    {
        Time.timeScale = 1f;

        AudioManager.instance.ResumeMusic();

        SceneManager.LoadScene("MainMenu");
    }
}
