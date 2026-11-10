using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Handles Ping Test for Task 7
/// Tests network connectivity and changes cable colors based on result
/// Works for both Level 1 and Level 2
/// </summary>
public class PingTest : MonoBehaviour
{
    [SerializeField] private Button pingButton;
    [SerializeField] private TMP_InputField targetIPField;  // NEW: Input field for target IP address
    [SerializeField] private TextMeshProUGUI pingResultText; // NEW: Dedicated result display field
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color failureColor = Color.red;
    [SerializeField] private float testDuration = 2f; // Time to simulate ping test
    [SerializeField] private float typingSpeed = 0.01f; // Delay between each character in typing animation (faster)

    private Level1Manager level1Manager;
    private Level2Manager level2Manager;
    private Level3Manager level3Manager;
    private Level4Manager level4Manager;
    private CableManager cableManager;
    private Coroutine typingCoroutine; // Track current typing animation

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();
        level2Manager = FindAnyObjectByType<Level2Manager>();
        level3Manager = FindAnyObjectByType<Level3Manager>();
        level4Manager = FindAnyObjectByType<Level4Manager>();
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
            ShowPingResult("❌ ERROR\nCableManager not found", Color.red);
            return;
        }

        // Determine which level is ACTIVE (enabled)
        bool level4Active = level4Manager != null && level4Manager.enabled;
        bool level3Active = level3Manager != null && level3Manager.enabled;
        bool level2Active = level2Manager != null && level2Manager.enabled;
        bool level1Active = level1Manager != null && level1Manager.enabled;

        if (level4Active)
        {
            // Level 4 — delegate entirely to PCConfigurationLevel4's ping logic
            PCConfigurationLevel4 pcConfig = FindAnyObjectByType<PCConfigurationLevel4>();
            if (pcConfig != null)
            {
                pcConfig.OnPingButtonClicked();
            }
            else
            {
                Debug.LogError("❌ PingTest: PCConfigurationLevel4 not found!");
                ShowPingResult("❌ ERROR\nPC Configuration panel not found", Color.red);
            }
        }
        else if (level3Active)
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
            // Level 1 - Validate target IP and PC configuration
            string validationError = ValidatePingLevel1();
            if (validationError != "")
            {
                ShowPingResult(validationError, Color.red);
                level1Manager.ShowValidationError(validationError);
                StartCoroutine(SimulatePingFailureLevel1());
            }
            else if (IsNetworkValidLevel1())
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
            ShowPingResult("❌ ERROR\nNo active level found", Color.red);
        }
    }

    /// <summary>
    /// NEW: Validate target IP and PC configuration for Level 1 ping test
    /// </summary>
    private string ValidatePingLevel1()
    {
        Debug.Log("🔍 ValidatePingLevel1: Starting validation...");

        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        if (pcConfig == null)
        {
            Debug.LogError("❌ PCConfiguration not found!");
            return "❌ PC CONFIG ERROR\nConfiguration not found";
        }

        Debug.Log("✓ PCConfiguration found");

        // Check if PC was properly configured
        bool isPCConfigured = pcConfig.IsPCConfigured();
        Debug.Log($"📊 IsPCConfigured: {isPCConfigured}");
        
        if (!isPCConfigured)
        {
            Debug.LogError("❌ PC not configured!");
            return "❌ PC NOT CONFIGURED\nConfigure PC with IP address first\n(Task 6)";
        }

        // Get target IP from input field
        string targetIP = targetIPField != null ? targetIPField.text.Trim() : "";
        Debug.Log($"📝 Target IP from input field: '{targetIP}'");
        
        if (string.IsNullOrEmpty(targetIP))
        {
            Debug.LogError("❌ Target IP is empty!");
            return "❌ TARGET IP EMPTY\nEnter target IP address\n(e.g., 192.168.1.2)";
        }

        // Get saved PC configuration IP
        string configuredIP = pcConfig.GetConfiguredIP();
        Debug.Log($"📝 Configured IP from PCConfiguration: '{configuredIP}'");
        
        if (string.IsNullOrEmpty(configuredIP))
        {
            Debug.LogError("❌ Configured IP is empty!");
            return "❌ PC NOT CONFIGURED\nConfigure PC with IP address first";
        }

        // Validate that target IP matches configured IP
        if (targetIP != configuredIP)
        {
            Debug.LogError($"❌ IP mismatch! Target: '{targetIP}' vs Configured: '{configuredIP}'");
            return $"❌ INCORRECT TARGET IP\nExpected: {configuredIP}\nYou entered: {targetIP}";
        }

        Debug.Log($"✓ Ping validation passed - Target IP: {targetIP}, Configured IP: {configuredIP}");
        return ""; // All validations passed
    }

    /// <summary>
    /// Simplified - Use ValidatePingLevel1 instead for Level 1
    /// </summary>
    private string ValidatePCConfigurationLevel1()
    {
        // This method is now deprecated - use ValidatePingLevel1 instead
        // Kept for compatibility with Level 2/3 logic if needed
        return "";
    }

    /// <summary>
    /// NEW: Display ping result in dedicated text field
    /// </summary>
    private void ShowPingResult(string resultMessage, Color resultColor)
    {
        ShowResult(resultMessage, resultColor);
    }

    public void ShowResult(string resultMessage, Color resultColor)
    {
        if (pingResultText != null)
        {
            if (typingCoroutine != null)
                StopCoroutine(typingCoroutine);

            typingCoroutine = StartCoroutine(TypePingResult(resultMessage, resultColor));
            Debug.Log($"📊 Ping Result: {resultMessage}");
        }
        else
        {
            Debug.LogWarning("⚠️ Ping Result Text field not assigned in inspector!");
        }
    }

    /// <summary>
    /// Coroutine to animate text typing effect on the ping result panel
    /// </summary>
    private IEnumerator TypePingResult(string fullText, Color textColor)
    {
        pingResultText.text = "";
        pingResultText.color = textColor;

        // Type out the message character by character
        foreach (char c in fullText)
        {
            pingResultText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }

        typingCoroutine = null;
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
            ShowPingResult("❌ PING FAILED\nNetwork not properly configured", Color.red);
            StartCoroutine(SimulatePingFailureLevel3());
            yield break;
        }

        // First ping: PC1 to PC3
        Debug.Log("Test 1: PC1 to PC3");
        level3Manager.ShowValidationSuccess("Pinging PC1 to PC3...");
        
        // Generate realistic terminal output for PC1 → PC3
        string pc1ToPC3Output = "C:\\Users\\Admin>ping 192.168.1.4\n";
        pc1ToPC3Output += "Pinging 192.168.1.4 with 32 bytes of data:\n\n";
        pc1ToPC3Output += "Reply from 192.168.1.4: bytes=32 time=4ms TTL=64\n";
        pc1ToPC3Output += "Reply from 192.168.1.4: bytes=32 time=3ms TTL=64\n";
        pc1ToPC3Output += "Reply from 192.168.1.4: bytes=32 time=4ms TTL=64\n";
        pc1ToPC3Output += "Reply from 192.168.1.4: bytes=32 time=4ms TTL=64\n\n";
        pc1ToPC3Output += "Ping statistics for 192.168.1.4:\n";
        pc1ToPC3Output += "    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n";
        pc1ToPC3Output += "Approximate round trip times in milli-seconds:\n";
        pc1ToPC3Output += "    Minimum = 3ms, Maximum = 4ms, Average = 3ms\n";
        
        ShowPingResult(pc1ToPC3Output, Color.yellow);
        yield return new WaitForSeconds(testDuration);

        // Turn PC1-PC3 cables green
        TurnPC1PC3CablesGreen();
        level3Manager.ShowValidationSuccess("PC1 to PC3 Connected!");
        ShowPingResult("✓ PC1 → PC3 Connection Successful\n\n" + pc1ToPC3Output, Color.green);
        yield return new WaitForSeconds(1f);

        // Second ping: PC2 → PC4
        Debug.Log("Test 2: PC2 to PC4");
        level3Manager.ShowValidationSuccess("Pinging PC2 to PC4...");
        
        // Generate realistic terminal output for PC2 → PC4
        string pc2ToPC4Output = "C:\\Users\\Admin>ping 192.168.1.5\n";
        pc2ToPC4Output += "Pinging 192.168.1.5 with 32 bytes of data:\n\n";
        pc2ToPC4Output += "Reply from 192.168.1.5: bytes=32 time=4ms TTL=64\n";
        pc2ToPC4Output += "Reply from 192.168.1.5: bytes=32 time=3ms TTL=64\n";
        pc2ToPC4Output += "Reply from 192.168.1.5: bytes=32 time=4ms TTL=64\n";
        pc2ToPC4Output += "Reply from 192.168.1.5: bytes=32 time=3ms TTL=64\n\n";
        pc2ToPC4Output += "Ping statistics for 192.168.1.5:\n";
        pc2ToPC4Output += "    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n";
        pc2ToPC4Output += "Approximate round trip times in milli-seconds:\n";
        pc2ToPC4Output += "    Minimum = 3ms, Maximum = 4ms, Average = 3ms\n";
        
        ShowPingResult(pc2ToPC4Output, Color.yellow);
        yield return new WaitForSeconds(testDuration);

        // Turn PC2-PC4 cables green
        TurnPC2PC4CablesGreen();
        level3Manager.ShowValidationSuccess("PC2 to PC4 Connected!");
        ShowPingResult("✓ PC2 → PC4 Connection Successful\n\n" + pc2ToPC4Output, Color.green);
        yield return new WaitForSeconds(1f);

        // All tests passed - show final summary
        string finalSummary = "========================================\n";
        finalSummary += "✓ PING TEST COMPLETE\n";
        finalSummary += "========================================\n\n";
        finalSummary += "Test 1: PC1 (192.168.1.2) → PC3 (192.168.1.4)\n";
        finalSummary += "Status: ✓ SUCCESS (4/4 packets received)\n\n";
        finalSummary += "Test 2: PC2 (192.168.1.3) → PC4 (192.168.1.5)\n";
        finalSummary += "Status: ✓ SUCCESS (4/4 packets received)\n\n";
        finalSummary += "Star Topology Network: VERIFIED\n";
        finalSummary += "All devices connected through switch\n";
        
        Debug.Log("All ping tests passed!");
        level3Manager.ShowValidationSuccess("All Connections Verified!\nStar Topology Complete!");
        ShowPingResult(finalSummary, Color.green);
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

                if (conn.lightningFlicker != null)
                    conn.lightningFlicker.SetColor(Color.green);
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

                if (conn.lightningFlicker != null)
                    conn.lightningFlicker.SetColor(Color.green);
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
            Debug.LogWarning("⚠️ Ping validation FAILED - network not properly configured");
            ChangeCableColors(failureColor);
            level2Manager.ShowValidationError("❌ Ping Failed\n\nCheck:\n• Router configured?\n• Cables connected?\n• PCs have unique IPs?");
            ShowPingResult("❌ PING FAILED\nNetwork not properly configured", Color.red);
            yield return new WaitForSeconds(testDuration);
            yield break;  // IMPORTANT: Do NOT call CompleteCurrentTask() here
        }

        // Network is valid - proceed with ping
        Debug.Log("✓ Ping test starting - checking PC1 to PC2 connectivity...");
        level2Manager.ShowValidationSuccess("🔍 Pinging PC1 → PC2...");
        ShowPingResult("🔍 Testing connectivity...", Color.yellow);

        // Wait 4 seconds while ping is "in progress"
        yield return new WaitForSeconds(4f);

        // Success - turn both cables green
        Debug.Log("✓ PC1 Ping SUCCESS - PC2 reachable!");
        ChangeCableColors(successColor);

        // Get actual configured IPs from PCConfigurationLevel2
        PCConfigurationLevel2 pcConfig = FindAnyObjectByType<PCConfigurationLevel2>();
        string pc1IP = pcConfig != null ? pcConfig.GetConfiguredPC1IP() : "192.168.1.2";
        string pc2IP = pcConfig != null ? pcConfig.GetConfiguredPC2IP() : "192.168.1.3";

        // Generate realistic terminal output for Level 2 ping (PC1 → PC2)
        string pingOutput = $"C:\\Users\\Admin>ping {pc2IP}\n";
        pingOutput += $"Pinging {pc2IP} with 32 bytes of data:\n\n";
        pingOutput += $"Reply from {pc2IP}: bytes=32 time=4ms TTL=64\n";
        pingOutput += $"Reply from {pc2IP}: bytes=32 time=3ms TTL=64\n";
        pingOutput += $"Reply from {pc2IP}: bytes=32 time=4ms TTL=64\n";
        pingOutput += $"Reply from {pc2IP}: bytes=32 time=4ms TTL=64\n\n";
        pingOutput += $"Ping statistics for {pc2IP}:\n";
        pingOutput += $"Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n";
        pingOutput += $"Approximate round trip times in milli-seconds:\n";
        pingOutput += $"Minimum = 3ms, Maximum = 4ms, Average = 3ms\n";
        pingOutput += $"C:\\Users\\Admin>";

        // Show completion message with realistic ping output
        level2Manager.ShowValidationSuccess("✓ Ping Successful - Level 2 Complete!");
        ShowPingResult(pingOutput, Color.green);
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

            if (connection.lightningFlicker != null)
            {
                string fromName = connection.fromPort.name.Trim();
                string toName   = connection.toPort.name.Trim();

                if (fromName == portName || toName == portName)
                    connection.lightningFlicker.SetColor(successColor);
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

        // NEW: Check if router is configured with gateway
        if (!level2Manager.IsRouterConfigured())
        {
            Debug.Log("❌ Router not configured with gateway");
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
        ShowPingResult("❌ PING FAILED\nCheck all PC connections", Color.red);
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

        // Get the target IP from input field
        string pingTargetIP = targetIPField != null ? targetIPField.text.Trim() : "192.168.1.2";

        // Generate realistic Windows ping output
        string pingOutput = GenerateRealisticPingOutput(pingTargetIP);

        // Show success message in BOTH places with realistic ping output
        level1Manager.ShowValidationSuccess("✓ Ping Successful - Level 1 Complete!");
        ShowPingResult(pingOutput, successColor);
        yield return new WaitForSeconds(testDuration);

        // Task 7 is the last task - mark level as complete and advance
        if (level1Manager.GetCurrentTask() == Level1Manager.TaskType.TestConnection)
        {
            Debug.Log("✓ Level 1 Complete!");
            // Mark task as completed THEN advance to show completion UI and evaluation button
            level1Manager.AdvanceTaskPublic();
        }
    }

    /// <summary>
    /// Generate a realistic Windows ping output format
    /// </summary>
    private string GenerateRealisticPingOutput(string targetIP)
    {
        string output = $"C:\\Users\\Admin>ping {targetIP}\n";
        output += $"Pinging {targetIP} with 32 bytes of data:\n\n";
        output += $"Reply from {targetIP}: bytes=32 time=4ms TTL=64\n";
        output += $"Reply from {targetIP}: bytes=32 time=3ms TTL=64\n";
        output += $"Reply from {targetIP}: bytes=32 time=4ms TTL=64\n";
        output += $"Reply from {targetIP}: bytes=32 time=4ms TTL=64\n\n";
        output += $"Ping statistics for {targetIP}:\n";
        output += $"Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n";
        output += $"Approximate round trip times in milli-seconds:\n";
        output += $"Minimum = 3ms, Maximum = 4ms, Average = 3ms\n";
        output += $"C:\\Users\\Admin>";
        
        return output;
    }

    private IEnumerator SimulatePingFailureLevel1()
    {
        Debug.Log("❌ Ping test FAILED (Level 1)");

        // Change all cable lines to red
        ChangeCableColors(failureColor);

        // Show failure message in BOTH places
        level1Manager.ShowValidationError("❌ Ping Failed\nCheck cable connections or PC configuration");
        ShowPingResult("❌ PING FAILED\nCheck connections & configuration", Color.red);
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

            // Also update the lightning effect on the prefab cable
            if (connection.lightningFlicker != null)
                connection.lightningFlicker.SetColor(newColor);
        }
    }

    /// <summary>
    /// Change the lightning bolt color on all prefab cables.
    /// Called separately for cases where only the lightning needs updating
    /// (e.g. per-cable coloring in Level 3).
    /// </summary>
    private void ChangeLightningColors(Color newColor)
    {
        var connections = cableManager.GetConnections();
        foreach (var connection in connections)
        {
            if (connection.lightningFlicker != null)
                connection.lightningFlicker.SetColor(newColor);
        }
    }

    /// <summary>
    /// Reset all cable colors back to blue (default state)
    /// Called when resetting the level or starting a new ping test
    /// </summary>
    public void ResetCableColorsToBlue()
    {
        if (cableManager == null) return;

        Color blueColor = new Color(0.1f, 0.35f, 0.85f, 1f); // Default ST_Cable blue
        var connections = cableManager.GetConnections();

        foreach (var connection in connections)
        {
            if (connection.lineRenderer != null)
            {
                Material lineMat = connection.lineRenderer.material;
                lineMat.color = blueColor;
            }

            if (connection.lightningFlicker != null)
                connection.lightningFlicker.SetColor(blueColor);
        }

        Debug.Log("🔵 All cables reset to blue");
    }

    /// <summary>
    /// NEW: Clear ping test UI when undoing the ping task
    /// Clears result text and target IP input field
    /// </summary>
    public void ClearPingTestUI()
    {
        // Clear ping result text
        if (pingResultText != null)
        {
            pingResultText.text = "";
            pingResultText.color = Color.white;
            Debug.Log("✓ Ping result text cleared");
        }

        // Clear target IP input field
        if (targetIPField != null)
        {
            targetIPField.text = "";
            Debug.Log("✓ Target IP field cleared");
        }

        // Stop any ongoing typing animation
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
            Debug.Log("✓ Typing animation stopped");
        }

        Debug.Log("✓ Ping test UI fully cleared");
    }
}
