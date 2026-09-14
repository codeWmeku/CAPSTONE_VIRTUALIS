using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Central game state manager that tracks:
/// - Current player position (scene, level)
/// - Level completion status
/// - Progress persistence across sessions
/// </summary>
public static class GameState
{
    // ── TESTING MODE ────────────────────────────────────────────────────
    // Set this to TRUE to always start fresh (for testing)
    private static readonly bool ALWAYS_RESET_ON_START = true;  // ← RESET NOW - Change back to FALSE after testing

    // ── PlayerPrefs Keys ────────────────────────────────────────────────────
    private const string CURRENT_SCENE_KEY = "GameState_CurrentScene";
    private const string CURRENT_LEVEL_KEY = "GameState_CurrentLevel";
    private const string LEVEL_COMPLETED_PREFIX = "GameState_Completed_Level_";
    private const string LEVEL_SCORE_PREFIX = "GameState_Score_Level_";
    private const string LAST_SESSION_KEY = "GameState_LastSession";

    // ── Scene Names ────────────────────────────────────────────────────────
    public const string SCENE_MAIN_MENU = "Main_Menu";
    public const string SCENE_TASK_SELECTION = "Task_Selection";
    public const string SCENE_LEVEL_1 = "Level_1";
    public const string SCENE_LEVEL_2 = "Level_2";
    public const string SCENE_EVALUATION = "Evaluation";

    // ── Properties ────────────────────────────────────────────────────────

    /// <summary>Which scene the player was last in.</summary>
    public static string CurrentScene
    {
        get => PlayerPrefs.GetString(CURRENT_SCENE_KEY, SCENE_MAIN_MENU);
        set { PlayerPrefs.SetString(CURRENT_SCENE_KEY, value); PlayerPrefs.Save(); }
    }

    /// <summary>Which level the player is currently on (1-based).</summary>
    public static int CurrentLevel
    {
        get => PlayerPrefs.GetInt(CURRENT_LEVEL_KEY, 1);
        set { PlayerPrefs.SetInt(CURRENT_LEVEL_KEY, value); PlayerPrefs.Save(); }
    }

    /// <summary>Last timestamp of player activity (stored as string since PlayerPrefs doesn't support long).</summary>
    public static string LastSessionTime
    {
        get => PlayerPrefs.GetString(LAST_SESSION_KEY, "0");
        set { PlayerPrefs.SetString(LAST_SESSION_KEY, value); PlayerPrefs.Save(); }
    }

    // ── Methods ────────────────────────────────────────────────────────────

    /// <summary>Initialize game state on first run (call from MainMenu or Awake).</summary>
    public static void InitializeIfNeeded()
    {
        // If testing mode is enabled, always reset
        if (ALWAYS_RESET_ON_START)
        {
            Debug.Log("[GameState] TESTING MODE: Always resetting on start");
            ResetAllProgress();
            CurrentScene = SCENE_MAIN_MENU;
            CurrentLevel = 1;
            PlayerPrefs.Save();
        }
        // If this is the first run (no scene saved), reset everything
        else if (!PlayerPrefs.HasKey(CURRENT_SCENE_KEY))
        {
            Debug.Log("[GameState] First run detected - initializing fresh game state");
            ResetAllProgress();
            CurrentScene = SCENE_MAIN_MENU;
            CurrentLevel = 1;
            PlayerPrefs.Save();
        }
        else
        {
            // Game has been played before - log current state
            Debug.Log($"[GameState] Loaded existing game state: Scene={CurrentScene}, Level={CurrentLevel}");
            LogProgressSummary();
        }
    }

    /// <summary>Force clear all PlayerPrefs data for this game (for testing/debugging).</summary>
    public static void ClearAllPlayerPrefs()
    {
        Debug.Log("[GameState] ⚠️ CLEARING ALL PLAYERPREFS...");
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[GameState] ✓ PlayerPrefs.DeleteAll() completed");
        
        ResetAllProgress();
        
        Debug.Log("[GameState] ✓✓ All PlayerPrefs and progress cleared!");
        Debug.Log("[GameState] Restart the game to see fresh state");
    }

