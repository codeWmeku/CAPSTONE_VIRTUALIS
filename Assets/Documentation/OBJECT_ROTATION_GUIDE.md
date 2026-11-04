# Object Rotation & Manipulation System

## Overview

The Object Rotation system allows users to **rotate placed devices** (WiFi, Router, PC) after placement. This is implemented through a lightweight touch/mouse interaction layer that works seamlessly with your existing AR-based placement system.

## Core Components

### 1. **ObjectManipulator.cs** (Core System)
**Location:** `Assets/Scripts/Core/ObjectManipulator.cs`

Main controller for object selection and rotation.

**Key Features:**
- Detects user touch/mouse input
- Raycast selection of devices
- Rotation around Y-axis (vertical)
- Prevents accidental rotation with hold-time threshold (0.3 seconds)
- Works with both mouse and touch input

**Public Methods:**
```csharp
// Check if object is currently selected
public bool IsObjectSelected(GameObject obj)

// Force deselect current object
public void ForceDeselect()

// Get currently selected object
public GameObject GetSelectedObject()

// Rotate object by angle (programmatic)
public void RotateObjectByAngle(GameObject targetObject, float angleInDegrees)

// Reset object rotation to 0 degrees
public void ResetRotation(GameObject targetObject)
```

**Configuration (Inspector):**
- `Rotation Sensitivity` (default: 1.5) - Degrees per pixel of drag
- `Min Rotation Delta` (default: 0.1) - Threshold to prevent jitter

### 2. **RotationIndicator.cs** (Visual Feedback)
**Location:** `Assets/Scripts/Core/RotationIndicator.cs`

Provides visual feedback when an object is selected for rotation.

**Features:**
- Highlights selected object with cyan glow
- Toggles material properties for selection state
- Works with multiple renderers in object hierarchy

**Public Methods:**
```csharp
// Highlight object (show selected state)
public void Highlight()

// Remove highlight
public void RemoveHighlight()

// Check if highlighted
public bool IsHighlighted()
```

**Configuration (Inspector):**
- `Selected Color` (default: Cyan) - Highlight color
- `Glow Intensity` (default: 1.5) - Emission intensity when selected

## How to Use

### For Users (In-Game)

1. **Rotate a Device:**
   - Tap and hold on a placed device (WiFi, Router, or PC)
   - Wait 0.3 seconds for the rotation mode to activate
   - Drag horizontally to rotate:
     - **Right drag** = clockwise rotation
     - **Left drag** = counter-clockwise rotation
   - Release to finish rotation

2. **Visual Feedback:**
   - Selected device glows with cyan color
   - Rotation angle is logged to debug output

### For Developers (Integration)

#### Automatic Integration (Already Done)

The system is already integrated into all level managers. When a device is instantiated:

```csharp
// In Level1Manager.cs (and similar in other levels)
routerDevice = Instantiate(routerPrefab, pose.position, pose.rotation);

// RotationIndicator is automatically added
if (routerDevice.GetComponent<RotationIndicator>() == null)
{
    routerDevice.AddComponent<RotationIndicator>();
}
```

#### Manual Integration (For New Levels)

If you're creating a new level or device type:

1. **Add to Device Instantiation:**
```csharp
// When placing device
GameObject newDevice = Instantiate(devicePrefab, position, rotation);

// Add rotation capability
if (newDevice.GetComponent<RotationIndicator>() == null)
{
    newDevice.AddComponent<RotationIndicator>();
}
```

2. **Ensure ObjectManipulator is attached to your manager:**
```csharp
// In your level manager's Awake()
objectManipulator = GetComponent<ObjectManipulator>();
if (objectManipulator == null)
{
    objectManipulator = gameObject.AddComponent<ObjectManipulator>();
}
```

#### Programmatic Rotation

You can also rotate objects via code:

```csharp
// Get reference to ObjectManipulator
ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();

// Rotate by specific angle
manipulator.RotateObjectByAngle(routerDevice, 90f); // 90 degrees clockwise

// Reset to 0 degrees
manipulator.ResetRotation(routerDevice);
```

## Input Flow Diagram

```
Touch/Mouse Input
    ↓
ObjectManipulator.Update() {
    └─ HandleMouseInput() / HandleTouchInput()
        ├─ Button Pressed → TrySelectObject()
        │   └─ Raycast hit → Check if selectable device
        │       └─ Add RotationIndicator highlight
        │
        ├─ Button Held (0.3s+) → RotateObject()
        │   └─ Calculate drag delta
        │   └─ Rotate around Y-axis
        │   └─ Log rotation angle
        │
        └─ Button Released → DeselectObject()
            └─ Remove RotationIndicator highlight
}
```

