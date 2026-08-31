using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Since XR initializes on startup, this script just waits for ARSession
/// to become ready then recycles ARCameraBackground so URP binds the feed.
/// </summary>
public class DeferredARLoader : MonoBehaviour
{
    [SerializeField] private float recycleDelay = 1.0f;

    private bool isARInitialized = false;

    private void Start()
    {
        StartCoroutine(WaitAndRecycleBackground());
    }

    private IEnumerator WaitAndRecycleBackground()
    {
        // Wait for ARSession to move past NotStarted/CheckingAvailability
        float timeout = 15f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            if (ARSession.state >= ARSessionState.SessionInitializing)
                break;
            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.Log($"[DeferredARLoader] AR Session state: {ARSession.state} after {elapsed:F1}s");

        // Extra settle time
        yield return new WaitForSeconds(recycleDelay);

        // Recycle ARCameraBackground so URP re-binds the camera texture
        ARCameraBackground bg = FindAnyObjectByType<ARCameraBackground>();
        if (bg != null)
        {
            bg.enabled = false;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            bg.enabled = true;
            Debug.Log("[DeferredARLoader] ARCameraBackground recycled - camera feed should now show");
        }
        else
        {
            Debug.LogWarning("[DeferredARLoader] ARCameraBackground not found");
        }

        // Ensure camera clear flags are correct
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.Depth;
            Debug.Log("[DeferredARLoader] Camera clear flags -> Depth");
        }

        isARInitialized = true;
    }

    // Keep this for compatibility with Level managers that check it
    public bool IsARInitialized => isARInitialized;

    // No-op since XR starts automatically now
    public void InitializeARManually() { }
}