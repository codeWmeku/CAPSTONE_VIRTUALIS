using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// CLI-based Router Configuration for Level 4 Task 13 (ConfigureRouters)
/// Configures 3 Routers in a mesh topology, each with interface G0/0.
/// Auto-cycles through routers — after saving each config, moves to next unconfigured router.
///
/// Mesh Topology:
/// - Router 1: G0/0 = 192.168.1.1 (Subnet 1 gateway)
/// - Router 2: G0/0 = 192.168.2.1 (Subnet 2 gateway)
/// - Router 3: G0/0 = 192.168.3.1 (Subnet 3 gateway)
///
/// CLI flow per router:
///   1. config t
///   2. interface g0/0
///   3. ip address 192.168.x.1 255.255.255.0
///   4. Click SAVE to confirm and advance to next router
///
/// After all 3 routers are saved, calls CompleteCurrentTask() → advances to ConfigureIPs (PC config).
/// </summary>
public class RouterConfigurationLevel4 : MonoBehaviour
{
    // ── CLI Interface ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI cliPromptText;       // CLI command output display
    [SerializeField] private TMP_InputField cliInputField;        // User command input
    [SerializeField] private TextMeshProUGUI resultPanelText;     // Result/feedback display
    [SerializeField] private Button submitCommandButton;          // Send/submit command button
    [SerializeField] private Button saveButton;                  // Save/confirm configuration button

    // ── Router Header ──────────────────────────────────────────────────────
    [SerializeField] private TextMeshProUGUI routerHeaderText;   // Shows "Router 1", "Router 2", "Router 3"

    // ── Interface Table — Router 1 G0/0 ────────────────────────────────────
    [SerializeField] private TextMeshProUGUI r1_g00_IP_Text;
    [SerializeField] private TextMeshProUGUI r1_g00_Status_Text;
    [SerializeField] private TextMeshProUGUI r1_g00_Protocol_Text;

    // ── Interface Table — Router 2 G0/0 ────────────────────────────────────
    [SerializeField] private TextMeshProUGUI r2_g00_IP_Text;
    [SerializeField] private TextMeshProUGUI r2_g00_Status_Text;
    [SerializeField] private TextMeshProUGUI r2_g00_Protocol_Text;

    // ── Interface Table — Router 3 G0/0 ────────────────────────────────────
    [SerializeField] private TextMeshProUGUI r3_g00_IP_Text;
    [SerializeField] private TextMeshProUGUI r3_g00_Protocol_Text;
    [SerializeField] private TextMeshProUGUI r3_g00_Status_Text;

    // ── Interface Table — PC 1 Fa0/0 (connected to Router 1) ─────────────────
    [SerializeField] private TextMeshProUGUI pc1_fa00_IP_Text;
    [SerializeField] private TextMeshProUGUI pc1_fa00_Status_Text;
    [SerializeField] private TextMeshProUGUI pc1_fa00_Protocol_Text;

    // ── Interface Table — PC 2 Fa0/0 (connected to Router 2) ─────────────────
    [SerializeField] private TextMeshProUGUI pc2_fa00_IP_Text;
    [SerializeField] private TextMeshProUGUI pc2_fa00_Status_Text;
    [SerializeField] private TextMeshProUGUI pc2_fa00_Protocol_Text;

    // ── Interface Table — PC 3 Fa0/0 (connected to Router 3) ─────────────────
    [SerializeField] private TextMeshProUGUI pc3_fa00_IP_Text;
    [SerializeField] private TextMeshProUGUI pc3_fa00_Status_Text;
    [SerializeField] private TextMeshProUGUI pc3_fa00_Protocol_Text;

    private Level4Manager level4Manager;

    // ── Router data ────────────────────────────────────────────────────────
    private string[] routerNames   = new string[] { "CCSE-ROUTER-01", "CCSE-ROUTER-02", "CCSE-ROUTER-03" };
    private string[] routerLabels   = new string[] { "Router 1", "Router 2", "Router 3" };
    private string[] routerIPs      = new string[] { "192.168.1.1", "192.168.2.1", "192.168.3.1" };
    private string[] pcIPs          = new string[] { "192.168.1.10", "192.168.2.10", "192.168.3.10" };
    private const  string SUBNET_MASK = "255.255.255.0";

