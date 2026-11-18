using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// PC Configuration for Level 4 — Task 14 (ConfigureIPs)
/// Configures PC-01, PC-02, PC-03 with static IPs and default gateways.
/// Follows the exact same pattern as PCConfigurationLevel3.
/// </summary>
public class PCConfigurationLevel4 : MonoBehaviour
{
    // ── Inspector references ───────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI pcHeaderText;
    [SerializeField] private TMP_InputField  hostNameField;
    [SerializeField] private TMP_InputField  ipAddressField;
    [SerializeField] private TMP_InputField  gatewayField;
    [SerializeField] private TextMeshProUGUI gatewayDisplayText;
    [SerializeField] private GameObject      gatewayFieldContainer;
    [SerializeField] private Button          saveButton;

    // ── Constants ──────────────────────────────────────────────────────────
    private const string PC1_HOSTNAME = "CCSE-PC-01";
    private const string PC2_HOSTNAME = "CCSE-PC-02";
    private const string PC3_HOSTNAME = "CCSE-PC-03";

    private const string PC1_IP      = "192.168.1.10";
    private const string PC2_IP      = "192.168.2.10";
    private const string PC3_IP      = "192.168.3.10";

    private const string PC1_GATEWAY = "192.168.1.1";
    private const string PC2_GATEWAY = "192.168.2.1";
    private const string PC3_GATEWAY = "192.168.3.1";

    private const float SUCCESS_DURATION = 1.5f;

    // ── State ──────────────────────────────────────────────────────────────
    private Level4Manager level4Manager;
    private CableManager  cableManager;

    private int  currentPCIndex    = 1;   // 1, 2, or 3
    private bool pc1Configured     = false;
    private bool pc2Configured     = false;
    private bool pc3Configured     = false;
    private string pc1IPInput      = "";
    private string pc2IPInput      = "";
    private string pc3IPInput      = "";
    private bool isSavingInProgress = false;

    // Failover cable tracking
    private bool hasDisabledR1toR2 = false;
    private CableManager.CableConnection disabledR1toR2Cable;

    // PingTest component on same GameObject — used to display result panel
    private PingTest pingTest;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        level4Manager = FindAnyObjectByType<Level4Manager>();
        cableManager  = FindAnyObjectByType<CableManager>();

        if (level4Manager == null)
            Debug.LogError("PCConfigurationLevel4: Level4Manager not found!");
        if (cableManager == null)
            Debug.LogWarning("PCConfigurationLevel4: CableManager not found!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("PCConfigurationLevel4: Save button not assigned!");

        if (pcHeaderText   == null) Debug.LogError("PCConfigurationLevel4: pcHeaderText not assigned!");
        if (hostNameField  == null) Debug.LogError("PCConfigurationLevel4: hostNameField not assigned!");
        if (ipAddressField == null) Debug.LogError("PCConfigurationLevel4: ipAddressField not assigned!");
        if (gatewayDisplayText == null) Debug.LogWarning("PCConfigurationLevel4: gatewayDisplayText (placeholder) not assigned!");

        // PingTest is a sibling component on this same GameObject
        pingTest = GetComponent<PingTest>();
        if (pingTest == null)
            Debug.LogWarning("PCConfigurationLevel4: PingTest component not found on this GameObject!");
    }

    private void OnEnable()
    {
        // Runs after Start() — safe to write to TMP fields here.
        // Also fires on every subsequent activation after the first.
        UpdatePCHeader();
        UpdateInputFields();
        Debug.Log($"PCConfigurationLevel4.OnEnable — populated for PC-{currentPCIndex:D2}");
    }

    private void Update()
    {
        // Handle SimulateFailure task — highlight R1↔R2 cable in red once
        if (level4Manager != null &&
            level4Manager.GetCurrentTask() == Level4Manager.TaskType.SimulateFailure)
        {
            if (!hasDisabledR1toR2)
            {
                AutoDisableR1toR2Connection();
                hasDisabledR1toR2 = true;
            }
        }
        else
        {
            hasDisabledR1toR2 = false;
        }
    }

