using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Ensures AR camera renders properly on device
/// Attach to Main Camera in Level scenes
/// </summary>
public class ARCameraFix : MonoBehaviour
{
    private Camera arCamera;
    private ARCameraBackground arCameraBg;

    private void Start()
    {
        arCamera = GetComponent<Camera>();
        arCameraBg = GetComponent<ARCameraBackground>();

        if (arCamera != null)
        {
            // CRITICAL: Set to Depth for AR to render the camera feed
            arCamera.enabled = true;
            arCamera.clearFlags = CameraClearFlags.Depth;
            arCamera.nearClipPlane = 0.01f;
            arCamera.farClipPlane = 1000f;
            Debug.Log("✓ AR Camera configured - Clear Flags set to DEPTH");
        }

        if (arCameraBg != null)
        {
            // Ensure AR background renders
            arCameraBg.enabled = true;
            Debug.Log("✓ AR Camera Background enabled");
        }
        else
        {
            Debug.LogWarning("⚠️ ARCameraBackground not found - adding it now");
            arCameraBg = gameObject.AddComponent<ARCameraBackground>();
            arCameraBg.enabled = true;
        }
    }
}
