# VIRTUALIS - Game Manual & Guide

## 📱 What is VIRTUALIS?

VIRTUALIS is an **AR-based networking educational game** where you learn real networking concepts by building and configuring networks in augmented reality. Place devices, connect cables, configure IP addresses, and test connectivity!

---

## ✅ Current Game Status

### **Features Implemented:**
- ✅ 5 Complete Levels with progressive difficulty
- ✅ AR device placement (WiFi, Routers, Switches, PCs)
- ✅ Cable management (Straight-Through & Crossover cables)
- ✅ IP address configuration system
- ✅ Network connectivity testing (Ping simulation)
- ✅ Progress tracking and persistence
- ✅ Device identification system
- ✅ Level unlocking progression
- ✅ Professional networking naming conventions
- ✅ Auto-save database system

### **What's Working:**
- ✅ **Database Persistence** - Progress saves and loads correctly
- ✅ **Level Progression** - Complete one level to unlock the next
- ✅ **Device Placement** - AR placement in real-world space
- ✅ **Cable Connections** - Draw cables between device ports
- ✅ **IP Configuration** - Configure realistic network IPs
- ✅ **Connectivity Testing** - Animated ping tests
- ✅ **Checklist UI** - Auto-scrolling task checklist
- ✅ **Error Validation** - Invalid inputs show helpful error messages
- ✅ **Mobile Ready** - Optimized for Android devices

---

## 🎮 How to Play

### **Basic Gameplay Loop:**

1. **Select a Level** → Choose from Level 1-5
2. **Read Task Instructions** → Follow the on-screen instructions
3. **Place Devices** → Tap the device button, then tap on ground to place
4. **Connect Cables** → Select cable type, drag from source port to destination port
5. **Configure IPs** → Enter IP addresses for each device
6. **Test Connectivity** → Click Ping button to verify network works
7. **Complete Level** → Evaluation button appears when done
8. **Progress Saved** → Your progress automatically saves

---

## 📚 Level Breakdown

### **Level 1: WiFi Basics**
**What You'll Learn:**
- Basic WiFi device placement
- Simple router connection
- Single PC network configuration

**Tasks:**
1. Place WiFi device
2. Place Router
3. Place PC
4. Connect PC to Router
5. Configure IP address
6. Run connectivity test

**Network:** Simple WiFi network with 1 PC

**Time:** ~5-10 minutes

---

### **Level 2: Router Networking**
**What You'll Learn:**
- Router with multiple connections
- Managing multiple PCs
- Basic LAN (Local Area Network)

**Tasks:**
1. Place Router
2. Place PC 1
3. Place PC 2
4. Connect PC1 to Router (Fa0/0)
5. Connect PC2 to Router (Fa0/1)
6. Configure all IPs
7. Test PC1 → PC2 connectivity

**Network:** 1 Router with 2 PCs

**Time:** ~10-15 minutes

---

### **Level 3: Switch Networking**
**What You'll Learn:**
- Managed switches
- Multiple device connections
- Star topology

**Tasks:**
1. Place Switch (gateway: 192.168.1.1)
2. Place 4 PCs
3. Connect all PCs to Switch (ST cables)
4. Configure IPs (192.168.1.2-1.5)
5. Test all connectivity paths

**Network:** 1 Switch with 4 PCs (Star topology)

**Time:** ~15-20 minutes

---

### **Level 4: Router Mesh**
**What You'll Learn:**
- Multiple routers working together
- Multiple subnets
- Router-to-router connections (Crossover cables)

**Tasks:**
1. Place 3 Routers
2. Place 3 PCs (one per subnet)
3. Connect Router-to-Router (CO cables on G0/0 ports)
4. Connect PCs to Routers (ST cables)
5. Configure 3 separate subnets:
   - Subnet 1: 192.168.1.x
   - Subnet 2: 192.168.2.x
   - Subnet 3: 192.168.3.x
6. Test cross-subnet connectivity

