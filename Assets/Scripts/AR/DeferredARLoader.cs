using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

/// <summary>
/// Deferred AR Loader
/// Manually initializes ARCore AFTER the loading screen completes.
/// This prevents app freeze on low-end devices like Poco F7.
/// 
/// Attach this to an object in the level scene that activates AFTER loading screen finishes.
/// </summary>
public class DeferredARLoader : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float delayBeforeInitialization = 0.5f;
    [Tooltip("If true, initializes AR when this script starts. If false, call InitializeARManually() from another script.")]
    [SerializeField] private bool initializeOnStart = true;

    private bool isARInitialized = false;

    private void Start()
    {
        if (initializeOnStart)
        {
            StartCoroutine(LoadARSubsystemAsync());
        }
    }

    /// <summary>
    /// Public method to manually trigger AR initialization from level managers
    /// </summary>
    public void InitializeARManually()
    {
        if (!isARInitialized)
        {
            StartCoroutine(LoadARSubsystemAsync());
        }
    }

    private IEnumerator LoadARSubsystemAsync()
    {
        Debug.Log("[AR Initialization] Waiting before ARCore framework initialization...");
        
        // Give the engine time to transition scenes and settle UI
        yield return new WaitForSeconds(delayBeforeInitialization);

        Debug.Log("[AR Initialization] Starting ARCore framework manually...");

        // Initialize the XR Loader backend asynchronously
        if (XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null)
        {
            if (!XRGeneralSettings.Instance.Manager.isInitializationComplete)
            {
                Debug.Log("[AR Initialization] XR Manager not initialized - initializing loader...");
                yield return XRGeneralSettings.Instance.Manager.InitializeLoader();
            }

            if (XRGeneralSettings.Instance.Manager.isInitializationComplete)
            {
                Debug.Log("[AR Initialization] Loader ready. Starting subsystems (Camera/Tracking)...");

                // Start the hardware systems (Camera sensor, tracking, etc.)
                XRGeneralSettings.Instance.Manager.StartSubsystems();

                isARInitialized = true;
                Debug.Log("[AR Initialization] ✓ ARCore active and running smoothly!");
            }
            else
            {
                Debug.LogError("[AR Initialization] ✗ ARCore loader failed to initialize.");
            }
        }
        else
        {
            Debug.LogError("[AR Initialization] ✗ XRGeneralSettings.Instance or Manager is NULL!");
        }
    }

    /// <summary>
    /// Clean up subsystems when leaving AR mode or closing the app
    /// </summary>
    private void OnDestroy()
    {
        if (isARInitialized && XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null)
        {
            if (XRGeneralSettings.Instance.Manager.isInitializationComplete)
            {
                Debug.Log("[AR Cleanup] Shutting down AR subsystems...");
                XRGeneralSettings.Instance.Manager.StopSubsystems();
                XRGeneralSettings.Instance.Manager.DeinitializeLoader();
                Debug.Log("[AR Cleanup] ✓ AR subsystems shutdown completed.");
            }
        }
    }

    public bool IsARInitialized => isARInitialized;
}
