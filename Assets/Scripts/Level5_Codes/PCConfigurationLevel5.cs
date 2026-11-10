using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// PC Configuration for Level 5 — Tree Topology
/// Configures PC-01 through PC-06 with static IPs and default gateway.
/// All PCs on 192.168.1.0/24 — gateway is Main Switch VLAN 1 (192.168.1.1).
///
/// PC assignments:
///   PC-01: 192.168.1.10  (Admin Switch)
///   PC-02: 192.168.1.11  (Admin Switch)
///   PC-03: 192.168.1.20  (Lab Switch)
///   PC-04: 192.168.1.21  (Lab Switch)
///   PC-05: 192.168.1.30  (Library Switch)
///   PC-06: 192.168.1.31  (Library Switch)
///   Gateway (all PCs): 192.168.1.1 (Main Switch VLAN 1)
/// </summary>
public class PCConfigurationLevel5 : MonoBehaviour
{
    // ── Inspector references ───────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI pcHeaderText;
    [SerializeField] private TMP_InputField  hostNameField;
    [SerializeField] private TMP_InputField  ipAddressField;
    [SerializeField] private TMP_InputField  gatewayField;
    [SerializeField] private TextMeshProUGUI gatewayDisplayText;   // Placeholder TMP inside gatewayField
    [SerializeField] private GameObject      gatewayFieldContainer;
    [SerializeField] private Button          saveButton;
    [SerializeField] private Button          closeButton;
    [SerializeField] private Button          pingButton;

    // ── Constants ──────────────────────────────────────────────────────────
    private static readonly string[] PC_HOSTNAMES = {
        "CCSE-PC-01", "CCSE-PC-02", "CCSE-PC-03",
        "CCSE-PC-04", "CCSE-PC-05", "CCSE-PC-06"
    };

    private static readonly string[] PC_IPS = {
        "192.168.1.10", "192.168.1.11",   // Admin Switch
        "192.168.1.20", "192.168.1.21",   // Lab Switch
        "192.168.1.30", "192.168.1.31"    // Library Switch
    };

    private const string GATEWAY     = "192.168.1.1";   // Main Switch VLAN 1
    private const string SUBNET_MASK  = "255.255.255.0";
    private const float  SUCCESS_DURATION = 1.5f;

    private static readonly Color[] PC_COLORS = {
        new Color(0.2f, 0.8f, 1f,  1f),   // PC-01: Cyan
        new Color(1f,   0.6f, 0.2f, 1f),   // PC-02: Orange
        new Color(0.2f, 1f,   0.6f, 1f),   // PC-03: Green
        new Color(1f,   0.2f, 0.6f, 1f),   // PC-04: Magenta
        new Color(1f,   1f,   0.2f, 1f),   // PC-05: Yellow
        new Color(0.6f, 0.2f, 1f,  1f)    // PC-06: Purple
    };

    // ── State ──────────────────────────────────────────────────────────────
    private Level5Manager level5Manager;
    private CableManager  cableManager;
    private PingTest      pingTest;

    private int      currentIndex      = 0;
    private bool[]   configured        = new bool[6];
    private string[] savedIPs          = new string[6];
    private bool     isSavingInProgress = false;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        level5Manager = FindAnyObjectByType<Level5Manager>();
        cableManager  = FindAnyObjectByType<CableManager>();
        pingTest      = GetComponent<PingTest>();

        if (level5Manager == null) Debug.LogError("PCConfigurationLevel5: Level5Manager not found!");
        if (cableManager  == null) Debug.LogWarning("PCConfigurationLevel5: CableManager not found!");
        if (pingTest      == null) Debug.LogWarning("PCConfigurationLevel5: PingTest not found on this GameObject!");

        if (saveButton  != null) saveButton.onClick.AddListener(OnSaveButtonClicked);
        else Debug.LogError("PCConfigurationLevel5: Save button not assigned!");

