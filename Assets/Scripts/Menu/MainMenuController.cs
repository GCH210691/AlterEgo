using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string stageSelectSceneName = "StageSelect";
    [SerializeField] private string loadoutSceneName = "Loadout";

    public void PlayGame()
    {
        GameSession.ClearEndlessMode();
        SceneManager.LoadScene(stageSelectSceneName);
    }

    public void PlayEndless()
    {
        GameSession.StartEndlessMode();
        SceneManager.LoadScene(loadoutSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