    // ── Public open method (called by Level4Manager) ───────────────────────

    /// <summary>
    /// Open the panel for ConfigureIPs task.
    /// Follows Level 3 pattern: set all data FIRST, then SetActive(true).
    /// </summary>
    public void OpenConfiguration(Level4Manager.TaskType task = Level4Manager.TaskType.ConfigureIPs)
    {
        Debug.Log($"PCConfigurationLevel4: OpenConfiguration({task})");

        if (task == Level4Manager.TaskType.ConfigureIPs)
        {
            // Set index BEFORE SetActive — OnEnable fires on activation and reads currentPCIndex
            currentPCIndex = GetFirstUnconfiguredPC();
            gameObject.SetActive(true);
            Debug.Log($"PC config panel opened for PC-{currentPCIndex:D2}");
        }
        else if (task == Level4Manager.TaskType.TestPC1toPC2)
        {
            SetPingHeader("Ping Test\nPC-01 → PC-02\n(IP: 192.168.2.10)",
                          new Color(0.2f, 0.8f, 1f, 1f));
            HideConfigFields();
            gameObject.SetActive(true);
        }
        else if (task == Level4Manager.TaskType.TestPC1toPC3)
        {
            SetPingHeader("Ping Test\nPC-01 → PC-03\n(IP: 192.168.3.10)",
                          new Color(0.2f, 1f, 0.6f, 1f));
            HideConfigFields();
            gameObject.SetActive(true);
        }
        else if (task == Level4Manager.TaskType.TestAfterFailure)
        {
            SetPingHeader("Failover Test\nPC-01 → PC-02\n(IP: 192.168.2.10)",
                          new Color(1f, 0.6f, 0.2f, 1f));
            HideConfigFields();
            gameObject.SetActive(true);
        }
        else
        {
            currentPCIndex = GetFirstUnconfiguredPC();
            gameObject.SetActive(true);
        }
    }

    // ── Header ─────────────────────────────────────────────────────────────

    private void UpdatePCHeader()
    {
        if (pcHeaderText == null) return;

        string pcName = $"PC-{currentPCIndex:D2}";
        string ip     = GetIPForPC(currentPCIndex);

        pcHeaderText.text  = $"Configuring {pcName}\n(IP: {ip})";
        pcHeaderText.color = GetColorForPC(currentPCIndex);

        Debug.Log($"Header → {pcHeaderText.text}");
    }

    private void SetPingHeader(string text, Color color)
    {
        if (pcHeaderText == null) return;
        pcHeaderText.text  = text;
        pcHeaderText.color = color;
    }

    // ── Input fields ───────────────────────────────────────────────────────

    private void UpdateInputFields()
    {
        // Hostname — SetTextWithoutNotify + ForceMeshUpdate
        if (hostNameField != null)
        {
            hostNameField.readOnly     = false;
            hostNameField.interactable = true;
            hostNameField.SetTextWithoutNotify(GetHostNameForPC(currentPCIndex));
            if (hostNameField.textComponent != null)
            {
                hostNameField.textComponent.text = GetHostNameForPC(currentPCIndex);
                hostNameField.textComponent.ForceMeshUpdate();
            }
            hostNameField.readOnly     = true;
            hostNameField.interactable = false;
            Debug.Log($"Hostname → {hostNameField.text}");
        }

        // IP address field (user-editable)
        if (ipAddressField != null)
        {
            string saved    = GetSavedIP(currentPCIndex);
            string expected = GetIPForPC(currentPCIndex);
            ipAddressField.SetTextWithoutNotify(saved);
            if (ipAddressField.placeholder != null)
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Enter {expected}";
            ipAddressField.Select();
        }

        // Gateway — write to placeholder text directly, keep InputField empty so placeholder shows
        if (gatewayDisplayText != null)
        {
            if (gatewayFieldContainer != null)
                gatewayFieldContainer.SetActive(true);
            gatewayDisplayText.gameObject.SetActive(true);

            string gw = GetGatewayForPC(currentPCIndex);

            // Write directly to the placeholder TMP component
            gatewayDisplayText.text = gw;

            // Ensure the InputField itself is empty so the placeholder stays visible
            // (placeholder hides automatically when InputField has any text content)
            if (gatewayField != null)
            {
                gatewayField.SetTextWithoutNotify("");
                gatewayField.readOnly     = true;
                gatewayField.interactable = false;
            }

            Debug.Log($"Gateway → {gw} for PC-{currentPCIndex:D2}");
        }
    }

