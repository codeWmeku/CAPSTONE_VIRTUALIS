using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// CLI-based Switch Configuration for Level 3 — Star Topology
/// Configures a single managed switch with VLAN 1 management IP 192.168.1.1.
///
/// CLI flow:
///   1. config t
///   2. interface vlan 1
///   3. ip address 192.168.1.1 255.255.255.0
///   4. Click SAVE → CompleteCurrentTask() → ConfigureIPs
///
/// Interface table:
///   VLAN 1  — Management (192.168.1.1)
///   Fa0/1   — PC1 (192.168.1.2)
///   Fa0/2   — PC2 (192.168.1.3)
///   Fa0/3   — PC3 (192.168.1.4)
///   Fa0/4   — PC4 (192.168.1.5)
/// </summary>
public class SwitchConfigurationLevel3 : MonoBehaviour
{
    // ── CLI Interface ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI cliPromptText;
    [SerializeField] private TMP_InputField  cliInputField;
    [SerializeField] private TextMeshProUGUI resultPanelText;
    [SerializeField] private Button          submitCommandButton;
    [SerializeField] private Button          saveButton;

    // ── Interface Table — VLAN 1 (Management) ─────────────────────────────
    [SerializeField] private TextMeshProUGUI vlan1IPAddress_Text;
    [SerializeField] private TextMeshProUGUI vlan1Status_Text;
    [SerializeField] private TextMeshProUGUI vlan1Protocol_Text;

    // ── Interface Table — Access Ports ─────────────────────────────────────
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;
    [SerializeField] private TextMeshProUGUI fa01Status_Text;
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;

    [SerializeField] private TextMeshProUGUI fa02IPAddress_Text;
    [SerializeField] private TextMeshProUGUI fa02Status_Text;
    [SerializeField] private TextMeshProUGUI fa02Protocol_Text;

    [SerializeField] private TextMeshProUGUI fa03IPAddress_Text;
    [SerializeField] private TextMeshProUGUI fa03Status_Text;
    [SerializeField] private TextMeshProUGUI fa03Protocol_Text;

    [SerializeField] private TextMeshProUGUI fa04IPAddress_Text;
    [SerializeField] private TextMeshProUGUI fa04Status_Text;
    [SerializeField] private TextMeshProUGUI fa04Protocol_Text;

    // ── Constants ──────────────────────────────────────────────────────────
    private const string SWITCH_NAME   = "SW1";
    private const string GATEWAY_IP    = "192.168.1.1";
    private const string SUBNET_MASK   = "255.255.255.0";
    private const float  SUCCESS_DURATION = 1.5f;

    private static readonly string[] PC_IPS = {
        "192.168.1.2", "192.168.1.3", "192.168.1.4", "192.168.1.5"
    };

    // ── State ──────────────────────────────────────────────────────────────
    private Level3Manager level3Manager;

    private bool isSwitchConfigured  = false;
    private bool isSavingInProgress  = false;

    // CLI state
    private bool   isInConfigMode  = false;
    private bool   isInVlanMode    = false;
    private string currentMode     = "switch>";
    private string cliOutput       = "";

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        level3Manager = FindAnyObjectByType<Level3Manager>();
        if (level3Manager == null)
            Debug.LogError("SwitchConfigurationLevel3: Level3Manager not found!");

        if (submitCommandButton != null)
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
        else
            Debug.LogError("SwitchConfigurationLevel3: Submit button not assigned!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("SwitchConfigurationLevel3: Save button not assigned!");
    }

    private void OnEnable()
    {
        ResetCLIState();
        UpdateInterfaceTable();
        Debug.Log("SwitchConfigurationLevel3.OnEnable");
    }

    // ── CLI state reset ────────────────────────────────────────────────────

    private void ResetCLIState()
    {
        isInConfigMode     = false;
        isInVlanMode       = false;
        currentMode        = "switch>";
        cliOutput          = $"{SWITCH_NAME}#\n";
        isSavingInProgress = false;

        if (cliPromptText   != null) cliPromptText.text   = cliOutput;
        if (cliInputField   != null) cliInputField.text   = "";
        if (resultPanelText != null)
        {
            resultPanelText.text  = "Ready · Type: config t";
            resultPanelText.color = new Color(1f, 1f, 0.5f);
        }
    }

    // ── Submit command ─────────────────────────────────────────────────────

    private void OnSubmitCommandClicked()
    {
        string command = cliInputField != null ? cliInputField.text.Trim().ToLower() : "";
        if (string.IsNullOrEmpty(command)) { UpdateResultPanel("Enter a command"); return; }

        cliOutput += command + "\n";
        ProcessCommand(command);
        if (cliInputField != null) cliInputField.text = "";
    }

    private void ProcessCommand(string command)
    {
        string result;

        // ── config t ──────────────────────────────────────────────────────
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode    = $"{SWITCH_NAME}(config)#";
                cliOutput     += $"{currentMode}\n";
                result         = "Entered Global Configuration Mode";
            }
            else result = "Already in configuration mode";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        if (!isInConfigMode)
        {
            UpdateResultPanel("Must start with: config t"); return;
        }

