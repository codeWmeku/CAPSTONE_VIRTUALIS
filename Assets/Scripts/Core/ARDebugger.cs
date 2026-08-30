using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Debug helper for AR Foundation issues
/// Logs comprehensive AR system state to help identify black screen problems
/// Attach to an empty GameObject in your level scenes for real-time debugging
/// </summary>
public class ARDebugger : MonoBehaviour
{
    [SerializeField] private float reportIntervalSeconds = 5f;
    private float nextReportTime = 0f;

    private void Update()
    {
        if (Time.time >= nextReportTime)
        {
            LogARStatus();
            nextReportTime = Time.time + reportIntervalSeconds;
        }
    }

    /// <summary>
    /// Log comprehensive AR system state
    /// </summary>
    private void LogARStatus()
    {
        Debug.Log("═══════════════════════════════════════════════════════════");
        Debug.Log("🔍 AR FOUNDATION STATUS REPORT");
        Debug.Log("═══════════════════════════════════════════════════════════");

        // AR Session
        var arSession = FindAnyObjectByType<ARSession>();
        Debug.Log($"AR Session: {(arSession != null ? $"✓ (enabled: {arSession.enabled})" : "✗ NOT FOUND")}");

        // AR Camera Manager
        var arCameraManager = FindAnyObjectByType<ARCameraManager>();
        if (arCameraManager != null)
        {
            Debug.Log($"AR Camera Manager: ✓ (enabled: {arCameraManager.enabled})");
        }
        else
        {
            Debug.Log("AR Camera Manager: ✗ NOT FOUND");
        }

        // AR Plane Manager
        var arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
        if (arPlaneManager != null)
        {
            Debug.Log($"AR Plane Manager: ✓ (enabled: {arPlaneManager.enabled}, planes detected: {arPlaneManager.trackables.count})");
        }
        else
        {
            Debug.Log("AR Plane Manager: ✗ NOT FOUND");
        }

        // Main Camera
        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Debug.Log($"Main Camera: ✓ (active: {mainCamera.gameObject.activeInHierarchy})");
            Debug.Log($"  └─ Clear Flags: {mainCamera.clearFlags} (should be SolidColor)");
            Debug.Log($"  └─ Near: {mainCamera.nearClipPlane}, Far: {mainCamera.farClipPlane}");
            bool arLayerIncluded = (mainCamera.cullingMask & (1 << 8)) != 0;
            Debug.Log($"  └─ AR Layer (8) included: {arLayerIncluded}");
        }
        else
        {
            Debug.Log("Main Camera: ✗ NOT FOUND");
        }

        Debug.Log("═══════════════════════════════════════════════════════════");
    }

    /// <summary>
    /// Call this manually from console to attempt AR recovery
    /// </summary>
    public void RecoverAR()
    {
        Debug.Log("🔄 Attempting AR recovery...");
        
        var arSession = FindAnyObjectByType<ARSession>();
        if (arSession != null)
        {
            arSession.Reset();
            Debug.Log("✓ AR Session reset");
        }

        var arCameraManager = FindAnyObjectByType<ARCameraManager>();
        if (arCameraManager != null && !arCameraManager.enabled)
        {
            arCameraManager.enabled = true;
            Debug.Log("✓ AR Camera Manager enabled");
        }

        var arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
        if (arPlaneManager != null && !arPlaneManager.enabled)
        {
            arPlaneManager.enabled = true;
            Debug.Log("✓ AR Plane Manager enabled");
        }

        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = Color.black;
            mainCamera.nearClipPlane = 0.01f;
            mainCamera.farClipPlane = 1000f;
            mainCamera.cullingMask |= (1 << 8);
            Debug.Log("✓ Camera settings fixed");
        }

        Debug.Log("✓ AR recovery complete");
    }
}
