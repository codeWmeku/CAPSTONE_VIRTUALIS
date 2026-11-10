using UnityEngine;

/// <summary>
/// Utility helpers for placing AR devices exactly on a detected surface.
///
/// Problem: AR Foundation's raycast returns the surface position at the hit point.
/// If a prefab's pivot is at its geometric center (common in Blender exports),
/// Instantiate(prefab, hitPos, rot) places the CENTER of the model at the surface —
/// the bottom half sinks into the floor.
///
/// Fix: Instantiate at a temporary position, measure how far the lowest point of
/// the mesh is below the pivot, then shift the object up by that amount so the
/// bottom of the mesh lands exactly on the surface.
/// </summary>
public static class PlacementUtils
{
    /// <summary>
    /// Instantiate a prefab and snap its bottom to the given surface position.
    /// Equivalent to Instantiate(prefab, surfacePos, rot) but with automatic
    /// ground-snap so the base of the model sits flush on the AR plane.
    /// </summary>
    /// <param name="prefab">The prefab to spawn.</param>
    /// <param name="surfacePos">World-space hit point on the AR plane.</param>
    /// <param name="rot">Desired world rotation (usually pose.rotation).</param>
    /// <param name="extraYOffset">Optional extra lift above the surface in metres
    /// (positive = up). Useful when you want a tiny gap so the model doesn't
    /// z-fight with the AR plane mesh.</param>
    /// <returns>The instantiated GameObject with its bottom on the surface.</returns>
    public static GameObject InstantiateOnSurface(
        GameObject prefab,
        Vector3    surfacePos,
        Quaternion rot,
        float      extraYOffset = 0.002f)
    {
        if (prefab == null)
        {
            Debug.LogError("[PlacementUtils] prefab is null");
            return null;
        }

        // 1. Spawn at the surface position so the renderers are active and
        //    their world-space bounds are computable.
        GameObject go = Object.Instantiate(prefab, surfacePos, rot);

        // 2. Measure the lowest Y-point of all renderers in world space.
        float lowestY = GetWorldSpaceBottom(go, surfacePos.y);

        // 3. The pivot is currently at surfacePos.y.
        //    The bottom of the mesh is at lowestY (which may be below surfacePos.y
        //    if the pivot is in the center).
        //    Shift up so the bottom touches surfacePos.y.
        float pivotToBottom = surfacePos.y - lowestY;   // positive when bottom is below surface
        go.transform.position = new Vector3(
            surfacePos.x,
            surfacePos.y + pivotToBottom + extraYOffset,
            surfacePos.z);

        return go;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Returns the lowest world-space Y coordinate of any renderer in the object.
    /// Falls back to the pivot Y if no renderers are found.
    /// </summary>
    private static float GetWorldSpaceBottom(GameObject go, float fallback)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return fallback;

        float minY = float.MaxValue;
        foreach (Renderer r in renderers)
        {
            // bounds.min.y is the lowest corner of the AABB in world space
            float bottom = r.bounds.min.y;
            if (bottom < minY) minY = bottom;
        }

        return minY < float.MaxValue ? minY : fallback;
    }
}
