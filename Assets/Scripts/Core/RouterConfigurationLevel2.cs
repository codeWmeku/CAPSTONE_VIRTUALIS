using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles Router Configuration for Level 2 Task 6
/// Configures Router with 2 LAN Interfaces (Fa0/1 and Fa0/2) for 2 PCs
/// 
/// Professional networking panel for router interfaces with CLI prompt:
/// - Shows CLI-style command prompt
/// - User enters Cisco IOS commands to configure interface G0/0 (gateway)
/// - Commands like: config t, interface g0/0, ip address 192.168.1.1 255.255.255.0
/// 
/// Learning objectives:
/// - Router acts as gateway for LAN with multiple devices
/// - Understanding Cisco IOS command structure
/// - Each interface needs its own IP address
/// - G0/0 is the LAN gateway (192.168.1.1)
/// - Fa0/1 and Fa0/2 connect to PC1 and PC2
/// </summary>
public class RouterConfigurationLevel2 : MonoBehaviour
{
    // CLI Interface
    [SerializeField] private TextMeshProUGUI cliPromptText;         // CLI command output display
    [SerializeField] private TMP_InputField cliInputField;          // User command input
    [SerializeField] private TextMeshProUGUI resultPanelText;       // Result/feedback display
    [SerializeField] private Button submitCommandButton;            // Send/submit command button
    [SerializeField] private Button saveButton;                     // Save/confirm configuration button

    // ── Interface Table — G0/0 (LAN gateway, user-configured) ─────────────
    [SerializeField] private TextMeshProUGUI g00IPAddress_Text;     // G0/0 IP Address cell
    [SerializeField] private TextMeshProUGUI g00Status_Text;        // G0/0 Status cell
    [SerializeField] private TextMeshProUGUI g00Protocol_Text;      // G0/0 Protocol cell

    // Interfaces Table Fields - Fa0/1 (PC1)
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;    // Fa0/1 IP Address cell
    [SerializeField] private TextMeshProUGUI fa01Status_Text;       // Fa0/1 Status cell
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;     // Fa0/1 Protocol cell

    // Interfaces Table Fields - Fa0/2 (PC2)
    [SerializeField] private TextMeshProUGUI fa02IPAddress_Text;    // Fa0/2 IP Address cell
    [SerializeField] private TextMeshProUGUI fa02Status_Text;       // Fa0/2 Status cell
    [SerializeField] private TextMeshProUGUI fa02Protocol_Text;     // Fa0/2 Protocol cell

    private Level2Manager level2Manager;
    private CableManager cableManager;
    
    // Networking constants
    private const string GATEWAY_IP = "192.168.1.1";
    private const string SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 0.8f;
    
    private bool isSavingInProgress = false;
    private bool isRouterConfigured = false;
    
    // CLI state tracking
    private bool isInConfigMode = false;
    private bool isInInterfaceMode = false;
    private string currentMode = "router>";
    private string cliOutput = "";

