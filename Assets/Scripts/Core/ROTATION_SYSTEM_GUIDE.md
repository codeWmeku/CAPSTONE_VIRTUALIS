# Object Rotation System - Enhanced Documentation

## Overview

Your project now has a comprehensive **object rotation and manipulation system** with advanced features for AR-based device placement and configuration.

## Features Implemented

### 1. **Single-Finger/Mouse Drag Rotation** ✅
- Hold and drag horizontally to rotate objects around Y-axis
- 0.3-second hold threshold prevents accidental rotation on tap
- Adjustable sensitivity (default: 1.5° per pixel)

**Usage:**
- Click/tap and hold an object
- Drag left/right to rotate
- Release to stop rotation

### 2. **Two-Finger Pinch Rotation** ✅
- Place two fingers on touchscreen
- Pinch inward = clockwise rotation
- Pinch outward = counter-clockwise rotation
- Separate sensitivity multiplier (default: 2.0x)

**Usage:**
- Touch object with two fingers
- Move fingers together or apart to rotate

### 3. **Rotation Angle Display** ✅
- Real-time angle display above rotating object
- Shows current rotation in degrees (-180° to 180°)
- Automatically hidden when rotation ends
- Can be toggled on/off in inspector

**Setup:**
- Assign a Canvas to the "World Canvas" field in ObjectManipulator
- Enable "Show Rotation Angle" toggle

### 4. **Snap-to-Angles** ✅
- Optional snapping to specific angle increments
- Default: 45° increments (configurable to 90°, 30°, etc.)
- Useful for grid-based alignment
- Toggle on/off and customize increment in inspector

**Setup:**
- Enable "Enable Snap To Angles" toggle
- Set "Snap Angle Increment" to desired value (45, 90, 30, etc.)

### 5. **Rotation Constraints** ✅
- Prevents rotation if it would cause collision with nearby objects
- Radius-based collision detection
- Improves user experience by blocking invalid rotations
- Can be toggled on/off

**Setup:**
- Enable "Enable Rotation Constraints" toggle
- Adjust "Constraint Check Radius" (default: 0.5m)

### 6. **Rotation Guide Visualization** ✅
- Optional curved arrows showing rotation direction
- Left arrow = counter-clockwise
- Right arrow = clockwise
- Appears above object when selected

**Setup:**
- Enable "Show Rotation Guide" in RotationIndicator component
- Adjust "Guide Scale" for arrow size
- Customize "Guide Color" if needed

### 7. **Undo/Redo Rotation History** ✅
- Automatic rotation state saving
- Full rotation history stack (up to 50 states)
- Undo last rotation programmatically

**API Usage:**
```csharp
ObjectManipulator manipulator = GetComponent<ObjectManipulator>();
manipulator.UndoLastRotation();
int historyCount = manipulator.GetRotationHistoryCount();
```

### 8. **Highlight/Selection Feedback** ✅
- Cyan glow appears when object is selected
- Material-based highlighting system
- Works with child renderers
- Integrates with RotationIndicator component

## Configuration Guide

### Basic Setup (No Code Changes Needed)

1. **Enable Object Rotation:**
   - All placed devices (WiFi, Router, PC) automatically get RotationIndicator
   - No additional setup required
   - Rotation works out-of-the-box

2. **Customize Rotation Sensitivity:**
   - Open `Level1Manager.cs` scene in inspector
   - Find `ObjectManipulator` component
   - Adjust `Rotation Sensitivity` (higher = more sensitive)
   - Adjust `Touch Rotation Sensitivity` for touch devices

3. **Enable Rotation Guides:**
   - Open any placed device prefab
   - Find `RotationIndicator` component
   - Enable "Show Rotation Guide"
   - Adjust "Guide Scale" and "Guide Color"

### Advanced Setup

#### Enable Snap-to-Angles (45° grid)
```
In Inspector on ObjectManipulator:
- Enable "Enable Snap To Angles"
- Set "Snap Angle Increment" = 45
```

#### Enable Rotation Constraints
```
In Inspector on ObjectManipulator:
- Enable "Enable Rotation Constraints"
- Adjust "Constraint Check Radius" = 0.5 (for 50cm radius)
```

#### Enable Real-Time Angle Display
```
In Inspector on ObjectManipulator:
- Enable "Show Rotation Angle"
- Assign main Canvas to "World Canvas" field
- Adjust "Angle Display Height" (default 0.3m above object)
```

## Programmatic API

### Rotate a Specific Object
```csharp
ObjectManipulator manipulator = GetComponent<ObjectManipulator>();

// Rotate by angle
manipulator.RotateObjectByAngle(myDevice, 45f);

// Set to specific angle
manipulator.SetRotationAngle(myDevice, 90f);

// Reset to 0°
manipulator.ResetRotation(myDevice);

// Undo last rotation
manipulator.UndoLastRotation();
```

### Configure Rotation Settings at Runtime
```csharp
// Enable/disable constraints
manipulator.SetRotationConstraintsEnabled(true);

// Enable/disable snap-to-angles
manipulator.SetSnapToAnglesEnabled(true);

// Change snap increment
manipulator.SetSnapAngleIncrement(90f);

// Get rotation history size
int historySize = manipulator.GetRotationHistoryCount();
```

### Selection Management
```csharp
// Check if object is selected
if (manipulator.IsObjectSelected(myDevice))
{
    Debug.Log("Device is selected for rotation");
}

// Get currently selected object
GameObject selected = manipulator.GetSelectedObject();

// Force deselect
manipulator.ForceDeselect();
```

