using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Enhanced object manipulation - rotation of placed devices via touch/mouse input
/// Supports:
/// - Single-finger/mouse drag rotation around Y-axis (vertical)
/// - Two-finger pinch rotation (touch)
/// - Optional snap-to-angles (45°/90° increments)
/// - Rotation constraint checking (collision detection)
/// - Visual angle display during rotation
/// - Undo/redo support for rotations
/// Reusable across all levels
/// </summary>
public class ObjectManipulator : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private float rotationSensitivity = 1.5f; // Degrees per pixel of drag
    [SerializeField] private float minRotationDelta = 0.1f; // Minimum rotation to register (prevents jitter)
    [SerializeField] private float touchRotationSensitivity = 2.0f; // Sensitivity multiplier for touch
    
    [Header("Rotation Constraints")]
    [SerializeField] private bool enableRotationConstraints = true; // Prevent rotation if collisions occur
    [SerializeField] private float constraintCheckRadius = 0.5f; // Radius for collision checking
    
    [Header("Snap to Angles")]
    [SerializeField] private bool enableSnapToAngles = false; // Snap to 45°/90° increments
    [SerializeField] private float snapAngleIncrement = 45f; // Snap to this angle (45, 90, etc.)
    
    [Header("Visual Feedback")]
    [SerializeField] private bool showRotationAngle = true; // Display angle while rotating
    [SerializeField] private Canvas worldCanvas; // For displaying rotation angle in world space
    [SerializeField] private float angleDisplayHeight = 0.3f; // Height above object for angle display
    
    private GameObject selectedObject = null;
    private Vector2 lastTouchPosition = Vector2.zero;
    private bool isRotating = false;
    private float totalRotationThisFrame = 0f;
    private float initialRotationY = 0f; // Initial Y rotation when drag started
    
    private Camera mainCamera;
    private float rotationStartTime = 0f;
    private const float HOLD_TIME_THRESHOLD = 0.3f; // Time to hold before rotation is recognized
    
    // Multi-touch support
    private float lastTwoFingerDistance = 0f;
    private bool isTwoFingerRotating = false;
    
    // Rotation history for undo/redo
    private Stack<RotationState> rotationHistory = new Stack<RotationState>();
    private const int MAX_ROTATION_HISTORY = 50;
    
    // Visual feedback
    private TextMeshProUGUI angleDisplayText;
    private GameObject angleDisplayObject;
    
    private struct RotationState
    {
        public GameObject targetObject;
        public Quaternion rotation;
        public float timestamp;
    }

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
            Debug.LogError("Main Camera not found!");
        
        // Initialize rotation history
        rotationHistory.Clear();
    }

    private void Update()
    {
        HandleMouseInput();
        HandleTouchInput();
    }

    /// <summary>
    /// Handle mouse input for object rotation
    /// </summary>
    private void HandleMouseInput()
    {
        if (Mouse.current == null)
            return;

        // Left mouse button pressed
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            TrySelectObject(mousePos);
            lastTouchPosition = mousePos;
            rotationStartTime = Time.time;
            if (selectedObject != null)
            {
                initialRotationY = selectedObject.transform.eulerAngles.y;
            }
        }

        // Mouse button held - rotate
        if (Mouse.current.leftButton.isPressed && selectedObject != null)
        {
            Vector2 currentPos = Mouse.current.position.ReadValue();
            
            // Only rotate after holding for a brief moment (prevents accidental rotation during tap)
            if (Time.time - rotationStartTime >= HOLD_TIME_THRESHOLD)
            {
                if (!isRotating)
                {
                    isRotating = true;
                    HighlightSelectedObject();
                    SaveRotationState();
                    Debug.Log($"🔄 Started rotating: {selectedObject.name}");
                }
                
                RotateObject(currentPos);
                UpdateAngleDisplay();
            }
            
            lastTouchPosition = currentPos;
        }

        // Mouse button released
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (isRotating)
            {
                Debug.Log($"✓ Finished rotating: {selectedObject.name}");
                HideAngleDisplay();
            }
            
            DeselectObject();
        }
    }

    /// <summary>
    /// Handle touch input for object rotation (single-finger and two-finger)
    /// </summary>
    private void HandleTouchInput()
    {
        if (Touchscreen.current == null)
            return;

        var touch = Touchscreen.current.primaryTouch;
        
        // Check for two-finger touch
        if (Touchscreen.current.touches.Count >= 2)
        {
            HandleTwoFingerRotation();
            return;
        }

        // Single touch
        // Touch began
        if (touch.press.wasPressedThisFrame)
        {
            Vector2 touchPos = touch.position.ReadValue();
            TrySelectObject(touchPos);
            lastTouchPosition = touchPos;
            rotationStartTime = Time.time;
            isTwoFingerRotating = false;
            if (selectedObject != null)
            {
                initialRotationY = selectedObject.transform.eulerAngles.y;
            }
        }

        // Touch moved - rotate
        if (touch.press.isPressed && selectedObject != null)
        {
            Vector2 currentPos = touch.position.ReadValue();
            
            // Only rotate after holding for a brief moment
            if (Time.time - rotationStartTime >= HOLD_TIME_THRESHOLD)
            {
                if (!isRotating)
                {
                    isRotating = true;
                    HighlightSelectedObject();
                    SaveRotationState();
                    Debug.Log($"🔄 Started rotating: {selectedObject.name}");
                }
                
                RotateObject(currentPos, touchRotationSensitivity);
                UpdateAngleDisplay();
            }
            
            lastTouchPosition = currentPos;
        }

        // Touch ended
        if (touch.press.wasReleasedThisFrame)
        {
            if (isRotating)
            {
                Debug.Log($"✓ Finished rotating: {selectedObject.name}");
                HideAngleDisplay();
            }
            
            DeselectObject();
        }
    }

    /// <summary>
    /// Handle two-finger rotation using pinch gesture
    /// </summary>
    private void HandleTwoFingerRotation()
    {
        var touches = Touchscreen.current.touches;
        
        if (touches.Count < 2)
        {
            isTwoFingerRotating = false;
            return;
        }

        var touch0 = touches[0];
        var touch1 = touches[1];

        Vector2 pos0 = touch0.position.ReadValue();
        Vector2 pos1 = touch1.position.ReadValue();
        
        float currentDistance = Vector2.Distance(pos0, pos1);

        // Two-finger touch began
        if (touch0.press.wasPressedThisFrame && touch1.press.isPressed)
        {
            Vector2 centerPos = (pos0 + pos1) * 0.5f;
            TrySelectObject(centerPos);
            lastTwoFingerDistance = currentDistance;
            isTwoFingerRotating = true;
            rotationStartTime = Time.time;
            if (selectedObject != null)
            {
                initialRotationY = selectedObject.transform.eulerAngles.y;
                HighlightSelectedObject();
                SaveRotationState();
            }
            return;
        }

        // Two-finger move - rotate based on pinch direction
        if (isTwoFingerRotating && selectedObject != null && touch0.press.isPressed && touch1.press.isPressed)
        {
            if (!isRotating)
            {
                isRotating = true;
                Debug.Log($"🔄 Started two-finger rotating: {selectedObject.name}");
            }

            float distanceDelta = currentDistance - lastTwoFingerDistance;
            
            // Pinch outward = counter-clockwise, pinch inward = clockwise
            float rotationAmount = -distanceDelta * rotationSensitivity * 0.1f;

            if (Mathf.Abs(rotationAmount) >= minRotationDelta)
            {
                RotateObjectByAmount(rotationAmount);
                UpdateAngleDisplay();
            }

            lastTwoFingerDistance = currentDistance;
        }

        // Two-finger end
        if ((touch0.press.wasReleasedThisFrame || touch1.press.wasReleasedThisFrame))
        {
            if (isRotating)
            {
                Debug.Log($"✓ Finished two-finger rotating: {selectedObject?.name}");
                HideAngleDisplay();
            }
            
            DeselectObject();
            isTwoFingerRotating = false;
        }
    }

    /// <summary>
    /// Try to select an object at the given screen position
    /// </summary>
    private void TrySelectObject(Vector2 screenPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 1000f))
        {
            GameObject hitObject = hit.collider.gameObject;
            
            // Check if this object or its parent has a device marker (WiFi, Router, PC, etc.)
            if (IsSelectableDevice(hitObject))
            {
                selectedObject = GetRootDevice(hitObject);
                Debug.Log($"📍 Selected object: {selectedObject.name}");
                return;
            }
        }

        selectedObject = null;
    }

    /// <summary>
    /// Check if an object is a selectable device (not a port, cable, or UI element)
    /// </summary>
    private bool IsSelectableDevice(GameObject obj)
    {
        // Exclude ports (they have Port component)
        if (obj.GetComponent<Port>() != null)
            return false;

        // Exclude cables
        if (obj.name.Contains("Cable") || obj.GetComponent<LineRenderer>() != null)
            return false;

        // Check if object or parent has expected device tags.
        // Uses SafeCompareTag to avoid "Tag not defined" exceptions when tags
        // haven't been added to the project's Tag Manager yet.
        if (SafeCompareTag(obj, "Device") || SafeCompareTag(obj, "WiFi") ||
            SafeCompareTag(obj, "Router") || SafeCompareTag(obj, "PC"))
            return true;

        // Check parent for tags
        if (obj.transform.parent != null)
        {
            Transform parent = obj.transform.parent;
            if (SafeCompareTag(parent.gameObject, "Device") || SafeCompareTag(parent.gameObject, "WiFi") ||
                SafeCompareTag(parent.gameObject, "Router") || SafeCompareTag(parent.gameObject, "PC"))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Get the root device GameObject (traverse up to find the main device)
    /// </summary>
    private GameObject GetRootDevice(GameObject obj)
    {
        // If object has Device tag or is a known device type, it's the root
        if (SafeCompareTag(obj, "Device") || SafeCompareTag(obj, "WiFi") ||
            SafeCompareTag(obj, "Router") || SafeCompareTag(obj, "PC"))
            return obj;

        // Otherwise traverse up to find the root
        if (obj.transform.parent != null)
        {
            GameObject parentDevice = GetRootDevice(obj.transform.parent.gameObject);
            if (parentDevice != null)
                return parentDevice;
        }

        return obj;
    }

    /// <summary>
    /// Tag-safe CompareTag: returns false instead of throwing when the tag
    /// has not been defined in the project's Tag Manager.
    /// </summary>
    private static bool SafeCompareTag(GameObject obj, string tag)
    {
        if (obj == null) return false;
        try   { return obj.CompareTag(tag); }
        catch { return false; }
    }

    /// <summary>
    /// Rotate the selected object based on horizontal drag distance
    /// Horizontal movement = rotation around Y-axis
    /// </summary>
    private void RotateObject(Vector2 currentPosition, float sensitivity = -1f)
    {
        if (selectedObject == null)
            return;

        if (sensitivity < 0)
            sensitivity = rotationSensitivity;

        // Calculate horizontal delta (in pixels)
        float horizontalDelta = currentPosition.x - lastTouchPosition.x;

        // Convert pixel delta to world rotation (sensitivity-adjusted)
        float rotationAmount = horizontalDelta * sensitivity;

        // Apply minimum delta threshold to prevent jitter
        if (Mathf.Abs(rotationAmount) < minRotationDelta)
            return;

        RotateObjectByAmount(rotationAmount);
    }

    /// <summary>
    /// Apply rotation amount with constraints and snap-to-angles
    /// </summary>
    private void RotateObjectByAmount(float rotationAmount)
    {
        if (selectedObject == null)
            return;

        // Check if rotation is allowed (collision constraints)
        if (enableRotationConstraints && !CanRotateWithoutCollision(rotationAmount))
        {
            Debug.LogWarning("❌ Rotation blocked - would cause collision");
            return;
        }

        // Store original rotation for potential rollback
        Quaternion originalRotation = selectedObject.transform.rotation;

        // Apply rotation
        selectedObject.transform.RotateAround(selectedObject.transform.position, Vector3.up, rotationAmount);

        // Apply snap-to-angles if enabled
        if (enableSnapToAngles)
        {
            SnapToNearestAngle();
        }

        totalRotationThisFrame += rotationAmount;

        Debug.Log($"🔄 Rotating {selectedObject.name} by {rotationAmount:F1}° (total this frame: {totalRotationThisFrame:F1}°)");
    }

    /// <summary>
    /// Check if rotation would cause collisions with other objects
    /// </summary>
    private bool CanRotateWithoutCollision(float rotationAmount)
    {
        if (selectedObject == null)
            return true;

        // Get all colliders in radius
        Collider[] nearbyColliders = Physics.OverlapSphere(selectedObject.transform.position, constraintCheckRadius);

        foreach (Collider collider in nearbyColliders)
        {
            if (collider.gameObject == selectedObject || collider.CompareTag("Port") || collider.CompareTag("Cable"))
                continue;

            if (collider.CompareTag("Device") || collider.CompareTag("WiFi") || collider.CompareTag("Router") || collider.CompareTag("PC"))
            {
                // Object would collide - don't allow rotation
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Snap current rotation to nearest angle increment
    /// </summary>
    private void SnapToNearestAngle()
    {
        if (selectedObject == null)
            return;

        Vector3 eulerAngles = selectedObject.transform.eulerAngles;
        float currentY = eulerAngles.y;

        // Snap to nearest increment
        float snappedY = Mathf.Round(currentY / snapAngleIncrement) * snapAngleIncrement;

        eulerAngles.y = snappedY;
        selectedObject.transform.eulerAngles = eulerAngles;

        Debug.Log($"📐 Snapped to {snappedY}°");
    }

    /// <summary>
    /// Deselect the current object and stop rotation
    /// </summary>
    private void DeselectObject()
    {
        if (selectedObject != null)
        {
            RemoveHighlight();
        }
        selectedObject = null;
        isRotating = false;
        totalRotationThisFrame = 0f;
    }

    /// <summary>
    /// Highlight selected object for visual feedback
    /// </summary>
    private void HighlightSelectedObject()
    {
        if (selectedObject == null)
            return;

        RotationIndicator rotationIndicator = selectedObject.GetComponent<RotationIndicator>();
        if (rotationIndicator != null)
        {
            rotationIndicator.Highlight();
        }
        else
        {
            // Try to find it in children
            rotationIndicator = selectedObject.GetComponentInChildren<RotationIndicator>();
            if (rotationIndicator != null)
            {
                rotationIndicator.Highlight();
            }
        }
    }

    /// <summary>
    /// Remove highlight from selected object
    /// </summary>
    private void RemoveHighlight()
    {
        if (selectedObject == null)
            return;

        RotationIndicator rotationIndicator = selectedObject.GetComponent<RotationIndicator>();
        if (rotationIndicator != null)
        {
            rotationIndicator.RemoveHighlight();
        }
        else
        {
            rotationIndicator = selectedObject.GetComponentInChildren<RotationIndicator>();
            if (rotationIndicator != null)
            {
                rotationIndicator.RemoveHighlight();
            }
        }
    }

    /// <summary>
    /// Save current rotation state for undo functionality
    /// </summary>
    private void SaveRotationState()
    {
        if (selectedObject == null)
            return;

        // Limit history size
        if (rotationHistory.Count >= MAX_ROTATION_HISTORY)
        {
            var tempList = new List<RotationState>(rotationHistory);
            tempList.RemoveAt(tempList.Count - 1);
            rotationHistory.Clear();
            foreach (var state in tempList)
                rotationHistory.Push(state);
        }

        rotationHistory.Push(new RotationState
        {
            targetObject = selectedObject,
            rotation = selectedObject.transform.rotation,
            timestamp = Time.time
        });
    }

    /// <summary>
    /// Undo last rotation
    /// </summary>
    public void UndoLastRotation()
    {
        if (rotationHistory.Count == 0)
        {
            Debug.LogWarning("⚠️ No rotation history to undo");
            return;
        }

        var state = rotationHistory.Pop();
        if (state.targetObject != null)
        {
            state.targetObject.transform.rotation = state.rotation;
            Debug.Log($"↶ Undid rotation for {state.targetObject.name}");
        }
    }

    /// <summary>
    /// Update angle display during rotation
    /// </summary>
    private void UpdateAngleDisplay()
    {
        if (!showRotationAngle || selectedObject == null)
            return;

        if (angleDisplayObject == null)
        {
            CreateAngleDisplay();
        }

        if (angleDisplayText != null)
        {
            float currentY = selectedObject.transform.eulerAngles.y;
            float displayAngle = (currentY > 180) ? currentY - 360 : currentY;
            angleDisplayText.text = $"{displayAngle:F0}°";
        }

        // Position display above object
        if (angleDisplayObject != null)
        {
            Vector3 displayPos = selectedObject.transform.position + Vector3.up * angleDisplayHeight;
            angleDisplayObject.transform.position = displayPos;
        }
    }

    /// <summary>
    /// Create the angle display text
    /// </summary>
    private void CreateAngleDisplay()
    {
        if (angleDisplayObject != null)
            return;

        if (worldCanvas == null)
        {
            // Try to find or create a world canvas
            worldCanvas = FindAnyObjectByType<Canvas>();
            if (worldCanvas == null)
            {
                Debug.LogWarning("⚠️ No Canvas found - angle display disabled");
                showRotationAngle = false;
                return;
            }
        }

        // Create text display
        angleDisplayObject = new GameObject("RotationAngleDisplay");
        angleDisplayObject.transform.SetParent(worldCanvas.transform);
        angleDisplayObject.transform.localScale = Vector3.one;

        // Add TextMeshProUGUI
        angleDisplayText = angleDisplayObject.AddComponent<TextMeshProUGUI>();
        angleDisplayText.text = "0°";
        angleDisplayText.fontSize = 36;
        angleDisplayText.alignment = TextAlignmentOptions.Center;

        // Position it
        Vector3 displayPos = selectedObject.transform.position + Vector3.up * angleDisplayHeight;
        angleDisplayObject.transform.position = displayPos;

        Debug.Log("✨ Created angle display");
    }

    /// <summary>
    /// Hide angle display
    /// </summary>
    private void HideAngleDisplay()
    {
        if (angleDisplayObject != null)
        {
            Destroy(angleDisplayObject);
            angleDisplayObject = null;
            angleDisplayText = null;
        }
    }

    /// <summary>
    /// Public method to check if an object is currently selected
    /// </summary>
    public bool IsObjectSelected(GameObject obj)
    {
        return selectedObject == obj;
    }

    /// <summary>
    /// Public method to forcefully deselect current object
    /// </summary>
    public void ForceDeselect()
    {
        DeselectObject();
    }

    /// <summary>
    /// Get the currently selected object
    /// </summary>
    public GameObject GetSelectedObject()
    {
        return selectedObject;
    }

    /// <summary>
    /// Rotate a specific object by angle (programmatically)
    /// </summary>
    public void RotateObjectByAngle(GameObject targetObject, float angleInDegrees)
    {
        if (targetObject != null)
        {
            targetObject.transform.RotateAround(targetObject.transform.position, Vector3.up, angleInDegrees);
            Debug.Log($"Rotated {targetObject.name} by {angleInDegrees}°");
        }
    }

    /// <summary>
    /// Reset object rotation to default (0 degrees)
    /// </summary>
    public void ResetRotation(GameObject targetObject)
    {
        if (targetObject != null)
        {
            Vector3 eulerAngles = targetObject.transform.eulerAngles;
            eulerAngles.y = 0f;
            targetObject.transform.eulerAngles = eulerAngles;
            Debug.Log($"Reset rotation for {targetObject.name}");
        }
    }

    /// <summary>
    /// Set rotation to specific angle
    /// </summary>
    public void SetRotationAngle(GameObject targetObject, float angleInDegrees)
    {
        if (targetObject != null)
        {
            Vector3 eulerAngles = targetObject.transform.eulerAngles;
            eulerAngles.y = angleInDegrees;
            targetObject.transform.eulerAngles = eulerAngles;
            Debug.Log($"Set rotation for {targetObject.name} to {angleInDegrees}°");
        }
    }

    /// <summary>
    /// Enable or disable rotation constraints
    /// </summary>
    public void SetRotationConstraintsEnabled(bool enabled)
    {
        enableRotationConstraints = enabled;
        Debug.Log($"Rotation constraints: {(enabled ? "ENABLED" : "DISABLED")}");
    }

    /// <summary>
    /// Enable or disable snap-to-angles
    /// </summary>
    public void SetSnapToAnglesEnabled(bool enabled)
    {
        enableSnapToAngles = enabled;
        Debug.Log($"Snap-to-angles: {(enabled ? "ENABLED" : "DISABLED")}");
    }

    /// <summary>
    /// Set the angle increment for snap-to-angles
    /// </summary>
    public void SetSnapAngleIncrement(float angle)
    {
        snapAngleIncrement = Mathf.Max(1f, angle);
        Debug.Log($"Snap angle increment set to {snapAngleIncrement}°");
    }

    /// <summary>
    /// Get rotation history count
    /// </summary>
    public int GetRotationHistoryCount()
    {
        return rotationHistory.Count;
    }
}
