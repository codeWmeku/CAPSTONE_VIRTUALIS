# Object Rotation - Code Examples

## Quick Examples

### Example 1: Rotate Device Programmatically

```csharp
using UnityEngine;

public class RotateDeviceExample : MonoBehaviour
{
    public void RotateRouterClockwise()
    {
        // Get the ObjectManipulator from scene
        ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
        
        if (manipulator != null)
        {
            // Get the router device (requires a reference)
            GameObject routerDevice = FindAnyObjectByType<Level1Manager>().GetRouterDevice();
            
            // Rotate 90 degrees clockwise
            manipulator.RotateObjectByAngle(routerDevice, 90f);
            
            Debug.Log("✓ Router rotated 90° clockwise");
        }
    }
}
```

### Example 2: Reset Device Rotation

```csharp
public void ResetDeviceOrientation(GameObject device)
{
    ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
    
    if (manipulator != null)
    {
        manipulator.ResetRotation(device);
        Debug.Log("✓ Device rotation reset to 0°");
    }
}
```

### Example 3: Check Current Rotation

```csharp
public void PrintDeviceRotation(GameObject device)
{
    Vector3 eulerAngles = device.transform.eulerAngles;
    float yRotation = eulerAngles.y;
    
    Debug.Log($"Device Y Rotation: {yRotation:F1}°");
    
    // Also check X and Z for reference
    Debug.Log($"Full rotation: X={eulerAngles.x:F1}°, Y={eulerAngles.y:F1}°, Z={eulerAngles.z:F1}°");
}
```

### Example 4: Highlight Specific Device

```csharp
public void HighlightDeviceForRotation(GameObject device)
{
    // Find or add RotationIndicator
    RotationIndicator indicator = device.GetComponent<RotationIndicator>();
    
    if (indicator == null)
    {
        indicator = device.AddComponent<RotationIndicator>();
    }
    
    // Show highlight
    indicator.Highlight();
    Debug.Log($"✨ {device.name} highlighted for rotation");
}
```

### Example 5: Remove Highlight

```csharp
public void UnhighlightDevice(GameObject device)
{
    RotationIndicator indicator = device.GetComponent<RotationIndicator>();
    
    if (indicator != null)
    {
        indicator.RemoveHighlight();
        Debug.Log($"✨ {device.name} highlight removed");
    }
}
```

---

## Advanced Examples

### Example 6: Rotate Around Different Axis

```csharp
public class AdvancedRotation : MonoBehaviour
{
    // Note: ObjectManipulator only supports Y-axis rotation
    // This example shows how to extend it for other axes
    
    public void RotateAroundXAxis(GameObject device, float angle)
    {
        device.transform.RotateAround(device.transform.position, Vector3.right, angle);
        Debug.Log($"Rotated {device.name} around X-axis by {angle}°");
    }
    
    public void RotateAroundZAxis(GameObject device, float angle)
    {
        device.transform.RotateAround(device.transform.position, Vector3.forward, angle);
        Debug.Log($"Rotated {device.name} around Z-axis by {angle}°");
    }
    
    public void RotateAroundCustomAxis(GameObject device, Vector3 axis, float angle)
    {
        device.transform.RotateAround(device.transform.position, axis.normalized, angle);
        Debug.Log($"Rotated {device.name} around custom axis by {angle}°");
    }
}
```

### Example 7: Smooth Rotation Over Time

```csharp
using System.Collections;

public class SmoothRotation : MonoBehaviour
{
    public IEnumerator RotateDeviceSmooth(GameObject device, float targetAngle, float duration = 1f)
    {
        Vector3 startEuler = device.transform.eulerAngles;
        Vector3 targetEuler = new Vector3(startEuler.x, targetAngle, startEuler.z);
        
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration; // 0 to 1
            
            Vector3 currentEuler = Vector3.Lerp(startEuler, targetEuler, t);
            device.transform.eulerAngles = currentEuler;
            
            yield return null;
        }
        
        // Ensure final rotation is exact
        device.transform.eulerAngles = targetEuler;
        Debug.Log($"✓ {device.name} smoothly rotated to {targetAngle}°");
    }
}

// Usage:
// StartCoroutine(smoothRotation.RotateDeviceSmooth(routerDevice, 90f, 1.5f));
```

### Example 8: Snap to Grid Rotation

```csharp
public class SnapRotation : MonoBehaviour
{
    private const float SNAP_ANGLE = 90f; // Snap to 90-degree increments
    
    public void SnapRotationToGrid(GameObject device)
    {
        Vector3 eulerAngles = device.transform.eulerAngles;
        
        // Snap Y rotation to nearest grid
        float snappedY = Mathf.Round(eulerAngles.y / SNAP_ANGLE) * SNAP_ANGLE;
        
        Vector3 snappedEuler = new Vector3(eulerAngles.x, snappedY, eulerAngles.z);
        device.transform.eulerAngles = snappedEuler;
        
        Debug.Log($"✓ {device.name} snapped to {snappedY}°");
    }
    
    // Snap to custom angle increments
    public void SnapRotationToCustomGrid(GameObject device, float snapAngle)
    {
        Vector3 eulerAngles = device.transform.eulerAngles;
        float snappedY = Mathf.Round(eulerAngles.y / snapAngle) * snapAngle;
        
        Vector3 snappedEuler = new Vector3(eulerAngles.x, snappedY, eulerAngles.z);
        device.transform.eulerAngles = snappedEuler;
        
        Debug.Log($"✓ {device.name} snapped to {snappedY}° (grid: {snapAngle}°)");
    }
}
```

