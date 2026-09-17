# Cisco Professional Port Naming Standards ✅

## Overview
Cisco uses different interface naming conventions for different device types. This guide shows how to properly differentiate ports professionally.

---

## Cisco Interface Types

### 1. FastEthernet (Fa0/0)
- **Speed**: 100 Mbps
- **Used on**: Older routers, switches, some older PCs
- **Format**: Fa0/0, Fa0/1, Fa0/2...
- **Example**: Cisco 2600 Router, Catalyst 2950 Switch

### 2. GigabitEthernet (G0/0 or Gi0/0)
- **Speed**: 1 Gbps (1000 Mbps)
- **Used on**: Modern routers, switches, high-end PCs
- **Format**: G0/0, G0/1, G0/2... OR Gi0/0, Gi0/1, Gi0/2...
- **Example**: Cisco 2911 Router, Catalyst 3850 Switch

### 3. Ethernet (E0/0)
- **Speed**: 10 Mbps (very old)
- **Used on**: Legacy devices
- **Format**: E0/0, E0/1...

---

## Device-Specific Port Naming (Cisco Standards)

### Router Ports (WAN/LAN)
- **FastEthernet**: Fa0/0, Fa0/1 (LAN interfaces)
- **GigabitEthernet**: G0/0, G0/1, G0/2 (high-speed LAN)
- **Serial**: S0/0, S0/1 (WAN connections - deprecated)
- **Management**: Vlan1 (virtual management interface)

**Example Router Interface Naming**:
```
Router Fa0/0 = FastEthernet 0/0 (first LAN port)
Router Fa0/1 = FastEthernet 0/1 (second LAN port)
Router G0/0 = GigabitEthernet 0/0 (first high-speed port)
Router G0/1 = GigabitEthernet 0/1 (second high-speed port)
```

### Switch Ports (Access Ports)
- **FastEthernet**: Fa0/1, Fa0/2, Fa0/3, Fa0/4... (access ports)
- **GigabitEthernet**: G0/1, G0/2 (uplink/trunk ports)
- **Format**: Same as router but purpose is different

**Example Switch Port Naming**:
```
Switch Fa0/1 = FastEthernet port 1 (PC connection)
Switch Fa0/2 = FastEthernet port 2 (PC connection)
Switch Fa0/3 = FastEthernet port 3 (PC connection)
Switch G0/1 = GigabitEthernet port 1 (uplink to other switch)
Switch G0/2 = GigabitEthernet port 2 (uplink to router)
```

### PC Ports (NIC - Network Interface Card)
- **FastEthernet**: Fa0/1, Fa0/2 (older network cards)
- **GigabitEthernet**: Eth0, Eth1 (Linux/Linux-style naming)
- **Windows**: NIC or Adapter name
- **Cisco Simulation**: Usually referred to as Fa0/1 or G0/1

**Example PC Port Naming**:
```
PC Fa0/1 = FastEthernet 0/1 (network interface on PC)
PC G0/1 = GigabitEthernet 0/1 (high-speed network interface)
```

---

## Professional Differentiation Methods

### Method 1: Interface Speed
```
FastEthernet (Fa0/x)  = 100 Mbps → Legacy/Standard devices
GigabitEthernet (G0/x) = 1 Gbps → Modern/High-speed devices
```

### Method 2: Device Type + Interface
```
Router Fa0/0   = Router's FastEthernet interface
Switch Fa0/1   = Switch's access port
PC Fa0/1       = PC's network interface
```

### Method 3: Port Purpose (Cisco Best Practice)
```
Access Port    = Fa0/1-24 (switches) - connects to PCs
Trunk Port     = G0/1-2  (switches) - connects to other switches/routers
Router Port    = Fa0/0-1 (routers)  - connects to networks
PC NIC Port    = Fa0/1   (PCs)      - connects to network
```

---

## Virtualis Game Current Status

### ❌ Issues Found:
1. **No speed differentiation** - all ports use Fa0/x (FastEthernet)
2. **PC ports not distinguished** - using same naming as routers
3. **No GigabitEthernet (G0/0)** - modern networks should use G0/x
4. **Missing professional conventions** - should specify device type

### ✅ Recommended Upgrade:

#### Level 1 (Point-to-Point) - FastEthernet Era
```
Device: WiFi AP
Output Port: Fa0/0 (fast output)

Device: Router (Cisco 2600)
Input Port: Fa0/0
Output Port: Fa0/1

Device: PC (older NIC)
NIC Port: Fa0/1
```

**Instructions Format**:
- Before: "Drag from Router Fa0/1 to PC Fa0/1"
- After: "Drag from Router port Fa0/1 to PC NIC port Fa0/1"

---

#### Level 2 (Star Topology) - Transition Era
```
Device: Router (Cisco 2600 Router)
LAN Port 1: Fa0/0 (PC1 connection)
LAN Port 2: Fa0/1 (PC2 connection)

Device: PC1 (legacy)
Network Interface: Fa0/1

Device: PC2 (legacy)
Network Interface: Fa0/1
```

---

