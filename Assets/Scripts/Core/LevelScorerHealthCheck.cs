using UnityEngine;

/// <summary>
/// Health check for LevelScorer system
/// Attach to any GameObject and check Console for initialization status
/// This script will verify that LevelScorer is working properly
/// </summary>
public class LevelScorerHealthCheck : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("\n" + new string('=', 60));
        Debug.Log("🏥 LEVELSCORER HEALTH CHECK - START");
        Debug.Log(new string('=', 60));
        
        // Check 1: Instance exists
        if (LevelScorer.Instance != null)
        {
            Debug.Log("✅ LevelScorer.Instance EXISTS");
        }
        else
        {
            Debug.LogError("❌ LevelScorer.Instance is NULL!");
            Debug.Log(new string('=', 60) + "\n");
            return;
        }
        
        // Check 2: Level active status
        bool isActive = LevelScorer.Instance.IsLevelActive();
        if (isActive)
        {
            Debug.Log("✅ LevelScorer.IsLevelActive() = TRUE");
        }
        else
        {
            Debug.LogWarning("⚠️  LevelScorer.IsLevelActive() = FALSE (should be TRUE during gameplay)");
        }
        
        // Check 3: Get current data
        var data = LevelScorer.Instance.GetCurrentData();
        Debug.Log($"📊 Current Data:");
        Debug.Log($"   - Level Number: {data.levelNumber}");
        Debug.Log($"   - Score: {data.totalScore}/100");
        Debug.Log($"   - Errors: {data.errorCount}");
        Debug.Log($"   - Accuracy: {data.accuracy}%");
        Debug.Log($"   - Error Messages: {data.errorMessages.Count}");
        Debug.Log($"   - Time: {data.timeSeconds:F2}s");
        
        // Check 4: Verify level number is valid
        if (data.levelNumber >= 1 && data.levelNumber <= 3)
        {
            Debug.Log($"✅ Level Number valid: {data.levelNumber}");
        }
        else if (data.levelNumber == 0)
        {
            Debug.LogWarning("⚠️  Level Number is 0 (not started yet - this is normal if called before StartLevel)");
        }
        else
        {
            Debug.LogError($"❌ Level Number invalid: {data.levelNumber}");
        }
        
        // Check 5: Test AddError
        Debug.Log("\n🧪 Testing AddError...");
        int errorCountBefore = data.errorCount;
        int scoreBefore = data.totalScore;
        
        LevelScorer.Instance.AddError("🧪 Test Error Message");
        
        data = LevelScorer.Instance.GetCurrentData();
        int errorCountAfter = data.errorCount;
        int scoreAfter = data.totalScore;
        
        if (errorCountAfter > errorCountBefore && scoreAfter < scoreBefore)
        {
            Debug.Log($"✅ AddError working!");
            Debug.Log($"   - Errors: {errorCountBefore} → {errorCountAfter}");
            Debug.Log($"   - Score: {scoreBefore} → {scoreAfter}");
        }
        else
        {
            Debug.LogError($"❌ AddError NOT working!");
            Debug.Log($"   - Errors: {errorCountBefore} → {errorCountAfter}");
            Debug.Log($"   - Score: {scoreBefore} → {scoreAfter}");
        }
        
        // Check 6: Evaluation system
        Debug.Log("\n🎯 Evaluation System Status:");
        var evalManager = FindAnyObjectByType<EvaluationPanelController>();
        if (evalManager != null)
        {
            Debug.Log("✅ EvaluationPanelController found in scene");
        }
        else
        {
            Debug.LogWarning("⚠️  EvaluationPanelController NOT found");
        }
        
        Debug.Log(new string('=', 60));
        Debug.Log("🏥 HEALTH CHECK COMPLETE");
        Debug.Log(new string('=', 60) + "\n");
    }
}
