# VIRTUALIS QA Testing Checklist

## 🎯 Testing Categories

---

## 1. DATABASE PERSISTENCE & SAVE SYSTEM

### 1.1 Session Saving
- [ ] **Complete Level 1** → Close game → Reopen → Level 2 should be unlocked
- [ ] **Progress Percentage** → Check if saved correctly (should match when reopened)
- [ ] **IP Configurations** → Configure IPs → Close → Reopen → IPs should be saved
- [ ] **Device Positions** → Place devices → Close → Reopen → Devices should be in same position
- [ ] **Task Completion** → Mark tasks complete → Close → Reopen → Tasks should show as complete

### 1.2 PlayerPrefs Persistence
- [ ] **Level Completion Flag** → Complete Level 1 → Close → Reopen → IsLevelCompleted(1) should be true
- [ ] **Level Unlocking** → Level 1 complete → Level 2 should unlock automatically
- [ ] **Current Level Save** → Change to Level 2 → Close → Reopen → Should stay on Level 2 (or return to level selection)

### 1.3 Device Identification
- [ ] **Device ID Generated** → First run → Check console for "Device ID Generated:" message
- [ ] **Device ID Persistent** → Close game → Reopen → Same Device ID should appear in console
- [ ] **Device ID in JSON** → Open GameSession.json → Should contain deviceId field

### 1.4 Crash Recovery
- [ ] **Force Close During Task** → Complete a task → Immediately force-close app → Reopen → Task should be saved
- [ ] **Force Close During IP Config** → Configure an IP → Force-close → Reopen → IP should be saved
- [ ] **Force Close After Level Complete** → Complete level → Force-close before evaluation → Reopen → Level should be marked complete

---

## 2. LEVEL PROGRESSION & UNLOCKING

### 2.1 Level 1
- [ ] **Place WiFi** → Can place WiFi device ✓
- [ ] **Place Router** → Can place Router device ✓
- [ ] **Place PC** → Can place PC device ✓
- [ ] **Connect PC to Router** → Can connect with ST Cable ✓
- [ ] **Configure IP** → Can enter Host-Name and IP (192.168.0.2) ✓
- [ ] **Evaluation** → After completing, evaluation button appears ✓
- [ ] **Level 2 Unlocks** → After completing Level 1, Level 2 should unlock ✓

### 2.2 Level 2
- [ ] **Place Router** → Can place Router ✓
- [ ] **Place PC1** → Can place first PC ✓
- [ ] **Place PC2** → Can place second PC ✓
- [ ] **Connect PC1 to Router** → Uses Router Fa0/0 to PC1 NIC Fa0/1 ✓
- [ ] **Connect PC2 to Router** → Uses Router Fa0/1 to PC2 NIC Fa0/1 ✓
- [ ] **Configure IPs** → Router, PC1, PC2 IPs saved correctly ✓
- [ ] **Ping Test** → Ping from PC1 to PC2 succeeds ✓
- [ ] **Level 3 Unlocks** → After completing Level 2, Level 3 should unlock ✓

### 2.3 Level 3
- [ ] **Place Switch** → Can place Switch ✓
- [ ] **Place 4 PCs** → Can place all 4 PCs ✓
- [ ] **Connect PCs to Switch** → Uses ST cables correctly ✓
- [ ] **Configure IPs** → All IPs in 192.168.1.x range ✓
- [ ] **Ping Test** → Connectivity tests succeed ✓
- [ ] **Level 4 Unlocks** → After completing Level 3, Level 4 should unlock ✓

### 2.4 Level 4
- [ ] **Place 3 Routers** → Can place all routers ✓
- [ ] **Place 3 PCs** → Can place all PCs ✓
- [ ] **Router-to-Router Connections** → Use CO cables for Router↔Router ✓
- [ ] **PC Connections** → Use ST cables for PC↔Router ✓
- [ ] **IP Configuration** → 3 separate subnets (192.168.1.x, 192.168.2.x, 192.168.3.x) ✓
- [ ] **Mesh Connectivity Tests** → All ping tests succeed ✓
- [ ] **Level 5 Unlocks** → After completing Level 4, Level 5 should unlock ✓

