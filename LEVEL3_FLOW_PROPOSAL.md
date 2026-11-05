# LEVEL 3 - STAR TOPOLOGY CONFIGURATION FLOW

## Overview
Level 3 uses a **star topology** where:
- **Central Hub**: 1 Managed Switch (has IP configuration like a router in Level 2)
- **Endpoints**: 4 PCs (need individual IP configuration)
- **Configuration Required**: Both switch AND all 4 PCs

---

## Current Structure vs. Proposed Changes

### Current Tasks (11 total)
1. Place Switch
2. Place PC1, PC2, PC3, PC4
3. Connect PC1, PC2, PC3, PC4 to Switch
4. **ConfigureIPs** (Task 10) - ALL 4 PCs at once
5. **PingTest** (Task 11)
6. **Complete** (Task 12) - Evaluation button

### Issues with Current Approach
- Single "ConfigureIPs" task tries to configure 4 different PCs
- No switch configuration step
- Doesn't follow the clean Level 1 & Level 2 pattern
- Can't handle sequential PC configuration

---

## PROPOSED NEW FLOW (Following Level 2 Pattern)

### New Task Structure (13 tasks total)

```
Task 1:  Place Switch
Task 2:  Place PC1
Task 3:  Place PC2
Task 4:  Place PC3
Task 5:  Place PC4
Task 6:  Connect PC1 to Switch (Port Fa0/1)
Task 7:  Connect PC2 to Switch (Port Fa0/2)
Task 8:  Connect PC3 to Switch (Port Fa0/3)
Task 9:  Connect PC4 to Switch (Port Fa0/4)
Task 10: Configure Switch (VLAN 1 IP: 192.168.1.1)
Task 11: Configure PC IPs (sequentially: PC1, PC2, PC3, PC4)
Task 12: Ping Test (bidirectional verification)
Task 13: Complete (Evaluation button)
```

---

## CONFIGURATION PANELS NEEDED

### 1. SwitchConfigurationLevel3 (NEW - Like RouterConfigurationLevel2)
**Purpose**: Configure switch management interface
**When**: Task 10
**Fields**:
- Command line interface (CLI) for switch config
- Commands to execute:
  ```
  config t
  interface vlan 1
  ip address 192.168.1.1 255.255.255.0
  ```
- Save button to complete configuration
- Status display for interface up/down

**UI Flow**:
- Opens automatically when Task 10 is reached
- Shows CLI input for commands
- User enters: `config t` → `interface vlan 1` → `ip address 192.168.1.1 255.255.255.0`
- User clicks SAVE
- Switch marked as configured
- Display all switch port statuses (Fa0/1 through Fa0/4)

### 2. PCConfigurationLevel3 (MODIFY - Already exists)
**Purpose**: Configure individual PC IPs
**When**: Task 11
**Sequential Flow**:
- Starts with PC1 (192.168.1.2)
- After PC1 saved → Auto-advance to PC2 (192.168.1.3)
- After PC2 saved → Auto-advance to PC3 (192.168.1.4)
- After PC3 saved → Auto-advance to PC4 (192.168.1.5)
- After PC4 saved → Auto-complete Task 11

**Fields for Each PC**:
```
Host-Name:    (CCSEPC-0X, auto-filled)
IP Address:   (192.168.1.X)
Subnet Mask:  255.255.255.0
Gateway:      192.168.1.1 (populated by switch config)
```

---

## DETAILED USER FLOW

### Phase 1: Placement (Tasks 1-5)
```
User clicks Switch → Places switch at center
User clicks PC4 times → Places PC1, PC2, PC3, PC4 around switch
```

### Phase 2: Connections (Tasks 6-9)
```
Task 6-9: User connects each PC to switch with Straight-Through cables
Cables turn green as connections validate
Auto-advance to next task on valid connection
```

### Phase 3: Switch Configuration (Task 10) ✨ NEW
```
Task 10 reached → SwitchConfigurationLevel3 panel opens

User enters CLI commands in sequence:
  1. Type: config t
  2. Type: interface vlan 1
  3. Type: ip address 192.168.1.1 255.255.255.0
  
Panel shows CLI feedback for each command
User clicks SAVE button
→ Switch configured
→ Gateway field appears in PC config panel
→ Switch port status table shows Fa0/1-Fa0/4 (initially DOWN)
→ Task 10 marked complete
→ Auto-advance to Task 11
→ PCConfigurationLevel3 opens with PC1 ready
```

