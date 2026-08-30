using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generic Level Scoring System - Reusable for all levels
/// Tracks performance: errors, time, accuracy
/// Also stores the actual error messages for feedback
/// </summary>
public class LevelScorer : MonoBehaviour
{
    public static LevelScorer Instance { get; private set; }

    [System.Serializable]
    public class LevelEvaluationData
    {
        public int levelNumber;             // Which level (1, 2, 3, etc)
        public int totalScore = 100;        // Starts at 100
        public int errorCount = 0;          // Number of errors made
        public float timeSeconds = 0;       // Time to complete
        public int accuracy = 100;          // 100 - errorCount
        public List<string> errorMessages = new List<string>();  // Actual error messages
    }

    private LevelEvaluationData evaluationData = new LevelEvaluationData();
    private float levelStartTime;
    private bool levelActive = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Initialize and start tracking a level
    /// </summary>
    public void StartLevel(int levelNumber = 1)
    {
        levelStartTime = Time.time;
        levelActive = true;
        
        evaluationData.levelNumber = levelNumber;
        evaluationData.errorCount = 0;
        evaluationData.totalScore = 100;
        evaluationData.accuracy = 100;
        evaluationData.errorMessages = new List<string>();
        
        Debug.Log("LevelScorer.StartLevel(" + levelNumber + ") called - levelActive = TRUE");
    }

    /// <summary>
    /// Add an error (deduct 1 point per error)
    /// Stores the error message for later display
    /// </summary>
    public void AddError(string errorDescription = "")
    {
        Debug.Log("[AddError] ENTRY - levelActive=" + levelActive + ", errorDesc='" + errorDescription + "'");
        
        if (!levelActive)
        {
            Debug.LogError("[AddError] BLOCKED - level not active! levelNumber=" + evaluationData.levelNumber + ", creating error anyway for tracking");
            // DON'T return - still track the error even if level isn't marked as active
            // This handles cases where level completion hasn't been called yet
        }

        evaluationData.errorCount++;
        int oldScore = evaluationData.totalScore;
        evaluationData.totalScore = Mathf.Max(0, evaluationData.totalScore - 1);
        evaluationData.accuracy = evaluationData.totalScore;
        
        string messageToAdd = string.IsNullOrEmpty(errorDescription) ? "Unknown error" : errorDescription;
        evaluationData.errorMessages.Add(messageToAdd);

        Debug.Log("[AddError] SUCCESS");
        Debug.Log("  Error #" + evaluationData.errorCount + ": " + messageToAdd);
        Debug.Log("  Score: " + oldScore + " → " + evaluationData.totalScore);
        Debug.Log("  Messages tracked: " + evaluationData.errorMessages.Count);
    }

    /// <summary>
    /// Add multiple errors at once
    /// </summary>
    public void AddErrors(int count, string description = "")
    {
        for (int i = 0; i < count; i++)
        {
            AddError(description);
        }
    }

    /// <summary>
    /// Deduct custom points
    /// </summary>
    public void DeductPoints(int points, string reason = "")
    {
        if (!levelActive) return;

        evaluationData.totalScore = Mathf.Max(0, evaluationData.totalScore - points);
        evaluationData.accuracy = evaluationData.totalScore;
        
        // Also track this as an error so it appears in the feedback list
        evaluationData.errorCount++;
        if (!string.IsNullOrEmpty(reason))
        {
            evaluationData.errorMessages.Add($"⚠️ Points Deducted: {reason}");
        }
        else
        {
            evaluationData.errorMessages.Add($"⚠️ {points} points deducted for minor mistake");
        }

        Debug.Log($"⚠️ {points} points deducted: {reason}");
        Debug.Log($"   Score now: {evaluationData.totalScore}");
    }

    /// <summary>
    /// Complete level and calculate final results
    /// </summary>
    public LevelEvaluationData CompleteLevel()
    {
        if (!levelActive)
        {
            Debug.LogError("Level not active - cannot complete!");
            Debug.Log("Current levelNumber: " + evaluationData.levelNumber);
            Debug.Log("Current score: " + evaluationData.totalScore);
            Debug.Log("Current errorCount: " + evaluationData.errorCount);
            return evaluationData;
        }

        // DO NOT set levelActive = false here - keep data available for evaluation panel
        evaluationData.timeSeconds = Time.time - levelStartTime;
        
        Debug.Log("Level " + evaluationData.levelNumber + " Complete!");
        Debug.Log("  Time: " + FormatTime(evaluationData.timeSeconds));
        Debug.Log("  Errors: " + evaluationData.errorCount);
        Debug.Log("  Error Messages: " + evaluationData.errorMessages.Count);
        Debug.Log("  Score: " + evaluationData.totalScore + "/100");
        Debug.Log("  Accuracy: " + evaluationData.accuracy + "%");

        SaveLevelCompletion();

        return evaluationData;
    }

    /// <summary>
    /// Save the level completion to persistent game state
    /// </summary>
    private void SaveLevelCompletion()
    {
        GameState.CompleteLevel(evaluationData.levelNumber, evaluationData.totalScore);
        GameState.SavePlayerLocation(GameState.SCENE_EVALUATION, evaluationData.levelNumber);
    }

    /// <summary>
    /// Get current evaluation data (without completing level)
    /// </summary>
    public LevelEvaluationData GetCurrentData()
    {
        evaluationData.timeSeconds = Time.time - levelStartTime;
        return evaluationData;
    }

    /// <summary>
    /// Get list of all errors made
    /// </summary>
    public List<string> GetErrorMessages()
    {
        return evaluationData.errorMessages;
    }

    /// <summary>
    /// Reset scorer for next level
    /// </summary>
    public void Reset()
    {
        levelActive = false;
        evaluationData = new LevelEvaluationData();
        Debug.Log("🔄 LevelScorer reset");
    }

    /// <summary>
    /// Format time as MM:SS
    /// </summary>
    private string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{minutes}:{secs:00}";
    }

    /// <summary>
    /// Get formatted time string
    /// </summary>
    public string GetFormattedTime()
    {
        return FormatTime(evaluationData.timeSeconds);
    }

    /// <summary>
    /// Get formatted time from current session
    /// </summary>
    public string GetCurrentFormattedTime()
    {
        float elapsed = Time.time - levelStartTime;
        return FormatTime(elapsed);
    }

    /// <summary>
    /// Get level number
    /// </summary>
    public int GetLevelNumber()
    {
        return evaluationData.levelNumber;
    }

    /// <summary>
    /// Check if level is currently active
    /// </summary>
    public bool IsLevelActive()
    {
        return levelActive;
    }
}
