using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles Switch Configuration for Level 3 Task 10
/// Configures Managed Switch with 4 LAN Interfaces (Fa0/1, Fa0/2, Fa0/3, Fa0/4) for 4 PCs
/// 
/// Professional networking panel for switch VLAN 1 interface with CLI prompt:
/// - Shows CLI-style command prompt
/// - User enters Cisco IOS commands to configure VLAN 1 management interface
/// - Commands like: config t, interface vlan 1, ip address 192.168.1.1 255.255.255.0
/// 
/// Learning objectives:
/// - Switch acts as central hub for star topology with multiple devices
/// - Understanding Cisco IOS command structure for switches
/// - Each switch port connects to a different PC
/// - VLAN 1 IP is the management interface (192.168.1.1) - same as router gateway concept
/// - Fa0/1, Fa0/2, Fa0/3, Fa0/4 connect to PC1, PC2, PC3, PC4
/// </summary>
public class SwitchConfigurationLevel3 : MonoBehaviour
{
    // CLI Interface
    [SerializeField] private TextMeshProUGUI cliPromptText;         // CLI command output display
    [SerializeField] private TMP_InputField cliInputField;          // User command input
    [SerializeField] private TextMeshProUGUI resultPanelText;       // Result/feedback display
    [SerializeField] private Button submitCommandButton;            // Send/submit command button
    [SerializeField] private Button saveButton;                     // Save/confirm configuration button

    // Switch Interfaces Table Fields - VLAN 1 (Management Interface)
    [SerializeField] private TextMeshProUGUI vlan1IPAddress_Text;   // VLAN 1 IP Address cell
    [SerializeField] private TextMeshProUGUI vlan1Status_Text;      // VLAN 1 Status cell
    [SerializeField] private TextMeshProUGUI vlan1Protocol_Text;    // VLAN 1 Protocol cell

    // Switch Port Interfaces Table Fields - Fa0/1 (PC1)
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;    // Fa0/1 IP Address cell
    [SerializeField] private TextMeshProUGUI fa01Status_Text;       // Fa0/1 Status cell
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;     // Fa0/1 Protocol cell

    // Switch Port Interfaces Table Fields - Fa0/2 (PC2)
    [SerializeField] private TextMeshProUGUI fa02IPAddress_Text;    // Fa0/2 IP Address cell
    [SerializeField] private TextMeshProUGUI fa02Status_Text;       // Fa0/2 Status cell
    [SerializeField] private TextMeshProUGUI fa02Protocol_Text;     // Fa0/2 Protocol cell

    // Switch Port Interfaces Table Fields - Fa0/3 (PC3)
    [SerializeField] private TextMeshProUGUI fa03IPAddress_Text;    // Fa0/3 IP Address cell
    [SerializeField] private TextMeshProUGUI fa03Status_Text;       // Fa0/3 Status cell
    [SerializeField] private TextMeshProUGUI fa03Protocol_Text;     // Fa0/3 Protocol cell

    // Switch Port Interfaces Table Fields - Fa0/4 (PC4)
    [SerializeField] private TextMeshProUGUI fa04IPAddress_Text;    // Fa0/4 IP Address cell
    [SerializeField] private TextMeshProUGUI fa04Status_Text;       // Fa0/4 Status cell
    [SerializeField] private TextMeshProUGUI fa04Protocol_Text;     // Fa0/4 Protocol cell

    private Level3Manager level3Manager;
    private CableManager cableManager;
    
    // Networking constants
    private const string GATEWAY_IP = "192.168.1.1";
    private const string SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 2f;
    
    private bool isSavingInProgress = false;
    private bool isSwitchConfigured = false;
    
    // CLI state tracking
    private bool isInConfigMode = false;
    private bool isInInterfaceMode = false;
    private string currentMode = "switch>";
    private string cliOutput = "";

