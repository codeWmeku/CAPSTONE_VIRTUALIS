using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// PC Configuration for Level 5 — Tree Topology
/// Configures PC-01 through PC-06 with static IPs and default gateway.
/// All PCs on 192.168.1.0/24 — gateway is Main Switch VLAN 1 (192.168.1.1).
///
/// Ping testing is handled entirely by PingTest.cs (attached to same GameObject).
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

    private const string GATEWAY      = "192.168.1.1";   // Main Switch VLAN 1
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

    private int      currentIndex       = 0;
    private bool[]   configured         = new bool[6];
    private string[] savedIPs           = new string[6];
    private bool     isSavingInProgress = false;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        level5Manager = FindAnyObjectByType<Level5Manager>();

        if (level5Manager == null)
            Debug.LogError("PCConfigurationLevel5: Level5Manager not found!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("PCConfigurationLevel5: Save button not assigned!");

        if (pcHeaderText   == null) Debug.LogError("PCConfigurationLevel5: pcHeaderText not assigned!");
        if (hostNameField  == null) Debug.LogError("PCConfigurationLevel5: hostNameField not assigned!");
        if (ipAddressField == null) Debug.LogError("PCConfigurationLevel5: ipAddressField not assigned!");
    }

    private void OnEnable()
    {
        // Fires after Start() on first activation — TMP is fully initialized here
        UpdatePCHeader();
        UpdateInputFields();
        Debug.Log($"PCConfigurationLevel5.OnEnable — PC-{currentIndex + 1:D2}");
    }

    // ── Public open method ─────────────────────────────────────────────────

    public void OpenConfiguration(Level5Manager.TaskType task = Level5Manager.TaskType.ConfigureIPs)
    {
        Debug.Log($"PCConfigurationLevel5: OpenConfiguration({task})");

        // Set index BEFORE SetActive — OnEnable fires on activation and reads currentIndex
        if (task == Level5Manager.TaskType.ConfigureIPs || task == Level5Manager.TaskType.TestConnectivity)
            currentIndex = GetFirstUnconfigured();

        gameObject.SetActive(true);
    }

    // ── Header ─────────────────────────────────────────────────────────────

    private void UpdatePCHeader()
    {
        if (pcHeaderText == null) return;

        // Show "Network Test" header during ping phase
        if (level5Manager != null &&
            level5Manager.GetCurrentTask() == Level5Manager.TaskType.TestConnectivity)
        {
            pcHeaderText.text  = "Network Test";
            pcHeaderText.color = new Color(0.2f, 0.8f, 1f, 1f);
            return;
        }

        string pcName      = $"PC-{currentIndex + 1:D2}";
        string ip          = currentIndex >= 0 && currentIndex < PC_IPS.Length
                             ? PC_IPS[currentIndex] : "";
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
            string hn = currentIndex >= 0 && currentIndex < PC_HOSTNAMES.Length
                        ? PC_HOSTNAMES[currentIndex] : "";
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
            string expected = currentIndex >= 0 && currentIndex < PC_IPS.Length
                              ? PC_IPS[currentIndex] : "";
            ipAddressField.SetTextWithoutNotify(savedIPs[currentIndex]);
            if (ipAddressField.placeholder != null)
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text =
                    $"Enter {expected}";
            ipAddressField.Select();
        }

        // Gateway — read-only, always 192.168.1.1
        if (gatewayDisplayText != null)
            gatewayDisplayText.text = GATEWAY;

        if (gatewayField != null)
        {
            gatewayField.gameObject.SetActive(true);
            gatewayField.SetTextWithoutNotify("");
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

        // Guard: only allow saving during the ConfigureIPs task
        if (level5Manager != null && level5Manager.GetCurrentTask() != Level5Manager.TaskType.ConfigureIPs)
        {
            level5Manager.ShowValidationError("❌ NOT AVAILABLE\nPC configuration is only for Task 21\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Save rejected — current task is not ConfigureIPs");
            return;
        }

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

        isSavingInProgress       = true;
        configured[currentIndex] = true;
        savedIPs[currentIndex]   = entered;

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

            // Panel already active — update directly
            UpdatePCHeader();
            UpdateInputFields();
            isSavingInProgress = false;
            level5Manager?.UpdateTaskUI();
            Debug.Log($"Advanced to PC-{currentIndex + 1:D2}");
        }
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public void SetPingSuccess()
    {
        if (pcHeaderText != null)
            pcHeaderText.color = Color.green;
    }

    public bool AreAllConfigured()
    {
        for (int i = 0; i < 6; i++)
            if (!configured[i]) return false;
        return true;
    }

    public int GetCurrentDeviceIndex() => currentIndex;

    public bool IsDeviceConfigured(int index)
    {
        if (index >= 0 && index < 6) return configured[index];
        return false;
    }

    public void UndoDeviceConfiguration(int index)
    {
        if (index < 0 || index >= 6 || !configured[index]) return;
        configured[index]  = false;
        savedIPs[index]    = "";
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

    private int GetFirstUnconfigured()
    {
        for (int i = 0; i < 6; i++)
            if (!configured[i]) return i;
        return -1;
    }
}
