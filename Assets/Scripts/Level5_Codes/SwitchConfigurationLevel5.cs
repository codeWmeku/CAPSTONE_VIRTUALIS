using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// CLI-based Switch Configuration for Level 5 — Tree Topology
/// Configures 4 managed switches with VLAN 1 management IPs.
/// Auto-cycles through switches after each save.
///
/// Tree Topology — all on 192.168.1.0/24:
///   Main Switch    → VLAN 1: 192.168.1.1  (core uplink hub)
///   Admin Switch   → VLAN 1: 192.168.1.2  (PC1, PC2)
///   Lab Switch     → VLAN 1: 192.168.1.3  (PC3, PC4)
///   Library Switch → VLAN 1: 192.168.1.4  (PC5, PC6)
///
/// CLI flow per switch:
///   1. config t
///   2. interface vlan 1
///   3. ip address 192.168.1.x 255.255.255.0
///   4. Click SAVE → advances to next switch
///
/// After all 4 switches saved → CompleteCurrentTask() → ConfigureIPs
/// </summary>
public class SwitchConfigurationLevel5 : MonoBehaviour
{
    // ── CLI Interface ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI cliPromptText;
    [SerializeField] private TMP_InputField  cliInputField;
    [SerializeField] private TextMeshProUGUI resultPanelText;
    [SerializeField] private Button          submitCommandButton;
    [SerializeField] private Button          saveButton;

    // ── Switch Header ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI switchHeaderText;

    // ── Interface Table — VLAN 1 rows (one per switch) ────────────────────
    [SerializeField] private TextMeshProUGUI main_vlan1_IP_Text;
    [SerializeField] private TextMeshProUGUI main_vlan1_Status_Text;
    [SerializeField] private TextMeshProUGUI main_vlan1_Protocol_Text;

    [SerializeField] private TextMeshProUGUI admin_vlan1_IP_Text;
    [SerializeField] private TextMeshProUGUI admin_vlan1_Status_Text;
    [SerializeField] private TextMeshProUGUI admin_vlan1_Protocol_Text;

    [SerializeField] private TextMeshProUGUI lab_vlan1_IP_Text;
    [SerializeField] private TextMeshProUGUI lab_vlan1_Status_Text;
    [SerializeField] private TextMeshProUGUI lab_vlan1_Protocol_Text;

    [SerializeField] private TextMeshProUGUI library_vlan1_IP_Text;
    [SerializeField] private TextMeshProUGUI library_vlan1_Status_Text;
    [SerializeField] private TextMeshProUGUI library_vlan1_Protocol_Text;

    // ── Constants ──────────────────────────────────────────────────────────
    private static readonly string[] SWITCH_LABELS = {
        "Main Switch", "Admin Switch", "Lab Switch", "Library Switch"
    };

    private static readonly string[] SWITCH_NAMES = {
        "CCSE-MAIN-SW", "CCSE-ADMIN-SW", "CCSE-LAB-SW", "CCSE-LIB-SW"
    };

    private static readonly string[] SWITCH_IPS = {
        "192.168.1.1", "192.168.1.2", "192.168.1.3", "192.168.1.4"
    };

    private static readonly Color[] SWITCH_COLORS = {
        new Color(0.2f, 0.8f, 1f,  1f),   // Main:    Cyan
        new Color(1f,   0.6f, 0.2f, 1f),   // Admin:   Orange
        new Color(0.2f, 1f,   0.6f, 1f),   // Lab:     Green
        new Color(1f,   0.2f, 0.6f, 1f)    // Library: Magenta
    };

    private const string SUBNET_MASK      = "255.255.255.0";
    private const float  SUCCESS_DURATION = 1.5f;
    private const float  MARQUEE_SPEED    = 0.03f;
    private const float  MARQUEE_PAUSE    = 1.2f;

    // ── State ──────────────────────────────────────────────────────────────
    private Level5Manager level5Manager;

    private int    currentSwitchIndex  = 0;
    private bool[] switchConfigured    = new bool[4];
    private bool   isSavingInProgress  = false;

    // CLI state
    private bool   isInConfigMode      = false;
    private bool   isInVlanMode        = false;
    private string currentMode         = "switch>";
    private string cliOutput           = "";

    private Coroutine marqueeCoroutine = null;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        level5Manager = FindAnyObjectByType<Level5Manager>();
        if (level5Manager == null)
            Debug.LogError("SwitchConfigurationLevel5: Level5Manager not found!");

        if (submitCommandButton != null)
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
        else
            Debug.LogError("SwitchConfigurationLevel5: Submit button not assigned!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("SwitchConfigurationLevel5: Save button not assigned!");
    }

