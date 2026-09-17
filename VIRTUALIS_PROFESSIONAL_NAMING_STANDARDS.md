# Virtualis Professional Naming Standards ✅

## Overview
Virtualis uses professional, industry-standard port naming conventions to provide clear device differentiation and educational value. All port naming follows FastEthernet (Fa0/0, Fa0/1, etc.) standards for consistency and clarity.

---

## Port Naming Convention

### FastEthernet (Fa0/x)
- **Speed**: 100 Mbps
- **Format**: Fa0/0, Fa0/1, Fa0/2...
- **Used For**: Standard network interfaces across all devices
- **Example**: Router Fa0/0, Switch Access Port Fa0/1, PC NIC Fa0/1

---

## Device Port Naming Standards

### Router Ports
```
Format: [Device Type] Fa0/[port number]
Examples:
  - Router Fa0/0 (input port)
  - Router Fa0/1 (output port)
  - Router Fa0/2 (additional port for mesh topology)
```

### Switch Ports
```
Format: Switch Access Port Fa0/[port number]
Examples:
  - Switch Access Port Fa0/1 (for PC1 connection)
  - Switch Access Port Fa0/2 (for PC2 connection)
  - Switch Access Port Fa0/3 (for PC3 connection)
  - Switch Access Port Fa0/4 (for PC4 connection)
```

### PC Network Interface Card (NIC) Ports
```
Format: PC NIC Fa0/1
Explanation:
  - PC = Personal Computer
  - NIC = Network Interface Card
  - Fa0/1 = FastEthernet 0/1 port
```

---

## Device-Specific Examples

### Level 1: Point-to-Point Topology
```
WiFi Access Point:
  Port: WiFi_Port_Out

Router:
  Input Port: Fa0/0
  Output Port: Fa0/1

PC:
  Network Interface: NIC Fa0/1
```

### Level 2: Star Topology (Router)
```
Router:
  Primary LAN Port: Fa0/0
  Secondary LAN Port: Fa0/1

PC1:
  Network Interface: NIC Fa0/1

PC2:
  Network Interface: NIC Fa0/1
```

### Level 3: Star Topology (Switch)
```
Switch:
  Access Port 1: Fa0/1
  Access Port 2: Fa0/2
  Access Port 3: Fa0/3
  Access Port 4: Fa0/4

PC1-4:
  Network Interface: NIC Fa0/1 (each PC)
```

### Level 4: Mesh Topology
```
Router 1:
  PC Connection: Fa0/0
  Router2 Connection: Fa0/1
  Router3 Connection: Fa0/2

Router 2:
  PC Connection: Fa0/0
  Router1 Connection: Fa0/1
  Router3 Connection: Fa0/2

Router 3:
  PC Connection: Fa0/0
  Router1 Connection: Fa0/1
  Router2 Connection: Fa0/2

PC1-3:
  Network Interface: NIC Fa0/1 (each PC)
```

### Level 5: Tree Topology
```
Main Switch:
  Admin Switch Link: Fa0/1
  Lab Switch Link: Fa0/2
  Library Switch Link: Fa0/3

Department Switches:
  Uplink to Main: Fa0/0
  PC1 Connection: Fa0/1
  PC2 Connection: Fa0/2

PCs:
  Network Interface: NIC Fa0/1 (each PC)
```

---

## Instruction Examples

### Clear Device Differentiation

#### Router-to-PC Connection:
```
"Drag from Router Fa0/1 to PC NIC Fa0/1"
```
→ Clearly shows Router port to PC's Network Interface Card

#### Switch-to-PC Connection:
```
"Drag from Switch Access Port Fa0/1 to PC1 NIC Fa0/1"
```
→ Shows Switch's access port (for PCs) to PC's NIC

#### Router-to-Router Connection:
```
"Drag from Router1 Fa0/1 to Router2 Fa0/1"
```
→ Shows Router-to-Router link (mesh topology)

---

## Professional Terminology

### Port Types Used:
- **Fa0/0** = FastEthernet Interface 0/0
- **Fa0/1** = FastEthernet Interface 0/1
- **NIC Fa0/1** = Network Interface Card port
- **Access Port Fa0/x** = Switch port for PC connections
- **Uplink Port** = Connection between network devices

