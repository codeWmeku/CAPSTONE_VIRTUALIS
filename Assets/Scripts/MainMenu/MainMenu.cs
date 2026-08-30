using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    private void Start()
    {
        // Initialize game state on first run
        GameState.InitializeIfNeeded();
    }

    public void PlayGame()
    {
        GameState.SavePlayerLocation(GameState.SCENE_MAIN_MENU);
        SceneManager.LoadScene(GameState.SCENE_TASK_SELECTION);
    }

    [ContextMenu("DEBUG - Clear All PlayerPrefs")]
    private void DebugClearPlayerPrefs()
    {
        GameState.ClearAllPlayerPrefs();
        GameState.LogProgressSummary();
    }
}
