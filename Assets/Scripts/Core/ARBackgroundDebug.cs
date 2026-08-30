using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Debug script to verify AR background is rendering
/// </summary>
public class ARBackgroundDebug : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("=== AR BACKGROUND DEBUG ===");

        // Check ARCameraBackground
        ARCameraBackground bg = GetComponent<ARCameraBackground>();
        if (bg != null)
        {
            Debug.Log($"✓ ARCameraBackground found on: {gameObject.name}");
            Debug.Log($"  Enabled: {bg.enabled}");
        }
        else
        {
            Debug.LogError("❌ ARCameraBackground NOT found on Main Camera!");
        }

        // Check Camera settings
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            Debug.Log($"✓ Camera found: {cam.name}");
            Debug.Log($"  Clear Flags: {cam.clearFlags}");
            Debug.Log($"  Background: {cam.backgroundColor}");
            Debug.Log($"  Enabled: {cam.enabled}");
        }

        // Check ARCameraManager
        ARCameraManager manager = FindAnyObjectByType<ARCameraManager>();
        if (manager != null)
        {
            Debug.Log($"✓ ARCameraManager found");
            Debug.Log($"  Enabled: {manager.enabled}");
            Debug.Log($"  GameObject Active: {manager.gameObject.activeSelf}");
        }

        // Check if URP is being used
        var pipelineAsset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        if (pipelineAsset != null)
        {
            Debug.Log($"✓ Render Pipeline: {pipelineAsset.name}");
        }

        Debug.Log("=== END DEBUG ===");
    }
}