### Example 9: Rotation Constraint (Min/Max Angles)

```csharp
public class ConstrainedRotation : MonoBehaviour
{
    private float minYRotation = 0f;
    private float maxYRotation = 360f;
    
    public void RotateWithConstraints(GameObject device, float angle)
    {
        Vector3 eulerAngles = device.transform.eulerAngles;
        float newYRotation = eulerAngles.y + angle;
        
        // Clamp between min and max
        newYRotation = Mathf.Clamp(newYRotation, minYRotation, maxYRotation);
        
        Vector3 constrainedEuler = new Vector3(eulerAngles.x, newYRotation, eulerAngles.z);
        device.transform.eulerAngles = constrainedEuler;
        
        Debug.Log($"✓ Rotation constrained: {newYRotation:F1}° (range: {minYRotation}-{maxYRotation})");
    }
    
    public void SetRotationConstraints(float min, float max)
    {
        minYRotation = min;
        maxYRotation = max;
    }
}
```

### Example 10: Get Cardinal Directions

```csharp
public class CardinalDirection : MonoBehaviour
{
    public enum Direction
    {
        North,    // 0°
        East,     // 90°
        South,    // 180°
        West      // 270°
    }
    
    public Direction GetCardinalDirection(GameObject device)
    {
        float yRotation = device.transform.eulerAngles.y;
        
        // Normalize to 0-360 and find closest 90-degree increment
        yRotation = Mathf.Round(yRotation / 90f) * 90f;
        
        return yRotation switch
        {
            0f => Direction.North,
            90f => Direction.East,
            180f => Direction.South,
            270f => Direction.West,
            _ => Direction.North
        };
    }
    
    public void RotateToDirection(GameObject device, Direction direction)
    {
        float targetAngle = direction switch
        {
            Direction.North => 0f,
            Direction.East => 90f,
            Direction.South => 180f,
            Direction.West => 270f,
            _ => 0f
        };
        
        ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
        if (manipulator != null)
        {
            manipulator.RotateObjectByAngle(device, targetAngle - device.transform.eulerAngles.y);
            Debug.Log($"✓ {device.name} rotated to face {direction}");
        }
    }
}

// Usage:
// cardinalDir.RotateToDirection(routerDevice, CardinalDirection.Direction.East);
```

### Example 11: Interactive Rotation UI Buttons

```csharp
using UnityEngine.UI;

public class RotationUIButtons : MonoBehaviour
{
    [SerializeField] private GameObject selectedDevice;
    [SerializeField] private Button rotateLeftButton;
    [SerializeField] private Button rotateRightButton;
    [SerializeField] private Button resetRotationButton;
    private float rotationStep = 15f; // Degrees per click
    
    private void Start()
    {
        rotateLeftButton.onClick.AddListener(OnRotateLeftClicked);
        rotateRightButton.onClick.AddListener(OnRotateRightClicked);
        resetRotationButton.onClick.AddListener(OnResetRotationClicked);
    }
    
    private void OnRotateLeftClicked()
    {
        if (selectedDevice != null)
        {
            ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
            if (manipulator != null)
            {
                manipulator.RotateObjectByAngle(selectedDevice, -rotationStep);
                Debug.Log($"↺ {selectedDevice.name} rotated {rotationStep}° counter-clockwise");
            }
        }
    }
    
    private void OnRotateRightClicked()
    {
        if (selectedDevice != null)
        {
            ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
            if (manipulator != null)
            {
                manipulator.RotateObjectByAngle(selectedDevice, rotationStep);
                Debug.Log($"↻ {selectedDevice.name} rotated {rotationStep}° clockwise");
            }
        }
    }
    
    private void OnResetRotationClicked()
    {
        if (selectedDevice != null)
        {
            ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
            if (manipulator != null)
            {
                manipulator.ResetRotation(selectedDevice);
                Debug.Log($"↶ {selectedDevice.name} rotation reset to 0°");
            }
        }
    }
}
```

### Example 12: Save/Load Rotation State

```csharp
[System.Serializable]
public class DeviceState
{
    public string deviceName;
    public float rotationY;
    public Vector3 position;
}

public class DeviceStateManager : MonoBehaviour
{
    public void SaveDeviceState(GameObject device, List<DeviceState> states)
    {
        DeviceState state = new DeviceState
        {
            deviceName = device.name,
            rotationY = device.transform.eulerAngles.y,
            position = device.transform.position
        };
        
        states.Add(state);
        Debug.Log($"✓ Saved state for {device.name}: rot={state.rotationY:F1}°");
    }
    
    public void RestoreDeviceState(GameObject device, DeviceState state)
    {
        device.transform.position = state.position;
        
        Vector3 euler = device.transform.eulerAngles;
        euler.y = state.rotationY;
        device.transform.eulerAngles = euler;
        
        Debug.Log($"✓ Restored state for {device.name}: rot={state.rotationY:F1}°");
    }
}
```

