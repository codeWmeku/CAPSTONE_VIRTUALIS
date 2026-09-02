using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles Ping Test for Task 7
/// Tests network connectivity and changes cable colors based on result
/// Works for both Level 1 and Level 2
/// </summary>
public class PingTest : MonoBehaviour
{
    [SerializeField] private Button pingButton;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color failureColor = Color.red;
    [SerializeField] private float testDuration = 2f; // Time to simulate ping test

    private Level1Manager level1Manager;
    private Level2Manager level2Manager;
    private Level3Manager level3Manager;
    private CableManager cableManager;
    
    // Level 3 specific: Track which ping tests have passed
    private bool level3_PC1PC3Pinged = false;
    private bool level3_PC2PC4Pinged = false;

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();
        level2Manager = FindAnyObjectByType<Level2Manager>();
        level3Manager = FindAnyObjectByType<Level3Manager>();
        cableManager = FindAnyObjectByType<CableManager>();

        if (pingButton != null)
        {
            pingButton.onClick.AddListener(OnPingButtonClicked);
            Debug.Log("✓ PingTest: Ping button listener added");
        }
        else
            Debug.LogError("❌ PingTest: Ping button not assigned!");
    }

    private void OnPingButtonClicked()
    {
        Debug.Log("🔍 Ping test started...");

        if (cableManager == null)
        {
            Debug.LogError("❌ PingTest: CableManager not found!");
            return;
        }

        // Determine which level is ACTIVE (enabled)
        bool level3Active = level3Manager != null && level3Manager.enabled;
        bool level2Active = level2Manager != null && level2Manager.enabled;
        bool level1Active = level1Manager != null && level1Manager.enabled;

        if (level3Active)
        {
            // Level 3 - Sequential ping tests (PC1→PC3, then PC2→PC4)
            StartCoroutine(PingLevel3PCs());
        }
        else if (level2Active)
        {
            // Level 2 - Ping both PCs individually
            StartCoroutine(PingLevel2PCs());
        }
        else if (level1Active)
        {
            // Level 1
            if (IsNetworkValidLevel1())
            {
                StartCoroutine(SimulatePingSuccessLevel1());
            }
            else
            {
                StartCoroutine(SimulatePingFailureLevel1());
            }
        }
        else
        {
            Debug.LogError("❌ No active level manager found!");
        }
    }

    /// <summary>
    /// Level 3: Sequential ping tests - PC1→PC3, then PC2→PC4
    /// Each successful ping turns the respective cables green
    /// </summary>
    private IEnumerator PingLevel3PCs()
    {
        Debug.Log("🔍 Level 3 Ping: Testing PC1 → PC3 connectivity...");

        // Validate Level 3 network configuration
        if (!IsNetworkValidLevel3())
        {
            Debug.Log("❌ Network not properly configured for ping");
            StartCoroutine(SimulatePingFailureLevel3());
            yield break;
        }

        // First ping: PC1 → PC3
        Debug.Log("▶ Test 1: PC1 → PC3");
        level3Manager.ShowValidationSuccess("🔄 Pinging PC1 → PC3...");
        yield return new WaitForSeconds(testDuration);

        // Turn PC1-PC3 cables green
        TurnPC1PC3CablesGreen();
        level3Manager.ShowValidationSuccess("✓ PC1 → PC3 Connected!");
        level3_PC1PC3Pinged = true;

        yield return new WaitForSeconds(1f);

        // Second ping: PC2 → PC4
        Debug.Log("▶ Test 2: PC2 → PC4");
        level3Manager.ShowValidationSuccess("🔄 Pinging PC2 → PC4...");
        yield return new WaitForSeconds(testDuration);

        // Turn PC2-PC4 cables green
        TurnPC2PC4CablesGreen();
        level3Manager.ShowValidationSuccess("✓ PC2 → PC4 Connected!");
        level3_PC2PC4Pinged = true;

        yield return new WaitForSeconds(1f);

        // All tests passed
        Debug.Log("✓ All ping tests passed!");
        level3Manager.ShowValidationSuccess("✓ All Connections Verified!\n✓ Star Topology Complete!");

        yield return new WaitForSeconds(1f);

        // Mark level as complete
        if (level3Manager.GetCurrentTask() == Level3Manager.TaskType.PingTest)
        {
            Debug.Log("✓ Level 3 Complete!");
            level3Manager.CompleteCurrentTask();
        }
    }

    /// <summary>
    /// Turn PC1 and PC3 cable lines green
    /// </summary>
    private void TurnPC1PC3CablesGreen()
    {
        if (cableManager == null) return;

        var connections = cableManager.GetConnections();
        foreach (var conn in connections)
        {
            string fromPort = conn.fromPort.name.Trim();
            string toPort = conn.toPort.name.Trim();

            // PC1 connections: LanPort1 ↔ PC1_Port_In1
            bool isPC1Connection = (fromPort == "LanPort1" && toPort == "PC_Port_In1") ||
                                  (fromPort == "PC_Port_In1" && toPort == "LanPort1");

            // PC3 connections: LanPort3 ↔ PC3_Port_In1
            bool isPC3Connection = (fromPort == "LanPort3" && toPort == "PC_Port_In1") ||
                                  (fromPort == "PC_Port_In1" && toPort == "LanPort3");

            if (isPC1Connection || isPC3Connection)
            {
                if (conn.lineRenderer != null)
                {
                    conn.lineRenderer.material.color = Color.green;
                    Debug.Log($"🟢 {fromPort} → {toPort} turned GREEN");
                }
            }
        }
    }

    /// <summary>
    /// Turn PC2 and PC4 cable lines green
    /// </summary>
    private void TurnPC2PC4CablesGreen()
    {
        if (cableManager == null) return;

        var connections = cableManager.GetConnections();
        foreach (var conn in connections)
        {
            string fromPort = conn.fromPort.name.Trim();
            string toPort = conn.toPort.name.Trim();

            // PC2 connections: LanPort2 ↔ PC2_Port_In1
            bool isPC2Connection = (fromPort == "LanPort2" && toPort == "PC_Port_In1") ||
                                  (fromPort == "PC_Port_In1" && toPort == "LanPort2");

            // PC4 connections: LanPort4 ↔ PC4_Port_In1
            bool isPC4Connection = (fromPort == "LanPort4" && toPort == "PC_Port_In1") ||
                                  (fromPort == "PC_Port_In1" && toPort == "LanPort4");

            if (isPC2Connection || isPC4Connection)
            {
                if (conn.lineRenderer != null)
                {
                    conn.lineRenderer.material.color = Color.green;
                    Debug.Log($"🟢 {fromPort} → {toPort} turned GREEN");
                }
            }
        }
    }

    /// <summary>
    /// Level 2: Ping PC1 to test connectivity to PC2
    /// Uses same logic as Level 1 but for Level 2 devices
    /// </summary>
    private IEnumerator PingLevel2PCs()
    {
        Debug.Log("🔍 Level 2 Ping: Testing PC1 → PC2 connectivity...");

        // Validate Level 2 network configuration
        if (!IsNetworkValidLevel2())
        {
            // Validation failed - show error and turn cables red
            ChangeCableColors(failureColor);
            level2Manager.ShowValidationError("❌ Ping Failed\nCheck cable connections or PC configuration");
            yield return new WaitForSeconds(testDuration);
            yield break;
        }

        // Network is valid - proceed with ping
        Debug.Log("✓ Ping test starting - checking PC1 to PC2 connectivity...");
        level2Manager.ShowValidationSuccess("🔍 Pinging PC1 → PC2...");

        // Wait 4 seconds while ping is "in progress"
        yield return new WaitForSeconds(4f);

        // Success - turn both cables green
        Debug.Log("✓ PC1 Ping SUCCESS - PC2 reachable!");
        ChangeCableColors(successColor);
        
        // Show completion message
        level2Manager.ShowValidationSuccess("✓ Ping Successful - Level 2 Complete!");

        yield return new WaitForSeconds(testDuration);

        // Mark level as complete in task flow and show evaluation button
        Debug.Log("✓ Ping test complete! Advancing Task Flow...");
        level2Manager.CompleteCurrentTask();
    }

    /// <summary>
    /// Turn specific cable green by port name
    /// </summary>
    private void TurnCableGreen(string portName)
    {
        var connections = cableManager.GetConnections();

        foreach (var connection in connections)
        {
            if (connection.lineRenderer != null)
            {
                // Match exact port name
                string fromName = connection.fromPort.name.Trim();
                string toName = connection.toPort.name.Trim();
                
                if (fromName == portName || toName == portName)
                {
                    Material lineMat = connection.lineRenderer.material;
                    lineMat.color = successColor;
                    Debug.Log($"🔌 Cable for {portName} turned green");
                }
            }
        }
    }

    /// <summary>
    /// Check if Level 2 network configuration is complete and valid
    /// </summary>
    private bool IsNetworkValidLevel2()
    {
        if (level2Manager == null)
            return false;

        // Check if all devices are placed
        if (level2Manager.GetRouterDevice() == null)
        {
            Debug.Log("❌ Router not placed");
            return false;
        }

        if (level2Manager.GetPC1Device() == null)
        {
            Debug.Log("❌ PC1 not placed");
            return false;
        }

        if (level2Manager.GetPC2Device() == null)
        {
            Debug.Log("❌ PC2 not placed");
            return false;
        }

        // Check both PC cables are connected
        bool pc1ToRouterConnected = cableManager.IsPC1ToRouterConnected();
        bool pc2ToRouterConnected = cableManager.IsPC2ToRouterConnected();

        if (!pc1ToRouterConnected)
        {
            Debug.Log("❌ PC1 to Router cable not connected");
            return false;
        }

        if (!pc2ToRouterConnected)
        {
            Debug.Log("❌ PC2 to Router cable not connected");
            return false;
        }

        // Check if both PCs are configured
        if (!level2Manager.IsBothPCsConfigured())
        {
            Debug.Log("❌ PCs not configured with IP addresses");
            return false;
        }

        Debug.Log("✓ Level 2 network configuration valid!");
        return true;
    }

    /// <summary>
    /// Check if Level 3 network configuration is complete and valid
    /// Star Topology: Switch connected to Router, 4 PCs connected to Switch
    /// </summary>
    private bool IsNetworkValidLevel3()
    {
        if (level3Manager == null)
            return false;

        // Check if all devices are placed
        if (level3Manager.GetSwitchDevice() == null)
        {
            Debug.Log("❌ Switch not placed");
            return false;
        }

        if (level3Manager.GetPC1Device() == null || level3Manager.GetPC2Device() == null ||
            level3Manager.GetPC3Device() == null || level3Manager.GetPC4Device() == null)
        {
            Debug.Log("❌ Not all PCs placed");
            return false;
        }

        // Check all 4 PCs are connected to switch
        bool pc1Connected = cableManager.IsSwitchToPC1Connected();
        bool pc2Connected = cableManager.IsSwitchToPC2Connected();
        bool pc3Connected = cableManager.IsSwitchToPC3Connected();
        bool pc4Connected = cableManager.IsSwitchToPC4Connected();

        if (!pc1Connected || !pc2Connected || !pc3Connected || !pc4Connected)
        {
            Debug.Log("❌ Not all PCs connected to Switch");
            return false;
        }

        // Check if all PCs are configured
        if (!level3Manager.AreAllPCsConfigured())
        {
            Debug.Log("❌ PCs not configured with IP addresses");
            return false;
        }

        Debug.Log("✓ Level 3 network configuration valid!");
        return true;
    }
    private IEnumerator SimulatePingFailureLevel3()
    {
        Debug.Log("❌ Ping test FAILED (Level 3)");

        // Show failure message
        level3Manager.ShowValidationError("❌ Ping Failed\nCheck all 4 PC connections and configurations");

        yield return new WaitForSeconds(testDuration);

        // Don't auto-advance - user needs to fix
    }

    /// <summary>
    /// Check if Level 1 network configuration is complete
    /// </summary>
    private bool IsNetworkValidLevel1()
    {
        if (level1Manager == null)
            return false;

        // Check if all devices are placed
        if (level1Manager.GetWiFiDevice() == null)
        {
            Debug.Log("❌ WiFi not placed");
            return false;
        }

        if (level1Manager.GetRouterDevice() == null)
        {
            Debug.Log("❌ Router not placed");
            return false;
        }

        if (level1Manager.GetPCDevice() == null)
        {
            Debug.Log("❌ PC not placed");
            return false;
        }

        // Check if both cables are connected
        bool wifiToRouterConnected = cableManager.IsWiFiToRouterConnected();
        bool routerToPCConnected = cableManager.IsRouterToPCConnected();

        if (!wifiToRouterConnected)
        {
            Debug.Log("❌ WiFi to Router cable not connected");
            return false;
        }

        if (!routerToPCConnected)
        {
            Debug.Log("❌ Router to PC cable not connected");
            return false;
        }

        // CHECK PC CONFIGURATION - NEW VALIDATION
        if (!level1Manager.IsPCConfigured())
        {
            Debug.Log("❌ PC not configured with IP address");
            return false;
        }

        Debug.Log("✓ Level 1 network configuration valid!");
        return true;
    }

    private IEnumerator SimulatePingSuccessLevel2()
    {
        Debug.Log("✓ Ping test SUCCESS (Level 2)");

        // Change all cable lines to green
        ChangeCableColors(successColor);

        // Show success message
        level2Manager.ShowValidationSuccess("✓ Ping Successful - Network Complete!");

        yield return new WaitForSeconds(testDuration);

        // Mark level as complete and show evaluation button (same as Level 1)
        if (level2Manager.GetCurrentTask() == Level2Manager.TaskType.PingTest)
        {
            Debug.Log("✓ Level 2 Complete!");
            // Mark task as completed THEN advance to show completion UI and evaluation button
            level2Manager.CompleteCurrentTask();
        }
    }

    private IEnumerator SimulatePingFailureLevel2()
    {
        Debug.Log("❌ Ping test FAILED (Level 2)");

        // Change all cable lines to red
        ChangeCableColors(failureColor);

        // Show failure message
        level2Manager.ShowValidationError("❌ Ping Failed\nCheck cable connections or PC configuration");

        yield return new WaitForSeconds(testDuration);

        // Don't auto-advance - user needs to fix
    }

    private IEnumerator SimulatePingSuccessLevel1()
    {
        Debug.Log("✓ Ping test SUCCESS (Level 1)");

        // Change all cable lines to green
        ChangeCableColors(successColor);

        // Show success message
        level1Manager.ShowValidationSuccess("✓ Ping Successful - Level 1 Complete!");

        yield return new WaitForSeconds(testDuration);

        // Task 7 is the last task - mark level as complete and advance
        if (level1Manager.GetCurrentTask() == Level1Manager.TaskType.TestConnection)
        {
            Debug.Log("✓ Level 1 Complete!");
            // Mark task as completed THEN advance to show completion UI and evaluation button
            level1Manager.AdvanceTaskPublic();
        }
    }

    private IEnumerator SimulatePingFailureLevel1()
    {
        Debug.Log("❌ Ping test FAILED (Level 1)");

        // Change all cable lines to red
        ChangeCableColors(failureColor);

        // Show failure message
        level1Manager.ShowValidationError("❌ Ping Failed\nCheck cable connections or PC configuration");

        yield return new WaitForSeconds(testDuration);

        // Don't auto-advance - user needs to fix
    }

    /// <summary>
    /// Change all cable line renderer colors
    /// </summary>
    private void ChangeCableColors(Color newColor)
    {
        var connections = cableManager.GetConnections();

        foreach (var connection in connections)
        {
            if (connection.lineRenderer != null)
            {
                // Update line material color
                Material lineMat = connection.lineRenderer.material;
                lineMat.color = newColor;
                Debug.Log($"🔌 Cable color changed to {newColor.ToString()}");
            }
        }
    }
}