#### Level 3 (Star - Switch) - Modern Era
```
Device: Switch (Catalyst 2950)
Access Port 1: Fa0/1 (PC1)
Access Port 2: Fa0/2 (PC2)
Access Port 3: Fa0/3 (PC3)
Access Port 4: Fa0/4 (PC4)

Device: PC1 (modern)
NIC Port: Fa0/1

Device: PC2 (modern)
NIC Port: Fa0/1
```

---

#### Level 4 (Mesh - Modern) - GigabitEthernet Era
```
Device: Router1 (Cisco 2911 - modern)
LAN Input: G0/0 (from PC1)
LAN Output 1: G0/1 (to Router2)
LAN Output 2: G0/2 (to Router3)

Device: Router2 (Cisco 2911 - modern)
Uplink: G0/0 (from main network)
Uplink 1: G0/1 (to Router1)
Uplink 2: G0/2 (to Router3)

Device: PC1 (modern)
NIC: G0/1 (modern NIC)
```

---

#### Level 5 (Tree - Enterprise) - GigabitEthernet Enterprise
```
Device: Main Switch (Catalyst 3850 - enterprise)
Uplink 1: G0/1 (to Admin Switch)
Uplink 2: G0/2 (to Lab Switch)
Uplink 3: G0/3 (to Library Switch)

Device: Admin Switch (Catalyst 2950 - department)
Uplink Port: G0/0 (from main switch)
Access Port 1: Fa0/1 (PC1)
Access Port 2: Fa0/2 (PC2)

Device: PC1 (modern workstation)
NIC: Fa0/1 or G0/1 (depending on workstation)
```

---

## Proposed Professional Format

### Clear Device Identification in Instructions:

**Current (Ambiguous)**:
```
"Drag from Router Fa0/1 to PC Fa0/1"
```

**Proposed (Professional)**:
```
"Drag from Router port Fa0/1 to PC NIC port Fa0/1"
OR
"Drag from Router FastEthernet 0/1 to PC Network Interface Card port Fa0/1"
```

**With Device Type (Most Professional)**:
```
"Connect Cisco 2600 Router Fa0/1 to PC Network Adapter Fa0/1"
OR
"Drag from Cisco Router Fa0/0 output to Cisco Switch Fa0/1 access port"
```

---

## Cisco Device Naming Convention Summary

| Device Type | Interface Type | Common | Port Format |
|-------------|---|---|---|
| Router | FastEthernet | Fa0/0, Fa0/1 | Fa[slot]/[port] |
| Router | GigabitEthernet | G0/0, G0/1 | G[slot]/[port] |
| Switch | FastEthernet | Fa0/1-24 | Fa0/[port] |
| Switch | GigabitEthernet | G0/1-2 | G0/[port] |
| PC NIC | FastEthernet | Fa0/1 | Fa0/1 |
| PC NIC | GigabitEthernet | G0/1 | G0/1 |

---

## Recommendations for Virtualis

### Option 1: Simple Enhancement (Minimal Changes)
Add device context to instructions:
```
"Drag from Router Fa0/1 to PC Network Interface Fa0/1"
```

### Option 2: Complete Professional (Recommended)
Specify interface type and device:
```
Level 1-2: Use FastEthernet (Fa0/x) - represents older Cisco equipment
Level 3: Use Switch Fa ports - represents departmental switches
Level 4: Use GigabitEthernet (G0/x) - represents modern routers
Level 5: Use mixed - G0/x for uplinks, Fa0/x for access ports
```

### Option 3: Maximum Realism (Advanced)
Include actual device models:
```
"Connect Cisco 2600 Router Fa0/1 to Cisco Switch Catalyst 2950 Fa0/1"
"Uplink: Catalyst 3850 Switch G0/1 to Main Distribution Frame"
```

---

## Implementation Roadmap

1. ✅ **Phase 1**: Add device type labels (Router port, PC NIC port, Switch port)
2. ⏳ **Phase 2**: Differentiate Fa0/x vs G0/x based on device era
3. ⏳ **Phase 3**: Add Cisco device model names to instructions
4. ⏳ **Phase 4**: Create interactive device specifications UI

---

## Best Practice Summary

| Aspect | Professional Way | Virtualis Current |
|--------|---|---|
| **PC Port** | "PC NIC Fa0/1" | "PC Fa0/1" ❌ |
| **Router Port** | "Router Fa0/0" | "Router Fa0/0" ✅ |
| **Switch Port** | "Switch Access Port Fa0/1" | "Switch Fa0/1" ❌ |
| **Uplink Port** | "Switch Uplink G0/1" | "Switch Fa0/x" ❌ |
| **Speed Notation** | Fa0/x (100Mbps), G0/x (1Gbps) | All Fa0/x ❌ |
| **Device Context** | "Router FastEthernet 0/1" | "Router Fa0/1" ⚠️ |

---

**Cisco Standards Reference**: Cisco IOS Configuration Fundamentals
**Professional Certifications**: CCNA (Cisco Certified Network Associate)
**Status**: Ready for Implementation