    // ── Save ───────────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress) return;

        // Guard: only allow saving during the ConfigureIPs task
        if (level4Manager != null && level4Manager.GetCurrentTask() != Level4Manager.TaskType.ConfigureIPs)
        {
            level4Manager.ShowValidationError("❌ NOT AVAILABLE\nPC configuration is only for Task 14\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Save rejected — current task is not ConfigureIPs");
            return;
        }

        string entered  = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string expected = GetIPForPC(currentPCIndex);

        Debug.Log($"Save PC-{currentPCIndex:D2} | entered={entered} expected={expected}");

        if (string.IsNullOrEmpty(entered))
        {
            level4Manager?.ShowValidationError($"IP cannot be empty\nExpected: {expected}");
            return;
        }

        if (entered != expected)
        {
            level4Manager?.ShowValidationError($"Wrong IP\nCorrect: {expected}");
            return;
        }

        isSavingInProgress = true;

        // Mark configured and save input
        SetConfigured(currentPCIndex, true);
        SaveIPInput(currentPCIndex, entered);

        if (SessionManager.Instance != null)
            SessionManager.Instance.SaveIPConfiguration($"PC-{currentPCIndex:D2}", entered);

        // Update router interface table
        RouterConfigurationLevel4 routerConfig =
            FindAnyObjectByType<RouterConfigurationLevel4>();
        routerConfig?.UpdateInterfaceTable();

