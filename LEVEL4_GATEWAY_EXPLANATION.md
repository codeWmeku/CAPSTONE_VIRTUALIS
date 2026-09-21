# Level 4 Gateway Configuration Guide

## 🎯 The Key Concept

In Level 4's **mesh topology with 3 separate subnets**, each PC must use **its local router as the gateway**, NOT always 192.168.1.1.

---

## 📊 Why This Works

### **Subnet Concept:**
A gateway must be in the **same subnet** as the device using it.

### **Level 4 Setup:**

```
Subnet 1 (192.168.1.x):
  └─ Router1: 192.168.1.1
  └─ PC1: 192.168.1.10
  └─ PC1 Gateway: 192.168.1.1 ← Same subnet, same gateway

Subnet 2 (192.168.2.x):
  └─ Router2: 192.168.2.1
  └─ PC2: 192.168.2.10
  └─ PC2 Gateway: 192.168.2.1 ← Same subnet, same gateway

Subnet 3 (192.168.3.x):
  └─ Router3: 192.168.3.1
  └─ PC3: 192.168.3.10
  └─ PC3 Gateway: 192.168.3.1 ← Same subnet, same gateway
```

---

## ✅ Configuration Table

| Device | IP Address | Gateway | Reason |
|--------|-----------|---------|--------|
| Router 1 | 192.168.1.1 | N/A | Routers don't need gateways |
| Router 2 | 192.168.2.1 | N/A | Routers don't need gateways |
| Router 3 | 192.168.3.1 | N/A | Routers don't need gateways |
| **PC 1** | 192.168.1.10 | **192.168.1.1** | Local router in same subnet |
| **PC 2** | 192.168.2.10 | **192.168.2.1** | Local router in same subnet |
| **PC 3** | 192.168.3.10 | **192.168.3.1** | Local router in same subnet |

---

## 🔑 Updated Instructions

When configuring each device in Level 4:

### **Router Configuration:**
```
Router 1: IP = 192.168.1.1 (No Gateway needed)
Router 2: IP = 192.168.2.1 (No Gateway needed)
Router 3: IP = 192.168.3.1 (No Gateway needed)
```

### **PC Configuration:**
```
PC 1: IP = 192.168.1.10, Gateway = 192.168.1.1
PC 2: IP = 192.168.2.10, Gateway = 192.168.2.1
PC 3: IP = 192.168.3.10, Gateway = 192.168.3.1
```

---

## 📝 In-Game Instructions (Updated)

When you open the configuration panel for each device, you'll now see:

**For Routers:**
```
Set Router 1:
IP: 192.168.1.1
(No Gateway - Router)
```

**For PCs:**
```
Set PC 1:
IP: 192.168.1.10
Gateway: 192.168.1.1
```

---

## 🧠 Why This Matters

### **Connectivity Example:**

When **PC1 (192.168.1.10)** wants to reach **PC2 (192.168.2.10)**:

1. PC1 checks: "Is 192.168.2.10 in my subnet (192.168.1.x)?"
2. Answer: No, it's in a different subnet
3. PC1 uses gateway: "I'll send this to 192.168.1.1 (Router1)"
4. Router1 receives it and forwards it to Router2
5. Router2 (192.168.2.1) forwards to PC2

**If PC1 used gateway 192.168.1.1 but was actually in subnet 2:**
- ❌ PC1 wouldn't be able to communicate with anything
- ❌ Gateway wouldn't be reachable (different subnet)
- ❌ Network would fail

---

## 🎮 Testing in Level 4

After configuring all devices with **correct subnet-specific gateways**:

### **Ping Test 1: PC1 → PC2**
```
Path: PC1 (192.168.1.10)
   ↓ uses Gateway 192.168.1.1
   → Router1 (192.168.1.1)
   → Router2 (192.168.2.1)
   → PC2 (192.168.2.10)
Status: ✅ Should succeed
```

### **Ping Test 2: PC1 → PC3**
```
Path: PC1 (192.168.1.10)
   ↓ uses Gateway 192.168.1.1
   → Router1 (192.168.1.1)
   → Router3 (192.168.3.1)
   → PC3 (192.168.3.10)
Status: ✅ Should succeed
```

### **Ping Test 3: PC1 → PC2 (After Failover)**
```
Path: PC1 (192.168.1.10)
   ↓ uses Gateway 192.168.1.1
   → Router1 (192.168.1.1)
   → Router3 (192.168.3.1)  ← Alternate path
   → Router2 (192.168.2.1)  ← Rerouted
   → PC2 (192.168.2.10)
Status: ✅ Should succeed
```

---

## 🚫 Common Mistakes

### **Mistake #1: Using 192.168.1.1 for All PCs**
```
PC1: IP = 192.168.1.10, Gateway = 192.168.1.1 ✅
PC2: IP = 192.168.2.10, Gateway = 192.168.1.1 ❌ WRONG!
     (PC2 is in subnet 2, gateway is in subnet 1)
PC3: IP = 192.168.3.10, Gateway = 192.168.1.1 ❌ WRONG!
     (PC3 is in subnet 3, gateway is in subnet 1)
```

**Result:** PC2 and PC3 can't reach their gateways ❌

### **Mistake #2: Not Setting Gateway At All**
```
PC1: IP = 192.168.1.10, Gateway = (empty) ❌
```

**Result:** PC can't reach other subnets ❌

### **Mistake #3: Wrong Gateway for Subnet**
```
PC2: IP = 192.168.2.10, Gateway = 192.168.2.2 ❌
     (Should be 192.168.2.1 - the router)
```

**Result:** Gateway doesn't exist in network ❌

---

## ✨ Summary

**In Level 4, the golden rule is:**

> **Each PC's gateway = the IP of its local router in the same subnet**

| PC | Subnet | Gateway |
|----|----|---------|
| PC1 | 192.168.1.x | 192.168.1.1 |
| PC2 | 192.168.2.x | 192.168.2.1 |
| PC3 | 192.168.3.x | 192.168.3.1 |

This allows routers to interconnect different subnets and enable mesh topology failover!