### 2.5 Level 5
- [ ] **Place 4 Switches** → Main, Admin, Lab, Library switches ✓
- [ ] **Place 6 PCs** → All 6 PCs placed correctly ✓
- [ ] **Switch-to-Switch Connections** → Use CO cables (Crossover) ✓
- [ ] **PC-to-Switch Connections** → Use ST cables (Straight-Through) ✓
- [ ] **IP Configuration** → All PCs in 192.168.1.x range ✓
- [ ] **Tree Topology Tests** → All connectivity tests succeed ✓

---

## 3. UI/UX INTERACTION

### 3.1 Button Responsiveness
- [ ] **Place Buttons** → Router/PC buttons toggle placement mode ✓
- [ ] **Cable Buttons** → ST/CO cable buttons work correctly ✓
- [ ] **Configure Button** → Opens IP configuration panel ✓
- [ ] **Ping Button** → Triggers ping test animation ✓
- [ ] **Evaluation Button** → Appears after task complete, navigates correctly ✓
- [ ] **Back Button** → Returns to level selection without losing progress ✓

### 3.2 Checklist Scrolling
- [ ] **Checklist Appears** → Task checklist visible on screen ✓
- [ ] **Auto-Scroll** → As tasks complete, checklist scrolls smoothly ✓
- [ ] **No Bounce-Back** → Checklist doesn't elastically bounce back ✓
- [ ] **All Tasks Visible** → Can scroll through all tasks in level ✓
- [ ] **Last Task Position** → When all tasks done, last task visible near middle ✓

### 3.3 Error Messages
- [ ] **Invalid IP** → Shows error message when IP incorrect ✓
- [ ] **Missing Fields** → Shows error when required fields empty ✓
- [ ] **Wrong Cable Type** → Shows error when using wrong cable type ✓
- [ ] **Invalid Connection** → Shows error when connection invalid ✓
- [ ] **Error Clears** → Error message disappears after timeout ✓

### 3.4 Text/Instructions
- [ ] **Task Instructions Clear** → Instructions easy to understand ✓
- [ ] **Professional Naming** → Device names (Router Fa0/0, PC NIC Fa0/1) used consistently ✓
- [ ] **Port Names Visible** → Port names display correctly on devices ✓
- [ ] **Progress Updates** → Progress percentage updates in real-time ✓

---

## 4. CABLE MANAGEMENT & CONNECTIONS

### 4.1 Straight-Through (ST) Cable
- [ ] **PC ↔ Router** → ST cable works correctly ✓
- [ ] **PC ↔ Switch** → ST cable works correctly ✓
- [ ] **Correct Port Selection** → Uses correct source/destination ports ✓
- [ ] **Visual Feedback** → Cable turns green when connected ✓

### 4.2 Crossover (CO) Cable
- [ ] **Router ↔ Router (Level 4)** → CO cable required and works ✓
- [ ] **Switch ↔ Switch (Level 5)** → CO cable required and works ✓
- [ ] **Rejects ST Cable** → Shows error if ST cable used for switch-to-switch ✓
- [ ] **Visual Feedback** → Cable turns green when correct cable used ✓

### 4.3 Cable Visualization
- [ ] **Cable Drawn Correctly** → Cables draw from source to destination port ✓
- [ ] **Cable Color Green** → All connected cables are green ✓
- [ ] **Cable Removal** → Can remove cables and reconnect ✓
- [ ] **Multiple Cables** → Multiple cables can exist simultaneously ✓

---

## 5. DEVICE PLACEMENT & POSITIONING

### 5.1 AR Placement
- [ ] **Tap to Place** → Tapping ground places device ✓
- [ ] **Device Visible** → Placed device visible in AR ✓
- [ ] **Multiple Devices** → Can place multiple devices in scene ✓
- [ ] **Device Position Saved** → Device positions persist (check via SessionManager) ✓

### 5.2 Device Ports
- [ ] **Router Ports** → Shows Fa0/0, Fa0/1, G0/0, etc. ✓
- [ ] **PC Ports** → Shows NIC Fa0/1 ✓
- [ ] **Switch Ports** → Shows LanPort1, LanPort2, etc. ✓
- [ ] **Ports Visible When Needed** → Ports appear during cable connection ✓
- [ ] **Ports Hidden Otherwise** → Ports not visible clutter-free ✓

---

## 6. IP CONFIGURATION & VALIDATION