### Phase 4: PC Configuration (Task 11) ✨ SEQUENTIAL
```
Task 11: PC1 Configuration Panel Opens
  - Host-Name: CCSEPC-01 (auto-filled)
  - IP Address: 192.168.1.2 (pre-filled)
  - Subnet Mask: 255.255.255.0 (pre-filled)
  - Gateway: 192.168.1.1 (populated from switch config)
  - User clicks SAVE
  - Switch port Fa0/1 updates to UP 🟢
  - PC1 checklist item crosses out
  - Panel auto-advances to PC2

Task 11: PC2 Configuration Panel Opens
  - Host-Name: CCSEPC-02 (auto-filled)
  - IP Address: 192.168.1.3 (pre-filled)
  - Subnet Mask: 255.255.255.0 (pre-filled)
  - Gateway: 192.168.1.1
  - User clicks SAVE
  - Switch port Fa0/2 updates to UP 🟢
  - PC2 checklist item crosses out
  - Panel auto-advances to PC3

[Repeat for PC3 and PC4...]

After PC4 Saved:
  - All 4 switch ports show UP 🟢
  - Task 11 marked complete
  - Auto-advance to Task 12 (PingTest)
```

### Phase 5: Validation (Task 12)
```
Task 12: Ping Test
  - Validate: Switch configured? 4 PCs configured? Cables connected?
  - Ping sequence: PC1↔PC2, PC1↔PC3, PC1↔PC4, PC2↔PC3, PC2↔PC4, PC3↔PC4
  - Show realistic terminal output for each ping
  - If all pass → Task 12 complete → Auto-advance to Task 13
  - Task 13 reached → Evaluation button appears
  - Show completion message
```

---

## KEY IMPROVEMENTS OVER CURRENT

✅ **Follows Level 2 Pattern**
- Separate switch configuration task (like router in Level 2)
- Separate PC configuration tasks (sequential, not all at once)
- Two distinct configuration panels

✅ **Better User Experience**
- One PC at a time (clearer instructions)
- Auto-advance to next PC after save
- Real-time port status updates
- Clear progression through 4 PCs

✅ **Better Validation**
- Switch config must complete before PC config
- Gateway auto-populated from switch config
- All 4 PCs individually validated
- Ports show UP status as each PC is configured

✅ **Scalable Architecture**
- If Level 5/6 need more devices, same pattern applies
- Configuration flow is intuitive and predictable
- Easy to add more tasks/devices

---

## IMPLEMENTATION CHECKLIST

### New Files to Create
- [ ] `SwitchConfigurationLevel3.cs` (Mirror of RouterConfigurationLevel2.cs)
  - CLI interface for switch config
  - Save button with validation
  - Port status display table
  - Clear fields for undo

### Modify Files
- [ ] `Level3Manager.cs`
  - Add Task 10: ConfigureSwitch (after Task 9)
  - Rename old ConfigureIPs → Move to Task 11
  - Adjust task numbering (11 tasks → 12 tasks)
  - Add SwitchConfigurationLevel3 panel reference
  - Add OnConfigureSwitchButtonClicked() handler
  - Create separate "Configure Switch" button
  - Update task validation logic
  - Add undo logic (like Level 2)

- [ ] `PCConfigurationLevel3.cs`
  - Add sequential PC advancement (4 PCs in series)
  - Auto-save then move to next PC
  - Update switch port statuses after each PC save
  - Add RefreshSwitchPortVisibility() integration

- [ ] `PingTest.cs`
  - Add Level 3 ping validation (all 4 PCs, all combinations)
  - Generate realistic ping output for Level 3
  - Validate: Switch configured + 4 PCs configured + cables connected

### UI Components
- [ ] Add "Configure Switch" button to Level 3 canvas
- [ ] Create SwitchConfigurationLevel3 prefab/panel
- [ ] Modify PCConfigurationLevel3 for sequential PC handling
- [ ] Update button visibility logic (show/hide at right times)

---

## SUMMARY

**Level 3 Star Topology follows Level 2's clean architecture:**

| Aspect | Level 2 (Linear) | Level 3 (Star) |
|--------|------------------|----------------|
| Hub Device | Router (Fa0/0 gateway) | Switch (VLAN 1 IP) |
| Config Tasks | 1 (Router) | 1 (Switch) |
| Endpoint Devices | 2 PCs | 4 PCs |
| Config Tasks | Sequential per PC | Sequential per PC |
| Total Tasks | 8 | 12 |
| Pattern | Proven & Clean | Same as Level 2 |

This provides an **intuitive progression** where users understand the pattern and can apply it across levels with increasing complexity.

---

## NEXT STEPS

1. **Approve this flow** - Do you agree with this structure?
2. **Create SwitchConfigurationLevel3.cs** - Mirror of RouterConfigurationLevel2.cs
3. **Update Level3Manager.cs** - Add task structure changes
4. **Modify PCConfigurationLevel3.cs** - Add sequential PC handling
5. **Update PingTest.cs** - Add Level 3 validation and ping output
6. **Add undo logic** - Follow Level 2's pattern
7. **Test end-to-end** - Verify all panels open at right times