**Network:** 3-Router mesh with 3 PCs (Advanced topology)

**Time:** ~20-30 minutes

---

### **Level 5: Switch Tree**
**What You'll Learn:**
- Complex switch hierarchies
- Tree topology
- Large-scale network design

**Tasks:**
1. Place Main Switch (gateway)
2. Place 3 Secondary Switches (Admin, Lab, Library)
3. Place 6 PCs across switches
4. Connect Switches to Main (CO cables)
5. Connect PCs to Switches (ST cables)
6. Configure all IPs (192.168.1.1-1.6)
7. Test multi-hop connectivity

**Network:** Tree topology with 4 Switches and 6 PCs

**Time:** ~25-35 minutes

---

## 🔧 Controls & Interactions

### **Mobile (Android):**
- **Tap Device Button** → Activate placement mode
- **Tap Ground** → Place device at location
- **Select Cable Type** → Choose ST or CO cable
- **Drag Cable** → From source port to destination port
- **Tap Configure** → Open IP configuration panel
- **Tap Ping** → Start connectivity test
- **Scroll Checklist** → View task progress

### **Laptop (Unity):**
- **Click Device Button** → Activate placement mode
- **Click Ground** → Place device
- **Select Cable Type** → Choose cable
- **Drag Cable** → Create connection
- **All other interactions same as mobile**

---

## 📋 Professional Naming Reference

### **Device Ports:**

**Router Ports:**
- `Fa0/0` - FastEthernet port (100 Mbps) for first connection
- `Fa0/1` - FastEthernet port (100 Mbps) for second connection
- `G0/0` - GigabitEthernet (1 Gbps) for router uplinks

**PC Ports:**
- `NIC Fa0/1` - Network Interface Card (100 Mbps)

**Switch Ports:**
- `LanPort1, LanPort2, etc.` - Access ports for device connections
- `Fa0/1` - FastEthernet uplink port

### **Cable Types:**

**Straight-Through (ST):**
- Used for: PC ↔ Router, PC ↔ Switch, Router ↔ Switch
- When: Connecting different device types

**Crossover (CO):**
- Used for: Router ↔ Router, Switch ↔ Switch, PC ↔ PC
- When: Connecting same device types

---

## 💾 Data Persistence

### **What Gets Saved:**
- ✅ Current level
- ✅ Current task progress
- ✅ Completed tasks checklist
- ✅ IP configurations
- ✅ Device positions
- ✅ Progress percentage
- ✅ Device identification ID

### **When Does It Save:**
- ✅ Every time you complete a task
- ✅ Every time you configure an IP
- ✅ Every time you advance to next task
- ✅ When you close the game

### **Data Recovery:**
- If the app crashes → Data already saved, resume from last point
- If you close the game → Next time you open, same progress
- If you reinstall → Data may persist (platform dependent)

---

## ⚙️ IP Address Reference

### **Level 1:**
- PC: 192.168.0.2

### **Level 2:**
- Router: 192.168.1.1
- PC1: 192.168.1.2 (Gateway: 192.168.1.1)
- PC2: 192.168.1.3 (Gateway: 192.168.1.1)

### **Level 3:**
- Switch Gateway: 192.168.1.1
- PC1: 192.168.1.2
- PC2: 192.168.1.3
- PC3: 192.168.1.4
- PC4: 192.168.1.5

### **Level 4 (3 Separate Subnets):**
- **Subnet 1:** Router1 (192.168.1.1), PC1 (192.168.1.2)
- **Subnet 2:** Router2 (192.168.2.1), PC2 (192.168.2.2)
- **Subnet 3:** Router3 (192.168.3.1), PC3 (192.168.3.2)

### **Level 5:**
- Main Switch Gateway: 192.168.1.1
- PC1: 192.168.1.1
- PC2: 192.168.1.2
- PC3: 192.168.1.3
- PC4: 192.168.1.4
- PC5: 192.168.1.5
- PC6: 192.168.1.6