### 6.1 IP Entry Validation
- [ ] **Valid IP Accepted** → Correct IP format accepted ✓
- [ ] **Invalid IP Rejected** → Wrong IP format shows error ✓
- [ ] **Empty Field Rejected** → Cannot submit empty IP ✓
- [ ] **Range Validation** → Only accepts 0-255 for each octet ✓

### 6.2 Gateway Configuration
- [ ] **Gateway Set** → Gateway correctly assigned to each PC ✓
- [ ] **Local Gateway** → PC uses local router as gateway (Level 4 mesh) ✓
- [ ] **Gateway Persistence** → Gateway saved in database ✓

### 6.3 Multiple Device IPs
- [ ] **Each Device Unique IP** → No duplicate IPs allowed ✓
- [ ] **Subnet Consistency** → All devices in same subnet (or correct subnets for Level 4) ✓
- [ ] **IP Save Progress** → Can configure multiple IPs without losing progress ✓

---

## 7. PING TEST & CONNECTIVITY

### 7.1 Ping Animation
- [ ] **Ping Starts** → Animation begins when ping button clicked ✓
- [ ] **Cables Green** → Cables turn green as path traced ✓
- [ ] **Sequential Animation** → Cables light up in sequence (0.6s intervals) ✓
- [ ] **Progress Increases** → Progress bar fills as ping completes ✓
- [ ] **100% Complete** → Progress reaches 100% after all cables animated ✓

### 7.2 Ping Results
- [ ] **Successful Ping** → Shows success message if path exists ✓
- [ ] **Failed Ping** → Shows failure message if connection broken ✓
- [ ] **Multiple Pings** → Can run ping test multiple times ✓
- [ ] **Reset State** → Can reset and try different configuration ✓

### 7.3 Connectivity Requirements
- [ ] **Level 2** → PC1 can reach PC2 via Router ✓
- [ ] **Level 3** → All PCs can reach each other via Switch ✓
- [ ] **Level 4** → PCs in different subnets can reach each other via Router mesh ✓
- [ ] **Level 5** → All PCs can reach each other via Switch tree topology ✓

---

## 8. NAVIGATION & SCENE MANAGEMENT

### 8.1 Level Selection
- [ ] **Locked Levels Disabled** → Can't select incomplete levels ✓
- [ ] **Unlocked Levels Enabled** → Can select completed levels ✓
- [ ] **Level 1 Always Available** → Level 1 never locked ✓
- [ ] **Level Indicators** → Visual indication of locked vs unlocked ✓

### 8.2 Scene Transitions
- [ ] **Loading Screen** → Appears when transitioning between levels ✓
- [ ] **Scene Loads** → New level loads without errors ✓
- [ ] **AR Reinitializes** → AR Foundation initializes for each level ✓
- [ ] **UI Resets** → UI properly resets for new level ✓

### 8.3 Back Navigation
- [ ] **Back Button Works** → Can return to level selection ✓
- [ ] **Progress Preserved** → Returning back doesn't lose progress ✓
- [ ] **Can Rejoin Level** → Can return to incomplete level from selection ✓

---

## 9. PERFORMANCE & STABILITY

### 9.1 Memory Usage
- [ ] **No Memory Leaks** → Memory usage stable over time ✓
- [ ] **Multiple Device Cycles** → Placing/removing devices doesn't accumulate memory ✓
- [ ] **Level Transitions** → Smooth transitions between levels ✓

### 9.2 Frame Rate
- [ ] **60 FPS on Laptop** → Smooth gameplay on development machine ✓
- [ ] **Stable FPS** → No frame rate drops during normal gameplay ✓
- [ ] **AR Performance** → AR doesn't cause frame drops ✓

### 9.3 Crashes & Errors
- [ ] **No Null Reference Errors** → Console clean of null exceptions ✓
- [ ] **No Missing References** → All serialized fields assigned ✓
- [ ] **No Input Errors** → Clicking rapidly doesn't crash ✓
- [ ] **No File I/O Errors** → Session save/load completes without errors ✓

---

## 10. EDGE CASES & STRESS TESTING

### 10.1 Rapid Interaction
- [ ] **Double-Click Save** → Save button clicked twice doesn't duplicate data ✓
- [ ] **Rapid Cable Connections** → Drawing multiple cables rapidly works ✓
- [ ] **Rapid Placement** → Placing devices rapidly doesn't cause issues ✓

