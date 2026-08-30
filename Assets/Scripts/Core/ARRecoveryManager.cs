using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Manages AR system recovery when scenes reload or AR feed becomes unresponsive
/// Provides diagnostic info and recovery methods for black screen issues
/// </summary>
public class ARRecoveryManager : MonoBehaviour
{
    private static ARRecoveryManager instance;
    
    [SerializeField] private bool enableDebugLogging = true;
    
    private ARSession arSession;
    private ARCameraManager arCameraManager;
    private ARPlaneManager arPlaneManager;
    private Camera mainCamera;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        
        FindARComponents();
    }

    /// <summary>
    /// Find all AR Foundation components in the scene
    /// </summary>
    private void FindARComponents()
    {
        arSession = FindAnyObjectByType<ARSession>();
        arCameraManager = FindAnyObjectByType<ARCameraManager>();
        arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
        mainCamera = Camera.main;

        if (enableDebugLogging)
        {
            Debug.Log("🔍 AR Components Found:");
            Debug.Log($"  - AR Session: {(arSession != null ? "✓" : "✗")}");
            Debug.Log($"  - AR Camera Manager: {(arCameraManager != null ? "✓" : "✗")}");
            Debug.Log($"  - AR Plane Manager: {(arPlaneManager != null ? "✓" : "✗")}");
            Debug.Log($"  - Main Camera: {(mainCamera != null ? "✓" : "✗")}");
        }
    }

    /// <summary>
    /// Perform full AR system recovery
    /// Call this when AR feed is black or unresponsive
    /// </summary>
    public void RecoverARSystem()
    {
        Debug.Log("🔄 Starting AR system recovery...");
        
        // Step 1: Reset AR Session
        if (arSession != null)
        {
            Debug.Log("  → Resetting AR Session...");
            arSession.Reset();
        }
        else
        {
            Debug.LogWarning("  ⚠️ AR Session not found - cannot reset");
        }
        
        // Step 2: Ensure AR components are enabled
        if (arCameraManager != null)
        {
            if (!arCameraManager.enabled)
            {
                Debug.Log("  → Enabling AR Camera Manager");
                arCameraManager.enabled = true;
            }
        }
        
        if (arPlaneManager != null)
        {
            if (!arPlaneManager.enabled)
            {
                Debug.Log("  → Enabling AR Plane Manager");
                arPlaneManager.enabled = true;
            }
        }
        
        // Step 3: Fix camera settings
        FixCameraSettings();
        
        Debug.Log("✓ AR system recovery complete");
    }

    /// <summary>
    /// Fix camera rendering settings for AR
    /// </summary>
    private void FixCameraSettings()
    {
        if (mainCamera == null)
        {
            Debug.LogWarning("⚠️ Main camera not found");
            return;
        }

        Debug.Log("  → Fixing camera settings...");
        
        // Use SolidColor for clear flags to allow AR background renderer
        mainCamera.clearFlags = CameraClearFlags.SolidColor;
        mainCamera.backgroundColor = Color.black;
        
        // Configure clip planes
        mainCamera.nearClipPlane = 0.01f;
        mainCamera.farClipPlane = 1000f;
        
        // Ensure AR layer (8) is rendered
        mainCamera.cullingMask |= (1 << 8);
        
        Debug.Log("    ✓ Camera: SolidColor, Near: 0.01, Far: 1000, AR Layer included");
    }

    /// <summary>
    /// Diagnose AR system state and return status report
    /// </summary>
    public string GetARDiagnosticsReport()
    {
        FindARComponents();
        
        string report = "=== AR DIAGNOSTICS REPORT ===\n";
        
        // AR Session status
        if (arSession != null)
        {
            report += $"AR Session: FOUND (enabled: {arSession.enabled})\n";
        }
        else
        {
            report += "AR Session: NOT FOUND ✗\n";
        }
        
        // AR Camera Manager status
        if (arCameraManager != null)
        {
            report += $"AR Camera Manager: FOUND (enabled: {arCameraManager.enabled})\n";
        }
        else
        {
            report += "AR Camera Manager: NOT FOUND ✗\n";
        }
        
        // AR Plane Manager status
        if (arPlaneManager != null)
        {
            report += $"AR Plane Manager: FOUND (enabled: {arPlaneManager.enabled}, detected: {arPlaneManager.trackables.count})\n";
        }
        else
        {
            report += "AR Plane Manager: NOT FOUND ✗\n";
        }
        
        // Main Camera status
        if (mainCamera != null)
        {
            report += $"Main Camera: FOUND\n";
            report += $"  - Clear Flags: {mainCamera.clearFlags}\n";
            report += $"  - Near: {mainCamera.nearClipPlane}, Far: {mainCamera.farClipPlane}\n";
            report += $"  - AR Layer (8) included: {((mainCamera.cullingMask & (1 << 8)) != 0)}\n";
        }
        else
        {
            report += "Main Camera: NOT FOUND ✗\n";
        }
        
        return report;
    }

    /// <summary>
    /// Static method to recover AR from anywhere
    /// </summary>
    public static void Recover()
    {
        if (instance != null)
        {
            instance.RecoverARSystem();
        }
        else
        {
            Debug.LogError("ARRecoveryManager instance not found!");
        }
    }

    /// <summary>
    /// Static method to get diagnostics from anywhere
    /// </summary>
    public static string GetDiagnostics()
    {
        if (instance != null)
        {
            return instance.GetARDiagnosticsReport();
        }
        else
        {
            return "ARRecoveryManager instance not found!";
        }
    }
}