---

## 🐛 Troubleshooting

### **Problem: Game resets to Level 1 when I reopen**
**Solution:** This was a bug, now fixed. Game should load your last progress.

### **Problem: Can't connect cable**
**Solution:** Make sure:
- Correct cable type selected (ST vs CO)
- Both ports are visible/active
- Dragging from source to destination port correctly

### **Problem: IP configuration rejected**
**Solution:** Check:
- IP is in correct range (see reference above)
- No duplicate IPs
- Format is correct (xxx.xxx.xxx.xxx)

### **Problem: Ping test shows failed**
**Solution:** Verify:
- All devices connected with cables
- All IPs configured correctly
- Gateway is set properly on PCs

### **Problem: Device won't place in AR**
**Solution:**
- Make sure AR is initialized (give camera permission)
- Tap on flat surface for best placement
- Try tapping elsewhere on ground

---

## 📊 Progress Tracking

### **How to Know If You're Making Progress:**

**Visual Indicators:**
- ✅ Checklist shows completed tasks with checkmark
- ✅ Progress percentage increases
- ✅ Devices turn green when successfully placed
- ✅ Cables turn green when properly connected
- ✅ Success messages appear

**Level Completion:**
- All tasks in checklist marked complete ✓
- Evaluation button appears
- Next level unlocks automatically

---

## 🚀 Progression Path

```
Level 1: WiFi Basics
    ↓ (Complete to unlock)
Level 2: Router Networking
    ↓ (Complete to unlock)
Level 3: Switch Networking
    ↓ (Complete to unlock)
Level 4: Router Mesh
    ↓ (Complete to unlock)
Level 5: Switch Tree
    ↓ (Complete to unlock)
🏆 GAME COMPLETE!
```

---

## 💡 Tips & Best Practices

1. **Read Instructions Carefully** - Each task has specific requirements
2. **Place Devices Strategically** - Leave room for cable connections
3. **Use Correct Cable Types** - ST vs CO matters for validation
4. **Check Port Names** - Make sure you're using correct ports
5. **Configure All IPs** - All devices need valid IPs
6. **Test Connectivity** - Always run ping test before submitting
7. **Watch the Checklist** - It auto-updates as you progress
8. **Take Your Time** - No time limit, perfect for learning

---

## 📱 Mobile vs Laptop

### **Same Everywhere:**
- ✅ Same game mechanics
- ✅ Same levels and tasks
- ✅ Same database system
- ✅ Same progression rules

### **Different:**
- **Laptop:** Uses Unity Editor (development environment)
- **Mobile:** Uses compiled APK (optimized for Android)
- **Mobile:** Touch-based controls instead of mouse/keyboard
- **Mobile:** Full-screen AR experience

---

## 🎯 Learning Outcomes

After completing all levels, you'll understand:

1. **Network Basics** - Devices, cables, connections
2. **IP Addressing** - Subnets, gateways, ranges
3. **Network Topologies** - Star, mesh, tree structures
4. **Device Roles** - Routers vs Switches vs PCs
5. **Cable Types** - When to use ST vs CO
6. **Connectivity** - How data flows through networks
7. **Configuration** - Practical network setup

---

## 📞 Support

### **If Game Doesn't Work:**
1. Check Unity Console for error messages
2. Verify database file exists: `GameSession.json`
3. Try restarting the game
4. Check device has AR capability
5. Ensure camera permissions granted

---

## 📝 Quick Start Checklist

- [ ] Download and install VIRTUALIS
- [ ] Grant camera permissions (for AR)
- [ ] Open Level 1
- [ ] Read task instructions
- [ ] Place first device
- [ ] Complete first task
- [ ] Check progress saves correctly
- [ ] Continue with remaining tasks
- [ ] Progress to Level 2
- [ ] Repeat for Levels 3-5

---

**Enjoy learning networking with VIRTUALIS!** 🎮✨
