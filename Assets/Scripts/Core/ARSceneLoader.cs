using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles clean XR restart between scene loads.
/// Place on a GameObject in your first/loading scene with DontDestroyOnLoad.
/// Call ARSceneLoader.LoadScene("Level_1") instead of SceneManager.LoadScene for AR levels.
/// </summary>
public class ARSceneLoader : MonoBehaviour
{
    private static ARSceneLoader instance;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        Debug.Log("✓ ARSceneLoader initialized with DontDestroyOnLoad");
    }

    /// <summary>
    /// Use this instead of SceneManager.LoadScene for any AR level.
    /// Properly stops XR, unloads the old scene, then restarts XR in the new one.
    /// </summary>
    public static void LoadScene(string sceneName)
    {
        if (instance == null)
        {
            Debug.LogWarning("[ARSceneLoader] No instance found, falling back to SceneManager.");
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return;
        }
        instance.StartCoroutine(instance.ReloadWithXRReset(sceneName));
    }

    private IEnumerator ReloadWithXRReset(string sceneName)
    {
        Debug.Log($"[ARSceneLoader] Starting XR reset for scene: {sceneName}");

        // 1 — Stop and tear down XR subsystems FIRST
        var manager = XRGeneralSettings.Instance?.Manager;
        if (manager != null)
        {
            Debug.Log("🔄 Stopping XR subsystems...");
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        yield return new WaitForSeconds(0.5f);

        // 2 — Load the new scene
        Debug.Log($"📂 Loading scene: {sceneName}");
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        yield return op;

        // 3 — Wait for scene to fully initialize
        yield return new WaitForSeconds(0.5f);

        // 4 — Reinitialize and start XR
        if (manager != null)
        {
            Debug.Log("🔄 Reinitializing XR loader...");
            yield return manager.InitializeLoader();
            manager.StartSubsystems();
            Debug.Log("✓ XR subsystems restarted");
        }

        // 5 — Wait for AR Foundation to detect planes
        yield return new WaitForSeconds(1.0f);

        // 6 — Ensure AR Session is reset and ready
        try
        {
            var arSession = FindAnyObjectByType<ARSession>();
            if (arSession != null)
            {
                arSession.Reset();
                Debug.Log("✓ AR Session reset");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"⚠️ AR Session reset failed: {e.Message}");
        }

        // 7 — Ensure AR Camera is enabled
        var arCamera = FindAnyObjectByType<ARCameraManager>();
        if (arCamera != null)
        {
            arCamera.enabled = true;
            arCamera.gameObject.SetActive(true);
            Debug.Log("✓ AR Camera Manager enabled");
        }

        Debug.Log($"✓ [ARSceneLoader] XR fully restarted for scene: {sceneName}");
    }
}
