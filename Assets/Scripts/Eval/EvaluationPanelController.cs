using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class EvaluationPanelController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI accuracyText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI errorCountText;
    [SerializeField] private TextMeshProUGUI issuesHeaderText;  // "Issues Found:" header
    [SerializeField] private TextMeshProUGUI issuesText;        // Scrollable content
    [SerializeField] private TextMeshProUGUI tipsHeaderText;    // "Tips for Next Time:" header
    [SerializeField] private TextMeshProUGUI tipsText;          // Scrollable content
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject evaluationPanel;
    
    // Layout adjustments
    [SerializeField] private LayoutGroup issuesLayoutGroup;     // For proper spacing
    [SerializeField] private LayoutGroup tipsLayoutGroup;       // For proper spacing

    private GameFlowController gameFlowController;
    private int currentLevelNumber = 1;
    
    // Store evaluation data locally so it persists
    private LevelScorer.LevelEvaluationData storedData;

    private void Start()
    {
        gameFlowController = FindAnyObjectByType<GameFlowController>();
        
        if (gameFlowController == null)
            Debug.LogError("✗ EvaluationPanelController: GameFlowController not found!");
        else
            Debug.Log("✓ EvaluationPanelController: GameFlowController found");
        
        if (retryButton != null)
            retryButton.onClick.AddListener(OnRetryClicked);

        if (nextButton != null)
            nextButton.onClick.AddListener(OnNextClicked);

        if (backButton != null)
            backButton.onClick.AddListener(OnBackClicked);

        if (evaluationPanel != null)
        {
            evaluationPanel.SetActive(false);
            Debug.Log("✓ EvaluationPanelController: Evaluation panel found and set to inactive");
        }
        else
        {
            Debug.LogError("✗ EvaluationPanelController: evaluationPanel is NOT assigned in Inspector!");
        }
    }

    public void ShowEvaluation()
    {
        Debug.Log("ShowEvaluation called - START");
        
        // Try to get data from LevelScorer first
        if (LevelScorer.Instance != null)
        {
            storedData = LevelScorer.Instance.GetCurrentData();
            Debug.Log("ShowEvaluation: Got data from LevelScorer");
            Debug.Log($"  Error count: {storedData.errorCount}");
            Debug.Log($"  Error messages: {storedData.errorMessages.Count}");
            foreach (var msg in storedData.errorMessages)
            {
                Debug.Log($"    - {msg}");
            }
        }
        else if (storedData == null)
        {
            Debug.LogError("ShowEvaluation: LevelScorer.Instance is NULL and no stored data!");
            return;
        }
        else
        {
            Debug.Log("ShowEvaluation: Using previously stored data");
        }

        var data = storedData;
        
        // Get the correct level number - try LevelScorer first, fall back to GameState
        if (data.levelNumber > 0)
        {
            currentLevelNumber = data.levelNumber;
            Debug.Log($"ShowEvaluation: Set currentLevelNumber to {currentLevelNumber} from LevelScorer data");
        }
        else
        {
            // Fallback: use GameState.CurrentLevel which should have been saved when level was selected
            currentLevelNumber = GameState.CurrentLevel;
            Debug.Log($"ShowEvaluation: LevelScorer levelNumber was 0, using GameState.CurrentLevel: {currentLevelNumber}");
        }

        // Display Score with color coding
        if (scoreText != null)
        {
            scoreText.text = data.totalScore + "/100";
            if (data.totalScore >= 90)
            {
                scoreText.color = Color.green;
                Debug.Log("✓ Excellent score!");
            }
            else if (data.totalScore >= 70)
            {
                scoreText.color = new Color(1f, 0.84f, 0f); // Gold/Yellow
                Debug.Log("✓ Good score!");
            }
            else
            {
                scoreText.color = Color.red;
                Debug.Log("⚠️ Below passing score!");
            }
        }

        // Display Accuracy
        if (accuracyText != null)
            accuracyText.text = data.accuracy + "%";

        // Display Time
        if (timeText != null)
            timeText.text = LevelScorer.Instance.GetFormattedTime();

        // Display Error Count with icon
        if (errorCountText != null)
        {
            if (data.errorCount == 0)
                errorCountText.text = "🎯 No Errors";
            else if (data.errorCount == 1)
                errorCountText.text = "⚠️ 1 Error";
            else
                errorCountText.text = $"❌ {data.errorCount} Errors";
        }

        // Update header based on score
        if (issuesHeaderText != null)
        {
            if (data.totalScore < 80)
            {
                issuesHeaderText.text = "❌ Task Failed!";
                issuesHeaderText.color = Color.red;
            }
            else
            {
                issuesHeaderText.text = "Issues Found:";
                issuesHeaderText.color = Color.white;
            }
        }

        // Display Issues Found section
        DisplayIssuesFound(data);

        // Display Tips for Next Time section
        DisplayTipsForNextTime(data);

        // Show evaluation panel
        if (evaluationPanel != null)
        {
            Debug.Log("ShowEvaluation: evaluationPanel found, setting active");
            evaluationPanel.SetActive(true);
            Debug.Log("ShowEvaluation: evaluationPanel.activeSelf = " + evaluationPanel.activeSelf);
            Debug.Log("ShowEvaluation: evaluationPanel.activeInHierarchy = " + evaluationPanel.activeInHierarchy);
        }
        else
        {
            Debug.LogError("ShowEvaluation: evaluationPanel is NULL!");
        }
        
        // ⚠️ REMOVED AUTO-ADVANCE: User must click Next button to proceed to next level
        // This allows users to review their evaluation and track progress before moving on
        Debug.Log($"Score: {data.totalScore}/100. User must click Next button to proceed.");
    }

    /// <summary>
    /// Display all issues found during the level
    /// </summary>
    private void DisplayIssuesFound(LevelScorer.LevelEvaluationData data)
    {
        if (issuesText == null)
        {
            Debug.LogWarning("❌ issuesText is NULL - cannot display issues!");
            return;
        }

        // Show header
        if (issuesHeaderText != null)
        {
            issuesHeaderText.text = "Issues Found:";
            issuesHeaderText.gameObject.SetActive(true);
        }

        if (data.errorCount == 0)
        {
            issuesText.text = "<color=green>✓ Perfect! No errors detected.\nYou completed all tasks correctly!</color>";
            issuesText.gameObject.SetActive(true);
            Debug.Log("✓ No errors - displaying perfect message");
        }
        else if (data.errorMessages.Count == 0)
        {
            // Fallback if error count exists but no messages
            issuesText.text = $"<color=orange>⚠️ {data.errorCount} error(s) occurred during gameplay.</color>";
            issuesText.gameObject.SetActive(true);
            Debug.Log($"⚠️ {data.errorCount} errors but no messages - showing fallback");
        }
        else
        {
            // Display all error messages with formatting
            string issues = "";
            for (int i = 0; i < data.errorMessages.Count; i++)
            {
                string error = data.errorMessages[i];
                
                // Remove emoji prefixes if they exist (they're already in the message)
                error = error.Replace("❌ INVALID ACTION\n", "").Replace("❌ ", "").Trim();
                
                // Add numbering and color
                if (i == 0)
                    issues += $"<color=red>1. {error}</color>";
                else
                    issues += $"\n<color=red>{i + 1}. {error}</color>";
            }
            
            issuesText.text = issues;
            issuesText.gameObject.SetActive(true);
            Debug.Log($"✓ Displaying {data.errorCount} errors");
        }

        Debug.Log($"Issues section updated with {data.errorCount} errors");
    }

    /// <summary>
    /// Display personalized tips based on performance
    /// </summary>
    private void DisplayTipsForNextTime(LevelScorer.LevelEvaluationData data)
    {
        if (tipsText == null)
        {
            Debug.LogWarning("❌ tipsText is NULL - cannot display tips!");
            return;
        }

        // Show header
        if (tipsHeaderText != null)
        {
            tipsHeaderText.text = "Tips for Improvement:";
            tipsHeaderText.gameObject.SetActive(true);
        }

        List<string> tips = new List<string>();

        // Build tips based on actual errors
        if (data.errorCount > 0)
        {
            // Analyze specific error types
            int invalidActionCount = 0;
            int placementErrorCount = 0;
            int connectionErrorCount = 0;
            int configErrorCount = 0;

            foreach (string error in data.errorMessages)
            {
                if (error.Contains("INVALID ACTION"))
                    invalidActionCount++;
                else if (error.Contains("PLACEMENT") || error.Contains("place"))
                    placementErrorCount++;
                else if (error.Contains("Connection") || error.Contains("cable") || error.Contains("connected"))
                    connectionErrorCount++;
                else if (error.Contains("Config") || error.Contains("IP"))
                    configErrorCount++;
            }

            // Add specific actionable tips based on what went wrong
            if (invalidActionCount > 0)
                tips.Add("Follow each task in order. Don't skip ahead to the next task.");

            if (placementErrorCount > 0)
                tips.Add("Position devices far apart in AR space to ensure proper tracking.");

            if (connectionErrorCount > 0)
                tips.Add("Check both ends of cables are firmly connected before proceeding.");

            if (configErrorCount > 0)
                tips.Add("Verify the correct IP address is entered in the configuration.");

            // If still passing, add encouragement
            if (data.totalScore >= 70)
                tips.Add("Good work! Continue practicing to improve your score.");
        }
        else
        {
            // Perfect - simple message
            tips.Add("Perfect! You've mastered this level without any errors.");
        }

        tipsText.text = string.Join("\n\n", tips);
        tipsText.gameObject.SetActive(true);

        Debug.Log($"✓ Tips section updated with {tips.Count} tips");
    }

    private void OnRetryClicked()
    {
        Debug.Log("🔄 Retry button clicked");
        
        // Hide evaluation panel first
        if (evaluationPanel != null)
        {
            evaluationPanel.SetActive(false);
            Debug.Log("✓ Evaluation panel hidden");
        }

        // Use the shared reset method
        ResetLevelForReplay();
    }

    private void OnNextClicked()
    {
        Debug.Log("➡️ Next button clicked");
        
        // Check if score is passing
        if (LevelScorer.Instance == null)
        {
            Debug.LogError("❌ LevelScorer.Instance is NULL!");
            return;
        }

        var data = LevelScorer.Instance.GetCurrentData();
        Debug.Log($"Current score: {data.totalScore}/100 (passing threshold: 80)");
        
        // ⚠️ FAILING SCORE: Below 80 - Cannot proceed to next level
        if (data.totalScore < 80)
        {
            Debug.Log($"❌ Score {data.totalScore} is below passing score of 80. Cannot proceed to next level!");
            return; // Exit early - do nothing
        }
        
        // ✅ PASSING SCORE: 80+ - Proceed to next level
        ProceedToNextLevel(data.totalScore);
    }

    /// <summary>
    /// Complete current level and return to level selection
    /// Called by OnNextClicked() when user clicks Next button
    /// User will see the next level is now unlocked in the level selection panel
    /// </summary>
    private void ProceedToNextLevel(int currentScore)
    {
        int completedLevel = currentLevelNumber;
        
        if (completedLevel <= 0)
        {
            Debug.LogError($"❌ Level number is still 0! Using default level 1");
            completedLevel = 1;
        }
        
        Debug.Log($"✅ EXCELLENT SCORE: {currentScore}! Level completed and next level unlocked!");
        
        // Complete level and unlock next
        GameState.CompleteLevel(completedLevel, currentScore);
        Debug.Log($"✓ Level {completedLevel} marked as completed with score {currentScore}");
        
        // Reset LevelScorer 
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.Reset();
            Debug.Log("✓ LevelScorer reset");
        }
        
        // Hide evaluation panel
        if (evaluationPanel != null)
            evaluationPanel.SetActive(false);
        
        // Return to Level Selection so user can see the next level is unlocked
        Debug.Log($"✓ Returning to Level Selection to show next level unlocked");
        if (gameFlowController != null)
        {
            gameFlowController.ReturnToLevelSelection();
        }
        else
        {
            Debug.LogError("❌ GameFlowController not found!");
        }
    }
    
    /// <summary>
    /// Allow user to retry a level even if they already passed it.
    /// This will reset the level state and allow them to play it again.
    /// </summary>
    public void ResetLevelForReplay()
    {
        Debug.Log($"🔄 Resetting Level {currentLevelNumber} for replay...");
        
        if (currentLevelNumber <= 0)
        {
            Debug.LogError("❌ Invalid level number!");
            return;
        }
        
        // Do NOT mark as uncompleted - just allow replay
        // User can replay even if they already unlocked the next level
        
        // Reset LevelScorer for fresh evaluation
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.Reset();
            Debug.Log("✓ LevelScorer reset for replay");
        }
        
        // Retry through GameFlowController
        if (gameFlowController != null)
        {
            Debug.Log("✓ Calling RetryCurrentLevel()");
            gameFlowController.RetryCurrentLevel();
        }
        else
        {
            Debug.LogError("❌ GameFlowController not found!");
        }
    }



    private void OnBackClicked()
    {
        Debug.Log("🏠 Back/Home button clicked");
        
        // Check if score is passing - if so, complete the level before returning to menu
        if (LevelScorer.Instance == null)
        {
            Debug.LogError("❌ LevelScorer.Instance is NULL!");
            goto ReturnToMenu;
        }

        var data = LevelScorer.Instance.GetCurrentData();
        Debug.Log($"Current score: {data.totalScore}/100 (passing threshold: 80)");
        
        // ✅ PASSING SCORE: 80+ - Complete level and unlock next before going to menu
        if (data.totalScore >= 80)
        {
            int completedLevel = currentLevelNumber;
            
            if (completedLevel <= 0)
            {
                Debug.LogError($"❌ Level number is still 0! Using default level 1");
                completedLevel = 1;
            }
            
            Debug.Log($"✅ EXCELLENT SCORE: {data.totalScore}! Completing level before returning to menu...");
            
            // Complete level and unlock next
            GameState.CompleteLevel(completedLevel, data.totalScore);
            Debug.Log($"✓ Level {completedLevel} marked as completed with score {data.totalScore}");
            
            // Reset LevelScorer
            if (LevelScorer.Instance != null)
            {
                LevelScorer.Instance.Reset();
                Debug.Log("✓ LevelScorer reset");
            }
        }
        else
        {
            Debug.Log($"❌ Score {data.totalScore} is below passing score of 80. Not completing level.");
        }
        
ReturnToMenu:
        // Hide evaluation panel
        if (evaluationPanel != null)
            evaluationPanel.SetActive(false);

        // Return to Main Menu
        if (gameFlowController != null)
        {
            Debug.Log("✓ Navigating to Main Menu");
            gameFlowController.ReturnToMainMenu();
        }
        else
        {
            Debug.LogError("❌ GameFlowController not found!");
        }
    }

    public void HideEvaluation()
    {
        if (evaluationPanel != null)
            evaluationPanel.SetActive(false);
    }

    public void StoreEvaluationData(LevelScorer.LevelEvaluationData data)
    {
        storedData = data;
        Debug.Log("EvaluationPanelController: Evaluation data stored for level " + data.levelNumber);
        Debug.Log($"  - Score: {data.totalScore}/100");
        Debug.Log($"  - Errors: {data.errorCount}");
        Debug.Log($"  - Error messages: {data.errorMessages.Count}");
    }
}