        if (closeButton != null) closeButton.onClick.AddListener(OnCloseButtonClicked);
        if (pingButton  != null) pingButton.onClick.AddListener(OnPingButtonClicked);
    }

    private void OnEnable()
    {
        // Fires after Start() on first activation — TMP is ready here
        ShowConfigFields();
        UpdatePCHeader();
        UpdateInputFields();
        if (pingButton != null) pingButton.gameObject.SetActive(false);
    }

    // ── Public open method ─────────────────────────────────────────────────

    public void OpenConfiguration(Level5Manager.TaskType task = Level5Manager.TaskType.ConfigureIPs)
    {
        if (task == Level5Manager.TaskType.ConfigureIPs)
        {
            currentIndex = GetFirstUnconfigured();
            ShowConfigFields();
            if (pingButton != null) pingButton.gameObject.SetActive(false);
            gameObject.SetActive(true);
        }
        else if (task == Level5Manager.TaskType.TestConnectivity)
        {
            if (pcHeaderText != null)
            {
                pcHeaderText.text  = "Network Test";
                pcHeaderText.color = new Color(0.2f, 0.8f, 1f, 1f);
            }
            HideConfigFields();
            if (pingButton  != null) pingButton.gameObject.SetActive(true);
            if (closeButton != null) closeButton.gameObject.SetActive(true);
            gameObject.SetActive(true);
        }
        else
        {
            currentIndex = GetFirstUnconfigured();
            ShowConfigFields();
            gameObject.SetActive(true);
        }
    }

    // ── Header ─────────────────────────────────────────────────────────────

    private void UpdatePCHeader()
    {
        if (pcHeaderText == null) return;
        string pcName = $"PC-{currentIndex + 1:D2}";
        string ip     = PC_IPS[currentIndex];
        pcHeaderText.text  = $"Configuring {pcName}\n(IP: {ip})";
        pcHeaderText.color = PC_COLORS[currentIndex];
        Debug.Log($"Header → {pcHeaderText.text}");
    }

    // ── Input fields ───────────────────────────────────────────────────────

    private void UpdateInputFields()
    {
        // Hostname — unlock → set → lock
        if (hostNameField != null)
        {
            string hn = PC_HOSTNAMES[currentIndex];
            hostNameField.readOnly     = false;
            hostNameField.interactable = true;
            hostNameField.SetTextWithoutNotify(hn);
            if (hostNameField.textComponent != null)
            {
                hostNameField.textComponent.text = hn;
                hostNameField.textComponent.ForceMeshUpdate();
            }
            hostNameField.readOnly     = true;
            hostNameField.interactable = false;
        }

        // IP address (editable)
        if (ipAddressField != null)
        {
            ipAddressField.SetTextWithoutNotify(savedIPs[currentIndex]);
            if (ipAddressField.placeholder != null)
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text =
                    $"Enter {PC_IPS[currentIndex]}";
            ipAddressField.Select();
        }

        // Gateway — read-only, always 192.168.1.1 (Main Switch VLAN 1)
        if (gatewayDisplayText != null)
        {
            gatewayDisplayText.text = GATEWAY;
        }
        if (gatewayField != null)
        {
            gatewayField.gameObject.SetActive(true);
            gatewayField.SetTextWithoutNotify("");   // keep empty so placeholder shows
            gatewayField.readOnly     = true;
            gatewayField.interactable = false;
        }
        if (gatewayFieldContainer != null)
            gatewayFieldContainer.SetActive(true);
    }

    // ── Save ───────────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress) return;

        string entered  = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string expected = PC_IPS[currentIndex];
        string pcName   = $"PC-{currentIndex + 1:D2}";

        if (string.IsNullOrEmpty(entered))
        {
            level5Manager?.ShowValidationError($"IP cannot be empty\nExpected: {expected}");
            return;
        }
        if (entered != expected)
        {
            level5Manager?.ShowValidationError($"Wrong IP for {pcName}\nCorrect: {expected}");
            return;
        }

        isSavingInProgress         = true;
        configured[currentIndex]   = true;
        savedIPs[currentIndex]     = entered;

        if (SessionManager.Instance != null)
            SessionManager.Instance.SaveIPConfiguration(pcName, entered);

        level5Manager?.ShowValidationSuccess($"{pcName} Configured");
        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_DURATION);

        if (AreAllConfigured())
        {
            Debug.Log("All 6 PCs configured — completing task");
            level5Manager?.CompleteCurrentTask();
        }
        else
        {
            int next = GetFirstUnconfigured();
            if (next == -1) yield break;

            if (ipAddressField != null) savedIPs[currentIndex] = ipAddressField.text;
            currentIndex = next;

            UpdatePCHeader();
            UpdateInputFields();
            isSavingInProgress = false;
            level5Manager?.UpdateTaskUI();
        }
    }

    // ── Close ──────────────────────────────────────────────────────────────

    private void OnCloseButtonClicked()
    {
        if (ipAddressField != null) savedIPs[currentIndex] = ipAddressField.text;
    }

    // ── Field visibility ───────────────────────────────────────────────────

    private void ShowConfigFields()
    {
        if (pcHeaderText      != null) pcHeaderText.gameObject.SetActive(true);
        if (hostNameField     != null) hostNameField.gameObject.SetActive(true);
        if (ipAddressField    != null) ipAddressField.gameObject.SetActive(true);
        if (gatewayField      != null) gatewayField.gameObject.SetActive(true);
        if (gatewayFieldContainer != null) gatewayFieldContainer.SetActive(true);
        if (saveButton        != null) saveButton.gameObject.SetActive(true);
        if (closeButton       != null) closeButton.gameObject.SetActive(true);
    }

    private void HideConfigFields()
    {
        if (hostNameField     != null) hostNameField.gameObject.SetActive(false);
        if (ipAddressField    != null) ipAddressField.gameObject.SetActive(false);
        if (gatewayField      != null) gatewayField.gameObject.SetActive(false);
        if (gatewayFieldContainer != null) gatewayFieldContainer.SetActive(false);
        if (saveButton        != null) saveButton.gameObject.SetActive(false);
    }

    // ── Ping test ──────────────────────────────────────────────────────────

    private void OnPingButtonClicked()
    {
        if (!AreAllConfigured())
        {
            ShowPingResult("PING ERROR\nAll 6 PCs must be configured first", Color.red);
            level5Manager?.ShowValidationError("PING ERROR\nAll 6 PCs must be configured first");
            return;
        }
        if (level5Manager?.GetCurrentTask() == Level5Manager.TaskType.TestConnectivity)
            StartCoroutine(PingTestSequence());
    }

    private IEnumerator PingTestSequence()
    {
        // Test 1: PC-01 → PC-03 (Admin → Lab, through Main Switch)
        string t1 = BuildPingOutput(PC_IPS[2], "PC-01", "PC-03",
                                    "PC-01 → Main SW → Lab SW → PC-03");
        ShowPingResult(t1, Color.yellow);
        level5Manager?.ShowValidationSuccess("Testing PC-01 → PC-03...");
        yield return StartCoroutine(AnimateCablesGreen());
        ShowPingResult(t1, Color.green);
        yield return new WaitForSeconds(0.8f);

        // Test 2: PC-01 → PC-05 (Admin → Library, through Main Switch)
        string t2 = BuildPingOutput(PC_IPS[4], "PC-01", "PC-05",
                                    "PC-01 → Main SW → Library SW → PC-05");
        ShowPingResult(t2, Color.yellow);
        level5Manager?.ShowValidationSuccess("Testing PC-01 → PC-05...");
        yield return new WaitForSeconds(1f);
        ShowPingResult(t2, Color.green);
        yield return new WaitForSeconds(0.8f);

        // Test 3: PC-01 → PC-06
        string t3 = BuildPingOutput(PC_IPS[5], "PC-01", "PC-06",
                                    "PC-01 → Main SW → Library SW → PC-06");
        ShowPingResult(t3, Color.yellow);
        level5Manager?.ShowValidationSuccess("Testing PC-01 → PC-06...");
        yield return new WaitForSeconds(1f);

        // Summary
        string summary  = "CONNECTIVITY TEST COMPLETE\n\n";
        summary += $"PC-01 → PC-03 ({PC_IPS[2]}): PASS\n";
        summary += $"PC-01 → PC-05 ({PC_IPS[4]}): PASS\n";
        summary += $"PC-01 → PC-06 ({PC_IPS[5]}): PASS\n\n";
        summary += "Tree Topology — all paths route through Main Switch\n";
        summary += $"Gateway: {GATEWAY} (Main Switch VLAN 1)";

        ShowPingResult(summary, Color.green);
        level5Manager?.ShowValidationSuccess("All Tests Passed!\nTree Topology Verified!");
        SetPingSuccess();

        if (level5Manager?.GetCurrentTask() == Level5Manager.TaskType.TestConnectivity)
            level5Manager.CompleteCurrentTask();
    }

    private string BuildPingOutput(string targetIP, string fromPC, string toPC, string path)
    {
        string s  = $"C:\\>{fromPC}>ping {targetIP}\n";
        s += $"Pinging {targetIP} with 32 bytes of data:\n\n";
        s += $"Reply from {targetIP}: bytes=32 time=4ms TTL=128\n";
        s += $"Reply from {targetIP}: bytes=32 time=3ms TTL=128\n";
        s += $"Reply from {targetIP}: bytes=32 time=4ms TTL=128\n";
        s += $"Reply from {targetIP}: bytes=32 time=3ms TTL=128\n\n";
        s += $"Packets: Sent=4, Received=4, Lost=0 (0% loss)\n";
        s += $"{fromPC} → {toPC} CONNECTED\nPath: {path}";
        return s;
    }

    private IEnumerator AnimateCablesGreen()
    {
        if (cableManager == null) yield break;
        var connections = cableManager.GetConnections();
        for (int i = 0; i < connections.Count; i++)
        {
            if (connections[i].lineRenderer != null)
            {
                yield return new WaitForSeconds(0.4f);
                connections[i].lineRenderer.material.color = Color.green;
            }
        }
    }

    private void ShowPingResult(string message, Color color)
    {
        if (pingTest != null) pingTest.ShowResult(message, color);
        else Debug.LogWarning("PCConfigurationLevel5: PingTest not found");
    }

    public void SetPingSuccess()
    {
        if (pcHeaderText != null) pcHeaderText.color = Color.green;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public bool AreAllConfigured()
    {
        for (int i = 0; i < 6; i++) if (!configured[i]) return false;
        return true;
    }

    public int  GetCurrentDeviceIndex() => currentIndex;

    public bool IsDeviceConfigured(int index)
    {
        if (index >= 0 && index < 6) return configured[index];
        return false;
    }

    public void UndoDeviceConfiguration(int index)
    {
        if (index < 0 || index >= 6 || !configured[index]) return;
        configured[index] = false;
        savedIPs[index]   = "";
        isSavingInProgress = false;
        UpdatePCHeader();
        UpdateInputFields();
    }

    public void ResetForRetry()
    {
        for (int i = 0; i < 6; i++) { configured[i] = false; savedIPs[i] = ""; }
        currentIndex       = 0;
        isSavingInProgress = false;
    }

    public void ResetConfiguration() => ResetForRetry();

    // ── Helpers ────────────────────────────────────────────────────────────

    private bool AreAllDevicesConfigured() => AreAllConfigured();

    private int GetFirstUnconfigured()
    {
        for (int i = 0; i < 6; i++) if (!configured[i]) return i;
        return -1;
    }
}
