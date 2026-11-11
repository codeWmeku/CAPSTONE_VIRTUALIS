using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Router Configuration for Level 1.
///
/// Interface layout:
///   G0/0  — LAN gateway (user configures: 192.168.1.1/24)
///   Fa0/1 — PC-side port (read-only, UP when Router→PC cable is connected)
///
/// Fa0/0 (uplink from WiFi/ISP) is intentionally not shown — it is a WAN
/// port that students do not need to configure in this scenario.
///
/// CLI flow:
///   1. config t
///   2. interface g0/0
///   3. ip address 192.168.1.1 255.255.255.0
///   4. Click SAVE
/// </summary>
public class RouterConfiguration : MonoBehaviour
{
    // ── CLI Interface ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI cliPromptText;
    [SerializeField] private TMP_InputField  cliInputField;
    [SerializeField] private TextMeshProUGUI resultPanelText;
    [SerializeField] private Button          submitCommandButton;
    [SerializeField] private Button          saveButton;

    // ── Interface Table — G0/0 (LAN gateway, user-configured) ─────────────
    [SerializeField] private TextMeshProUGUI g00IPAddress_Text;
    [SerializeField] private TextMeshProUGUI g00Status_Text;
    [SerializeField] private TextMeshProUGUI g00Protocol_Text;

    // ── Interface Table — Fa0/1 (PC-side, read-only) ──────────────────────
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;
    [SerializeField] private TextMeshProUGUI fa01Status_Text;
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;

    // ── Constants ──────────────────────────────────────────────────────────
    private const string ROUTER_NAME      = "CCSE-ROUTER-01";
    private const string VALID_G00_IP     = "192.168.1.1";
    private const string VALID_SUBNET     = "255.255.255.0";
    private const float  SUCCESS_DURATION = 0.8f;

    // ── State ──────────────────────────────────────────────────────────────
    private Level1Manager level1Manager;

    private bool isRouterConfigured  = false;
    private bool isSavingInProgress  = false;

    // CLI state
    private bool   isInConfigMode    = false;
    private bool   isInInterfaceMode = false;
    private string currentMode       = "router>";
    private string cliOutput         = "";

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();

        if (level1Manager == null)
            Debug.LogError("RouterConfiguration: Level1Manager not found!");

        if (submitCommandButton != null)
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
        else
            Debug.LogError("RouterConfiguration: Submit button not assigned!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("RouterConfiguration: Save button not assigned!");

        InitializePanel();
    }