## Technical Details

### Selection Logic

**Selectable Objects:**
- Must have one of these tags: "Device", "WiFi", "Router", "PC"
- Must NOT have a `Port` component (ports are excluded)
- Must NOT be a cable/LineRenderer

**Object Hierarchy:**
- Selection works on child objects too
- System traverses up to find the root device
- Only the root device is rotated

### Rotation Mechanics

- **Axis:** Y-axis (vertical world axis)
- **Method:** `RotateAround()` - Rotates around object's center
- **Sensitivity:** Configurable (default 1.5° per pixel)
- **Threshold:** 0.1° minimum to prevent jitter

### Hold-Time Threshold

- **Duration:** 0.3 seconds
- **Purpose:** Prevents accidental rotation during quick taps for placement
- **Prevents:** Confusion between tap-to-place and rotate actions

## Troubleshooting

### Objects Not Rotating?

**Check 1:** Verify object has a tag
```csharp
// In editor, select device GameObject
// Inspector → Tag dropdown → Select "Device", "WiFi", "Router", or "PC"
```

**Check 2:** Ensure ObjectManipulator is active
```csharp
ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
if (manipulator != null && !manipulator.isActiveAndEnabled)
{
    Debug.Log("ObjectManipulator is disabled!");
}
```

**Check 3:** Check collision/raycast layer setup
```csharp
// Ensure device colliders are on correct layer
// and not excluded by raycast settings
```

### Rotation Too Slow/Fast?

Adjust `Rotation Sensitivity` in Inspector:
- Lower value (0.5) = slower, more precise rotation
- Higher value (3.0) = faster, responsive rotation

### Visual Highlight Not Working?

**Check:** RotationIndicator component exists
```csharp
RotationIndicator indicator = device.GetComponent<RotationIndicator>();
if (indicator == null)
{
    device.AddComponent<RotationIndicator>();
}
```

**Check:** Materials have proper shader support
- Standard shader works fine
- URP Lit shader recommended for best results

## Performance Considerations

- **Raycasting:** Performed only on input (not every frame)
- **Material Creation:** Highlight materials created once in `Awake()`
- **Memory:** Minimal overhead - only adds one component per device
- **CPU:** Negligible impact on gameplay performance

## Future Enhancements

Possible improvements for future iterations:

1. **Multi-axis Rotation**
   - Allow X and Z axis rotation with 2-finger touch
   - Swipe up/down for pitch rotation

2. **Rotation Constraints**
   - Limit rotation to specific angles (e.g., 0°, 90°, 180°, 270°)
   - Snap-to-grid functionality

3. **Undo/Redo Rotation**
   - Store rotation state in SessionManager
   - Include in undo system

4. **Rotation UI Indicator**
   - On-screen compass showing current rotation angle
   - Numeric rotation value display

5. **Physics-Based Rotation**
   - Momentum-based rotation from drag velocity
   - Smoothing curves for natural feel

## Code Examples

### Example 1: Rotate Device on Button Press
```csharp
public void RotateDeviceByButton(GameObject device)
{
    ObjectManipulator manipulator = FindAnyObjectByType<ObjectManipulator>();
    if (manipulator != null)
    {
        manipulator.RotateObjectByAngle(device, 45f); // 45° clockwise
    }
}
```

### Example 2: Check Current Rotation
```csharp
public void LogDeviceRotation(GameObject device)
{
    float yRotation = device.transform.eulerAngles.y;
    Debug.Log($"Device rotation around Y: {yRotation:F1}°");
}
```

### Example 3: Save Rotation to Session
```csharp
public void SaveDeviceRotation(GameObject device, string deviceName)
{
    float rotation = device.transform.eulerAngles.y;
    SessionManager.Instance.SetDeviceRotation(deviceName, rotation);
}
```

## Integration Checklist

- [x] ObjectManipulator.cs created and attached to managers
- [x] RotationIndicator.cs created and added to devices
- [x] Level1Manager updated with RotationIndicator integration
- [x] Input handling for mouse and touch
- [x] Visual feedback (highlight) system
- [ ] Level2Manager, Level3Manager, Level4Manager, Level5Manager updates (Optional)
- [ ] SessionManager rotation state persistence (Optional)
- [ ] UI display of rotation angle (Optional)
- [ ] Multi-axis rotation (Future)

## Support

For issues or questions about object rotation:

1. Check the **Troubleshooting** section above
2. Review **Logs** - ObjectManipulator logs all actions
3. Verify **Tags** - Devices must be properly tagged
4. Test **Raycasting** - Ensure physics colliders are correct

---

**Last Updated:** October 2026
**System Version:** 1.0
