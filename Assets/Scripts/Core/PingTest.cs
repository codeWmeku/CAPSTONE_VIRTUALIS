using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Handles ping tests for all levels.
/// Result panel shows realistic Windows terminal output — no animation,
/// text is set directly. Cables turn green all at once after the result.
/// </summary>
public class PingTest : MonoBehaviour
{
    [SerializeField] private Button          pingButton;
    [SerializeField] private TMP_InputField  targetIPField;
    [SerializeField] private TextMeshProUGUI pingResultText;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color failureColor = Color.red;
    [SerializeField] private float testDuration = 2f;

    private Level1Manager level1Manager;
    private Level2Manager level2Manager;
    private Level3Manager level3Manager;
    private Level4Manager level4Manager;
    private Level5Manager level5Manager;
    private CableManager  cableManager;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();
        level2Manager = FindAnyObjectByType<Level2Manager>();
        level3Manager = FindAnyObjectByType<Level3Manager>();
        level4Manager = FindAnyObjectByType<Level4Manager>();
        level5Manager = FindAnyObjectByType<Level5Manager>();
        cableManager  = FindAnyObjectByType<CableManager>();

        if (pingButton != null)
            pingButton.onClick.AddListener(OnPingButtonClicked);
        else
            Debug.LogError("PingTest: Ping button not assigned!");
    }

    // ── Entry point ────────────────────────────────────────────────────────

    private void OnPingButtonClicked()
    {
        if (cableManager == null)
        {
            ShowResult("Request timed out.\nRequest timed out.\nRequest timed out.\nRequest timed out.\n\nCableManager not found.", Color.red);
            return;
        }

        bool level5Active = level5Manager != null && level5Manager.enabled;
        bool level4Active = level4Manager != null && level4Manager.enabled;
        bool level3Active = level3Manager != null && level3Manager.enabled;
        bool level2Active = level2Manager != null && level2Manager.enabled;
        bool level1Active = level1Manager != null && level1Manager.enabled;

        if (level5Active)
        {
            PCConfigurationLevel5 pcConfig =
                FindAnyObjectByType<PCConfigurationLevel5>(FindObjectsInactive.Include);
            if (pcConfig == null)
            {
                ShowResult("PING: transmit failed.\nPC Configuration panel not found.", Color.red);
                return;
            }
            if (!pcConfig.AreAllConfigured())
            {
                ShowResult("PING: transmit failed.\nNot all PCs are configured.", Color.red);
                level5Manager.ShowValidationError("All 6 PCs must be configured first");
                return;
            }
            StartCoroutine(PingLevel5(pcConfig));
        }
        else if (level4Active)
        {
            PCConfigurationLevel4 pcConfig =
                FindAnyObjectByType<PCConfigurationLevel4>(FindObjectsInactive.Include);
            if (pcConfig != null)
                pcConfig.OnPingButtonClicked();
            else
                ShowResult("PING: transmit failed.\nPC Configuration panel not found.", Color.red);
        }
        else if (level3Active)
        {
            PCConfigurationLevel3 pcCfg3 =
                FindAnyObjectByType<PCConfigurationLevel3>(FindObjectsInactive.Include);

            string pc1IP = pcCfg3 != null ? pcCfg3.GetConfiguredIP(1) : "192.168.1.2";
            string pc3IP = pcCfg3 != null ? pcCfg3.GetConfiguredIP(3) : "192.168.1.4";

            if (!IsNetworkValidLevel3())
            {
                ShowResult(
                    $"C:\\Users\\Admin>ping {pc3IP}\n\n" +
                    $"Pinging {pc3IP} with 32 bytes of data:\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n\n" +
                    $"Ping statistics for {pc3IP}:\n" +
                    "    Packets: Sent = 4, Received = 0, Lost = 4 (100% loss)\n\n" +
                    "Check all cable connections and PC configurations.",
                    Color.red);
                level3Manager.ShowValidationError("Ping failed\nCheck all connections");
                return;
            }
            StartCoroutine(PingLevel3(pc1IP, pc3IP));
        }
        else if (level2Active)
        {
            if (!IsNetworkValidLevel2())
            {
                PCConfigurationLevel2 pcCfg = FindAnyObjectByType<PCConfigurationLevel2>();
                string target = pcCfg != null ? pcCfg.GetConfiguredPC2IP() : "192.168.1.3";
                ShowResult(
                    $"C:\\Users\\Admin>ping {target}\n\n" +
                    $"Pinging {target} with 32 bytes of data:\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n\n" +
                    $"Ping statistics for {target}:\n" +
                    "    Packets: Sent = 4, Received = 0, Lost = 4 (100% loss)\n\n" +
                    "Check router config, cable connections, and PC IPs.",
                    Color.red);
                level2Manager.ShowValidationError("Ping failed\nCheck router and connections");
                return;
            }
            StartCoroutine(PingLevel2());
        }
        else if (level1Active)
        {
            string err = ValidatePingLevel1();
            if (err != "")
            {
                ShowResult(err, Color.red);
                level1Manager.ShowValidationError(err);
                ChangeCableColors(failureColor);
                return;
            }
            if (!IsNetworkValidLevel1())
            {
                string target = targetIPField != null ? targetIPField.text.Trim() : "192.168.1.2";
                ShowResult(
                    $"C:\\Users\\Admin>ping {target}\n\n" +
                    $"Pinging {target} with 32 bytes of data:\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n" +
                    "Request timed out.\n\n" +
                    $"Ping statistics for {target}:\n" +
                    "    Packets: Sent = 4, Received = 0, Lost = 4 (100% loss)\n\n" +
                    "Check all cable connections and PC configuration.",
                    Color.red);
                ChangeCableColors(failureColor);
                return;
            }
            StartCoroutine(PingLevel1());
        }
        else
        {
            ShowResult("No active level found.", Color.red);
        }
    }

    // ── Level 1 ────────────────────────────────────────────────────────────

    private IEnumerator PingLevel1()
    {
        string target = targetIPField != null ? targetIPField.text.Trim() : "192.168.1.2";

        ShowResult(
            $"C:\\Users\\Admin>ping {target}\n\n" +
            $"Pinging {target} with 32 bytes of data:",
            Color.white);

        yield return new WaitForSeconds(testDuration);

        ChangeCableColors(successColor);

        ShowResult(
            $"C:\\Users\\Admin>ping {target}\n\n" +
            $"Pinging {target} with 32 bytes of data:\n" +
            $"Reply from {target}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {target}: bytes=32 time=3ms TTL=64\n" +
            $"Reply from {target}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {target}: bytes=32 time=3ms TTL=64\n\n" +
            $"Ping statistics for {target}:\n" +
            $"    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            $"Approximate round trip times in milli-seconds:\n" +
            $"    Minimum = 3ms, Maximum = 4ms, Average = 3ms\n\n" +
            $"--- Connection Path ---\n" +
            $"This PC  →  Router  →  {target}\n" +
            $"Physical link verified.",
            Color.green);

        level1Manager.ShowValidationSuccess("Ping successful");

        yield return new WaitForSeconds(1f);

        if (level1Manager.GetCurrentTask() == Level1Manager.TaskType.TestConnection)
            level1Manager.AdvanceTaskPublic();
    }

    // ── Level 2 ────────────────────────────────────────────────────────────

    private IEnumerator PingLevel2()
    {
        PCConfigurationLevel2 pcConfig = FindAnyObjectByType<PCConfigurationLevel2>();
        string pc1IP = pcConfig != null ? pcConfig.GetConfiguredPC1IP() : "192.168.1.2";
        string pc2IP = pcConfig != null ? pcConfig.GetConfiguredPC2IP() : "192.168.1.3";

        // Read what the user actually typed
        string enteredTarget = targetIPField != null ? targetIPField.text.Trim() : "";

        // Validate: target must be one of the configured PC IPs and must NOT be PC1's own IP
        // (PC1 is pinging, so it cannot ping itself)
        bool targetIsPC2 = enteredTarget == pc2IP;
        bool targetIsPC1Self = enteredTarget == pc1IP;

        if (!targetIsPC2)
        {
            string reason = targetIsPC1Self
                ? $"Cannot ping own IP ({pc1IP})\nEnter {pc2IP} to reach PC-02"
                : $"Incorrect target IP: {enteredTarget}\nExpected: {pc2IP} (PC-02)";

            ShowResult(
                $"C:\\Users\\Admin>ping {enteredTarget}\n\n" +
                $"Pinging {enteredTarget} with 32 bytes of data:\n" +
                "Request timed out.\n" +
                "Request timed out.\n" +
                "Request timed out.\n" +
                "Request timed out.\n\n" +
                $"Ping statistics for {enteredTarget}:\n" +
                "    Packets: Sent = 4, Received = 0, Lost = 4 (100% loss)\n\n" +
                reason,
                Color.red);
            level2Manager.ShowValidationError($"Ping failed\n{reason}");
            ChangeCableColors(failureColor);
            yield break;
        }

        // Correct target — simulate successful ping
        ShowResult(
            $"C:\\Users\\Admin>ping {pc2IP}\n\n" +
            $"Pinging {pc2IP} with 32 bytes of data:",
            Color.white);

        yield return new WaitForSeconds(testDuration);

        ChangeCableColors(successColor);

        ShowResult(
            $"C:\\Users\\Admin>ping {pc2IP}\n\n" +
            $"Pinging {pc2IP} with 32 bytes of data:\n" +
            $"Reply from {pc2IP}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {pc2IP}: bytes=32 time=3ms TTL=64\n" +
            $"Reply from {pc2IP}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {pc2IP}: bytes=32 time=3ms TTL=64\n\n" +
            $"Ping statistics for {pc2IP}:\n" +
            $"    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            $"Approximate round trip times in milli-seconds:\n" +
            $"    Minimum = 3ms, Maximum = 4ms, Average = 3ms\n\n" +
            $"--- Connection Path ---\n" +
            $"PC-01 ({pc1IP})  →  Router (192.168.1.1)  →  PC-02 ({pc2IP})\n" +
            $"Star topology link verified.",
            Color.green);

        level2Manager.ShowValidationSuccess("Ping successful");

        yield return new WaitForSeconds(1f);

        level2Manager.CompleteCurrentTask();
    }

    // ── Level 3 ────────────────────────────────────────────────────────────

    private IEnumerator PingLevel3(string pc1IP, string pc3IP)
    {
        // PC1 → PC3 through the managed switch
        ShowResult(
            $"C:\\Users\\Admin>ping {pc3IP}\n\n" +
            $"Pinging {pc3IP} with 32 bytes of data:",
            Color.white);

        level3Manager.ShowValidationSuccess("Testing PC1 → PC3...");
        yield return new WaitForSeconds(testDuration);

        ChangeCableColors(successColor);

        ShowResult(
            $"C:\\Users\\Admin>ping {pc3IP}\n\n" +
            $"Pinging {pc3IP} with 32 bytes of data:\n" +
            $"Reply from {pc3IP}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {pc3IP}: bytes=32 time=3ms TTL=64\n" +
            $"Reply from {pc3IP}: bytes=32 time=4ms TTL=64\n" +
            $"Reply from {pc3IP}: bytes=32 time=3ms TTL=64\n\n" +
            $"Ping statistics for {pc3IP}:\n" +
            "    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            "Approximate round trip times in milli-seconds:\n" +
            "    Minimum = 3ms, Maximum = 4ms, Average = 3ms\n\n" +
            "--- Connection Path ---\n" +
            $"PC-01 ({pc1IP})\n" +
            "  └─ Switch (VLAN 1: 192.168.1.1)\n" +
            $"       └─ PC-03 ({pc3IP})  REACHABLE\n\n" +
            "All 4 stations reachable through the switch.\n" +
            "Star topology: VERIFIED.",
            Color.green);

        level3Manager.ShowValidationSuccess("Star topology verified");

        yield return new WaitForSeconds(1f);

        if (level3Manager.GetCurrentTask() == Level3Manager.TaskType.PingTest)
            level3Manager.CompleteCurrentTask();
    }

    // ── Level 5 ────────────────────────────────────────────────────────────

    private IEnumerator PingLevel5(PCConfigurationLevel5 pcConfig)
    {
        ShowResult(
            "C:\\Users\\Admin>ping 192.168.1.20\n\n" +
            "Pinging 192.168.1.20 with 32 bytes of data:",
            Color.white);

        level5Manager.ShowValidationSuccess("Testing campus connectivity...");

        yield return new WaitForSeconds(testDuration);

        ChangeCableColors(successColor);

        ShowResult(
            "C:\\Users\\Admin>ping 192.168.1.20\n\n" +
            "Pinging 192.168.1.20 with 32 bytes of data:\n" +
            "Reply from 192.168.1.20: bytes=32 time=2ms TTL=128\n" +
            "Reply from 192.168.1.20: bytes=32 time=1ms TTL=128\n" +
            "Reply from 192.168.1.20: bytes=32 time=2ms TTL=128\n" +
            "Reply from 192.168.1.20: bytes=32 time=1ms TTL=128\n\n" +
            "Ping statistics for 192.168.1.20:\n" +
            "    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            "Approximate round trip times in milli-seconds:\n" +
            "    Minimum = 1ms, Maximum = 2ms, Average = 1ms\n\n" +
            "--- Tree Topology Route Traced ---\n" +
            "PC-01 (192.168.1.10)\n" +
            "  └─ Admin Switch  (VLAN 1: 192.168.1.2)\n" +
            "       └─ Main Switch  (VLAN 1: 192.168.1.1)\n" +
            "            └─ Lab Switch  (VLAN 1: 192.168.1.3)\n" +
            "                 └─ PC-03 (192.168.1.20)  REACHABLE\n\n" +
            "All switches reachable via VLAN 1.\n" +
            "Campus tree topology: VERIFIED.",
            Color.green);

        level5Manager.ShowValidationSuccess("Campus connectivity verified");
        pcConfig.SetPingSuccess();

        yield return new WaitForSeconds(0.5f);

        if (level5Manager.GetCurrentTask() == Level5Manager.TaskType.TestConnectivity)
            level5Manager.CompleteCurrentTask();
    }

    // ── Validation ─────────────────────────────────────────────────────────

    private string ValidatePingLevel1()
    {
        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        if (pcConfig == null)
            return "PC configuration not found.\nComplete PC setup before pinging.";

        if (!pcConfig.IsPCConfigured())
            return "PC is not configured.\nAssign an IP address to this PC first.";

        string target = targetIPField != null ? targetIPField.text.Trim() : "";
        if (string.IsNullOrEmpty(target))
            return "No target IP entered.\nEnter the destination IP address.";

        string configured = pcConfig.GetConfiguredIP();
        if (target != configured)
            return $"Wrong target IP.\nEntered: {target}\nExpected: {configured}";

        return "";
    }

    private bool IsNetworkValidLevel2()
    {
        if (level2Manager == null) return false;
        if (level2Manager.GetRouterDevice() == null)  return false;
        if (level2Manager.GetPC1Device() == null)     return false;
        if (level2Manager.GetPC2Device() == null)     return false;
        if (!level2Manager.IsRouterConfigured())      return false;
        if (!cableManager.IsPC1ToRouterConnected())   return false;
        if (!cableManager.IsPC2ToRouterConnected())   return false;
        if (!level2Manager.IsBothPCsConfigured())     return false;
        return true;
    }

    private bool IsNetworkValidLevel3()
    {
        if (level3Manager == null) return false;
        if (level3Manager.GetSwitchDevice() == null) return false;
        if (level3Manager.GetPC1Device() == null || level3Manager.GetPC2Device() == null ||
            level3Manager.GetPC3Device() == null || level3Manager.GetPC4Device() == null)
            return false;
        if (!cableManager.IsSwitchToPC1Connected() || !cableManager.IsSwitchToPC2Connected() ||
            !cableManager.IsSwitchToPC3Connected() || !cableManager.IsSwitchToPC4Connected())
            return false;
        if (!level3Manager.AreAllPCsConfigured()) return false;
        return true;
    }

    private bool IsNetworkValidLevel1()
    {
        if (level1Manager == null) return false;
        if (level1Manager.GetWiFiDevice() == null)   return false;
        if (level1Manager.GetRouterDevice() == null) return false;
        if (level1Manager.GetPCDevice() == null)     return false;
        if (!cableManager.IsWiFiToRouterConnected()) return false;
        if (!cableManager.IsRouterToPCConnected())   return false;
        if (!level1Manager.IsPCConfigured())         return false;
        return true;
    }

    // ── Utilities ──────────────────────────────────────────────────────────

    /// <summary>
    /// Set result panel text directly — no animation.
    /// Called by this script and by PCConfigurationLevel4/5 for their own ping outputs.
    /// </summary>
    public void ShowResult(string message, Color color)
    {
        if (pingResultText == null)
        {
            Debug.LogWarning("PingTest: pingResultText not assigned!");
            return;
        }
        pingResultText.text  = message;
        pingResultText.color = color;
    }

    /// <summary>
    /// Returns whatever the user typed into the target IP field.
    /// </summary>
    public string GetTargetIP()
    {
        return targetIPField != null ? targetIPField.text.Trim() : "";
    }

    private void ChangeCableColors(Color color)
    {
        if (cableManager == null) return;
        var connections = cableManager.GetConnections();
        foreach (var conn in connections)
        {
            if (conn.lineRenderer != null)
                conn.lineRenderer.material.color = color;
            if (conn.lightningFlicker != null)
                conn.lightningFlicker.SetColor(color);
        }
    }

    public void ResetCableColorsToBlue()
    {
        Color blue = new Color(0.1f, 0.35f, 0.85f, 1f);
        ChangeCableColors(blue);
    }

    public void ClearPingTestUI()
    {
        if (pingResultText != null)
        {
            pingResultText.text  = "";
            pingResultText.color = Color.white;
        }
        if (targetIPField != null)
            targetIPField.text = "";
    }
}
