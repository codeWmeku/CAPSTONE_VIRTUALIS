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
/// - User enters Cisco IOS commands to configure interface Fa0/0 (gateway)
/// - Commands like: config t, interface fa0/0, ip address 192.168.1.1 255.255.255.0
/// 
/// Learning objectives:
/// - Router acts as gateway for LAN with multiple devices
/// - Understanding Cisco IOS command structure
/// - Each interface needs its own IP address
/// - Fa0/0 is the LAN gateway (192.168.1.1)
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

    // Interfaces Table Fields - Fa0/0 (Gateway)
    [SerializeField] private TextMeshProUGUI fa00IPAddress_Text;    // Fa0/0 IP Address cell
    [SerializeField] private TextMeshProUGUI fa00Status_Text;       // Fa0/0 Status cell
    [SerializeField] private TextMeshProUGUI fa00Protocol_Text;     // Fa0/0 Protocol cell

    // Interfaces Table Fields - Fa0/1 (PC1)
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;    // Fa0/1 IP Address cell
    [SerializeField] private TextMeshProUGUI fa01Status_Text;       // Fa0/1 Status cell
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;     // Fa0/1 Protocol cell

    // Interfaces Table Fields - Fa0/2 (PC2) - NEW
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
        if (fa00IPAddress_Text == null || fa00Status_Text == null || fa00Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some Fa0/0 interface fields not assigned");
        if (fa01IPAddress_Text == null || fa01Status_Text == null || fa01Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some Fa0/1 interface fields not assigned");
        if (fa02IPAddress_Text == null || fa02Status_Text == null || fa02Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfigurationLevel2: Some Fa0/2 interface fields not assigned");

        InitializePanel();
    }

    private void OnEnable()
    {
        // VALIDATION: Check if this panel should be open (only for Task 6)
        if (level2Manager != null)
        {
            Level2Manager.TaskType currentTask = level2Manager.GetCurrentTask();
            if (currentTask != Level2Manager.TaskType.ConfigureRouter)
            {
                Debug.LogWarning($"⚠️ Router configuration opened during Task {(int)currentTask}, not Task 6!");
                Debug.LogWarning("🔒 Disabling router configuration panel - Task 6 not reached yet");
                gameObject.SetActive(false);
                return;
            }
        }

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
        // Initialize Fa0/0 (Gateway) - Will be configured (RED = down initially)
        if (fa00IPAddress_Text != null) 
        { 
            fa00IPAddress_Text.text = "unassigned";
            fa00IPAddress_Text.color = Color.white;
        }
        if (fa00Status_Text != null) 
        { 
            fa00Status_Text.text = "down";
            fa00Status_Text.color = Color.red;
        }
        if (fa00Protocol_Text != null) 
        { 
            fa00Protocol_Text.text = "down";
            fa00Protocol_Text.color = Color.red;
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

        Debug.Log("✓ Router Interfaces table initialized (Fa0/0, Fa0/1, Fa0/2) - all RED (down)");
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
            UpdateResultPanel("❌ Router Interface Not Configured\n\n" +
                             "Follow these steps:\n" +
                             "1. Type: config t\n" +
                             "   (enters configuration mode)\n" +
                             "2. Type: interface fa0/0\n" +
                             "   (selects gateway interface)\n" +
                             "3. Type: ip address 192.168.1.1 255.255.255.0\n" +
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
        string commandResult = ""; // Result panel feedback

        // Step 1: Enter config mode
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Global Configuration Mode\n(Ready to configure interface Fa0/0)";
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

        // Step 2: Select interface Fa0/0
        if (command == "interface fa0/0" || command == "interface fastethernet 0/0")
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode = "router(config-if)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Interface Fa0/0 Mode\n(LAN Gateway Interface - for connecting PCs)";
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
            commandResult = "❌ Must select interface first\n\nType: interface fa0/0\n(Fa0/0 = Gateway port for the LAN)";
            UpdateResultPanel(commandResult);
            return;
        }

        // Step 3: Set IP address
        if (command.StartsWith("ip address"))
        {
            commandResult = ValidateIPAddressCommand(command);
            
            if (commandResult.StartsWith("✓"))
            {
                // Success - mark as configured but DON'T complete task yet
                isRouterConfigured = true;
                cliOutput += $"{currentMode}\n";
                UpdateCLIDisplay();
                UpdateInterfaceTable();
                // IMPORTANT: Do NOT call ShowSuccess() here - only call it when Save button is clicked
                commandResult = $"✓ Gateway Successfully Configured\n\n" +
                               $"Interface Fa0/0 (LAN Gateway):\n" +
                               $"IP Address: 192.168.1.1\n" +
                               $"Subnet Mask: 255.255.255.0\n\n" +
                               $"Now click SAVE button to apply configuration.";
            }
            else
            {
                // Error
                UpdateCLIDisplay();
            }
            UpdateResultPanel(commandResult);
            return;
        }

        // Unknown command
        commandResult = $"❌ Unknown command\n\nValid commands:\n" +
                       "• config t\n" +
                       "• interface fa0/0\n" +
                       "• ip address 192.168.1.1 255.255.255.0";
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
            return "❌ Invalid Command Syntax\n\n" +
                   "Correct format:\n" +
                   "ip address 192.168.1.1 255.255.255.0\n\n" +
                   "Where:\n" +
                   "• 192.168.1.1 = Gateway IP (Router)\n" +
                   "• 255.255.255.0 = Subnet Mask";
        }

        string inputIP = parts[2].Trim();
        string inputMask = parts[3].Trim();

        // Validate IP
        if (inputIP != GATEWAY_IP)
        {
            return $"❌ Incorrect IP Address\n\n" +
                   $"You entered: {inputIP}\n" +
                   $"Correct IP: {GATEWAY_IP}\n\n" +
                   "This is the gateway all PCs will use";
        }

        // Validate subnet mask
        if (inputMask != SUBNET_MASK)
        {
            return $"❌ Incorrect Subnet Mask\n\n" +
                   $"You entered: {inputMask}\n" +
                   $"Correct Mask: {SUBNET_MASK}\n\n" +
                   "This /24 network supports up to 254 hosts";
        }

        return $"✓ Interface Fa0/0 Configured\n\n" +
               $"Gateway IP: {GATEWAY_IP}\n" +
               $"Subnet Mask: {SUBNET_MASK}\n\n" +
               "Router is now ready for PC connections!";
    }

    /// <summary>
    /// Update result panel with color coding
    /// </summary>
    private void UpdateResultPanel(string message)
    {
        if (resultPanelText != null)
        {
            resultPanelText.text = message;
            
            // Color code based on message prefix
            if (message.StartsWith("✓"))
                resultPanelText.color = Color.green;
            else if (message.StartsWith("❌"))
                resultPanelText.color = Color.red;
            else
                resultPanelText.color = new Color(1f, 1f, 0.5f); // Light yellow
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
    /// Update the interface status table based on current configuration state
    /// Shows Fa0/0 status based on router config
    /// Shows Fa0/1 and Fa0/2 status based on PC configuration
    /// PUBLIC so PCConfigurationLevel2 can trigger updates when PCs are configured
    /// </summary>
    public void UpdateInterfaceTable()
    {
        if (isRouterConfigured)
        {
            // Fa0/0 is now configured and UP
            if (fa00IPAddress_Text != null) 
            { 
                fa00IPAddress_Text.text = GATEWAY_IP;
                fa00IPAddress_Text.color = Color.green;
            }
            if (fa00Status_Text != null) 
            { 
                fa00Status_Text.text = "UP ✓";
                fa00Status_Text.color = Color.green;
            }
            if (fa00Protocol_Text != null) 
            { 
                fa00Protocol_Text.text = "UP ✓";
                fa00Protocol_Text.color = Color.green;
            }

            // NEW: Check PC1 configuration status for Fa0/1
            PCConfigurationLevel2 pcConfig = FindAnyObjectByType<PCConfigurationLevel2>();
            bool pc1Configured = pcConfig != null && pcConfig.IsPC1Configured();
            
            if (pc1Configured)
            {
                // PC1 is configured - Fa0/1 is UP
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
                // PC1 not configured - Fa0/1 is DOWN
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

            // NEW: Check PC2 configuration status for Fa0/2
            bool pc2Configured = pcConfig != null && pcConfig.IsPC2Configured();
            
            if (pc2Configured)
            {
                // PC2 is configured - Fa0/2 is UP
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
                // PC2 not configured - Fa0/2 is DOWN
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
            // Currently configuring Fa0/0 - show as YELLOW
            if (fa00IPAddress_Text != null) 
            { 
                fa00IPAddress_Text.text = "configuring...";
                fa00IPAddress_Text.color = Color.yellow;
            }
            if (fa00Status_Text != null) 
            { 
                fa00Status_Text.text = "config";
                fa00Status_Text.color = Color.yellow;
            }
            if (fa00Protocol_Text != null) 
            { 
                fa00Protocol_Text.text = "config";
                fa00Protocol_Text.color = Color.yellow;
            }

            Debug.Log("🟡 Interface Fa0/0 is being configured");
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
                                  $"Gateway (Fa0/0): {GATEWAY_IP}\n" +
                                  $"Subnet: {SUBNET_MASK}\n\n" +
                                  "Now configure PC IPs";
            resultPanelText.color = Color.green;
        }

        if (level2Manager != null)
        {
            // Set router configured flag in Level2Manager (following Level 1 pattern)
            level2Manager.SetRouterConfigured(true);
            level2Manager.ShowValidationSuccess("✓ Router Configuration Complete");
            Debug.Log("✓ Router configuration successful");
            
            // Refresh gateway field visibility in PC Configuration panel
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
            // Mark current task (Task 6) as completed, then advance to Task 7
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
        // Don't hide the panel here - let Level2Manager control visibility
        // gameObject.SetActive(false);
        Debug.Log("🔄 RouterConfigurationLevel2 reset for retry");
    }
}