        level4Manager?.ShowValidationSuccess($"PC-{currentPCIndex:D2} Configured ✓");
        Debug.Log($"PC-{currentPCIndex:D2} saved OK");

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_DURATION);

        if (pc1Configured && pc2Configured && pc3Configured)
        {
            Debug.Log("All 3 PCs configured — completing task");
            level4Manager?.CompleteCurrentTask();
        }
        else
        {
            int next = GetFirstUnconfiguredPC();
            if (next == -1)
            {
                Debug.LogError("No unconfigured PC found but not all done?");
                yield break;
            }

            SaveCurrentIPInput();
            currentPCIndex = next;

            // Panel is already active — write then display
            UpdatePCHeader();
            UpdateInputFields();
            isSavingInProgress = false;
            level4Manager?.UpdateTaskUI();
            Debug.Log($"Advanced to PC-{currentPCIndex:D2}");
        }
    }

    // ── Field visibility ───────────────────────────────────────────────────

    private void HideConfigFields()
    {
        if (hostNameField != null)         hostNameField.gameObject.SetActive(false);
        if (ipAddressField != null)        ipAddressField.gameObject.SetActive(false);
        if (gatewayField != null)          gatewayField.gameObject.SetActive(false);
        if (gatewayFieldContainer != null) gatewayFieldContainer.SetActive(false);
        if (saveButton != null)            saveButton.gameObject.SetActive(false);
    }

    private void ShowConfigFields()
    {
        if (pcHeaderText != null)          pcHeaderText.gameObject.SetActive(true);
        if (hostNameField != null)         hostNameField.gameObject.SetActive(true);
        if (ipAddressField != null)        ipAddressField.gameObject.SetActive(true);
        if (gatewayField != null)          gatewayField.gameObject.SetActive(true);
        if (gatewayFieldContainer != null) gatewayFieldContainer.SetActive(true);
        if (saveButton != null)            saveButton.gameObject.SetActive(true);
    }

    // ── Ping tests ─────────────────────────────────────────────────────────

    public void OnPingButtonClicked()
    {
        if (level4Manager == null || cableManager == null)
        {
            Debug.LogError("PCConfigurationLevel4: missing Level4Manager or CableManager");
            return;
        }

        Level4Manager.TaskType task = level4Manager.GetCurrentTask();

        if (!pc1Configured || !pc2Configured || !pc3Configured)
        {
            ShowPingResult("PING ERROR\nAll 3 PCs must be configured first", Color.red);
            level4Manager.ShowValidationError("PING ERROR\nAll 3 PCs must be configured first");
            return;
        }

        if (!IsNetworkValidForCurrentTask())
        {
            ShowPingResult("PING FAILED\nNetwork not fully connected", Color.red);
            level4Manager.ShowValidationError("PING FAILED\nNetwork not fully connected");
            return;
        }

        // Validate the IP the user typed matches the expected target for this task
        string expectedTarget = task switch
        {
            Level4Manager.TaskType.TestPC1toPC2      => PC2_IP,
            Level4Manager.TaskType.TestPC1toPC3      => PC3_IP,
            Level4Manager.TaskType.TestAfterFailure  => PC2_IP,
            _                                        => ""
        };

        string enteredTarget = pingTest != null ? pingTest.GetTargetIP() : "";

        if (!string.IsNullOrEmpty(expectedTarget))
        {
            if (string.IsNullOrEmpty(enteredTarget))
            {
                ShowPingResult(
                    $"C:\\Users\\Admin>ping\n\n" +
                    $"❌ No target IP entered.\n" +
                    $"Expected: {expectedTarget}",
                    Color.red);
                level4Manager.ShowValidationError($"Enter target IP: {expectedTarget}");
                return;
            }

            if (enteredTarget != expectedTarget)
            {
                ShowPingResult(
                    $"C:\\Users\\Admin>ping {enteredTarget}\n\n" +
                    $"Pinging {enteredTarget} with 32 bytes of data:\n" +
                    $"Request timed out.\n" +
                    $"Request timed out.\n" +
                    $"Request timed out.\n" +
                    $"Request timed out.\n\n" +
                    $"Ping statistics for {enteredTarget}:\n" +
                    $"    Packets: Sent = 4, Received = 0, Lost = 4 (100% loss)\n\n" +
                    $"❌ Wrong target IP.\n" +
                    $"   Entered:  {enteredTarget}\n" +
                    $"   Expected: {expectedTarget}",
                    Color.red);
                level4Manager.ShowValidationError($"Wrong IP\nExpected: {expectedTarget}");
                return;
            }
        }

        switch (task)
        {
            case Level4Manager.TaskType.TestPC1toPC2:
                StartCoroutine(PingPC1toPC2());
                break;
            case Level4Manager.TaskType.TestPC1toPC3:
                StartCoroutine(PingPC1toPC3());
                break;
            case Level4Manager.TaskType.TestAfterFailure:
                StartCoroutine(PingPC1toPC2Failover());
                break;
            default:
                Debug.LogError($"Ping not available for task: {task}");
                break;
        }    }

    private IEnumerator PingPC1toPC2()
    {
        string targetIP = PC2_IP;

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:",
            Color.white);

        level4Manager.ShowValidationSuccess("Testing PC1 → PC2...");
        yield return new WaitForSeconds(2f);

        TurnAllCablesGreen();

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:\n" +
            $"Reply from {targetIP}: bytes=32 time=8ms TTL=64\n" +
            $"Reply from {targetIP}: bytes=32 time=7ms TTL=64\n" +
            $"Reply from {targetIP}: bytes=32 time=8ms TTL=64\n" +
            $"Reply from {targetIP}: bytes=32 time=7ms TTL=64\n\n" +
            $"Ping statistics for {targetIP}:\n" +
            $"    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            $"Approximate round trip times in milli-seconds:\n" +
            $"    Minimum = 7ms, Maximum = 8ms, Average = 7ms\n\n" +
            $"--- Mesh Route Traced ---\n" +
            $"PC-01 (192.168.1.10)\n" +
            $"  └─ Router 1  (G0/0: 192.168.1.1)\n" +
            $"       └─ Router 2  (G0/0: 192.168.2.1)\n" +
            $"            └─ PC-02 (192.168.2.10)  REACHABLE\n\n" +
            $"Cross-subnet routing verified.",
            Color.green);

        level4Manager.ShowValidationSuccess("PC1 → PC2 connected");
        SetPingSuccess();
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestPC1toPC2)
            level4Manager.CompleteCurrentTask();
    }

    private IEnumerator PingPC1toPC3()
    {
        string targetIP = PC3_IP;

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:",
            Color.white);

        level4Manager.ShowValidationSuccess("Testing PC1 → PC3...");
        yield return new WaitForSeconds(2f);

        TurnAllCablesGreen();

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:\n" +
            $"Reply from {targetIP}: bytes=32 time=12ms TTL=63\n" +
            $"Reply from {targetIP}: bytes=32 time=11ms TTL=63\n" +
            $"Reply from {targetIP}: bytes=32 time=12ms TTL=63\n" +
            $"Reply from {targetIP}: bytes=32 time=11ms TTL=63\n\n" +
            $"Ping statistics for {targetIP}:\n" +
            $"    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            $"Approximate round trip times in milli-seconds:\n" +
            $"    Minimum = 11ms, Maximum = 12ms, Average = 11ms\n\n" +
            $"--- Mesh Route Traced ---\n" +
            $"PC-01 (192.168.1.10)\n" +
            $"  └─ Router 1  (G0/0: 192.168.1.1)\n" +
            $"       └─ Router 3  (G0/0: 192.168.3.1)\n" +
            $"            └─ PC-03 (192.168.3.10)  REACHABLE\n\n" +
            $"Cross-subnet routing verified.",
            Color.green);

        level4Manager.ShowValidationSuccess("PC1 → PC3 connected");
        SetPingSuccess();
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestPC1toPC3)
            level4Manager.CompleteCurrentTask();
    }

    private IEnumerator PingPC1toPC2Failover()
    {
        string targetIP = PC2_IP;

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:\n" +
            $"(R1 → R2 direct link is down — rerouting via R3)",
            Color.white);

        level4Manager.ShowValidationSuccess("Testing failover path...");
        yield return new WaitForSeconds(2f);

        TurnAllCablesGreen();

        ShowPingResult(
            $"C:\\Users\\Admin>ping {targetIP}\n\n" +
            $"Pinging {targetIP} with 32 bytes of data:\n" +
            $"Reply from {targetIP}: bytes=32 time=18ms TTL=62\n" +
            $"Reply from {targetIP}: bytes=32 time=17ms TTL=62\n" +
            $"Reply from {targetIP}: bytes=32 time=18ms TTL=62\n" +
            $"Reply from {targetIP}: bytes=32 time=17ms TTL=62\n\n" +
            $"Ping statistics for {targetIP}:\n" +
            $"    Packets: Sent = 4, Received = 4, Lost = 0 (0% loss),\n" +
            $"Approximate round trip times in milli-seconds:\n" +
            $"    Minimum = 17ms, Maximum = 18ms, Average = 17ms\n\n" +
            $"--- Failover Route Traced ---\n" +
            $"PC-01 (192.168.1.10)\n" +
            $"  └─ Router 1  (G0/0: 192.168.1.1)\n" +
            $"       └─ Router 3  (G0/0: 192.168.3.1)  [rerouted]\n" +
            $"            └─ Router 2  (G0/0: 192.168.2.1)\n" +
            $"                 └─ PC-02 (192.168.2.10)  REACHABLE\n\n" +
            $"Mesh redundancy verified. R1-R2 failover via R3.",
            Color.green);

        level4Manager.ShowValidationSuccess("Failover path verified");
        SetPingSuccess();
        RemoveDisabledR1toR2Cable();
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestAfterFailure)
            level4Manager.CompleteCurrentTask();
    }

    // ── Ping result display (delegates to PingTest component) ─────────────

    private void ShowPingResult(string message, Color color)
    {
        if (pingTest != null)
            pingTest.ShowResult(message, color);
        else
            Debug.LogWarning("PCConfigurationLevel4: PingTest component not found — result panel won't update");
    }

    private void TurnAllCablesGreen()
    {
        if (cableManager == null) return;
        var connections = cableManager.GetConnections();
        for (int i = 0; i < connections.Count; i++)
        {
            if (connections[i].lineRenderer != null)
                connections[i].lineRenderer.material.color = Color.green;
        }
    }

    public void SetPingSuccess()
    {
        if (pcHeaderText != null)
            pcHeaderText.color = Color.green;
    }

    // ── SimulateFailure ────────────────────────────────────────────────────

    private void AutoDisableR1toR2Connection()
    {
        if (cableManager == null || level4Manager == null) return;

        GameObject r1 = level4Manager.GetRouter1Device();
        GameObject r2 = level4Manager.GetRouter2Device();
        if (r1 == null || r2 == null) return;

        int r1ID = r1.GetHashCode();
        int r2ID = r2.GetHashCode();

        var connections = cableManager.GetConnections();
        for (int i = 0; i < connections.Count; i++)
        {
            var conn = connections[i];
            if (conn.lineRenderer == null) continue;

            GameObject from = conn.fromPort?.transform.root.gameObject;
            GameObject to   = conn.toPort?.transform.root.gameObject;
            if (from == null || to == null) continue;

            if ((from.GetHashCode() == r1ID && to.GetHashCode() == r2ID) ||
                (from.GetHashCode() == r2ID && to.GetHashCode() == r1ID))
            {
                conn.lineRenderer.material.color = new Color(1f, 0f, 0f, 1f);
                conn.lineRenderer.widthMultiplier = 2f;
                disabledR1toR2Cable = conn;
                Debug.Log("R1↔R2 cable marked RED (simulated failure)");
                level4Manager.ShowValidationSuccess(
                    "NETWORK FAILURE DETECTED\nR1→R2 link disabled\nTesting failover...");
                StartCoroutine(AdvanceAfterDelay());
                return;
            }
        }
    }

    private void RemoveDisabledR1toR2Cable()
    {
        StartCoroutine(DelayedCableRemoval());
    }

    private IEnumerator DelayedCableRemoval()
    {
        yield return new WaitForSeconds(1f);
        if (disabledR1toR2Cable.lineRenderer != null)
            disabledR1toR2Cable.lineRenderer.enabled = false;
        try { cableManager.GetConnections().Remove(disabledR1toR2Cable); }
        catch { /* ignore */ }
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public bool AreAllConfigured() => pc1Configured && pc2Configured && pc3Configured;

    public bool IsDeviceConfigured(int index)
    {
        return index switch
        {
            3 => pc1Configured,
            4 => pc2Configured,
            5 => pc3Configured,
            _ => false
        };
    }

    public void ResetDeviceConfig(int deviceIndex)
    {
        switch (deviceIndex)
        {
            case 3: pc1Configured = false; pc1IPInput = ""; break;
            case 4: pc2Configured = false; pc2IPInput = ""; break;
            case 5: pc3Configured = false; pc3IPInput = ""; break;
        }
        isSavingInProgress = false;
        FindAnyObjectByType<RouterConfigurationLevel4>()?.UpdateInterfaceTable();
    }

    public void ResetForRetry()
    {
        pc1Configured = pc2Configured = pc3Configured = false;
        pc1IPInput = pc2IPInput = pc3IPInput = "";
        currentPCIndex = 1;
        isSavingInProgress = false;
        Debug.Log("PCConfigurationLevel4 reset");
    }

    public void ResetConfiguration() => ResetForRetry();

    public string GetDefaultGateway(int index)
    {
        return index switch
        {
            3 => PC1_GATEWAY,
            4 => PC2_GATEWAY,
            5 => PC3_GATEWAY,
            _ => ""
        };
    }

    // ── Network validation ─────────────────────────────────────────────────

    private bool IsNetworkValidForCurrentTask()
    {
        if (level4Manager == null || cableManager == null) return false;

        var task = level4Manager.GetCurrentTask();

        if (level4Manager.GetRouter1Device() == null || level4Manager.GetRouter2Device() == null ||
            level4Manager.GetRouter3Device() == null || level4Manager.GetPC1Device() == null ||
            level4Manager.GetPC2Device() == null    || level4Manager.GetPC3Device() == null)
            return false;

        if (!level4Manager.AreAllDevicesConfigured()) return false;

        if (task == Level4Manager.TaskType.TestPC1toPC2)
            return cableManager.IsPC1ToRouter1Connected() && cableManager.IsRouter1ToRouter2Connected();

        if (task == Level4Manager.TaskType.TestPC1toPC3)
            return cableManager.IsPC1ToRouter1Connected() && cableManager.IsRouter1ToRouter3Connected();

        if (task == Level4Manager.TaskType.TestAfterFailure)
            return cableManager.IsPC1ToRouter1Connected() &&
                   cableManager.IsRouter1ToRouter3Connected() &&
                   cableManager.IsRouter2ToRouter3Connected();

        return true;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private int GetFirstUnconfiguredPC()
    {
        if (!pc1Configured) return 1;
        if (!pc2Configured) return 2;
        if (!pc3Configured) return 3;
        return -1;
    }

    private string GetIPForPC(int pc) => pc switch
    {
        1 => PC1_IP,
        2 => PC2_IP,
        3 => PC3_IP,
        _ => ""
    };

    private string GetHostNameForPC(int pc) => pc switch
    {
        1 => PC1_HOSTNAME,
        2 => PC2_HOSTNAME,
        3 => PC3_HOSTNAME,
        _ => ""
    };

    private string GetGatewayForPC(int pc) => pc switch
    {
        1 => PC1_GATEWAY,
        2 => PC2_GATEWAY,
        3 => PC3_GATEWAY,
        _ => ""
    };

    private Color GetColorForPC(int pc) => pc switch
    {
        1 => new Color(0.2f, 0.8f, 1f, 1f),   // Cyan
        2 => new Color(1f, 0.6f, 0.2f, 1f),   // Orange
        3 => new Color(0.2f, 1f, 0.6f, 1f),   // Green
        _ => Color.white
    };

    private string GetSavedIP(int pc) => pc switch
    {
        1 => pc1IPInput,
        2 => pc2IPInput,
        3 => pc3IPInput,
        _ => ""
    };

    private void SetConfigured(int pc, bool value)
    {
        if (pc == 1) pc1Configured = value;
        else if (pc == 2) pc2Configured = value;
        else if (pc == 3) pc3Configured = value;
    }

    private void SaveIPInput(int pc, string ip)
    {
        if (pc == 1) pc1IPInput = ip;
        else if (pc == 2) pc2IPInput = ip;
        else if (pc == 3) pc3IPInput = ip;
    }

    private void SaveCurrentIPInput()
    {
        if (ipAddressField != null)
            SaveIPInput(currentPCIndex, ipAddressField.text);
    }
}