    private void Start()
    {
        // Auto-find Level2Manager
        level2Manager = FindAnyObjectByType<Level2Manager>();
        cableManager = FindAnyObjectByType<CableManager>();
        
        if (level2Manager == null)
        {
            Debug.LogError("❌ RouterConfigurationLevel2: Level2Manager not found! Make sure it's in the scene.");
            return;
        }
        
        Debug.Log("✓ RouterConfigurationLevel2: Level2Manager auto-found and connected");

        if (cableManager == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: CableManager not found");
        
        if (submitCommandButton != null)
        {
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
            Debug.Log("✓ RouterConfigurationLevel2: Submit button listener added");
        }
        else
            Debug.LogError("❌ RouterConfigurationLevel2: Submit button not assigned!");

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ RouterConfigurationLevel2: Save button listener added");
        }
        else
            Debug.LogError("❌ RouterConfigurationLevel2: Save button not assigned!");

        if (cliInputField == null)
            Debug.LogError("❌ RouterConfigurationLevel2: CLI input field not assigned!");
        if (cliPromptText == null)
            Debug.LogError("❌ RouterConfigurationLevel2: CLI prompt text not assigned!");

        // Validate interface table fields
        if (g00IPAddress_Text == null || g00Status_Text == null || g00Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some G0/0 interface fields not assigned");
        if (fa01IPAddress_Text == null || fa01Status_Text == null || fa01Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some Fa0/1 interface fields not assigned");
        if (fa02IPAddress_Text == null || fa02Status_Text == null || fa02Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some Fa0/2 interface fields not assigned");

        InitializePanel();
    }

    private void OnEnable()
    {
        // Display CLI welcome message when panel opens
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = "Router#\n";
            cliPromptText.text = cliOutput;
            Debug.Log("✓ OnEnable: Router CLI initialized for Task 6");
        }
    }

    private void InitializePanel()
    {
        // Initialize G0/0 (Gateway) - Will be configured (RED = down initially)
        if (g00IPAddress_Text != null) 
        { 
            g00IPAddress_Text.text = "unassigned";
            g00IPAddress_Text.color = Color.white;
        }
        if (g00Status_Text != null) 
        { 
            g00Status_Text.text = "down";
            g00Status_Text.color = Color.red;
        }
        if (g00Protocol_Text != null) 
        { 
            g00Protocol_Text.text = "down";
            g00Protocol_Text.color = Color.red;
        }

        // Initialize Fa0/1 (PC1 connection) - Passive (RED = down)
        if (fa01IPAddress_Text != null) 
        { 
            fa01IPAddress_Text.text = "unassigned";
            fa01IPAddress_Text.color = Color.white;
        }
        if (fa01Status_Text != null) 
        { 
            fa01Status_Text.text = "down";
            fa01Status_Text.color = Color.red;
        }
        if (fa01Protocol_Text != null) 
        { 
            fa01Protocol_Text.text = "down";
            fa01Protocol_Text.color = Color.red;
        }

        // Initialize Fa0/2 (PC2 connection) - Passive (RED = down)
        if (fa02IPAddress_Text != null) 
        { 
            fa02IPAddress_Text.text = "unassigned";
            fa02IPAddress_Text.color = Color.white;
        }
        if (fa02Status_Text != null) 
        { 
            fa02Status_Text.text = "down";
            fa02Status_Text.color = Color.red;
        }
        if (fa02Protocol_Text != null) 
        { 
            fa02Protocol_Text.text = "down";
            fa02Protocol_Text.color = Color.red;
        }

        Debug.Log("✓ Router Interfaces table initialized (G0/0, Fa0/1, Fa0/2) - all RED (down)");
    }

    /// <summary>
    /// Submit button clicked - process individual commands
    /// </summary>
    private void OnSubmitCommandClicked()
    {
        // VALIDATION: Check if this is the right task
        if (level2Manager != null && level2Manager.GetCurrentTask() != Level2Manager.TaskType.ConfigureRouter)
        {
            UpdateResultPanel("❌ NOT AVAILABLE\n\nRouter configuration is only for Task 6\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Command rejected - current task is not ConfigureRouter");
            return;
        }

        string command = cliInputField != null ? cliInputField.text.Trim().ToLower() : "";

        if (string.IsNullOrEmpty(command))
        {
            UpdateResultPanel("❌ Please enter a command");
            return;
        }

        // Add command to CLI output
        cliOutput += command + "\n";
        
        Debug.Log($"🔧 Router command entered: {command}");

        ProcessCommand(command);

        // Clear input field for next command
        if (cliInputField != null)
            cliInputField.text = "";
    }

    /// <summary>
    /// Save button clicked - confirm and complete configuration
    /// </summary>
    private void OnSaveButtonClicked()
    {
        // VALIDATION: Check if this is the right task
        if (level2Manager != null && level2Manager.GetCurrentTask() != Level2Manager.TaskType.ConfigureRouter)
        {
            UpdateResultPanel("❌ NOT AVAILABLE\n\nRouter configuration is only for Task 6\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Save rejected - current task is not ConfigureRouter");
            return;
        }

        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log("🔘 Save button clicked for router configuration");

        // Check if router was configured via CLI
        if (!isRouterConfigured)
        {
            UpdateResultPanel("❌ G0/0 not configured\n\n" +
                             "Follow these steps:\n" +
                             "1. Type: config t\n" +
                             "   (enters configuration mode)\n" +
                             "2. Type: interface g0/0\n" +
                             "   (selects gateway interface)\n" +
                             $"3. Type: ip address {GATEWAY_IP} {SUBNET_MASK}\n" +
                             "   (sets gateway IP and subnet)\n\n" +
                             "Then click Save");
            Debug.Log("❌ Router not configured yet");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;
        
        Debug.Log("✓ Router configuration validated!");
        ShowSuccess();
    }

    /// <summary>
    /// Process router configuration commands
    /// </summary>
    private void ProcessCommand(string command)
    {
        string commandResult = "";

        // Step 1: Enter config mode
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Global Configuration Mode";
                Debug.Log("✓ Config mode enabled");
            }
            else
            {
                commandResult = "❌ Already in configuration mode\n(Type 'exit' to return)";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        if (!isInConfigMode)
        {
            commandResult = "❌ Must start with: config t\n\n(Starts global configuration mode)";
            UpdateResultPanel(commandResult);
            return;
        }

        // Step 2: Select interface G0/0
        if (command == "interface g0/0" || command == "interface gigabitethernet 0/0" ||
            command == "interface gi0/0")
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode = "router(config-if)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Interface G0/0 Mode\n(LAN gateway interface)";
                Debug.Log("✓ Interface mode enabled");
            }
            else
            {
                commandResult = "❌ Already in interface mode";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        if (!isInInterfaceMode)
        {
            commandResult = "❌ Must select interface first\nType: interface g0/0";
            UpdateResultPanel(commandResult);
            return;
        }

        // Step 3: Set IP address
        if (command.StartsWith("ip address"))
        {
            commandResult = ValidateIPAddressCommand(command);
            
            if (commandResult.StartsWith("✓"))
            {
                isRouterConfigured = true;
                cliOutput += $"✓ Interface G0/0 configured\n{currentMode}\n";
                UpdateCLIDisplay();
                UpdateInterfaceTable();
                commandResult = $"✓ G0/0 Configured\n\n" +
                               $"IP: {GATEWAY_IP}\nMask: {SUBNET_MASK}\n\n" +
                               "Click SAVE to apply configuration.";
            }
            else
            {
                UpdateCLIDisplay();
            }
            UpdateResultPanel(commandResult);
            return;
        }

        // ── exit ──────────────────────────────────────────────────────────
        if (command == "exit")
        {
            if (isInInterfaceMode)
            {
                isInInterfaceMode = false;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Exited Interface Mode";
            }
            else
            {
                isInConfigMode = false;
                currentMode = "router#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Exited Configuration Mode";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        // ── help ──────────────────────────────────────────────────────────
        if (command == "help")
        {
            commandResult = "CONFIGURATION STEPS:\n\n" +
                           "1. config t\n" +
                           "2. interface g0/0\n" +
                           $"3. ip address {GATEWAY_IP} {SUBNET_MASK}\n\n" +
                           "Then click Save";
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        // Unknown command
        commandResult = $"❌ Unknown command — type: help";
        UpdateCLIDisplay();
        UpdateResultPanel(commandResult);
    }

    /// <summary>
    /// Validate IP address command
    /// </summary>
    private string ValidateIPAddressCommand(string command)
    {
        string[] parts = command.Split(' ');
        
        if (parts.Length != 4 || parts[0] != "ip" || parts[1] != "address")
        {
            return $"❌ Invalid syntax\nFormat: ip address {GATEWAY_IP} {SUBNET_MASK}";
        }

        string inputIP = parts[2].Trim();
        string inputMask = parts[3].Trim();

        if (inputIP != GATEWAY_IP)
        {
            return $"❌ Wrong IP\nEntered: {inputIP}\nCorrect: {GATEWAY_IP}";
        }

        if (inputMask != SUBNET_MASK)
        {
            return $"❌ Wrong subnet mask\nEntered: {inputMask}\nCorrect: {SUBNET_MASK}";
        }

        return $"✓ G0/0 Configured\n\nGateway IP: {GATEWAY_IP}\nSubnet Mask: {SUBNET_MASK}";
    }

    /// <summary>
    /// Update result panel with color coding
    /// </summary>
    private void UpdateResultPanel(string message)
    {
        if (resultPanelText != null)
        {
            resultPanelText.text = message;
            
            if (message.StartsWith("✓"))
                resultPanelText.color = Color.green;
            else if (message.StartsWith("❌"))
                resultPanelText.color = Color.red;
            else
                resultPanelText.color = new Color(1f, 1f, 0.5f);
        }
    }

    /// <summary>
    /// Update CLI display in the text field
    /// </summary>
    private void UpdateCLIDisplay()
    {
        if (cliPromptText != null)
        {
            cliPromptText.text = cliOutput;
            Debug.Log($"📝 CLI Output Updated:\n{cliOutput}");
        }
    }

    /// <summary>
    /// Update the interface status table based on current configuration state.
    /// G0/0 status based on router config; Fa0/1 and Fa0/2 based on PC configuration.
    /// PUBLIC so PCConfigurationLevel2 can trigger updates when PCs are configured.
    /// </summary>
    public void UpdateInterfaceTable()
    {
        if (isRouterConfigured)
        {
            // G0/0 is now configured and UP
            if (g00IPAddress_Text != null) 
            { 
                g00IPAddress_Text.text = GATEWAY_IP;
                g00IPAddress_Text.color = Color.green;
            }
            if (g00Status_Text != null) 
            { 
                g00Status_Text.text = "UP ✓";
                g00Status_Text.color = Color.green;
            }
            if (g00Protocol_Text != null) 
            { 
                g00Protocol_Text.text = "UP ✓";
                g00Protocol_Text.color = Color.green;
            }
            Debug.Log("🟢 Interface G0/0 is configured and UP");

            // Check PC1 configuration status for Fa0/1
            PCConfigurationLevel2 pcConfig = FindAnyObjectByType<PCConfigurationLevel2>();
            bool pc1Configured = pcConfig != null && pcConfig.IsPC1Configured();
            
            if (pc1Configured)
            {
                if (fa01IPAddress_Text != null) 
                { 
                    fa01IPAddress_Text.text = "192.168.1.2";
                    fa01IPAddress_Text.color = Color.green;
                }
                if (fa01Status_Text != null) 
                { 
                    fa01Status_Text.text = "UP ✓";
                    fa01Status_Text.color = Color.green;
                }
                if (fa01Protocol_Text != null) 
                { 
                    fa01Protocol_Text.text = "UP ✓";
                    fa01Protocol_Text.color = Color.green;
                }
                Debug.Log("🟢 Fa0/1: UP (PC1 configured)");
            }
            else
            {
                if (fa01IPAddress_Text != null) 
                { 
                    fa01IPAddress_Text.text = "unassigned";
                    fa01IPAddress_Text.color = Color.white;
                }
                if (fa01Status_Text != null) 
                { 
                    fa01Status_Text.text = "down";
                    fa01Status_Text.color = Color.red;
                }
                if (fa01Protocol_Text != null) 
                { 
                    fa01Protocol_Text.text = "down";
                    fa01Protocol_Text.color = Color.red;
                }
                Debug.Log("🔴 Fa0/1: DOWN (PC1 not configured)");
            }

            // Check PC2 configuration status for Fa0/2
            bool pc2Configured = pcConfig != null && pcConfig.IsPC2Configured();
            
            if (pc2Configured)
            {
                if (fa02IPAddress_Text != null) 
                { 
                    fa02IPAddress_Text.text = "192.168.1.3";
                    fa02IPAddress_Text.color = Color.green;
                }
                if (fa02Status_Text != null) 
                { 
                    fa02Status_Text.text = "UP ✓";
                    fa02Status_Text.color = Color.green;
                }
                if (fa02Protocol_Text != null) 
                { 
                    fa02Protocol_Text.text = "UP ✓";
                    fa02Protocol_Text.color = Color.green;
                }
                Debug.Log("🟢 Fa0/2: UP (PC2 configured)");
            }
            else
            {
                if (fa02IPAddress_Text != null) 
                { 
                    fa02IPAddress_Text.text = "unassigned";
                    fa02IPAddress_Text.color = Color.white;
                }
                if (fa02Status_Text != null) 
                { 
                    fa02Status_Text.text = "down";
                    fa02Status_Text.color = Color.red;
                }
                if (fa02Protocol_Text != null) 
                { 
                    fa02Protocol_Text.text = "down";
                    fa02Protocol_Text.color = Color.red;
                }
                Debug.Log("🔴 Fa0/2: DOWN (PC2 not configured)");
            }
        }
        else if (isInInterfaceMode)
        {
            // Currently configuring G0/0 - show as YELLOW
            if (g00IPAddress_Text != null) 
            { 
                g00IPAddress_Text.text = "configuring...";
                g00IPAddress_Text.color = Color.yellow;
            }
            if (g00Status_Text != null) 
            { 
                g00Status_Text.text = "config";
                g00Status_Text.color = Color.yellow;
            }
            if (g00Protocol_Text != null) 
            { 
                g00Protocol_Text.text = "config";
                g00Protocol_Text.color = Color.yellow;
            }
            Debug.Log("🟡 Interface G0/0 is being configured");
        }
    }

    /// <summary>
    /// Show success message and complete task
    /// </summary>
    private void ShowSuccess()
    {
        if (resultPanelText != null)
        {
            resultPanelText.text = "✓ Router Configuration Complete!\n\n" +
                                  $"Gateway (G0/0): {GATEWAY_IP}\n" +
                                  $"Subnet: {SUBNET_MASK}\n\n" +
                                  "Now configure PC IPs";
            resultPanelText.color = Color.green;
        }

        if (level2Manager != null)
        {
            level2Manager.SetRouterConfigured(true);
            level2Manager.ShowValidationSuccess("✓ Router Configuration Complete");
            Debug.Log("✓ Router configuration successful");
            
            PCConfigurationLevel2 pcConfig = FindAnyObjectByType<PCConfigurationLevel2>();
            if (pcConfig != null)
            {
                pcConfig.RefreshGatewayFieldVisibility();
                Debug.Log("✓ RouterConfigurationLevel2: Called PCConfigurationLevel2.RefreshGatewayFieldVisibility()");
            }
            
            StartCoroutine(AdvanceAfterDelay());
        }
    }

    /// <summary>
    /// Advance to next task after delay
    /// </summary>
    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);
        
        if (level2Manager != null)
        {
            level2Manager.CompleteCurrentTask();
            Debug.Log("✓ Task 6 completed - advancing to Task 7 (Configure IPs)");
        }
    }

    /// <summary>
    /// Clear all configuration fields
    /// </summary>
    public void ClearConfigurationFields()
    {
        isInConfigMode = false;
        isInInterfaceMode = false;
        isRouterConfigured = false;
        isSavingInProgress = false;
        currentMode = "router>";
        cliOutput = "Router#\n";

        if (cliInputField != null)
            cliInputField.text = "";

        if (cliPromptText != null)
            cliPromptText.text = cliOutput;

        if (resultPanelText != null)
        {
            resultPanelText.text = "Configuration cleared.\n\nEnter command: config t";
            resultPanelText.color = Color.white;
        }

        InitializePanel();
        Debug.Log("✓ Router configuration fields cleared");
    }

    /// <summary>
    /// Check if router is configured
    /// </summary>
    public bool IsRouterConfigured()
    {
        return isRouterConfigured;
    }

    /// <summary>
    /// Get the configured gateway IP for PC configuration
    /// </summary>
    public string GetConfiguredGatewayIP()
    {
        string result = isRouterConfigured ? GATEWAY_IP : "";
        Debug.Log($"🔍 GetConfiguredGatewayIP() called - isRouterConfigured={isRouterConfigured}, returning: '{result}'");
        return result;
    }

    /// <summary>
    /// Reset for level retry
    /// </summary>
    public void ResetForRetry()
    {
        ClearConfigurationFields();
        Debug.Log("🔄 RouterConfigurationLevel2 reset for retry");
    }
}