    /// <summary>Check if a specific level has been completed.</summary>
    public static bool IsLevelCompleted(int levelId)
    {
        return PlayerPrefs.GetInt(LEVEL_COMPLETED_PREFIX + levelId, 0) == 1;
    }

    /// <summary>Get the score for a completed level (0 if not completed).</summary>
    public static int GetLevelScore(int levelId)
    {
        return PlayerPrefs.GetInt(LEVEL_SCORE_PREFIX + levelId, 0);
    }

    /// <summary>Check if a level is unlocked (previous level completed or first level).</summary>
    public static bool IsLevelUnlocked(int levelId)
    {
        if (levelId == 1) return true; // First level always unlocked
        if (levelId == 5) return true; // TESTING: Level 5 always unlocked for development
        return IsLevelCompleted(levelId - 1); // Unlocked if previous is completed
    }

    /// <summary>Get the highest unlocked level.</summary>
    public static int GetHighestUnlockedLevel()
    {
        int level = 1;
        int maxLevel = 5; // Maximum 5 levels
        while (level <= maxLevel && IsLevelUnlocked(level))
        {
            level++;
        }
        return level - 1;
    }

    /// <summary>Mark a level as completed and save the score.</summary>
    public static void CompleteLevel(int levelId, int score = 0)
    {
        PlayerPrefs.SetInt(LEVEL_COMPLETED_PREFIX + levelId, 1);
        PlayerPrefs.SetInt(LEVEL_SCORE_PREFIX + levelId, score);
        
        PlayerPrefs.Save();
        Debug.Log($"[GameState] Level {levelId} completed with score {score}. Level {levelId + 1} unlocked.");
    }

    /// <summary>Save the current player location and session time.</summary>
    public static void SavePlayerLocation(string scene, int level = 1)
    {
        CurrentScene = scene;
        CurrentLevel = level;
        LastSessionTime = System.DateTime.Now.Ticks.ToString();
        PlayerPrefs.Save();
        Debug.Log($"[GameState] Saved location: Scene={scene}, Level={level}");
    }

    /// <summary>Reset all progress (for testing/new game).</summary>
    public static void ResetAllProgress()
    {
        Debug.Log("[GameState] Resetting all progress...");
        PlayerPrefs.DeleteKey(CURRENT_SCENE_KEY);
        PlayerPrefs.DeleteKey(CURRENT_LEVEL_KEY);
        PlayerPrefs.DeleteKey(LAST_SESSION_KEY);
        
        int maxLevel = 5;
        for (int i = 1; i <= maxLevel; i++)
        {
            string completedKey = LEVEL_COMPLETED_PREFIX + i;
            string scoreKey = LEVEL_SCORE_PREFIX + i;
            PlayerPrefs.DeleteKey(completedKey);
            PlayerPrefs.DeleteKey(scoreKey);
            Debug.Log($"  Deleted: {completedKey}, {scoreKey}");
        }
        
        PlayerPrefs.Save();
        Debug.Log("[GameState] ✓ All progress reset.");
    }

    /// <summary>Get a summary of all progress (for debugging).</summary>
    public static void LogProgressSummary()
    {
        Debug.Log("=== GAME STATE SUMMARY ===");
        Debug.Log($"Current Scene: {CurrentScene}");
        Debug.Log($"Current Level: {CurrentLevel}");
        Debug.Log($"Highest Unlocked Level: {GetHighestUnlockedLevel()}");
        
        int maxLevel = 5;
        for (int i = 1; i <= maxLevel; i++)
        {
            bool completed = IsLevelCompleted(i);
            int score = GetLevelScore(i);
            Debug.Log($"  Level {i}: Completed={completed}, Score={score}, Unlocked={IsLevelUnlocked(i)}");
        }
        Debug.Log("===========================");
    }
}