    private void OnEnable()
    {
        // Reset CLI output on first open
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = $"{ROUTER_NAME}#\n";
            cliPromptText.text = cliOutput;
        }
        UpdateInterfacesTable();
    }

    private void InitializePanel()
    {
        // G0/0 — will be configured by user
        SetCell(g00IPAddress_Text, "unassigned", Color.white);
        SetCell(g00Status_Text,    "down",       Color.red);
        SetCell(g00Protocol_Text,  "down",       Color.red);

        // Fa0/1 — PC-side, depends on cable
        SetCell(fa01IPAddress_Text, "unassigned", Color.white);
        SetCell(fa01Status_Text,    "down",       Color.red);
        SetCell(fa01Protocol_Text,  "down",       Color.red);
    }

    // ── Submit command ─────────────────────────────────────────────────────

    private void OnSubmitCommandClicked()
    {
        if (cliInputField == null) return;

        string command = cliInputField.text.Trim().ToLower();
        cliInputField.text = "";

        if (string.IsNullOrEmpty(command))
        {
            UpdateResultPanel("Please enter a command", Color.yellow);
            return;
        }

        ProcessCommand(command);
        UpdateInterfacesTable();
    }

    private void ProcessCommand(string command)
    {
        cliOutput += $"{currentMode} {command}\n";
        string result;

        // ── config t ──────────────────────────────────────────────────────
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode    = "router(config)#";
                cliOutput     += $"{currentMode}\n";
                result         = "✓ Entered Global Configuration Mode";
            }
            else result = "❌ Already in configuration mode";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        if (!isInConfigMode)
        {
            UpdateResultPanel("❌ Must start with: config t"); return;
        }

        // ── interface g0/0 ────────────────────────────────────────────────
        if (command == "interface g0/0" || command == "interface gigabitethernet 0/0" ||
            command == "interface gi0/0")
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode       = "router(config-if)#";
                cliOutput        += $"{currentMode}\n";
                result            = "✓ Entered Interface G0/0 Mode\n(LAN gateway interface)";
            }
            else result = "❌ Already in interface mode";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        if (!isInInterfaceMode)
        {
            UpdateResultPanel("❌ Must select interface first\nType: interface g0/0"); return;
        }

        // ── ip address ───────────────────────────────────────────────────
        if (command.StartsWith("ip address"))
        {
            result = ValidateIPCommand(command);
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        // ── exit ──────────────────────────────────────────────────────────
        if (command == "exit")
        {
            if (isInInterfaceMode)
            {
                isInInterfaceMode = false;
                currentMode       = "router(config)#";
                cliOutput        += $"{currentMode}\n";
                result            = "✓ Exited Interface Mode";
            }
            else
            {
                isInConfigMode = false;
                currentMode    = "router#";
                cliOutput     += $"{currentMode}\n";
                result         = "✓ Exited Configuration Mode";
            }
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        // ── help ──────────────────────────────────────────────────────────
        if (command == "help")
        {
            result = "CONFIGURATION STEPS:\n\n" +
                     "1. config t\n" +
                     "2. interface g0/0\n" +
                     $"3. ip address {VALID_G00_IP} {VALID_SUBNET}\n\n" +
                     "Then click Save";
            UpdateCLIDisplay(); UpdateResultPanel(result); return;
        }

        UpdateResultPanel("❌ Unknown command — type: help");
        UpdateCLIDisplay();
    }

    private string ValidateIPCommand(string command)
    {
        string[] parts = command.Split(' ');
        if (parts.Length != 4 || parts[0] != "ip" || parts[1] != "address")
            return $"❌ Invalid syntax\nFormat: ip address {VALID_G00_IP} {VALID_SUBNET}";

        string ip   = parts[2].Trim();
        string mask = parts[3].Trim();

        if (!IsValidIP(ip))   return $"❌ Invalid IP address: {ip}";
        if (!IsValidIP(mask)) return $"❌ Invalid subnet mask: {mask}";

        if (ip != VALID_G00_IP)
            return $"❌ Wrong IP\nEntered: {ip}\nCorrect: {VALID_G00_IP}";
        if (mask != VALID_SUBNET)
            return $"❌ Wrong subnet mask\nEntered: {mask}\nCorrect: {VALID_SUBNET}";

        // Success
        isRouterConfigured = true;
        cliOutput += $"✓ Interface G0/0 configured\n{currentMode}\n";
        Debug.Log($"RouterConfiguration: G0/0 configured — {ip} {mask}");
        return $"✓ G0/0 Configured\nIP: {ip}\nMask: {mask}\n\nClick SAVE to apply";
    }

    private bool IsValidIP(string ip)
    {
        string[] p = ip.Split('.');
        if (p.Length != 4) return false;
        foreach (string s in p)
            if (!int.TryParse(s, out int n) || n < 0 || n > 255) return false;
        return true;
    }

    // ── Save ───────────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress) return;

        if (!isRouterConfigured)
        {
            UpdateResultPanel("❌ G0/0 not configured\n\nSteps: config t → interface g0/0\n→ ip address 192.168.1.1 255.255.255.0 → SAVE");
            level1Manager?.ShowValidationError("Router G0/0 not configured yet");
            return;
        }

        isSavingInProgress = true;
        UpdateResultPanel($"✓ Router Configured\nG0/0: {VALID_G00_IP}");
        level1Manager?.ShowValidationSuccess($"✓ Router Configured\nG0/0: {VALID_G00_IP}");
        level1Manager?.SetRouterConfigured(true);

        if (SessionManager.Instance != null)
            SessionManager.Instance.SaveRouterConfiguration(VALID_G00_IP);

        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        pcConfig?.RefreshGatewayFieldVisibility();

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_DURATION);
        level1Manager?.AdvanceTaskPublic();
    }

    // ── Interface table ────────────────────────────────────────────────────

    private void UpdateInterfacesTable()
    {
        // G0/0 — user-configured LAN gateway
        if (isRouterConfigured)
        {
            SetCell(g00IPAddress_Text, VALID_G00_IP, Color.green);
            SetCell(g00Status_Text,    "UP",         Color.green);
            SetCell(g00Protocol_Text,  "UP",         Color.green);
        }
        else if (isInInterfaceMode)
        {
            SetCell(g00IPAddress_Text, "configuring...", Color.yellow);
            SetCell(g00Status_Text,    "config",         Color.yellow);
            SetCell(g00Protocol_Text,  "config",         Color.yellow);
        }
        else
        {
            SetCell(g00IPAddress_Text, "unassigned", Color.white);
            SetCell(g00Status_Text,    "down",       Color.red);
            SetCell(g00Protocol_Text,  "down",       Color.red);
        }

        // Fa0/1 — PC-side, UP only when the PC has been configured with an IP
        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        bool pcConfigured = pcConfig != null && pcConfig.IsPCConfigured();
        string pcIP = pcConfigured && pcConfig != null ? pcConfig.GetConfiguredIP() : "unassigned";
        SetCell(fa01IPAddress_Text, pcIP,                      pcConfigured ? Color.green : Color.white);
        SetCell(fa01Status_Text,    pcConfigured ? "UP" : "down", pcConfigured ? Color.green : Color.red);
        SetCell(fa01Protocol_Text,  pcConfigured ? "UP" : "down", pcConfigured ? Color.green : Color.red);
    }

    private void SetCell(TextMeshProUGUI cell, string text, Color color)
    {
        if (cell == null) return;
        cell.text  = text;
        cell.color = color;
    }

    // ── CLI helpers ────────────────────────────────────────────────────────

    private void UpdateCLIDisplay()
    {
        if (cliPromptText == null) return;
        cliPromptText.text = cliOutput;
        Canvas.ForceUpdateCanvases();
        ScrollRect sr = cliPromptText.GetComponentInParent<ScrollRect>();
        if (sr != null) sr.verticalNormalizedPosition = 0f;
    }

    private void UpdateResultPanel(string message)
    {
        if (resultPanelText == null) return;
        resultPanelText.text = message;

        if (message.StartsWith("✓"))
            resultPanelText.color = Color.green;
        else if (message.StartsWith("❌"))
            resultPanelText.color = Color.red;
        else
            resultPanelText.color = new Color(1f, 1f, 0.5f);
    }

    private void UpdateResultPanel(string message, Color color)
    {
        if (resultPanelText == null) return;
        resultPanelText.text  = message;
        resultPanelText.color = color;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public bool IsRouterConfigured() => isRouterConfigured;

    /// <summary>
    /// Called by PCConfiguration when the PC is saved — refreshes the
    /// Fa0/1 row to show the PC's configured IP and UP status.
    /// </summary>
    public void RefreshInterfaceTable()
    {
        UpdateInterfacesTable();
    }

    public void ClearConfigurationFields()
    {
        isRouterConfigured = false;
        isInConfigMode     = false;
        isInInterfaceMode  = false;
        isSavingInProgress = false;
        currentMode        = "router>";
        cliOutput          = $"{ROUTER_NAME}#\n";

        if (cliPromptText  != null) cliPromptText.text  = cliOutput;
        if (cliInputField  != null) cliInputField.text  = "";
        if (resultPanelText != null) { resultPanelText.text = "Ready · Type: config t"; resultPanelText.color = Color.white; }

        UpdateInterfacesTable();

        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        pcConfig?.ResetGatewayFieldVisibility();

        Debug.Log("RouterConfiguration: Cleared");
    }
}