### Example 13: Rotation Animation Sequence

```csharp
using System.Collections;

public class RotationSequence : MonoBehaviour
{
    public IEnumerator PlayRotationSequence(GameObject device)
    {
        float[] angles = { 0f, 90f, 180f, 270f, 360f };
        
        foreach (float angle in angles)
        {
            ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
            if (manipulator != null)
            {
                manipulator.RotateObjectByAngle(device, angle - device.transform.eulerAngles.y);
            }
            
            yield return new WaitForSeconds(0.5f); // Hold for 0.5 seconds
        }
        
        Debug.Log($"✓ Rotation sequence complete for {device.name}");
    }
}

// Usage:
// StartCoroutine(sequence.PlayRotationSequence(routerDevice));
```

### Example 14: Rotate All Devices

```csharp
public class BulkRotation : MonoBehaviour
{
    public void RotateAllDevices(float angle)
    {
        ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
        Level1Manager level1 = FindAnyObjectByType<Level1Manager>();
        
        if (manipulator != null && level1 != null)
        {
            // Assuming you have public getters for devices
            var devices = FindObjectsOfType<RotationIndicator>();
            
            foreach (var indicator in devices)
            {
                GameObject device = indicator.gameObject;
                manipulator.RotateObjectByAngle(device, angle);
            }
            
            Debug.Log($"✓ All devices rotated {angle}° clockwise");
        }
    }
}
```

### Example 15: Extended ObjectManipulator with Extra Features

```csharp
public partial class ObjectManipulatorExtended : ObjectManipulator
{
    // Extension: Rotate by cardinal direction
    public void RotateToCardinal(GameObject obj, int directionIndex)
    {
        // 0=North, 1=East, 2=South, 3=West
        float angle = (directionIndex % 4) * 90f;
        RotateObjectByAngle(obj, angle - obj.transform.eulerAngles.y);
    }
    
    // Extension: Get rotation in degrees (0-360)
    public float GetRotationDegrees(GameObject obj)
    {
        return obj.transform.eulerAngles.y;
    }
    
    // Extension: Check if object is pointing toward target
    public bool IsPointingToward(GameObject device, Vector3 targetPosition, float tolerance = 45f)
    {
        Vector3 deviceForward = device.transform.forward;
        Vector3 directionToTarget = (targetPosition - device.transform.position).normalized;
        
        float angle = Vector3.Angle(deviceForward, directionToTarget);
        return angle < tolerance;
    }
}
```

---

## Integration Patterns

### Pattern 1: Rotate on Property Change

```csharp
private float _desiredRotation = 0f;

public float DesiredRotation
{
    get => _desiredRotation;
    set
    {
        _desiredRotation = value;
        UpdateDeviceRotation();
    }
}

private void UpdateDeviceRotation()
{
    ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
    GameObject device = GetSelectedDevice();
    
    if (manipulator != null && device != null)
    {
        float current = device.transform.eulerAngles.y;
        float delta = _desiredRotation - current;
        manipulator.RotateObjectByAngle(device, delta);
    }
}
```

### Pattern 2: Rotation Listener

```csharp
public delegate void OnRotationChangedHandler(GameObject device, float newRotation);
public event OnRotationChangedHandler OnRotationChanged;

public void NotifyRotationChanged(GameObject device)
{
    float rotation = device.transform.eulerAngles.y;
    OnRotationChanged?.Invoke(device, rotation);
}

// Usage:
// rotationManager.OnRotationChanged += (device, rot) => Debug.Log($"Rotation: {rot}°");
```

### Pattern 3: Rotation Constraints Manager

```csharp
public class RotationConstraints : MonoBehaviour
{
    private Dictionary<GameObject, (float min, float max)> constraints = new();
    
    public void SetConstraint(GameObject device, float minAngle, float maxAngle)
    {
        constraints[device] = (minAngle, maxAngle);
    }
    
    public bool IsRotationValid(GameObject device, float angle)
    {
        if (!constraints.ContainsKey(device))
            return true;
        
        var (min, max) = constraints[device];
        return angle >= min && angle <= max;
    }
}
```

---

## Common Use Cases

### Use Case 1: Align Device to Wall
```csharp
// Rotate device to face user (180°)
manipulator.RotateObjectByAngle(device, 180f);
```

### Use Case 2: Align Devices in Row
```csharp
// Rotate all devices to same direction
foreach (var device in devices)
{
    manipulator.ResetRotation(device); // All point forward (0°)
}
```

### Use Case 3: Random Device Orientation
```csharp
// Rotate to random angle
float randomAngle = Random.Range(0f, 360f);
manipulator.RotateObjectByAngle(device, randomAngle - device.transform.eulerAngles.y);
```

---

**Last Updated:** October 2026
**Version:** 1.0
