using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Slider-based rotation controller for placed AR devices.
/// Replaces the drag-based ObjectManipulator.
///
/// Setup in the Unity Editor:
///   1. Create a Slider (and optional panel + angle text) in your level canvas
///   2. Add this component to the same GameObject as the LevelNManager
///   3. Assign the slider, angle text (optional), and panel references below
///
/// Flow:
///   1. Tap a placed device → highlights cyan, slider panel appears
///   2. Drag the slider → device rotates around Y (0-360°, snaps to 15°)
///   3. Tap empty AR surface → deselect, slider panel hides
/// </summary>
public class RotationSliderController : MonoBehaviour
{
    [Header("UI References (assign in Inspector)")]
    [SerializeField] private Slider rotationSlider;       // The UI Slider
    [SerializeField] private TextMeshProUGUI angleText;    // Optional: shows "90°" etc.
    [SerializeField] private GameObject sliderPanel;        // Panel to show/hide (the slider's parent or wrapper)

    [Header("Settings")]
    [SerializeField] private float snapIncrement = 15f;     // Rotation step size in degrees

    // ── Runtime state ──────────────────────────────────────────────────────────

    private GameObject selectedDevice;
    private Camera mainCamera;

    // Cached device lookup — refreshed at most every 2 seconds to avoid
    // calling the expensive FindObjectsByType on every tap.
    private RotationIndicator[] cachedIndicators;
    private float lastCacheRefresh = -999f;
    private const float CACHE_REFRESH_INTERVAL = 2f;

    // AR plane detection toggle — off after 5 s of no placement activity.
    // Always ON at start and whenever a device is placed or removed.
    private ARPlaneManager cachedPlaneManager;
    private int   lastDeviceCount    = -1;   // -1 = not yet checked
    private float lastPlacementTime  = -1f;  // -1 = no device placed yet
    private float lastPlaneCheckTime =  0f;
    private const float PLANE_CHECK_INTERVAL  = 1f;
    private const float PLACEMENT_GRACE       = 5f;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    private void Start()
    {
        // Ensure raycasts hit trigger colliders (required for the tap colliders
        // that RotationIndicator creates on devices without built-in colliders).
        Physics.queriesHitTriggers = true;

        mainCamera = Camera.main;
        if (mainCamera == null)
            mainCamera = FindAnyObjectByType<Camera>();

        // Auto-find the Slider component inside the panel if not assigned directly
        if (rotationSlider == null && sliderPanel != null)
        {
            rotationSlider = sliderPanel.GetComponentInChildren<Slider>();
            if (rotationSlider != null)
                Debug.Log("[RotationSliderController] Auto-found Slider component inside sliderPanel");
        }

        Debug.Log($"[RotationSliderController] Start — rotationSlider: {(rotationSlider != null ? "assigned ✓" : "NULL ✗")}, angleText: {(angleText != null ? "assigned ✓" : "NULL")}, sliderPanel: {(sliderPanel != null ? "assigned ✓" : "NULL")}");

        if (rotationSlider != null)
        {
            int maxSteps = Mathf.RoundToInt(360f / snapIncrement); // 24 for 15°
            rotationSlider.minValue = 0;
            rotationSlider.maxValue = maxSteps;
            rotationSlider.wholeNumbers = true;
            rotationSlider.direction = Slider.Direction.LeftToRight;
            rotationSlider.navigation = new Navigation { mode = Navigation.Mode.None };
            rotationSlider.onValueChanged.AddListener(OnSliderValueChanged);
        }
        else
        {
            Debug.LogWarning("[RotationSliderController] No slider found! Make sure your Slider Panel has a Slider component as a child.");
        }

        HideSlider();
    }

    private void Update()
    {
        // If the selected device was destroyed (undo / reset / level change), clean up.
        if (selectedDevice != null && !selectedDevice.activeInHierarchy)
            DeselectDevice();

        // Turn plane detection off when all devices are placed and stable.
        UpdatePlaneDetection();

        HandleInput();
    }

    // ── Input ──────────────────────────────────────────────────────────────────

