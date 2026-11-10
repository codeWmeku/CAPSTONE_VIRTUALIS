# Level 3 - Switch Config Panel Testing Guide

## Current Issue
You're at Task 10 (Configure Switch) with 75% progress, but clicking the Switch Config button does not open the panel.

## Testing Steps

### Step 1: Add Debug Helper (Unity Editor)
1. In Unity, create an empty GameObject: `GameObject > Create Empty`
2. Name it "Level3DebugHelper"
3. Add the script: `Level3DebugHelper.cs` to it
4. Save the scene

### Step 2: Run the Game and Check Console Logs
1. Start Level 3
2. Look for these log messages in Unity Console:
   ```
   === LEVEL 3 DEBUG HELPER STARTED ===
   Level3Manager found: True/False
   SwitchConfigurationLevel3 found: True/False
   PCConfigurationLevel3 found: True/False
   Current Task: 10 (ConfigureSwitch)
   ```

### Step 3: Test Button Manually
When you're at Task 10:

1. Click the **Switch Config** button in the game UI
2. Check Unity Console for these logs:
   ```
   🔧 Switch Config button clicked
   🔍 Current task: 10 (ConfigureSwitch), Required: 10 (ConfigureSwitch)
   ✓ Task validation passed, attempting to open Switch Configuration panel
   ```

### Step 4: Force Open Panel (Debug Keys)
If the button doesn't work, try these keyboard shortcuts:

- **Press 'S'** = Force open Switch Configuration panel
- **Press 'P'** = Force open PC Configuration panel  
- **Press 'T'** = Print current task info

When you press 'S', look for:
```
🔑 DEBUG: 'S' key pressed - Force opening Switch Configuration
✓ Switch panel found, current active state: False
✓ SetActive(true) called, new state: True
```

## Possible Issues & Solutions

### Issue 1: Button is NULL
**Console shows:**
```
❌ switchConfigButton is NULL - not assigned in Unity Inspector!
```

**Solution:**
1. Open Unity Editor
2. Select the `Level3Manager` GameObject in the scene
3. In the Inspector, find the `Level3Manager` component
4. Look for the `Switch Config Button` field
5. Drag the Switch Config button from the scene hierarchy into this field
6. Save the scene

### Issue 2: Panel is NULL
**Console shows:**
```
❌ SwitchConfigurationLevel3 NOT FOUND in scene! Panel will not work.
```

**Solution:**
1. The Switch Configuration panel GameObject is missing from the scene
2. Check if it exists in the scene hierarchy
3. It should be a child of the Canvas
4. If missing, you need to add it from a prefab or create it

### Issue 3: Panel Exists but SetActive Returns False
**Console shows:**
```
✓ SetActive(true) called, new state: active=False
```

**Solution:**
This means the panel's `OnEnable()` method is closing it immediately. Check for:
- Parent Canvas might be inactive
- Panel might be checking wrong task number
- There might be another script disabling it

### Issue 4: OnEnable Closes the Panel
**Console shows:**
```
⚠️ Switch configuration opened too early - Task 10
🔒 Disabling switch configuration panel - Task 10 not reached yet
```

**Solution:**
The enum comparison is still broken. The fix I applied should resolve this, but verify:
1. Check if the SwitchConfigurationLevel3.cs changes were saved
2. Make sure Unity recompiled the scripts
3. Try restarting Unity Editor

## Expected Successful Flow

When everything works, you should see:

```
🔧 Switch Config button clicked
🔍 Current task: 10 (ConfigureSwitch), Required: 10 (ConfigureSwitch)
✓ Task validation passed, attempting to open Switch Configuration panel
✓ Found SwitchConfigurationLevel3, current state: active=False
✓ SetActive(true) called, new state: active=True
🔍 OnEnable: Current task is 10 (ConfigureSwitch), ConfigureSwitch is 10
✓ OnEnable: Task validation passed - current task 10 >= required task 10
✓ OnEnable: Switch CLI initialized for Task 10+
```

Then the Switch Configuration panel should be visible on screen.

## Quick Verification Checklist

Run through this checklist:

- [ ] You're at Task 10 (Configure Switch)
- [ ] Progress shows 75% or 83% (Task 10/12)
- [ ] Switch Config button exists in the UI
- [ ] Button has a click listener attached
- [ ] SwitchConfigurationLevel3 GameObject exists in scene
- [ ] Panel is assigned to Level3Manager in Inspector
- [ ] OnEnable validation uses integer casting: `(int)currentTask`
- [ ] No error logs when clicking the button

## If Nothing Works

If the panel still won't open after all debugging:

1. **Check Unity Inspector:**
   - Select Level3Manager GameObject
   - Screenshot the Inspector showing all assigned fields
   - Share the screenshot

2. **Check Console Logs:**
   - Filter by "Switch" or "Config"
   - Copy all relevant log messages
   - Share the logs

3. **Try Manual Open:**
   - In Unity Editor, while game is running
   - Find the Switch Configuration panel in Hierarchy
   - Manually enable it in Inspector
   - See if it appears on screen
   - If it does, the issue is with the button/script
   - If it doesn't, the issue is with the panel UI itself

## Alternative: Bypass Validation (TEMPORARY)

If you need to test the panel NOW, you can temporarily remove validation:

In `SwitchConfigurationLevel3.cs`, comment out the OnEnable validation:

```csharp
private void OnEnable()
{
    // TEMPORARILY DISABLED FOR TESTING
    // if ((int)currentTask < (int)Level3Manager.TaskType.ConfigureSwitch)
    // {
    //     gameObject.SetActive(false);
    //     return;
    // }
    
    Debug.Log("✓ OnEnable: Validation BYPASSED for testing");
    
    // Display CLI welcome message...
}
```

This will let the panel open at any task. **Remember to re-enable validation after testing!**
