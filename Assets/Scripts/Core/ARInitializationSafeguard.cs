using UnityEngine;
using UnityEngine.XR.ARFoundation;
using System.Collections;

/// <summary>
/// Safeguard that detects if AR Core initialization is hanging
/// and gracefully disables it to prevent app freeze on Poco F7 and similar devices
/// </summary>
public class ARInitializationSafeguard : MonoBehaviour
{
    [SerializeField] private float initializationTimeout = 10f;  // Max 10 seconds for AR to initialize
    
    private ARSession arSession;
    private bool arInitialized = false;
    private float initStartTime = 0f;

    private void Awake()
    {
        // Find AR components
        arSession = FindAnyObjectByType<ARSession>();
        
        if (arSession != null)
        {
            Debug.Log("🔍 ARInitializationSafeguard: AR Session found - monitoring initialization...");
            initStartTime = Time.time;
            StartCoroutine(MonitorARInitialization());
        }
        else
        {
            Debug.Log("ℹ️ ARInitializationSafeguard: No AR Session in scene - no safeguard needed");
        }
    }

    private IEnumerator MonitorARInitialization()
    {
        // Wait for AR to initialize
        float elapsedTime = 0f;
        
        while (!arInitialized && elapsedTime < initializationTimeout)
        {
            elapsedTime = Time.time - initStartTime;
            
            // Check if AR session is tracking
            if (arSession != null && arSession.enabled)
            {
                try
                {
                    // If we can access AR objects, it's initialized
                    var arCameraManager = FindAnyObjectByType<ARCameraManager>();
                    if (arCameraManager != null && arCameraManager.enabled)
                    {
                        arInitialized = true;
                        Debug.Log($"✅ AR initialized successfully in {elapsedTime:F2} seconds");
                        yield break;
                    }
                }
                catch
                {
                    // AR is having issues
                }
            }
            
            yield return new WaitForSeconds(0.5f);
        }

        // If we reach here, AR didn't initialize in time
        if (!arInitialized)
        {
            Debug.LogWarning($"⚠️ AR initialization timeout after {initializationTimeout} seconds - disabling AR to prevent freeze");
            DisableARSafely();
        }
    }

    private void DisableARSafely()
    {
        try
        {
            // Disable AR Session
            if (arSession != null)
            {
                arSession.enabled = false;
                Debug.Log("✓ AR Session disabled");
            }

            // Disable AR Camera Manager
            var arCameraManager = FindAnyObjectByType<ARCameraManager>();
            if (arCameraManager != null)
            {
                arCameraManager.enabled = false;
                arCameraManager.gameObject.SetActive(false);
                Debug.Log("✓ AR Camera Manager disabled");
            }

            // Disable AR Plane Manager
            var arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
            if (arPlaneManager != null)
            {
                arPlaneManager.enabled = false;
                arPlaneManager.gameObject.SetActive(false);
                Debug.Log("✓ AR Plane Manager disabled");
            }

            Debug.Log("✅ AR systems safely disabled - game will continue without AR");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error disabling AR: {e.Message}");
        }
    }

    public bool IsARInitialized => arInitialized;
    public bool IsARAvailable => arSession != null && arSession.enabled;
}
