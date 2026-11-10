using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks how many times each prefab base-name has been placed in the current level.
/// First instance → "PC", second → "PC 2", third → "PC 3", etc.
/// Call ResetLevel() in every LevelManager.ResetLevelState() to clear counters.
/// </summary>
public class PrefabLabelManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────

    public static PrefabLabelManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Destroy only this component, not the whole GameObject (which may be shared)
            Destroy(this);
            return;
        }
        Instance = this;
        // Only mark DontDestroyOnLoad when we are a true root object
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
    }

    // ── State ─────────────────────────────────────────────────────────────────

    // Count of instances placed per base-name key this level
    private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Register a newly spawned device, attach a styled label to it, and return
    /// the display name that was assigned.
    ///
    /// Pass the plain base-name of the prefab type ("PC", "Router", "Switch").
    ///
    /// Slot-based (preferred): pass the 1-based slot number.
    ///   number = 1  → "PC"      (no suffix for the first instance)
    ///   number = 2  → "PC 2"
    ///   number = 3  → "PC 3"
    ///
    /// Counter-based fallback (number <= 0): increments an internal counter.
    /// Use this only when the slot is not known in advance.
    /// </summary>
    public string Register(GameObject device, string baseName, int number = 0)
    {
        if (device == null || string.IsNullOrEmpty(baseName))
        {
            Debug.LogWarning("[PrefabLabelManager] Register called with null device or empty name.");
            return baseName;
        }

        int slot;
        if (number > 0)
        {
            // Slot-based: use the caller-supplied number directly
            slot = number;
        }
        else
        {
            // Counter-based fallback
            if (!_counts.TryGetValue(baseName, out int count))
                count = 0;
            count++;
            _counts[baseName] = count;
            slot = count;
        }

        // slot 1 → plain name; slot 2+ → "Name N"
        string displayName = slot <= 1 ? baseName : $"{baseName} {slot}";

        // Attach the visual label
        DeviceLabel.Attach(device, displayName);

        Debug.Log($"[PrefabLabelManager] Registered '{displayName}' (slot {slot} for '{baseName}')");
        return displayName;
    }

    /// <summary>
    /// Reset all counters. Call this in every LevelManager.ResetLevelState()
    /// so that re-placed devices get correct numbers again.
    /// </summary>
    public void ResetLevel()
    {
        _counts.Clear();
        Debug.Log("[PrefabLabelManager] Level counters reset.");
    }

    // ── Fallback: auto-create if not in scene ─────────────────────────────────

    /// <summary>
    /// Returns the singleton, creating a temporary one if it's missing from the
    /// scene (safety net — the manager should always be in the scene).
    /// </summary>
    public static PrefabLabelManager GetOrCreate()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("PrefabLabelManager");
        Debug.LogWarning("[PrefabLabelManager] Not found in scene — created automatically.");
        return go.AddComponent<PrefabLabelManager>();
    }
}