    private void Start()
    {
        // Auto-find Level3Manager
        level3Manager = FindAnyObjectByType<Level3Manager>();
        cableManager = FindAnyObjectByType<CableManager>();
        
        if (level3Manager == null)
        {
            Debug.LogError("❌ SwitchConfigurationLevel3: Level3Manager not found! Make sure it's in the scene.");
            return;
        }
        
        Debug.Log("✓ SwitchConfigurationLevel3: Level3Manager auto-found and connected");

        if (cableManager == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: CableManager not found");
        
        if (submitCommandButton != null)
        {
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
            Debug.Log("✓ SwitchConfigurationLevel3: Submit button listener added");
        }
        else
            Debug.LogError("❌ SwitchConfigurationLevel3: Submit button not assigned!");

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ SwitchConfigurationLevel3: Save button listener added");
        }
        else
            Debug.LogError("❌ SwitchConfigurationLevel3: Save button not assigned!");

        if (cliInputField == null)
            Debug.LogError("❌ SwitchConfigurationLevel3: CLI input field not assigned!");
        if (cliPromptText == null)
            Debug.LogError("❌ SwitchConfigurationLevel3: CLI prompt text not assigned!");

        // Validate VLAN 1 interface fields
        if (vlan1IPAddress_Text == null || vlan1Status_Text == null || vlan1Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some VLAN 1 interface fields not assigned");

        // Validate all 4 switch port interface fields
        if (fa01IPAddress_Text == null || fa01Status_Text == null || fa01Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/1 interface fields not assigned");
        if (fa02IPAddress_Text == null || fa02Status_Text == null || fa02Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/2 interface fields not assigned");
        if (fa03IPAddress_Text == null || fa03Status_Text == null || fa03Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/3 interface fields not assigned");
        if (fa04IPAddress_Text == null || fa04Status_Text == null || fa04Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/4 interface fields not assigned");

        InitializePanel();
    }

    private void OnEnable()
    {
        // VALIDATION: Check if this panel should be open (only for Task 10)
        if (level3Manager != null)
        {
            Level3Manager.TaskType currentTask = level3Manager.GetCurrentTask();
            if (currentTask != Level3Manager.TaskType.ConfigureSwitch)
            {
                Debug.LogWarning($"⚠️ Switch configuration opened during Task {(int)currentTask}, not Task 10!");
                Debug.LogWarning("🔒 Disabling switch configuration panel - Task 10 not reached yet");
                gameObject.SetActive(false);
                return;
            }
        }

        // Display CLI welcome message when panel opens
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = "Switch#\n";
            cliPromptText.text = cliOutput;
            Debug.Log("✓ OnEnable: Switch CLI initialized for Task 10");
        }
    }

    private void InitializePanel()
    {
        // Initialize VLAN 1 (Management Interface) - Will be configured (RED = down initially)
        if (vlan1IPAddress_Text != null) 
        { 
            vlan1IPAddress_Text.text = "unassigned";
            vlan1IPAddress_Text.color = Color.white;
        }
        if (vlan1Status_Text != null) 
        { 
            vlan1Status_Text.text = "down";
            vlan1Status_Text.color = Color.red;
        }
        if (vlan1Protocol_Text != null) 
        { 
            vlan1Protocol_Text.text = "down";
            vlan1Protocol_Text.color = Color.red;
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

        // Initialize Fa0/3 (PC3 connection) - Passive (RED = down)
        if (fa03IPAddress_Text != null) 
        { 
            fa03IPAddress_Text.text = "unassigned";
            fa03IPAddress_Text.color = Color.white;
        }
        if (fa03Status_Text != null) 
        { 
            fa03Status_Text.text = "down";
            fa03Status_Text.color = Color.red;
        }
        if (fa03Protocol_Text != null) 
        { 
            fa03Protocol_Text.text = "down";
            fa03Protocol_Text.color = Color.red;
        }

        // Initialize Fa0/4 (PC4 connection) - Passive (RED = down)
        if (fa04IPAddress_Text != null) 
        { 
            fa04IPAddress_Text.text = "unassigned";
            fa04IPAddress_Text.color = Color.white;
        }
        if (fa04Status_Text != null) 
        { 
            fa04Status_Text.text = "down";
            fa04Status_Text.color = Color.red;
        }
        if (fa04Protocol_Text != null) 
        { 
            fa04Protocol_Text.text = "down";
            fa04Protocol_Text.color = Color.red;
        }

        Debug.Log("✓ Switch Interfaces table initialized (VLAN 1, Fa0/1-Fa0/4) - all RED (down)");
    }

    /// <summary>
    /// Submit button clicked - process individual commands
    /// </summary>
    private void OnSubmitCommandClicked()
    {
        // VALIDATION: Check if this is the right task
        if (level3Manager != null && level3Manager.GetCurrentTask() != Level3Manager.TaskType.ConfigureSwitch)
        {
            UpdateResultPanel("❌ NOT AVAILABLE\n\nSwitch configuration is only for Task 10\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Command rejected - current task is not ConfigureSwitch");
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
        
        Debug.Log($"🔧 Switch command entered: {command}");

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
        if (level3Manager != null && level3Manager.GetCurrentTask() != Level3Manager.TaskType.ConfigureSwitch)
        {
            UpdateResultPanel("❌ NOT AVAILABLE\n\nSwitch configuration is only for Task 10\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Save rejected - current task is not ConfigureSwitch");
            return;
        }

        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log("🔘 Save button clicked for switch configuration");

        // Check if switch was configured via CLI
        if (!isSwitchConfigured)
        {
            UpdateResultPanel("❌ Switch VLAN 1 Not Configured\n\n" +
                             "Follow these steps:\n" +
                             "1. Type: config t\n" +
                             "   (enters configuration mode)\n" +
                             "2. Type: interface vlan 1\n" +
                             "   (selects management interface)\n" +
                             "3. Type: ip address 192.168.1.1 255.255.255.0\n" +
                             "   (sets gateway IP and subnet)\n\n" +
                             "Then click Save");
            Debug.Log("❌ Switch not configured yet");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;
        
        Debug.Log("✓ Switch configuration validated!");
        ShowSuccess();
    }

    /// <summary>
    /// Process switch configuration commands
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
                currentMode = "switch(config)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Global Configuration Mode\n(Ready to configure VLAN 1 interface)";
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

        // Step 2: Select VLAN 1 interface
        if (command == "interface vlan 1" || command == "interface vlan1")
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode = "switch(config-if)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered Interface VLAN 1 Mode\n(Management interface - for switch management and gateway for PCs)";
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
            commandResult = "❌ Must select interface first\n\nType: interface vlan 1\n(VLAN 1 = Management interface for the switch)";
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
                isSwitchConfigured = true;
                cliOutput += $"{currentMode}\n";
                UpdateCLIDisplay();
                UpdateInterfaceTable();
                // IMPORTANT: Do NOT call ShowSuccess() here - only call it when Save button is clicked
                commandResult = $"✓ Management Interface Successfully Configured\n\n" +
                               $"VLAN 1 (Management Interface):\n" +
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
                       "• interface vlan 1\n" +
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
                   "• 192.168.1.1 = Switch Management IP (Gateway)\n" +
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
                   "This is the gateway all 4 PCs will use";
        }

        // Validate subnet mask
        if (inputMask != SUBNET_MASK)
        {
            return $"❌ Incorrect Subnet Mask\n\n" +
                   $"You entered: {inputMask}\n" +
                   $"Correct Mask: {SUBNET_MASK}\n\n" +
                   "This /24 network supports up to 254 hosts";
        }

        return $"✓ Interface VLAN 1 Configured\n\n" +
               $"Gateway IP: {GATEWAY_IP}\n" +
               $"Subnet Mask: {SUBNET_MASK}\n\n" +
               "Switch is now ready for PC connections!";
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
    /// Shows VLAN 1 status based on switch config
    /// Shows Fa0/1-Fa0/4 status based on PC configuration
    /// PUBLIC so PCConfigurationLevel3 can trigger updates when PCs are configured
    /// </summary>
    public void UpdateInterfaceTable()
    {
        if (isSwitchConfigured)
        {
            // VLAN 1 is now configured and UP
            if (vlan1IPAddress_Text != null) 
            { 
                vlan1IPAddress_Text.text = GATEWAY_IP;
                vlan1IPAddress_Text.color = Color.green;
            }
            if (vlan1Status_Text != null) 
            { 
                vlan1Status_Text.text = "UP ✓";
                vlan1Status_Text.color = Color.green;
            }
            if (vlan1Protocol_Text != null) 
            { 
                vlan1Protocol_Text.text = "UP ✓";
                vlan1Protocol_Text.color = Color.green;
            }

            // Check PC1-PC4 configuration status for Fa0/1-Fa0/4
            PCConfigurationLevel3 pcConfig = FindAnyObjectByType<PCConfigurationLevel3>();
            
            // Fa0/1 (PC1)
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

            // Fa0/2 (PC2)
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

            // Fa0/3 (PC3)
            bool pc3Configured = pcConfig != null && pcConfig.IsPC3Configured();
            
            if (pc3Configured)
            {
                if (fa03IPAddress_Text != null) 
                { 
                    fa03IPAddress_Text.text = "192.168.1.4";
                    fa03IPAddress_Text.color = Color.green;
                }
                if (fa03Status_Text != null) 
                { 
                    fa03Status_Text.text = "UP ✓";
                    fa03Status_Text.color = Color.green;
                }
                if (fa03Protocol_Text != null) 
                { 
                    fa03Protocol_Text.text = "UP ✓";
                    fa03Protocol_Text.color = Color.green;
                }
                Debug.Log("🟢 Fa0/3: UP (PC3 configured)");
            }
            else
            {
                if (fa03IPAddress_Text != null) 
                { 
                    fa03IPAddress_Text.text = "unassigned";
                    fa03IPAddress_Text.color = Color.white;
                }
                if (fa03Status_Text != null) 
                { 
                    fa03Status_Text.text = "down";
                    fa03Status_Text.color = Color.red;
                }
                if (fa03Protocol_Text != null) 
                { 
                    fa03Protocol_Text.text = "down";
                    fa03Protocol_Text.color = Color.red;
                }
                Debug.Log("🔴 Fa0/3: DOWN (PC3 not configured)");
            }

            // Fa0/4 (PC4)
            bool pc4Configured = pcConfig != null && pcConfig.IsPC4Configured();
            
            if (pc4Configured)
            {
                if (fa04IPAddress_Text != null) 
                { 
                    fa04IPAddress_Text.text = "192.168.1.5";
                    fa04IPAddress_Text.color = Color.green;
                }
                if (fa04Status_Text != null) 
                { 
                    fa04Status_Text.text = "UP ✓";
                    fa04Status_Text.color = Color.green;
                }
                if (fa04Protocol_Text != null) 
                { 
                    fa04Protocol_Text.text = "UP ✓";
                    fa04Protocol_Text.color = Color.green;
                }
                Debug.Log("🟢 Fa0/4: UP (PC4 configured)");
            }
            else
            {
                if (fa04IPAddress_Text != null) 
                { 
                    fa04IPAddress_Text.text = "unassigned";
                    fa04IPAddress_Text.color = Color.white;
                }
                if (fa04Status_Text != null) 
                { 
                    fa04Status_Text.text = "down";
                    fa04Status_Text.color = Color.red;
                }
                if (fa04Protocol_Text != null) 
                { 
                    fa04Protocol_Text.text = "down";
                    fa04Protocol_Text.color = Color.red;
                }
                Debug.Log("🔴 Fa0/4: DOWN (PC4 not configured)");
            }
        }
        else if (isInInterfaceMode)
        {
            // Currently configuring VLAN 1 - show as YELLOW
            if (vlan1IPAddress_Text != null) 
            { 
                vlan1IPAddress_Text.text = "configuring...";
                vlan1IPAddress_Text.color = Color.yellow;
            }
            if (vlan1Status_Text != null) 
            { 
                vlan1Status_Text.text = "config";
                vlan1Status_Text.color = Color.yellow;
            }
            if (vlan1Protocol_Text != null) 
            { 
                vlan1Protocol_Text.text = "config";
                vlan1Protocol_Text.color = Color.yellow;
            }

            Debug.Log("🟡 Interface VLAN 1 is being configured");
        }
    }

    /// <summary>
    /// Show success message and complete task
    /// </summary>
    private void ShowSuccess()
    {
        if (resultPanelText != null)
        {
            resultPanelText.text = "✓ Switch Configuration Complete!\n\n" +
                                  $"Management Interface (VLAN 1): {GATEWAY_IP}\n" +
                                  $"Subnet: {SUBNET_MASK}\n\n" +
                                  "Now configure PC IPs sequentially";
            resultPanelText.color = Color.green;
        }

        if (level3Manager != null)
        {
            // Set switch configured flag in Level3Manager (following Level 2 pattern)
            level3Manager.SetSwitchConfigured(true);
            level3Manager.ShowValidationSuccess("✓ Switch Configuration Complete");
            Debug.Log("✓ Switch configuration successful");
            
            // Refresh gateway field visibility in PC Configuration panel
            PCConfigurationLevel3 pcConfig = FindAnyObjectByType<PCConfigurationLevel3>();
            if (pcConfig != null)
            {
                pcConfig.RefreshGatewayFieldVisibility();
                Debug.Log("✓ SwitchConfigurationLevel3: Called PCConfigurationLevel3.RefreshGatewayFieldVisibility()");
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
        
        if (level3Manager != null)
        {
            // Mark current task (Task 10) as completed, then advance to Task 11
            level3Manager.CompleteCurrentTask();
            Debug.Log("✓ Task 10 completed - advancing to Task 11 (Configure PC IPs)");
        }
    }

    /// <summary>
    /// Clear all configuration fields
    /// </summary>
    public void ClearConfigurationFields()
    {
        isInConfigMode = false;
        isInInterfaceMode = false;
        isSwitchConfigured = false;
        currentMode = "switch>";
        cliOutput = "Switch#\n";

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
        Debug.Log("✓ Switch configuration fields cleared");
    }

    /// <summary>
    /// Check if switch is configured
    /// </summary>
    public bool IsSwitchConfigured()
    {
        return isSwitchConfigured;
    }

    /// <summary>
    /// Get the configured gateway IP for PC configuration
    /// </summary>
    public string GetConfiguredGatewayIP()
    {
        string result = isSwitchConfigured ? GATEWAY_IP : "";
        Debug.Log($"🔍 GetConfiguredGatewayIP() called - isSwitchConfigured={isSwitchConfigured}, returning: '{result}'");
        return result;
    }

    /// <summary>
    /// Reset for level retry
    /// </summary>
    public void ResetForRetry()
    {
        ClearConfigurationFields();
        // Don't hide the panel here - let Level3Manager control visibility
        // gameObject.SetActive(false);
        Debug.Log("🔄 SwitchConfigurationLevel3 reset for retry");
    }
}