### 10.2 Boundary Conditions
- [ ] **Maximum Devices Placed** → Can place all required devices ✓
- [ ] **Maximum Cables Connected** → Can connect all required cables ✓
- [ ] **Long IP Address** → Can enter 15-character IP without truncation ✓

### 10.3 Unusual User Behavior
- [ ] **Incomplete Level Skip** → Can't skip tasks (must complete in order) ✓
- [ ] **Disconnect Cable Mid-Config** → Can re-establish connection ✓
- [ ] **Restart Level** → Can reset level without affecting other levels ✓
- [ ] **Switch Levels** → Can switch to another level then return ✓

---

## 11. DATA INTEGRITY

### 11.1 File Structure
- [ ] **GameSession.json Readable** → JSON file is valid and readable ✓
- [ ] **All Fields Present** → deviceId, level, task, IPs all present ✓
- [ ] **Data Types Correct** → Numbers are numbers, strings are strings ✓

### 11.2 Progress Tracking
- [ ] **Task Completion Accurate** → Completed tasks marked correctly ✓
- [ ] **Progress Percentage Correct** → Percentage matches completed tasks ✓
- [ ] **Level Completion Accurate** → Level marked complete only when all tasks done ✓

### 11.3 Recovery After Issues
- [ ] **Corrupted JSON** → Game handles gracefully (creates new session) ✓
- [ ] **Missing JSON** → Game creates new session without error ✓
- [ ] **Partial Data** → Game doesn't crash with incomplete saved data ✓

---

## 12. PLATFORM-SPECIFIC (For Mobile Testing)

### 12.1 Android Permissions
- [ ] **File Write Permission** → Game can write to persistent storage ✓
- [ ] **AR Permission** → Camera permission granted for AR ✓
- [ ] **Screen Orientation** → Game locked to correct orientation ✓

### 12.2 Mobile Controls
- [ ] **Touch Placement** → Can tap to place devices ✓
- [ ] **Touch Cable Drawing** → Can drag to create cables ✓
- [ ] **Button Touch** → All buttons responsive to touch ✓
- [ ] **Scrolling** → Checklist scrolls smoothly with touch ✓

### 12.3 Mobile Storage
- [ ] **App Install** → APK installs without errors ✓
- [ ] **Data Persists** → Session data survives app close/reopen ✓
- [ ] **Multiple Installs** → Can reinstall without affecting data (if not cleared) ✓

---

## 13. DOCUMENTATION & CONSOLE LOGS

### 13.1 Debug Output
- [ ] **Session Logs** → Console shows session save/load messages ✓
- [ ] **Device ID Logs** → Console shows device ID generation ✓
- [ ] **Connection Logs** → Console shows connection validation messages ✓
- [ ] **Error Logs** → Console shows meaningful error messages ✓

### 13.2 User Instructions
- [ ] **Clear Task Instructions** → Users understand what to do ✓
- [ ] **Port Naming Clear** → Port designations (Fa0/0, NIC Fa0/1) clearly labeled ✓
- [ ] **Cable Type Specified** → Instructions specify ST or CO cable ✓

---

## Testing Results Summary

| Category | Status | Notes |
|----------|--------|-------|
| Database Persistence | ⬜ Pending | |
| Level Progression | ⬜ Pending | |
| UI/UX | ⬜ Pending | |
| Cables & Connections | ⬜ Pending | |
| Device Placement | ⬜ Pending | |
| IP Configuration | ⬜ Pending | |
| Ping Test | ⬜ Pending | |
| Navigation | ⬜ Pending | |
| Performance | ⬜ Pending | |
| Edge Cases | ⬜ Pending | |
| Data Integrity | ⬜ Pending | |
| Platform-Specific | ⬜ Pending (Mobile) | |
| Documentation | ⬜ Pending | |

---

## How to Use This Checklist

1. **Go through each test systematically**
2. **Mark with ✓ if passes, ✗ if fails**
3. **Document any failures with details**
4. **Prioritize critical failures (database, progression, crashes)**
5. **Fix and retest failed items**
6. **Once all pass, ready for mobile testing**

Good luck with QA! 🚀