### Device Labels:
- **Router** = Network routing device
- **Switch** = Network switching device
- **PC** = Personal Computer
- **NIC** = Network Interface Card
- **Network Adapter** = PC's network connection hardware

---

## Configuration Instructions Format

### IP Configuration Examples

**Level 2:**
```
Router (Fa0/0, Fa0/1): 192.168.1.1
PC1 (NIC Fa0/1): 192.168.1.2 (Gateway: 192.168.1.1)
PC2 (NIC Fa0/1): 192.168.1.3 (Gateway: 192.168.1.1)
```

**Level 3:**
```
Switch (Gateway): 192.168.1.1

PC1 (NIC Fa0/1): 192.168.1.2
PC2 (NIC Fa0/1): 192.168.1.3
PC3 (NIC Fa0/1): 192.168.1.4
PC4 (NIC Fa0/1): 192.168.1.5
Subnet: 255.255.255.0
```

**Level 5:**
```
Main Switch: Gateway
  Admin Switch: 192.168.1.1 via Fa0/1
  Lab Switch: 192.168.1.1 via Fa0/2
  Library Switch: 192.168.1.1 via Fa0/3

PCs:
  PC1 (NIC Fa0/1): 192.168.1.1
  PC2 (NIC Fa0/1): 192.168.1.2
  PC3 (NIC Fa0/1): 192.168.1.3
  PC4 (NIC Fa0/1): 192.168.1.4
  PC5 (NIC Fa0/1): 192.168.1.5
  PC6 (NIC Fa0/1): 192.168.1.6
```

---

## Cable Connection Format

### Professional Cable Instructions:
```
"Select [Cable Type]
Drag from [Source Device] [Port Name]
to [Destination Device] [Port Name]"
```

### Examples:
```
"Select Straight-Through Cable
Drag from Router Fa0/0
to PC1 NIC Fa0/1"

"Select Straight-Through Cable
Drag from Switch Access Port Fa0/1
to PC1 NIC Fa0/1"

"Select Crossover Cable
Drag from Router1 Fa0/1
to Router2 Fa0/1"
```

---

## Summary Table

| Device | Port Type | Example | Speed |
|--------|-----------|---------|-------|
| Router | FastEthernet | Router Fa0/0 | 100 Mbps |
| Router | FastEthernet | Router Fa0/1 | 100 Mbps |
| Switch | Access Port | Switch Access Port Fa0/1 | 100 Mbps |
| Switch | Access Port | Switch Access Port Fa0/2 | 100 Mbps |
| PC | Network Interface | PC NIC Fa0/1 | 100 Mbps |

---

## Standards Alignment

✅ **Professional Port Naming**: Industry-standard interface naming
✅ **Clear Differentiation**: Device type is explicit in all instructions
✅ **Educational Value**: Users learn proper networking terminology
✅ **Consistency**: Same naming convention across all 5 levels
✅ **Real-World Ready**: Prepares for actual network equipment interaction

---

## Files Updated

1. ✅ `Assets/Scripts/Level1_Codes/Level1Manager.cs`
2. ✅ `Assets/Scripts/Level2_Codes/Level2Manager.cs`
3. ✅ `Assets/Scripts/Level3_Codes/Level3Manager.cs`
4. ✅ `Assets/Scripts/Level4_Codes/Level4Manager.cs`
5. ✅ `Assets/Scripts/Level5_Codes/Level5Manager.cs`

---

## What's NOT Included

❌ No vendor-specific branding (Cisco, Juniper, etc.)
❌ No proprietary terminology
❌ No unnecessary complexity
✅ Pure professional networking standards

---

## Virtualis Branding

All instructions now use **Virtualis-native professional terminology**:
- Router
- Switch
- PC
- NIC
- Access Port
- FastEthernet (Fa0/x)

This creates a consistent, professional experience that's purely Virtualis-focused while maintaining industry-standard port naming conventions.

---

**Implementation Status**: ✅ COMPLETE
**Virtualis Branding**: ✅ PRESERVED
**Professional Standards**: ✅ APPLIED
**Vendor Neutrality**: ✅ MAINTAINED

