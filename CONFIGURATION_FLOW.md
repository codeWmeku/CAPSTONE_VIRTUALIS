# Level 3 Configuration Flow - Complete Guide

## Overview
The configuration system for Level 3 follows the same pattern as Level 2, but extended to handle **4 PCs** instead of 2.

---

## Configuration Flow Steps

### 1. **Task 10 Triggered** (82% completion)
- User completes Task 9 (ConnectPC4) by connecting the 4th PC to the switch
- `CheckConnectionTasks()` detects the connection
- `CompleteCurrentTask()` is called
- `AdvanceTask()` moves from Task 9 → Task 10 (ConfigureIPs)
- `UpdateTaskUI()` runs and shows the IP configuration instructions

### 2. **Configure Button Appears**
- `UpdatePortVisibility()` checks: `if (currentTask == TaskType.ConfigureIPs)`
- Configure button becomes visible on the UI
- Instruction text shows:
  ```
  Configure IP addresses:
  PC1: 192.168.20.2
  PC2: 192.168.20.3
  PC3: 192.168.20.4
  PC4: 192.168.20.5
  Subnet: 255.255.255.0
  ```

### 3. **User Clicks Configure Button**
- `OnConfigureButtonClicked()` validates all 4 PCs are placed
- Calls `pcConfigurationPanel.OpenConfigurationForPC(1)` to start with PC1
- Configuration panel activates and shows:
  - Header: **"PC-01"** (cyan color)
  - Input field: Ready for IP address entry
  - Placeholder: "Enter 192.168.20.2"

### 4. **Configure PC1**
- User enters IP address: `192.168.20.2`
- User clicks **Save** button
- `OnSaveButtonClicked()` validates:
  - ✅ IP is not empty
  - ✅ IP matches expected value (192.168.20.2)
- If correct:
  - ✅ Success message shown: "✓ PC-01 Configuration Complete"
  - ✅ `pc1Configured = true`
  - ✅ Waits 2 seconds, then switches to PC2

### 5. **Configure PC2**
- Header updates to: **"PC-02"** (orange color)
- Input field clears (but remembers previous input if user revisits)
- Placeholder: "Enter 192.168.20.3"
- Same validation flow:
  - User enters: `192.168.20.3`
  - Click Save → validates → success → switches to PC3

### 6. **Configure PC3**
- Header: **"PC-03"** (green color)
- Expected IP: `192.168.20.4`
- Same flow → switches to PC4

### 7. **Configure PC4**
- Header: **"PC-04"** (magenta color)
- Expected IP: `192.168.20.5`
- User enters IP and clicks Save

### 8. **All PCs Configured** (91% completion)
- After PC4 validation succeeds:
  - All 4 PCs marked as configured ✅
  - `CompleteCurrentTask()` is called
  - Advances to Task 11 (PingTest)
  - **Panel stays visible** for the Ping test phase
  - Progress updates to 91% (10/11 tasks)

### 9. **Task 11 - Ping Test**
- Panel remains open (it's needed for Ping testing)
- Instructions: "Click Ping button on PC1 → Test connectivity to PC3"
- Ping button appears
- User can click it to test the network topology

### 10. **Level Complete** (100% completion)
- After Ping test passes
- Task 12 (if needed) or evaluation phase begins
- Evaluation button appears

---

## Key Design Features

### ✅ **State Management**
- Each PC's configuration state is tracked: `pc1Configured`, `pc2Configured`, etc.
- User input is saved per PC, so switching back doesn't lose data
- Only moves to next PC after current one is successfully validated

### ✅ **User Experience**
- Color-coded headers help users track which PC they're configuring
- Placeholder text shows the expected IP address
- Clear error messages if IP is incorrect
- 2-second delay after success gives users visual feedback

### ✅ **Validation**
- IP address must not be empty
- IP address must match exactly (no typos)
- All 4 PCs must be configured before advancing

### ✅ **Flexibility**
- User can navigate back to previous PCs if needed
- All changes are remembered
- Can restart from any PC

---

## Code Structure

### **Level3Manager.cs**
- Detects connection completion
- Advances tasks
- Shows/hides Configure button based on current task
- Calls `pcConfigurationPanel.OpenConfigurationForPC(1)`

### **PCConfigurationLevel3.cs**
- Manages the UI panel
- Validates each PC's IP address
- Tracks configuration state
- Auto-switches between PCs
- Shows success/error messages via Level3Manager

### **Differences from Level 2**
| Feature | Level 2 | Level 3 |
|---------|---------|---------|
| Number of PCs | 2 | 4 |
| IPs | 192.168.10.x | 192.168.20.x |
| Color codes | Cyan, Orange | Cyan, Orange, Green, Magenta |
| Tasks | 7 total | 11 total |

---

## Testing the Flow

### To test locally:
1. ✅ Complete all 4 PC placements (Tasks 1-5)
2. ✅ Connect all 4 PCs to switch (Tasks 6-9)
3. ✅ Configure button should appear automatically
4. ✅ Click Configure → PC-01 panel opens
5. ✅ Enter `192.168.20.2` → Save → Success
6. ✅ Panel switches to PC-02
7. ✅ Repeat for PC3 and PC4
8. ✅ After PC4 → Advances to Task 11 (Ping)

---

## Future Enhancements

- Add DNS and Gateway configuration fields
- Add subnet mask validation
- Add configuration presets for quick setup
- Add a "Skip Configuration" option for testing
- Add configuration history/logs