    private void OnEnable()
    {
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = $"{SWITCH_NAMES[currentSwitchIndex]}#\n";
            cliPromptText.text = cliOutput;
        }
    }

    // ── Public open method ─────────────────────────────────────────────────

    /// <summary>
    /// Called by Level5Manager when Configure button is tapped for switch config tasks.
    /// Sets the current switch index and activates the panel.
    /// </summary>
    public void OpenConfiguration()
    {
        Debug.Log("SwitchConfigurationLevel5: OpenConfiguration() called");

        // Find first unconfigured switch
        currentSwitchIndex = 0;
        for (int i = 0; i < 4; i++)
        {
            if (!switchConfigured[i]) { currentSwitchIndex = i; break; }
        }

        // Set header + reset CLI before activating
        UpdateSwitchHeader();
        ResetCLIState();
        UpdateInterfaceTable();

        gameObject.SetActive(true);
        Debug.Log($"Switch config panel opened for {SWITCH_LABELS[currentSwitchIndex]}");
    }

    // ── Header ─────────────────────────────────────────────────────────────

    private void UpdateSwitchHeader()
    {
        if (switchHeaderText == null) return;
        switchHeaderText.text  = $"Configuring {SWITCH_LABELS[currentSwitchIndex]}\n(VLAN 1: {SWITCH_IPS[currentSwitchIndex]})";
        switchHeaderText.color = SWITCH_COLORS[currentSwitchIndex];
    }

    // ── CLI state ──────────────────────────────────────────────────────────

    private void ResetCLIState()
    {
        isInConfigMode    = false;
        isInVlanMode      = false;
        currentMode       = "switch>";
        cliOutput         = $"{SWITCH_NAMES[currentSwitchIndex]}#\n";
        isSavingInProgress = false;

        if (cliPromptText  != null) cliPromptText.text  = cliOutput;
        if (cliInputField  != null) cliInputField.text  = "";
        if (resultPanelText != null)
        {
            resultPanelText.text  = "Ready · Type: config t";
            resultPanelText.color = Color.white;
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

        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode    = $"{SWITCH_NAMES[currentSwitchIndex]}(config)#";
                cliOutput     += $"{currentMode}\n";
                result         = $"Entered Global Configuration Mode";
            }
            else result = "Already in configuration mode";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        if (!isInConfigMode)
        {
            UpdateResultPanel("Must start with: config t"); return;
        }

        if (command == "interface vlan 1" || command == "interface vlan1")
        {
            if (!isInVlanMode)
            {
                isInVlanMode = true;
                currentMode  = $"{SWITCH_NAMES[currentSwitchIndex]}(config-if)#";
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
            return $"Invalid syntax\nFormat: ip address {SWITCH_IPS[currentSwitchIndex]} {SUBNET_MASK}";

        string inputIP   = parts[2].Trim();
        string inputMask = parts[3].Trim();
        string expected  = SWITCH_IPS[currentSwitchIndex];

        if (inputIP != expected)
            return $"Wrong IP\nEntered: {inputIP}\nCorrect: {expected}";

        if (inputMask != SUBNET_MASK)
            return $"Wrong subnet mask\nEntered: {inputMask}\nCorrect: {SUBNET_MASK}";

        // Mark configured
        switchConfigured[currentSwitchIndex] = true;
        cliOutput += $"{currentMode}\n";
        UpdateInterfaceTable();

        return $"VLAN 1 Configured\nIP: {expected}\nMask: {SUBNET_MASK}\n\nClick SAVE to apply";
    }

    // ── Save ───────────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress) return;

        if (!switchConfigured[currentSwitchIndex])
        {
            UpdateResultPanel($"{SWITCH_LABELS[currentSwitchIndex]} not configured yet\n" +
                              "Steps: config t → interface vlan 1 → ip address ... → SAVE");
            return;
        }

        isSavingInProgress = true;

        level5Manager?.ShowValidationSuccess(
            $"{SWITCH_LABELS[currentSwitchIndex]} Configured\nVLAN 1: {SWITCH_IPS[currentSwitchIndex]}");

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_DURATION);

        int configuredCount = 0;
        for (int i = 0; i < 4; i++)
            if (switchConfigured[i]) configuredCount++;

        if (configuredCount >= 4)
        {
            Debug.Log("All 4 switches configured — completing task");
            isSavingInProgress = false;
            level5Manager?.CompleteCurrentTask();
        }
        else
        {
            // Advance to next unconfigured switch
            for (int i = 0; i < 4; i++)
            {
                if (!switchConfigured[i])
                {
                    currentSwitchIndex = i;
                    ResetCLIState();
                    UpdateSwitchHeader();
                    UpdateInterfaceTable();
                    isSavingInProgress = false;
                    Debug.Log($"Advanced to {SWITCH_LABELS[currentSwitchIndex]}");
                    break;
                }
            }
        }
    }

    // ── Interface table ────────────────────────────────────────────────────

    public void UpdateInterfaceTable()
    {
        UpdateRow(main_vlan1_IP_Text,    main_vlan1_Status_Text,    main_vlan1_Protocol_Text,
                  switchConfigured[0], SWITCH_IPS[0]);
        UpdateRow(admin_vlan1_IP_Text,   admin_vlan1_Status_Text,   admin_vlan1_Protocol_Text,
                  switchConfigured[1], SWITCH_IPS[1]);
        UpdateRow(lab_vlan1_IP_Text,     lab_vlan1_Status_Text,     lab_vlan1_Protocol_Text,
                  switchConfigured[2], SWITCH_IPS[2]);
        UpdateRow(library_vlan1_IP_Text, library_vlan1_Status_Text, library_vlan1_Protocol_Text,
                  switchConfigured[3], SWITCH_IPS[3]);
    }

    private void UpdateRow(TextMeshProUGUI ipText, TextMeshProUGUI statusText,
                           TextMeshProUGUI protocolText, bool configured, string ip)
    {
        Color up   = Color.green;
        Color down = Color.red;

        if (ipText != null)
        {
            ipText.text  = configured ? ip : "unassigned";
            ipText.color = configured ? up : Color.white;
        }
        if (statusText != null)
        {
            statusText.text  = configured ? "UP" : "down";
            statusText.color = configured ? up : down;
        }
        if (protocolText != null)
        {
            protocolText.text  = configured ? "UP" : "down";
            protocolText.color = configured ? up : down;
        }
    }

    // ── Result panel (marquee) ─────────────────────────────────────────────

    private void UpdateResultPanel(string message)
    {
        if (resultPanelText == null) return;

        string single = message
            .Replace("\r\n", " · ").Replace("\n", " · ")
            .Replace("  ", " ").Trim();

        resultPanelText.color = message.StartsWith("VLAN 1 Configured") || message.StartsWith("All") || message.StartsWith("Entered")
            ? Color.green
            : message.StartsWith("Wrong") || message.StartsWith("Invalid") || message.StartsWith("Must") || message.StartsWith("Unknown")
                ? Color.red
                : new Color(1f, 1f, 0.5f);

        if (marqueeCoroutine != null) StopCoroutine(marqueeCoroutine);
        marqueeCoroutine = StartCoroutine(MarqueeText(single));
    }

    private IEnumerator MarqueeText(string text)
    {
        resultPanelText.text = "";
        foreach (char c in text)
        {
            resultPanelText.text += c;
            yield return new WaitForSeconds(MARQUEE_SPEED);
        }
        yield return new WaitForSeconds(MARQUEE_PAUSE);

        string padded = text + "   ";
        while (true)
        {
            for (int i = 0; i < padded.Length; i++)
            {
                resultPanelText.text = padded.Substring(i);
                yield return new WaitForSeconds(MARQUEE_SPEED);
            }
            resultPanelText.text = "";
            yield return new WaitForSeconds(MARQUEE_PAUSE * 0.5f);

            resultPanelText.text = "";
            foreach (char c in text)
            {
                resultPanelText.text += c;
                yield return new WaitForSeconds(MARQUEE_SPEED);
            }
            yield return new WaitForSeconds(MARQUEE_PAUSE);
        }
    }

    private void UpdateCLIDisplay()
    {
        if (cliPromptText != null)
            cliPromptText.text = cliOutput;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public bool IsSwitchConfigured(int index)
    {
        if (index >= 0 && index < 4) return switchConfigured[index];
        return false;
    }

    public bool AreAllSwitchesConfigured()
    {
        for (int i = 0; i < 4; i++)
            if (!switchConfigured[i]) return false;
        return true;
    }

    public void ResetSwitchConfig(int index)
    {
        if (index >= 0 && index < 4)
        {
            switchConfigured[index] = false;
            UpdateInterfaceTable();
        }
    }

    public void ResetForRetry()
    {
        for (int i = 0; i < 4; i++)
            switchConfigured[i] = false;
        currentSwitchIndex = 0;
        isSavingInProgress = false;
        ResetCLIState();
        UpdateInterfaceTable();
        Debug.Log("SwitchConfigurationLevel5 reset");
    }
}