        // ── interface vlan 1 ─────────────────────────────────────────────
        if (command == "interface vlan 1" || command == "interface vlan1")
        {
            if (!isInVlanMode)
            {
                isInVlanMode = true;
                currentMode  = $"{SWITCH_NAME}(config-if)#";
                cliOutput   += $"{currentMode}\n";
                result       = "Entered VLAN 1 Interface Mode\n(Management interface for this switch)";
            }
            else result = "Already in VLAN 1 interface mode";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        if (!isInVlanMode)
        {
            UpdateResultPanel("Must select interface first\nType: interface vlan 1"); return;
        }

        // ── ip address ───────────────────────────────────────────────────
        if (command.StartsWith("ip address"))
        {
            result = ValidateIPCommand(command);
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        UpdateResultPanel("Unknown command\nValid: config t · interface vlan 1 · ip address");
        UpdateCLIDisplay();
    }

    private string ValidateIPCommand(string command)
    {
        string[] parts = command.Split(' ');
        if (parts.Length != 4 || parts[0] != "ip" || parts[1] != "address")
            return $"Invalid syntax\nFormat: ip address {GATEWAY_IP} {SUBNET_MASK}";

        string inputIP   = parts[2].Trim();
        string inputMask = parts[3].Trim();

        if (inputIP != GATEWAY_IP)
            return $"Wrong IP\nEntered: {inputIP}\nCorrect: {GATEWAY_IP}";

        if (inputMask != SUBNET_MASK)
            return $"Wrong subnet mask\nEntered: {inputMask}\nCorrect: {SUBNET_MASK}";

        isSwitchConfigured = true;
        cliOutput += $"{currentMode}\n";
        UpdateInterfaceTable();

        return $"VLAN 1 Configured\nIP: {GATEWAY_IP}\nMask: {SUBNET_MASK}\n\nClick SAVE to apply";
    }

    // ── Save ───────────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress) return;

        if (!isSwitchConfigured)
        {
            UpdateResultPanel("Switch not configured yet\n" +
                              "Steps: config t → interface vlan 1 → ip address ... → SAVE");
            return;
        }

        isSavingInProgress = true;
        UpdateResultPanel($"✓ Switch Configured\nVLAN 1: {GATEWAY_IP}");
        level3Manager?.ShowValidationSuccess($"Switch Configured\nVLAN 1: {GATEWAY_IP}");

        // Notify Level3Manager flag
        level3Manager?.SetSwitchConfigured(true);

        // Let PCConfigurationLevel3 know the gateway is now available
        PCConfigurationLevel3 pcConfig = FindAnyObjectByType<PCConfigurationLevel3>();
        pcConfig?.RefreshGatewayFieldVisibility();

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_DURATION);
        level3Manager?.CompleteCurrentTask();
        Debug.Log("SwitchConfigurationLevel3: Task completed");
    }

    // ── Interface table ────────────────────────────────────────────────────

    public void UpdateInterfaceTable()
    {
        // VLAN 1 — Management
        UpdateRow(vlan1IPAddress_Text, vlan1Status_Text, vlan1Protocol_Text,
                  isSwitchConfigured, GATEWAY_IP);

        // Access ports — reflect PC configuration state
        PCConfigurationLevel3 pcConfig = FindAnyObjectByType<PCConfigurationLevel3>();
        bool[] pcReady = {
            pcConfig != null && pcConfig.IsPC1Configured(),
            pcConfig != null && pcConfig.IsPC2Configured(),
            pcConfig != null && pcConfig.IsPC3Configured(),
            pcConfig != null && pcConfig.IsPC4Configured()
        };

        TextMeshProUGUI[][] portFields = {
            new[] { fa01IPAddress_Text, fa01Status_Text, fa01Protocol_Text },
            new[] { fa02IPAddress_Text, fa02Status_Text, fa02Protocol_Text },
            new[] { fa03IPAddress_Text, fa03Status_Text, fa03Protocol_Text },
            new[] { fa04IPAddress_Text, fa04Status_Text, fa04Protocol_Text }
        };

        for (int i = 0; i < 4; i++)
            UpdateRow(portFields[i][0], portFields[i][1], portFields[i][2],
                      isSwitchConfigured && pcReady[i], PC_IPS[i]);
    }

    private void UpdateRow(TextMeshProUGUI ipText, TextMeshProUGUI statusText,
                           TextMeshProUGUI protocolText, bool configured, string ip)
    {
        if (ipText != null)
        {
            ipText.text  = configured ? ip          : "unassigned";
            ipText.color = configured ? Color.green : Color.white;
        }
        if (statusText != null)
        {
            statusText.text  = configured ? "UP"   : "down";
            statusText.color = configured ? Color.green : Color.red;
        }
        if (protocolText != null)
        {
            protocolText.text  = configured ? "UP"   : "down";
            protocolText.color = configured ? Color.green : Color.red;
        }
    }

    // ── Result panel ───────────────────────────────────────────────────────

    private void UpdateResultPanel(string message)
    {
        if (resultPanelText == null) return;
        resultPanelText.text = message;

        if (message.StartsWith("✓") || message.StartsWith("VLAN 1 Configured") ||
            message.StartsWith("Entered"))
            resultPanelText.color = Color.green;
        else if (message.StartsWith("Wrong") || message.StartsWith("Invalid") ||
                 message.StartsWith("Must")  || message.StartsWith("Unknown") ||
                 message.StartsWith("Switch not"))
            resultPanelText.color = Color.red;
        else
            resultPanelText.color = new Color(1f, 1f, 0.5f);
    }

    private void UpdateCLIDisplay()
    {
        if (cliPromptText != null)
            cliPromptText.text = cliOutput;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public bool IsSwitchConfigured() => isSwitchConfigured;

    public string GetConfiguredManagementIP() => isSwitchConfigured ? GATEWAY_IP : "";

    public string GetConfiguredGatewayIP() => GetConfiguredManagementIP();

    public void ClearConfigurationFields()
    {
        isSwitchConfigured = false;
        ResetCLIState();
        UpdateInterfaceTable();
        Debug.Log("SwitchConfigurationLevel3: Cleared");
    }

    public void ResetForRetry()
    {
        isSwitchConfigured = false;
        ResetCLIState();
        UpdateInterfaceTable();
        Debug.Log("SwitchConfigurationLevel3: Reset for retry");
    }
}