    private void HandleInput()
    {
        // Touch first (mobile), mouse as fallback
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            HandleTap(Touchscreen.current.primaryTouch.position.ReadValue());
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            HandleTap(Mouse.current.position.ReadValue());
        }
    }

    // Pre-allocated buffer to avoid garbage on every tap (mobile GC spike prevention).
    private RaycastHit[] raycastBuffer = new RaycastHit[16];

    private void HandleTap(Vector2 screenPosition)
    {
        // If the tap landed on any UI element (slider, buttons, panels), don't
        // treat it as a select / deselect — let the UI handle it.
        if (IsPointerOverUIElement(screenPosition))
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        // ── Attempt 1: Physics.RaycastNonAlloc ────────────────────────────────
        // Works for devices that have colliders the ray can reach.
        // Uses a pre-allocated buffer to avoid garbage collection on every tap.
        int hitCount = Physics.RaycastNonAlloc(ray, raycastBuffer, 1000f);

        // Sort only the filled portion by distance — closest first.
        System.Array.Sort(raycastBuffer, 0, hitCount, Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));

        for (int i = 0; i < hitCount; i++)
        {
            GameObject device = FindDeviceWithRotationIndicator(raycastBuffer[i].collider.gameObject);
            if (device != null)
            {
                SelectDevice(device);
                return;
            }
        }

        // ── Attempt 2: Distance-based fallback ───────────────────────────────
        // For devices whose colliders are too thin / blocked by the AR plane,
        // find the placed device closest to the camera ray.  Uses the renderer
        // bounds center (middle of the visible model) instead of transform.position
        // (which is at the base on the AR plane) so the user can tap anywhere
        // on the device body.
        EnsureIndicatorCache();
        RotationIndicator[] indicators = cachedIndicators;

        GameObject closest  = null;
        float    closestDist = float.MaxValue;

        foreach (RotationIndicator ri in indicators)
        {
            if (ri == null) continue;

            // Use the center of the renderer bounds — but ONLY renderers that are
            // close to the device base (within 50 cm).  This excludes the
            // DeviceLabel text (floats ~2 m above) and the rotation guide arrows
            // (LineRenderers), which would otherwise drag the center upward and
            // make the distance check useless.
            Vector3 checkPos = ri.transform.position;
            Renderer[] rends = ri.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = new Bounds(ri.transform.position, Vector3.zero);
                bool found = false;
                foreach (Renderer r in rends)
                {
                    if (r is LineRenderer) continue;  // skip rotation guide arrows
                    if (Vector3.Distance(r.bounds.center, ri.transform.position) > 0.5f) continue; // skip label text far above

                    if (!found) { b = r.bounds; found = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (found) checkPos = b.center;
            }

            // Project the device position onto the ray and measure perpendicular distance.
            Vector3  toDev  = checkPos - ray.origin;
            float    proj   = Vector3.Dot(toDev, ray.direction);
            if (proj < 0) continue;                          // behind camera

            Vector3  point  = ray.origin + ray.direction * proj;
            float    dist   = Vector3.Distance(checkPos, point);

            if (dist < closestDist)
            {
                closestDist = dist;
                closest     = ri.gameObject;
            }
        }

        // 15 cm threshold — generous enough to tap anywhere on the device body
        Debug.Log($"[RotationSlider] Fallback: {indicators.Length} devices found, closest = {closestDist:F3}m ({closest?.name ?? "none"})");
        if (closest != null && closestDist < 0.15f)
        {
            SelectDevice(closest);
            return;
        }

        // No device found — tapped empty surface, deselect.
        if (selectedDevice != null)
            DeselectDevice();
    }

    private bool IsPointerOverUIElement(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;
        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    /// <summary>
    /// Walk up the hierarchy from the hit object looking for a RotationIndicator.
    /// Ports and cables won't have one, so they're naturally excluded.
    /// </summary>
    private GameObject FindDeviceWithRotationIndicator(GameObject hitObj)
    {
        Transform current = hitObj.transform;
        while (current != null)
        {
            if (current.GetComponent<RotationIndicator>() != null)
                return current.gameObject;
            current = current.parent;
        }
        return null;
    }

    /// <summary>
    /// Refreshes the cached RotationIndicator list at most every CACHE_REFRESH_INTERVAL
    /// seconds, avoiding the expensive FindObjectsByType call on every tap.
    /// </summary>
    private void EnsureIndicatorCache()
    {
        if (cachedIndicators == null || Time.time - lastCacheRefresh > CACHE_REFRESH_INTERVAL)
        {
            cachedIndicators = FindObjectsByType<RotationIndicator>();
            lastCacheRefresh = Time.time;
        }
    }

    /// <summary>
    /// Keeps AR plane detection ON while the user needs to place devices,
    /// and turns it OFF after all devices have been placed and stable for
    /// PLACEMENT_GRACE seconds (saves CPU/heat during config and cable tasks).
    /// Turns back ON immediately whenever a device is removed (undo/reset).
    /// </summary>
    private void UpdatePlaneDetection()
    {
        if (Time.time - lastPlaneCheckTime < PLANE_CHECK_INTERVAL) return;
        lastPlaneCheckTime = Time.time;

        // Lazy-find the ARPlaneManager once.
        if (cachedPlaneManager == null)
            cachedPlaneManager = FindAnyObjectByType<ARPlaneManager>();
        if (cachedPlaneManager == null) return;

        EnsureIndicatorCache();
        int currentCount = cachedIndicators == null ? 0 : cachedIndicators.Length;

        // A device was placed — reset the grace timer.
        if (currentCount > lastDeviceCount && lastDeviceCount >= 0)
            lastPlacementTime = Time.time;

        bool needsDetection;

        if (lastDeviceCount < 0)
        {
            // First check ever — always ON at level start.
            needsDetection = true;
        }
        else if (currentCount == 0)
        {
            // No devices placed yet — always ON.
            needsDetection = true;
        }
        else if (currentCount < lastDeviceCount)
        {
            // A device was removed (undo/reset) — turn ON and reset grace.
            lastPlacementTime = Time.time;
            needsDetection = true;
        }
        else if (lastPlacementTime < 0f)
        {
            // Grace timer not started yet — stay ON.
            needsDetection = true;
        }
        else
        {
            // All devices stable — OFF after grace period.
            needsDetection = (Time.time - lastPlacementTime) < PLACEMENT_GRACE;
        }

        lastDeviceCount = currentCount;

        var desired = needsDetection ? PlaneDetectionMode.Horizontal : PlaneDetectionMode.None;
        if (cachedPlaneManager.requestedDetectionMode != desired)
        {
            cachedPlaneManager.requestedDetectionMode = desired;
            Debug.Log($"[RotationSlider] Plane detection → {(needsDetection ? "ON" : "OFF")} ({currentCount} devices)");
        }
    }

    /// <summary>
    // ── Select / Deselect ─────────────────────────────────────────────────────

    private void SelectDevice(GameObject device)
    {
        // Switching selection — remove highlight from old device first
        if (selectedDevice != null && selectedDevice != device)
            DeselectDevice();

        selectedDevice = device;

        // Highlight
        var indicator = device.GetComponent<RotationIndicator>();
        if (indicator != null)
            indicator.Highlight();

        // Snap slider to the device's current Y angle (nearest increment)
        if (rotationSlider != null)
        {
            float currentY = device.transform.eulerAngles.y;
            int sliderValue = Mathf.Clamp(
                Mathf.RoundToInt(currentY / snapIncrement),
                0,
                Mathf.RoundToInt(360f / snapIncrement));
            rotationSlider.value = sliderValue; // triggers OnSliderValueChanged → snaps device
        }

        ShowSlider();
        Debug.Log($"[RotationSlider] Selected '{device.name}' at {device.transform.eulerAngles.y:F0}°");
    }

    private void DeselectDevice()
    {
        if (selectedDevice != null)
        {
            var indicator = selectedDevice.GetComponent<RotationIndicator>();
            if (indicator != null)
                indicator.RemoveHighlight();
        }
        selectedDevice = null;
        HideSlider();
    }

    /// <summary>
    /// Called by LevelNManager.ResetLevelState() to clear rotation state.
    /// </summary>
    public void ForceDeselect()
    {
        DeselectDevice();
    }

    // ── Slider callback ────────────────────────────────────────────────────────

    private void OnSliderValueChanged(float value)
    {
        if (selectedDevice == null)
            return;

        float angle = value * snapIncrement;
        Vector3 euler = selectedDevice.transform.eulerAngles;
        euler.y = angle;
        selectedDevice.transform.eulerAngles = euler;

        if (angleText != null)
            angleText.text = $"{angle:F0}°";
    }

    // ── Show / Hide ────────────────────────────────────────────────────────────

    private void ShowSlider()
    {
        if (sliderPanel != null)
        {
            sliderPanel.SetActive(true);
            Debug.Log("[RotationSliderController] ShowSlider — panel activated");
        }
        else if (rotationSlider != null)
        {
            rotationSlider.gameObject.SetActive(true);
            Debug.Log("[RotationSliderController] ShowSlider — slider gameObject activated");
        }
        else
        {
            Debug.LogWarning("[RotationSliderController] ShowSlider — no slider or panel assigned! Assign them in the Inspector.");
        }
    }

    private void HideSlider()
    {
        if (sliderPanel != null)
            sliderPanel.SetActive(false);
        else if (rotationSlider != null)
            rotationSlider.gameObject.SetActive(false);
    }
}
