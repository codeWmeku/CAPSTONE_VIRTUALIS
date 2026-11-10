using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Utility to check for collisions and overlaps between placed devices
/// Prevents devices from merging or overlapping during placement
/// </summary>
public class CollisionChecker : MonoBehaviour
{
    [SerializeField] private float minDistanceBetweenDevices = 0.15f; // Minimum distance between device centers (15cm separation)
    [SerializeField] private LayerMask deviceLayer; // Layer mask for device colliders
    
    private List<GameObject> placedDevices = new List<GameObject>();

    /// <summary>
    /// Check if a device can be placed at given position without colliding
    /// </summary>
    public bool CanPlaceDevice(Vector3 position, float deviceRadius, GameObject excludeDevice = null)
    {
        // Check distance to all other placed devices
        foreach (GameObject device in placedDevices)
        {
            if (device == null)
                continue;

            if (excludeDevice != null && device == excludeDevice)
                continue;

            float distanceBetween = Vector3.Distance(position, device.transform.position);
            
            // Get the bounds of the other device to calculate its size
            Bounds deviceBounds = GetDeviceBounds(device);
            float otherDeviceRadius = deviceBounds.extents.magnitude; // Approximate radius
            
            float minimumDistance = deviceRadius + otherDeviceRadius + minDistanceBetweenDevices;

            if (distanceBetween < minimumDistance)
            {
                Debug.Log($"⚠️ Collision detected! Distance: {distanceBetween:F2}m, Required: {minimumDistance:F2}m");
                return false;
            }
        }

        // Check for physics overlaps
        Collider[] overlaps = Physics.OverlapSphere(position, deviceRadius);
        foreach (Collider col in overlaps)
        {
            if (col.CompareTag("Device") || col.gameObject.layer == LayerMask.NameToLayer("Device"))
            {
                if (excludeDevice == null || col.gameObject != excludeDevice)
                {
                    Debug.Log($"⚠️ Physics overlap detected with: {col.gameObject.name}");
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Register a device as placed (add to tracking list)
    /// </summary>
    public void RegisterDevice(GameObject device)
    {
        if (device != null && !placedDevices.Contains(device))
        {
            placedDevices.Add(device);
            
            Debug.Log($"✓ Device registered: {device.name}");
        }
    }

    /// <summary>
    /// Unregister a device (remove from tracking)
    /// </summary>
    public void UnregisterDevice(GameObject device)
    {
        if (placedDevices.Contains(device))
        {
            placedDevices.Remove(device);
            Debug.Log($"✓ Device unregistered: {device.name}");
        }
    }

    /// <summary>
    /// Get the bounds of a device (accounting for all child colliders)
    /// </summary>
    private Bounds GetDeviceBounds(GameObject device)
    {
        Collider[] colliders = device.GetComponentsInChildren<Collider>();
        
        if (colliders.Length == 0)
        {
            // Fallback: use a default size
            return new Bounds(device.transform.position, Vector3.one * 0.2f);
        }

        Bounds bounds = new Bounds(device.transform.position, Vector3.zero);
        bool found = false;

        for (int i = 0; i < colliders.Length; i++)
        {
            // Ignore trigger colliders (like ports)
            if (colliders[i].isTrigger) continue;

            // Ignore tap-only colliders (added by RotationIndicator for raycast selection)
            if (colliders[i].gameObject.name == "TapCollider") continue;

            if (!found)
            {
                bounds = colliders[i].bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(colliders[i].bounds);
            }
        }

        if (!found)
            return new Bounds(device.transform.position, Vector3.one * 0.2f);

        return bounds;
    }

    /// <summary>
    /// Clear all registered devices
    /// </summary>
    public void ClearAllDevices()
    {
        placedDevices.Clear();
        Debug.Log("✓ All devices cleared from collision checker");
    }

    /// <summary>
    /// Get approximate device radius for collision checking
    /// </summary>
    public float GetDeviceRadius(GameObject device)
    {
        Bounds bounds = GetDeviceBounds(device);
        return bounds.extents.magnitude;
    }
}
