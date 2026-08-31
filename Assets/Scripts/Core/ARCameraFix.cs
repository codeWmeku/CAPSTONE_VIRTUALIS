using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Ensures the AR camera renders the real-world feed correctly under URP.
/// Attach to the AR Camera (the one with ARCameraBackground).
/// </summary>
public class ARCameraFix : MonoBehaviour
{
    private Camera arCamera;
    private ARCameraBackground arCameraBg;

    private void Awake()
    {
        arCamera = GetComponent<Camera>();
        arCameraBg = GetComponent<ARCameraBackground>();
    }

    private void Start()
    {
        ApplyCameraSettings();
        // Subscribe to AR session state changes so we can re-bind when AR becomes ready
        ARSession.stateChanged += OnARSessionStateChanged;
    }

    private void OnDestroy()
    {
        ARSession.stateChanged -= OnARSessionStateChanged;
    }

    private void OnARSessionStateChanged(ARSessionStateChangedEventArgs args)
    {
        // When the camera becomes available, recycle the background component
        if (args.state == ARSessionState.SessionTracking ||
            args.state == ARSessionState.SessionInitializing)
        {
            Debug.Log($"[ARCameraFix] AR state -> {args.state}, recycling camera background.");
            StartCoroutine(RecycleBackground());
        }
    }

    private void ApplyCameraSettings()
    {
        if (arCamera != null)
        {
            arCamera.enabled = true;
            arCamera.clearFlags = CameraClearFlags.Depth;
            arCamera.nearClipPlane = 0.01f;
            arCamera.farClipPlane = 1000f;
            Debug.Log("[ARCameraFix] Camera clear flags -> Depth ✓");
        }

        if (arCameraBg == null)
        {
            Debug.LogWarning("[ARCameraFix] ARCameraBackground not found - adding it.");
            arCameraBg = gameObject.AddComponent<ARCameraBackground>();
        }
        arCameraBg.enabled = true;
        Debug.Log("[ARCameraFix] ARCameraBackground enabled ✓");
    }

    private IEnumerator RecycleBackground()
    {
        if (arCameraBg == null) yield break;

        arCameraBg.enabled = false;
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        arCameraBg.enabled = true;

        // Re-apply clear flags in case something reset them
        if (arCamera != null)
            arCamera.clearFlags = CameraClearFlags.Depth;

        Debug.Log("[ARCameraFix] Background recycled after AR state change ✓");
    }
}