    // ── State tracking ─────────────────────────────────────────────────────
    private int   currentRouterIndex  = 0;
    private bool[] routerConfigured    = new bool[3];
    private bool  isSavingInProgress   = false;

    // CLI state
    private bool  isInConfigMode     = false;
    private bool  isInInterfaceMode  = false;
    private string currentMode       = "router>";
    private string cliOutput          = "";

    private const float SUCCESS_MESSAGE_DURATION = 2f;

    private void Start()
    {
        level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager == null)
        {
            Debug.LogError("RouterConfigurationLevel4: Level4Manager not found!");
            return;
        }

        if (submitCommandButton != null)
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
        else
            Debug.LogError("RouterConfigurationLevel4: Submit button not assigned!");

        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);
        else
            Debug.LogError("RouterConfigurationLevel4: Save button not assigned!");

        // Initialize interface table to "down" state (but don't call InitializePanel
        // which would reset routerConfigured — OpenConfiguration handles full setup)
        InitializeInterfaceTableDefaults();
    }

    /// <summary>
    /// Called by Unity every time the panel becomes active.
    /// Ensures the header is always correct when visible.
    /// </summary>
    private void OnEnable()
    {
        // Update header AND interface table when panel becomes visible
        // This ensures PC rows show UP if PCs were configured while panel was closed
        UpdateRouterHeader();
        UpdateInterfaceTable();
    }

    /// <summary>
    /// Set all interface table cells to their default "down" state.
    /// </summary>
    private void InitializeInterfaceTableDefaults()
    {
        for (int i = 0; i < 3; i++)
            routerConfigured[i] = false;

        // Router 1 G0/0
        SetInterfaceCell(r1_g00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(r1_g00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(r1_g00_Protocol_Text, "down",       Color.red);

        // Router 2 G0/0
        SetInterfaceCell(r2_g00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(r2_g00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(r2_g00_Protocol_Text, "down",       Color.red);

        // Router 3 G0/0
        SetInterfaceCell(r3_g00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(r3_g00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(r3_g00_Protocol_Text, "down",       Color.red);

        // PC 1 Fa0/0
        SetInterfaceCell(pc1_fa00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(pc1_fa00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(pc1_fa00_Protocol_Text, "down",       Color.red);

        // PC 2 Fa0/0
        SetInterfaceCell(pc2_fa00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(pc2_fa00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(pc2_fa00_Protocol_Text, "down",       Color.red);

        // PC 3 Fa0/0
        SetInterfaceCell(pc3_fa00_IP_Text,       "unassigned", Color.white);
        SetInterfaceCell(pc3_fa00_Status_Text,   "down",       Color.red);
        SetInterfaceCell(pc3_fa00_Protocol_Text, "down",       Color.red);

        currentRouterIndex = 0;
        Debug.Log("RouterConfigurationLevel4: Interface table defaults set");
    }

    /// <summary>
    /// Called by Level4Manager.OnConfigureButtonClicked when task is ConfigureRouters.
    /// Opens the panel and starts from the first unconfigured router.
    /// </summary>
    public void OpenConfiguration()
    {
        Debug.Log("RouterConfigurationLevel4: OpenConfiguration() called");

        // Activate the panel FIRST so TextMeshProUGUI components initialize
        gameObject.SetActive(true);

        // Find first unconfigured router
        currentRouterIndex = 0;
        for (int i = 0; i < 3; i++)
        {
            if (!routerConfigured[i])
            {
                currentRouterIndex = i;
                break;
            }
        }

        ResetCLIState();
        UpdateRouterHeader();
        UpdateInterfaceTable();

        Debug.Log($"Router configuration panel opened for {routerLabels[currentRouterIndex]}");
    }

    private void SetInterfaceCell(TextMeshProUGUI cell, string text, Color color)
    {
        if (cell != null)
        {
            cell.text = text;
            cell.color = color;
        }
    }

    // ── CLI state management ────────────────────────────────────────────────

    private void ResetCLIState()
    {
        isInConfigMode    = false;
        isInInterfaceMode = false;
        currentMode       = "router>";
        cliOutput         = $"{routerNames[currentRouterIndex]}#\n";
        isSavingInProgress = false;

        if (cliPromptText != null)
            cliPromptText.text = cliOutput;

        if (cliInputField != null)
            cliInputField.text = "";

        if (resultPanelText != null)
        {
            resultPanelText.text = "Ready · Type: config t";
            resultPanelText.color = Color.white;
        }

        Debug.Log($"CLI reset for {routerLabels[currentRouterIndex]}");
    }

    // Per-router header colors (matching Level 3's per-device color pattern)
    private Color[] routerHeaderColors = new Color[]
    {
        new Color(1f, 0.3f, 0.3f, 1f),   // Router 1: Red
        new Color(1f, 0.6f, 0.2f, 1f),   // Router 2: Orange
        new Color(0.6f, 0.3f, 1f, 1f)    // Router 3: Purple
    };

    private void UpdateRouterHeader()
    {
        if (routerHeaderText != null)
        {
            string routerName = $"Router-{currentRouterIndex + 1:D2}";
            string ip = routerIPs[currentRouterIndex];
            routerHeaderText.text = $"Configuring {routerName}\n(IP: {ip})";
            routerHeaderText.color = routerHeaderColors[currentRouterIndex];
            Debug.Log($"Header updated: Configuring {routerName} (IP: {ip})");
        }
    }

    // ── Submit command ─────────────────────────────────────────────────────

    private void OnSubmitCommandClicked()
    {
        string command = cliInputField != null ? cliInputField.text.Trim().ToLower() : "";

        if (string.IsNullOrEmpty(command))
        {
            UpdateResultPanel("Please enter a command");
            return;
        }

        // Add command to CLI output
        cliOutput += $"{currentMode} {command}\n";
        Debug.Log($"CLI command: {command}");

        ProcessCommand(command);

        // Clear input field for next command
        if (cliInputField != null)
            cliInputField.text = "";
    }

    // ── Command processing ─────────────────────────────────────────────────

    private void ProcessCommand(string command)
    {
        string commandResult;

        // Step 1: Enter config mode
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "Entered Global Configuration Mode\n(Ready to configure interface)";
                Debug.Log("Config mode enabled");
            }
            else
            {
                commandResult = "Already in configuration mode\n(Type 'exit' to return)";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        if (!isInConfigMode)
        {
            commandResult = "Must start with: config t\n\n(Starts global configuration mode)";
            UpdateResultPanel(commandResult);
            return;
        }

        // Step 2: Select G0/0 interface
        if (command == "interface g0/0" || command == "interface gigabitethernet 0/0" ||
            command == "interface gi0/0")
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode = "router(config-if)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "Entered Interface G0/0 Mode\n(Gateway interface for this subnet)";
                Debug.Log("Interface G0/0 mode enabled");
            }
            else
            {
                commandResult = "Already in interface mode";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        if (!isInInterfaceMode)
        {
            commandResult = "Must select interface first\n\nType: interface g0/0\n(G0/0 = Gateway interface for subnet)";
            UpdateResultPanel(commandResult);
            return;
        }

        // Step 3: Set IP address
        if (command.StartsWith("ip address"))
        {
            commandResult = ValidateIPAddressCommand(command);

            if (commandResult.StartsWith("✓"))
            {
                // Success — mark this router as configured via CLI (but don't complete task yet)
                routerConfigured[currentRouterIndex] = true;
                cliOutput += $"{currentMode}\n";
                UpdateCLIDisplay();
                UpdateInterfaceTable();
                commandResult = $"G0/0 Interface Configured\n\n" +
                                 $"Router: {routerLabels[currentRouterIndex]}\n" +
                                 $"IP Address: {routerIPs[currentRouterIndex]}\n" +
                                 $"Subnet Mask: {SUBNET_MASK}\n\n" +
                                 $"Click SAVE to apply and continue.";
            }
            else
            {
                UpdateCLIDisplay();
            }
            UpdateResultPanel(commandResult);
            return;
        }

        // Exit command
        if (command == "exit")
        {
            if (isInInterfaceMode)
            {
                isInInterfaceMode = false;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "Exited Interface Mode";
            }
            else if (isInConfigMode)
            {
                isInConfigMode = false;
                currentMode = "router#";
                cliOutput += $"{currentMode}\n";
                commandResult = "Exited Configuration Mode";
            }
            else
            {
                commandResult = "Already at root level\n(Type 'config t' to configure)";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        // Help command
        if (command == "help")
        {
            commandResult = "CONFIGURATION STEPS:\n\n" +
                           "1. config t\n" +
                           "2. interface g0/0\n" +
                           $"3. ip address {routerIPs[currentRouterIndex]} {SUBNET_MASK}\n\n" +
                           "Then click SAVE button";
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        // Unknown command
        if (isInConfigMode || isInInterfaceMode)
            commandResult = $"Unknown command\nTry: help";
        else
            commandResult = $"Unknown command\nType 'config t' to start";

        UpdateCLIDisplay();
        UpdateResultPanel(commandResult);
    }

    /// <summary>
    /// Validate the ip address command against expected values for current router.
    /// </summary>
    private string ValidateIPAddressCommand(string command)
    {
        string[] parts = command.Split(' ');

        if (parts.Length != 4 || parts[0] != "ip" || parts[1] != "address")
        {
            return "Invalid Command Syntax\n\n" +
                   "Correct format:\n" +
                   $"ip address {routerIPs[currentRouterIndex]} {SUBNET_MASK}\n\n" +
                   "Where:\n" +
                   $"• {routerIPs[currentRouterIndex]} = Gateway IP for {routerLabels[currentRouterIndex]}\n" +
                   $"• {SUBNET_MASK} = Subnet Mask";
        }

        string inputIP   = parts[2].Trim();
        string inputMask = parts[3].Trim();

        if (!IsValidIPAddress(inputIP))
        {
            return $"Invalid IP Address: {inputIP}\n\nFormat: XXX.XXX.XXX.XXX\nEach number must be 0-255";
        }

        if (!IsValidIPAddress(inputMask))
        {
            return $"Invalid Subnet Mask: {inputMask}\n\nFormat: XXX.XXX.XXX.XXX\nEach number must be 0-255";
        }

        string expectedIP = routerIPs[currentRouterIndex];

        if (inputIP != expectedIP)
        {
            return $"Incorrect IP Address\n\n" +
                   $"You entered: {inputIP}\n" +
                   $"Correct IP: {expectedIP}\n\n" +
                   $"This is the gateway for Subnet {currentRouterIndex + 1}";
        }

        if (inputMask != SUBNET_MASK)
        {
            return $"Incorrect Subnet Mask\n\n" +
                   $"You entered: {inputMask}\n" +
                   $"Correct Mask: {SUBNET_MASK}\n\n" +
                   "This /24 network supports up to 254 hosts";
        }

        // Success
        Debug.Log($"G0/0 configured for {routerLabels[currentRouterIndex]}: {inputIP} {inputMask}");
        return $"✓ G0/0 Interface Configured\n\n" +
               $"IP Address: {inputIP}\n" +
               $"Subnet Mask: {inputMask}\n\n" +
               $"Click SAVE to apply configuration.";
    }

    private bool IsValidIPAddress(string ip)
    {
        string[] parts = ip.Split('.');
        if (parts.Length != 4)
            return false;

        foreach (string part in parts)
        {
            if (!int.TryParse(part, out int num) || num < 0 || num > 255)
                return false;
        }
        return true;
    }

    // ── Save button ────────────────────────────────────────────────────────

    private void OnSaveButtonClicked()
    {
        if (isSavingInProgress)
        {
            Debug.LogWarning("Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log($"Save button clicked for {routerLabels[currentRouterIndex]}");

        // Check if current router was configured via CLI
        if (!routerConfigured[currentRouterIndex])
        {
            UpdateResultPanel("Router Interface Not Configured\n\n" +
                             "Follow these steps:\n" +
                             "1. Type: config t\n" +
                             "   (enters configuration mode)\n" +
                             "2. Type: interface g0/0\n" +
                             "   (selects gateway interface)\n" +
                             $"3. Type: ip address {routerIPs[currentRouterIndex]} {SUBNET_MASK}\n" +
                             "   (sets gateway IP and subnet)\n\n" +
                             "Then click Save");
            return;
        }

        isSavingInProgress = true;
        ShowSuccess();
    }

    private void ShowSuccess()
    {
        string routerIP = routerIPs[currentRouterIndex];
        string routerName = routerLabels[currentRouterIndex];

        if (resultPanelText != null)
        {
            resultPanelText.text = $"✓ {routerName} Configuration Complete!\n\n" +
                                  $"G0/0: {routerIP}\n" +
                                  $"Subnet: {SUBNET_MASK}";
            resultPanelText.color = Color.green;
        }

        if (level4Manager != null)
        {
            level4Manager.ShowValidationSuccess($"✓ {routerName} Configured\nG0/0: {routerIP}");
        }

        // Save to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SaveIPConfiguration(routerName, routerIP);
            Debug.Log($"SessionManager: IP {routerIP} saved for {routerName}");
        }

        UpdateInterfaceTable();
        StartCoroutine(AdvanceAfterDelay());
    }

    /// <summary>
    /// After saving a router, either advance to the next unconfigured router
    /// or complete the ConfigureRouters task if all 3 are done.
    /// </summary>
    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        // Count configured routers
        int configuredCount = 0;
        for (int i = 0; i < 3; i++)
            if (routerConfigured[i]) configuredCount++;

        Debug.Log($"Router config progress: {configuredCount}/3");

        if (configuredCount >= 3)
        {
            // All 3 routers configured — complete the task
            Debug.Log("ALL 3 ROUTERS CONFIGURED!");
            isSavingInProgress = false;

            if (level4Manager != null)
            {
                level4Manager.CompleteCurrentTask();
            }
        }
        else
        {
            // Find next unconfigured router
            bool foundNext = false;
            for (int i = 0; i < 3; i++)
            {
                if (!routerConfigured[i])
                {
                    currentRouterIndex = i;
                    ResetCLIState();
                    UpdateRouterHeader();
                    isSavingInProgress = false;
                    foundNext = true;
                    Debug.Log($"Advanced to {routerLabels[currentRouterIndex]}");
                    break;
                }
            }

            if (!foundNext)
            {
                Debug.LogError("Could not find next unconfigured router!");
                isSavingInProgress = false;
            }
        }
    }

    // ── CLI display & result panel ─────────────────────────────────────────

    private void UpdateCLIDisplay()
    {
        if (cliPromptText != null)
        {
            cliPromptText.text = cliOutput;

            // Auto-scroll to bottom
            Canvas.ForceUpdateCanvases();
            ScrollRect scrollRect = cliPromptText.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 0f;
        }
    }

    /// <summary>
    /// Display result message with color coding (simple, like Level 1).
    /// </summary>
    private void UpdateResultPanel(string message)
    {
        if (resultPanelText == null) return;

        resultPanelText.text = message;

        // Color code: green for success, red for error, yellow for info
        if (message.StartsWith("✓"))
            resultPanelText.color = Color.green;
        else if (message.StartsWith("❌") || message.StartsWith("Invalid") || message.StartsWith("Incorrect") || message.StartsWith("Must") || message.StartsWith("NOT") || message.StartsWith("Please") || message.StartsWith("Router Interface"))
            resultPanelText.color = Color.red;
        else
            resultPanelText.color = new Color(1f, 1f, 0.5f); // Light yellow
    }

    // ── Interface status table ─────────────────────────────────────────────

    /// <summary>
    /// Update the interface status table for all 3 routers AND 3 PCs.
    /// Router G0/0 rows update based on router configuration state.
    /// PC Fa0/0 rows update based on PCConfigurationLevel4 state.
    /// PUBLIC so PCConfigurationLevel4 can trigger updates when PCs are configured.
    /// </summary>
    public void UpdateInterfaceTable()
    {
        // Update router interface rows
        UpdateRouterInterfaceRow(r1_g00_IP_Text, r1_g00_Status_Text, r1_g00_Protocol_Text, 0, routerIPs[0]);
        UpdateRouterInterfaceRow(r2_g00_IP_Text, r2_g00_Status_Text, r2_g00_Protocol_Text, 1, routerIPs[1]);
        UpdateRouterInterfaceRow(r3_g00_IP_Text, r3_g00_Status_Text, r3_g00_Protocol_Text, 2, routerIPs[2]);

        // Update PC interface rows based on PCConfigurationLevel4 state
        PCConfigurationLevel4 pcConfig = FindAnyObjectByType<PCConfigurationLevel4>(FindObjectsInactive.Include);

        bool pc1Configured = pcConfig != null && pcConfig.IsDeviceConfigured(1);
        UpdatePCInterfaceRow(pc1_fa00_IP_Text, pc1_fa00_Status_Text, pc1_fa00_Protocol_Text, pc1Configured, pcIPs[0]);

        bool pc2Configured = pcConfig != null && pcConfig.IsDeviceConfigured(2);
        UpdatePCInterfaceRow(pc2_fa00_IP_Text, pc2_fa00_Status_Text, pc2_fa00_Protocol_Text, pc2Configured, pcIPs[1]);

        bool pc3Configured = pcConfig != null && pcConfig.IsDeviceConfigured(3);
        UpdatePCInterfaceRow(pc3_fa00_IP_Text, pc3_fa00_Status_Text, pc3_fa00_Protocol_Text, pc3Configured, pcIPs[2]);
    }

    /// <summary>
    /// Update a PC interface row based on whether the PC is configured.
    /// </summary>
    private void UpdatePCInterfaceRow(TextMeshProUGUI ipText, TextMeshProUGUI statusText, TextMeshProUGUI protocolText,
                                      bool isConfigured, string expectedIP)
    {
        if (isConfigured)
        {
            SetInterfaceCell(ipText,       expectedIP, Color.green);
            SetInterfaceCell(statusText,   "UP ✓",    Color.green);
            SetInterfaceCell(protocolText, "UP ✓",    Color.green);
        }
        else
        {
            SetInterfaceCell(ipText,       "unassigned", Color.white);
            SetInterfaceCell(statusText,   "down",       Color.red);
            SetInterfaceCell(protocolText, "down",       Color.red);
        }
    }

    private void UpdateRouterInterfaceRow(TextMeshProUGUI ipText, TextMeshProUGUI statusText, TextMeshProUGUI protocolText,
                                          int routerIndex, string expectedIP)
    {
        if (routerConfigured[routerIndex])
        {
            // Configured — UP
            SetInterfaceCell(ipText,       expectedIP,  Color.green);
            SetInterfaceCell(statusText,   "UP ✓",     Color.green);
            SetInterfaceCell(protocolText, "UP ✓",     Color.green);
        }
        else if (routerIndex == currentRouterIndex && isInInterfaceMode)
        {
            // Currently being configured
            SetInterfaceCell(ipText,       "configuring...", Color.yellow);
            SetInterfaceCell(statusText,   "config",        Color.yellow);
            SetInterfaceCell(protocolText, "config",        Color.yellow);
        }
        else
        {
            // Not configured — down
            SetInterfaceCell(ipText,       "unassigned", Color.white);
            SetInterfaceCell(statusText,   "down",       Color.red);
            SetInterfaceCell(protocolText, "down",       Color.red);
        }
    }

    // ── Public API for Level4Manager ────────────────────────────────────────

    /// <summary>
    /// Check if a specific router (by index 0-2) is configured.
    /// Used by Level4Manager for undo tracking.
    /// </summary>
    public bool IsRouterConfigured(int index)
    {
        if (index >= 0 && index < 3)
            return routerConfigured[index];
        return false;
    }

    /// <summary>
    /// Reset a specific router's configuration (for undo).
    /// </summary>
    public void ResetRouterConfig(int index)
    {
        if (index < 0 || index >= 3)
        {
            Debug.LogWarning($"Invalid router index {index}");
            return;
        }

        if (!routerConfigured[index])
        {
            Debug.Log($"Router {index + 1} not configured yet, nothing to undo");
            return;
        }

        routerConfigured[index] = false;
        Debug.Log($"Router {index + 1} ({routerLabels[index]}) configuration undone");

        // If we're undoing the current router, reset CLI
        if (index == currentRouterIndex)
        {
            ResetCLIState();
        }

        UpdateRouterHeader();
        UpdateInterfaceTable();
    }

    /// <summary>
    /// Clear all configuration fields (for undo and level reset).
    /// </summary>
    public void ClearConfigurationFields()
    {
        for (int i = 0; i < 3; i++)
            routerConfigured[i] = false;

        currentRouterIndex = 0;

        ResetCLIState();
        InitializeInterfaceTableDefaults();
        Debug.Log("Router configuration fields cleared");
    }

    /// <summary>
    /// Reset for level retry.
    /// </summary>
    public void ResetForRetry()
    {
        ClearConfigurationFields();
        Debug.Log("RouterConfigurationLevel4 reset for retry");
    }

    /// <summary>
    /// Get the current router index being configured.
    /// </summary>
    public int GetCurrentRouterIndex() => currentRouterIndex;
}
