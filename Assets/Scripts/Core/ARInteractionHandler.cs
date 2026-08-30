using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

/// <summary>
/// Handles AR interactions (tapping, raycasting to place objects)
/// Reusable across all levels
/// </summary>
public class ARInteractionHandler : MonoBehaviour
{
    private ARRaycastManager raycastManager;
    private ARSession arSession;

    private void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        if (raycastManager == null)
            raycastManager = FindAnyObjectByType<ARRaycastManager>();

        arSession = FindAnyObjectByType<ARSession>();
    }

    /// <summary>
    /// Casts a ray from screen position and returns the hit pose if successful
    /// </summary>
    public bool TryGetARHitPose(Vector2 screenPosition, out Pose hitPose)
    {
        hitPose = Pose.identity;

        if (raycastManager == null)
        {
            Debug.LogError("AR Raycast Manager not found!");
            return false;
        }

        List<ARRaycastHit> hits = new List<ARRaycastHit>();

        if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
        {
            hitPose = hits[0].pose;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Check if there's a valid AR plane at screen position
    /// </summary>
    public bool HasARPlaneAtPosition(Vector2 screenPosition)
    {
        List<ARRaycastHit> hits = new List<ARRaycastHit>();
        return raycastManager != null && raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon);
    }

    /// <summary>
    /// Reset the AR session and reinitialize tracking
    /// </summary>
    public void ResetARSession()
    {
        try
        {
            if (arSession == null)
            {
                arSession = FindAnyObjectByType<ARSession>();
            }

            if (arSession != null)
            {
                Debug.Log("🔄 Resetting AR Session tracking...");
                arSession.Reset();
            }
            else
            {
                Debug.LogWarning("⚠️ AR Session not found to reset");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error resetting AR session: {e.Message}");
        }
    }
}
