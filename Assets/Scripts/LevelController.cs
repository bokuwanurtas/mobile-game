using UnityEngine;

public class LevelController : MonoBehaviour
{
    public static LevelController instance;

    public LevelData level;

    void Awake()
    {
        instance = this;
    }

    void Start(){
    if (AudioManager.instance != null)
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level3_Boss")
        {
            AudioManager.instance.PlayBossMusic();
        }
        else
        {
            AudioManager.instance.PlayLevelMusic();
        }
    }

    if (level.levelNumber == 1)
    {
        SaveManager.instance.runScore = 0;
    }
    }

    public void CompleteLevel(int levelScore)
    {
        SaveManager saveManager = SaveManager.instance;

        saveManager.runScore = saveManager.runScore + levelScore;
        saveManager.SubmitScore(saveManager.runScore);
        saveManager.UnlockLevel(level.levelNumber + 1);
        saveManager.Save();
    }
}