## Input Methods

| Input | Action | Result |
|-------|--------|--------|
| **Mouse** | Click + Hold + Drag Right | Rotate clockwise |
| **Mouse** | Click + Hold + Drag Left | Rotate counter-clockwise |
| **Touch (1 finger)** | Hold + Drag Right | Rotate clockwise |
| **Touch (1 finger)** | Hold + Drag Left | Rotate counter-clockwise |
| **Touch (2 fingers)** | Pinch Outward | Rotate counter-clockwise |
| **Touch (2 fingers)** | Pinch Inward | Rotate clockwise |
| **Any Input** | Tap (quick) | Select object (0.3s threshold before rotation) |

## Visual Feedback

### Highlighting
- Selected objects glow cyan
- Automatically applied when rotation starts
- Removed when rotation ends

### Rotation Guide (Optional)
- Two curved arrows above object
- Left arrow: counter-clockwise direction
- Right arrow: clockwise direction
- Enable in RotationIndicator component

### Angle Display (Optional)
- Text showing current angle in degrees
- Updates in real-time while rotating
- Example: "-45°", "90°", "180°"
- Enable in ObjectManipulator component

## Integration with Level Managers

All Level Managers automatically:
1. Add `RotationIndicator` to placed devices
2. Reference `ObjectManipulator` component
3. Deselect objects during state transitions
4. Maintain rotation state across tasks

**No changes required** - rotation is enabled by default!

## Example: Configuring Level 1 for Enhanced Rotation

```csharp
// In Level1Manager.Start() or similar
ObjectManipulator manipulator = GetComponent<ObjectManipulator>();

// Enable snap-to-angles for WiFi placement
manipulator.SetSnapToAnglesEnabled(true);
manipulator.SetSnapAngleIncrement(45f);

// Enable constraints to prevent overlapping rotations
manipulator.SetRotationConstraintsEnabled(true);

// Access rotation history if needed
Debug.Log($"Rotation history: {manipulator.GetRotationHistoryCount()} states");
```

## Performance Considerations

- **Rotation History**: Limited to 50 states (configurable in code)
- **Collision Detection**: Only checks nearby objects (configurable radius)
- **Angle Display**: Only created during rotation (automatic cleanup)
- **Multi-touch**: Only processes when 2+ fingers detected

## Troubleshooting

### Objects Won't Rotate
- **Check**: Is `ObjectManipulator` attached to scene manager?
- **Check**: Do objects have `RotationIndicator` component?
- **Check**: Is "Enable Rotation Constraints" blocking rotation?
- **Solution**: Temporarily disable constraints to test

### Rotation Too Sensitive
- Decrease `Rotation Sensitivity` (default 1.5)
- Try `1.0` for slower rotation
- Increase for faster rotation

### Rotation Too Slow
- Increase `Rotation Sensitivity` (default 1.5)
- Increase `Touch Rotation Sensitivity` (default 2.0)

### Angle Display Not Showing
- Check: Is `Show Rotation Angle` enabled?
- Check: Is `World Canvas` assigned?
- Check: Does Canvas exist in scene?
- Solution: Assign main Canvas manually

### Two-Finger Rotation Not Working
- Verify: Device has touchscreen support
- Check: Both fingers are on same object
- Check: Touchscreen.current is not null

## Technical Details

### Rotation Methods

**RotateAround()** - Used for all rotations
- Maintains object position
- Rotates around Y-axis through object center
- Smooth, continuous rotation

**Snap System** - Optional angle quantization
- Rounds rotation to nearest increment
- Example: 47° → 45° (with 45° increment)

**Constraint Check** - Collision detection
- Physics.OverlapSphere() radius check
- Checks for "Device", "WiFi", "Router", "PC" tags
- Prevents rotation if collision detected

### Event Flow

```
User Input (Mouse/Touch)
    ↓
HandleMouseInput() / HandleTouchInput()
    ↓
TrySelectObject() - Raycast to find device
    ↓
0.3s Hold Threshold Check
    ↓
HighlightSelectedObject() - Apply cyan glow
    ↓
SaveRotationState() - Save for undo
    ↓
RotateObject() - Calculate drag delta
    ↓
CanRotateWithoutCollision() - Check constraints
    ↓
RotateObjectByAmount() - Apply rotation
    ↓
SnapToNearestAngle() - Optional snapping
    ↓
UpdateAngleDisplay() - Show current angle
    ↓
Release Input
    ↓
RemoveHighlight() - Remove glow
    ↓
HideAngleDisplay() - Clean up display
    ↓
DeselectObject()
```

## Future Enhancement Ideas

1. **3D Rotation** - Rotate on X/Z axes (currently Y-only)
2. **Rotation Gizmo** - Visual 3D rotation control widget
3. **Constrained Rotation** - Limit rotation to specific ranges (0-90°)
4. **Rotation Animations** - Smooth rotation tweens
5. **Rotation Presets** - Save/load rotation configurations
6. **Haptic Feedback** - Vibration on rotation milestones
7. **Network Sync** - Sync rotations across multiplayer sessions

## Support

For issues or questions:
1. Check **Console** for debug logs (look for 🔄 emoji)
2. Verify component setup in Inspector
3. Test with simple scene first
4. Check collision detection with nearby objects

---

**Last Updated:** October 2026
**System Version:** 2.0 Enhanced
**Status:** Production Ready ✅
