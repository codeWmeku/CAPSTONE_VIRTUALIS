using UnityEngine;

/// <summary>
/// Simple tracer to verify evaluation flow works end-to-end
/// This logs every step of the evaluation process
/// </summary>
public class EvaluationFlowTracer : MonoBehaviour
{
    private LevelScorer levelScorer;
    
    private void Start()
    {
        levelScorer = LevelScorer.Instance;
        Debug.Log("🔍 EvaluationFlowTracer active - monitoring evaluation flow");
    }
    
    private void Update()
    {
        // Check for evaluation activation in next frame
        // This is just a monitoring script
    }
    
    /// <summary>
    /// Call this from your code to trace evaluation start
    /// </summary>
    public static void TraceEvaluationStart(int levelNumber, int errorCount, int score)
    {
        Debug.Log("\n📊 ════════════════════════════════════════════════");
        Debug.Log("📊 EVALUATION FLOW START");
        Debug.Log("📊 Level: " + levelNumber);
        Debug.Log("📊 Score: " + score + "/100");
        Debug.Log("📊 Errors: " + errorCount);
        Debug.Log("📊 ════════════════════════════════════════════════\n");
    }
    
    /// <summary>
    /// Call this from your code to trace evaluation completion
    /// </summary>
    public static void TraceEvaluationComplete(string panelStatus)
    {
        Debug.Log("\n✅ ════════════════════════════════════════════════");
        Debug.Log("✅ EVALUATION FLOW COMPLETE");
        Debug.Log("✅ Panel Status: " + panelStatus);
        Debug.Log("✅ ════════════════════════════════════════════════\n");
    }
}
