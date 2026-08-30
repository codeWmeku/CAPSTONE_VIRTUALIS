using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Debug script to verify evaluation system setup
/// Attach this to any GameObject and run in Play mode to check for issues
/// Run this once at startup to diagnose connection issues
/// </summary>
public class EvaluationSetupDebugger : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("\n╔════════════════════════════════════════════════════╗");
        Debug.Log("║     EVALUATION SYSTEM - SETUP DIAGNOSTIC            ║");
        Debug.Log("╚════════════════════════════════════════════════════╝\n");
        
        bool allGood = true;
        
        // Check GameFlowController
        var gameFlow = FindAnyObjectByType<GameFlowController>();
        if (gameFlow != null)
        {
            Debug.Log("✅ GameFlowController: FOUND");
        }
        else
        {
            Debug.LogError("❌ GameFlowController: NOT FOUND!");
            allGood = false;
        }
        
        // Check EvaluationPanelController
        var evalPanel = FindAnyObjectByType<EvaluationPanelController>();
        if (evalPanel != null)
        {
            Debug.Log("✅ EvaluationPanelController: FOUND (" + evalPanel.gameObject.name + ")");
            
            // Check required UI fields using reflection
            CheckField(evalPanel, "scoreText");
            CheckField(evalPanel, "accuracyText");
            CheckField(evalPanel, "timeText");
            CheckField(evalPanel, "errorCountText");
            CheckField(evalPanel, "issuesText");
            CheckField(evalPanel, "tipsText");
            CheckField(evalPanel, "retryButton");
            CheckField(evalPanel, "nextButton");
            CheckField(evalPanel, "backButton");
            CheckField(evalPanel, "evaluationPanel");
        }
        else
        {
            Debug.LogError("❌ EvaluationPanelController: NOT FOUND!");
            allGood = false;
        }
        
        // Check Level1Manager
        var level1 = FindAnyObjectByType<Level1Manager>();
        if (level1 != null)
        {
            Debug.Log("✅ Level1Manager: FOUND");
            CheckField(level1, "evaluationButton");
        }
        else
        {
            Debug.Log("⚠️  Level1Manager: Not found (may not be loaded yet)");
        }
        
        // Check LevelScorer
        var scorer = LevelScorer.Instance;
        if (scorer != null)
        {
            Debug.Log("✅ LevelScorer: FOUND (Instance accessible)");
            Debug.Log("   - Level Active: " + scorer.IsLevelActive());
        }
        else
        {
            Debug.LogError("❌ LevelScorer: Instance not accessible!");
            allGood = false;
        }
        
        Debug.Log("\n╔════════════════════════════════════════════════════╗");
        if (allGood)
        {
            Debug.Log("║  ✅ ALL SYSTEMS GO - READY FOR TESTING             ║");
        }
        else
        {
            Debug.Log("║  ⚠️  SOME ISSUES FOUND - CHECK ABOVE              ║");
        }
        Debug.Log("╚════════════════════════════════════════════════════╝\n");
    }
    
    private void CheckField(MonoBehaviour component, string fieldName)
    {
        var field = component.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var value = field.GetValue(component);
            if (value != null)
            {
                Debug.Log("   ✅ " + fieldName + ": ASSIGNED");
            }
            else
            {
                Debug.LogWarning("   ⚠️  " + fieldName + ": NOT ASSIGNED in Inspector");
            }
        }
    }
}
