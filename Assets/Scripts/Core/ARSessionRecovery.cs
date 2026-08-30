using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Advanced AR Session recovery for when plane detection stops working
/// Handles complete AR subsystem restart including session and tracking
/// </summary>
public class ARSessionRecovery : MonoBehaviour
{
    [SerializeField] private float recoveryWaitTime = 0.5f;
    
    private ARSession arSession;
    private ARCameraManager arCameraManager;
    private ARPlaneManager arPlaneManager;

    /// <summary>
    /// Perform aggressive AR recovery - completely restart all AR systems
    /// </summary>
    public void PerformAggressiveRecovery()
    {
        Debug.Log("🔴 PERFORMING AGGRESSIVE AR RECOVERY...");
        StartCoroutine(AggressiveRecoverySequence());
    }

    /// <summary>
    /// Sequence: Stop AR → Wait → Restart AR → Resume tracking
    /// </summary>
    private System.Collections.IEnumerator AggressiveRecoverySequence()
    {
        FindARComponents();

        // Step 1: Disable all AR systems
        Debug.Log("  [1/4] Disabling AR systems...");
        if (arCameraManager != null)
        {
            arCameraManager.enabled = false;
            Debug.Log("    ✓ AR Camera Manager disabled");
        }

        if (arPlaneManager != null)
        {
            arPlaneManager.enabled = false;
            Debug.Log("    ✓ AR Plane Manager disabled");
        }

        if (arSession != null)
        {
            arSession.enabled = false;
            Debug.Log("    ✓ AR Session disabled");
        }

        // Step 2: Wait for systems to fully shut down
        Debug.Log($"  [2/4] Waiting {recoveryWaitTime} seconds for shutdown...");
        yield return new WaitForSeconds(recoveryWaitTime);

        // Step 3: Reset AR Session state
        if (arSession != null)
        {
            Debug.Log("  [3/4] Resetting AR Session...");
            arSession.Reset();
            Debug.Log("    ✓ AR Session reset complete");
        }

        // Step 4: Re-enable all AR systems in order
        Debug.Log("  [4/4] Re-enabling AR systems...");
        
        if (arSession != null)
        {
            arSession.enabled = true;
            yield return new WaitForEndOfFrame();
            Debug.Log("    ✓ AR Session enabled");
        }

        yield return new WaitForEndOfFrame();

        if (arCameraManager != null)
        {
            arCameraManager.enabled = true;
            yield return new WaitForEndOfFrame();
            Debug.Log("    ✓ AR Camera Manager enabled");
        }

        if (arPlaneManager != null)
        {
            arPlaneManager.enabled = true;
            yield return new WaitForEndOfFrame();
            Debug.Log("    ✓ AR Plane Manager enabled");
        }

        Debug.Log("✅ AGGRESSIVE AR RECOVERY COMPLETE");
        Debug.Log($"  - Planes detected: {(arPlaneManager != null ? arPlaneManager.trackables.count : 0)}");
    }

    /// <summary>
    /// Quick recovery - just disable/enable without full reset
    /// </summary>
    public void PerformQuickRecovery()
    {
        Debug.Log("🟡 PERFORMING QUICK AR RECOVERY...");
        StartCoroutine(QuickRecoverySequence());
    }

    private System.Collections.IEnumerator QuickRecoverySequence()
    {
        FindARComponents();

        // Disable AR Camera Manager
        if (arCameraManager != null)
        {
            arCameraManager.enabled = false;
            Debug.Log("  ✓ AR Camera Manager disabled");
        }

        yield return new WaitForEndOfFrame();

        // Re-enable AR Camera Manager
        if (arCameraManager != null)
        {
            arCameraManager.enabled = true;
            Debug.Log("  ✓ AR Camera Manager re-enabled");
        }

        yield return new WaitForEndOfFrame();

        // Disable and re-enable AR Plane Manager
        if (arPlaneManager != null)
        {
            arPlaneManager.enabled = false;
            Debug.Log("  ✓ AR Plane Manager disabled");
        }

        yield return new WaitForEndOfFrame();

        if (arPlaneManager != null)
        {
            arPlaneManager.enabled = true;
            Debug.Log("  ✓ AR Plane Manager re-enabled");
        }

        Debug.Log("✅ QUICK AR RECOVERY COMPLETE");
    }

    /// <summary>
    /// Find all AR components in scene
    /// </summary>
    private void FindARComponents()
    {
        if (arSession == null)
            arSession = FindAnyObjectByType<ARSession>();
        if (arCameraManager == null)
            arCameraManager = FindAnyObjectByType<ARCameraManager>();
        if (arPlaneManager == null)
            arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
    }

    /// <summary>
    /// Get current AR tracking status
    /// </summary>
    public string GetARStatus()
    {
        FindARComponents();
        
        string status = "AR STATUS:\n";
        status += $"  Session: {(arSession != null ? (arSession.enabled ? "✓ Enabled" : "✗ Disabled") : "✗ Not Found")}\n";
        status += $"  Camera: {(arCameraManager != null ? (arCameraManager.enabled ? "✓ Enabled" : "✗ Disabled") : "✗ Not Found")}\n";
        status += $"  Planes: {(arPlaneManager != null ? (arPlaneManager.enabled ? $"✓ Enabled ({arPlaneManager.trackables.count} detected)" : "✗ Disabled") : "✗ Not Found")}\n";
        
        return status;
    }
}
