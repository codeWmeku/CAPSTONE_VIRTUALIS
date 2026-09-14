# Task 13 - ConnectMainToLibrary Troubleshooting Guide

## Problem
Stuck on connecting Main Switch → Library Switch

## Checklist Before Connecting

### ✅ Prerequisites
- [ ] Main Switch placed ✓
- [ ] Admin Switch placed ✓
- [ ] Lab Switch placed ✓
- [ ] **Library Switch placed** ← Essential!
- [ ] All 6 PCs placed ✓

### ✅ Connection Requirements
- [ ] **ST Cable SELECTED** (not CO Cable) ← This is critical!
- [ ] Main Switch LanPort3 visible (should be yellow)
- [ ] Library Switch LanPort1 visible (should be yellow)

## How to Connect

### Step-by-Step
1. **Click the ST_Cable button** (Select Straight-Through cable first!)
   - The ST cable button should light up/highlight
   - You should see "ST_Cable" confirmation message

2. **Look for the yellow port indicators**
   - Main Switch should show: Yellow circle on **right side, lower** (LanPort3)
   - Library Switch should show: Yellow circle on **right side, upper** (LanPort1)

3. **Drag from Main Switch port to Library Switch port**
   - Long press/tap on Main Switch yellow port
   - Drag to Library Switch yellow port
   - Release

### Expected Result
✅ Cable appears (blue line)
✅ Task auto-completes
✅ Game advances to Task 14: ConnectPC1

## If It Fails

### Console Messages You Might See

**Error 1: "❌ WRONG CABLE TYPE"**
```
❌ WRONG CABLE TYPE
Use ST_Cable for connections
Switch to ST and try again
```
→ **Solution**: Click ST_Cable button, not CO_Cable

**Error 2: "Switch to Switch connection NOT FOUND"**
```
❌ Switch to Switch connection NOT FOUND
Checking: Main Switch (ID: 123) ↔ Library Switch (ID: 456)
Total connections: 2
```
→ **Solution**: This means the cable WAS created but the connection checker didn't find it
   - Look at the "Total connections" count
   - Should be 3 (Main→Admin, Main→Lab, Main→Library)
   - If it's 2, the new cable wasn't stored properly

**Error 3: "Port not found"**
```
⚠️ ShowPort: Device is null for port LanPort1
```
→ **Solution**: Library Switch may not be placed, or the port wasn't created
   - Try placing Library Switch again

## Debug Info to Collect

If it still doesn't work, tell me what the console shows:

1. **When you tap the ST_Cable button**:
   - Should log: "ST Cable mode active"

2. **When you drag to connect**:
   - Should log: "TryEndDrag at [position]"
   - Should log: "Found valid end port: LanPort1"
   - Should log: "Valid connection: LanPort3 → LanPort1 (Level 5 - Switch to Switch with ST_Cable)"

3. **After connection**:
   - Should log: "✅ Main Switch → Library Switch connected!"
   - Should log: "✓ Main Switch → Library Switch connected!"
   - Should log: "Task advancement complete"

## Alternative: Manual Testing

If you want to test without the game UI:

1. Build a test version that logs everything
2. Add breakpoints in CableManager.cs at line 873 (MainToLibrary check)
3. Verify librarySwitch is not null before checking connection

---

**Key Point**: The Library Switch MUST be placed before Task 13 can complete. If you see "Device is null" in console, place it again.
