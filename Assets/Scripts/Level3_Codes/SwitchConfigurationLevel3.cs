using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles Switch Configuration for Level 3 Task 10
/// Configures Managed Switch with Management VLAN 1 interface
/// Configuration: Management IP (192.168.1.1) on VLAN 1
/// 
/// Professional networking panel for switch management interface with CLI prompt:
/// - Shows CLI-style command prompt
/// - User enters Cisco IOS commands to configure VLAN 1 (management interface)
/// - Commands like: config t, interface vlan 1, ip address 192.168.1.1 255.255.255.0
/// 
/// Star Topology:
/// - Central Switch: VLAN 1 gateway (192.168.1.1)
/// - 4 Access Ports: Fa0/1 (PC1), Fa0/2 (PC2), Fa0/3 (PC3), Fa0/4 (PC4)
/// 
/// Learning objectives:
/// - Switch acts as central hub in star topology
/// - Management interface (VLAN 1) configures the switch
/// - Access ports connect to end devices (PCs)
/// - Understanding Cisco IOS command structure for switches
/// - Port status shows UP/DOWN based on connected device configuration
/// </summary>
public class SwitchConfigurationLevel3 : MonoBehaviour
{
    // CLI Interface
    [SerializeField] private TextMeshProUGUI cliPromptText;         // CLI command output display
    [SerializeField] private TMP_InputField cliInputField;          // User command input
    [SerializeField] private TextMeshProUGUI resultPanelText;       // Result/feedback display
    [SerializeField] private Button submitCommandButton;            // Send/submit command button
    [SerializeField] private Button saveButton;                     // Save/confirm configuration button

    // Management Interface Table Fields - VLAN 1 (Gateway)
    [SerializeField] private TextMeshProUGUI vlan1IPAddress_Text;    // VLAN 1 IP Address cell
    [SerializeField] private TextMeshProUGUI vlan1Status_Text;       // VLAN 1 Status cell
    [SerializeField] private TextMeshProUGUI vlan1Protocol_Text;     // VLAN 1 Protocol cell

    // Access Port Table Fields - Fa0/1 (PC1)
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;    // Fa0/1 IP Address cell
    [SerializeField] private TextMeshProUGUI fa01Status_Text;       // Fa0/1 Status cell
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;     // Fa0/1 Protocol cell

    // Access Port Table Fields - Fa0/2 (PC2)
    [SerializeField] private TextMeshProUGUI fa02IPAddress_Text;    // Fa0/2 IP Address cell
    [SerializeField] private TextMeshProUGUI fa02Status_Text;       // Fa0/2 Status cell
    [SerializeField] private TextMeshProUGUI fa02Protocol_Text;     // Fa0/2 Protocol cell

    // Access Port Table Fields - Fa0/3 (PC3)
    [SerializeField] private TextMeshProUGUI fa03IPAddress_Text;    // Fa0/3 IP Address cell
    [SerializeField] private TextMeshProUGUI fa03Status_Text;       // Fa0/3 Status cell
    [SerializeField] private TextMeshProUGUI fa03Protocol_Text;     // Fa0/3 Protocol cell

    // Access Port Table Fields - Fa0/4 (PC4)
    [SerializeField] private TextMeshProUGUI fa04IPAddress_Text;    // Fa0/4 IP Address cell
    [SerializeField] private TextMeshProUGUI fa04Status_Text;       // Fa0/4 Status cell
    [SerializeField] private TextMeshProUGUI fa04Protocol_Text;     // Fa0/4 Protocol cell

    private Level3Manager level3Manager;
    private CableManager cableManager;
    
    // Networking constants
    private const string GATEWAY_IP = "192.168.1.1";
    private const string SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 0.8f;
    
    private bool isSavingInProgress = false;
    private bool isSwitchConfigured = false;
    
    // CLI state tracking
    private bool isInConfigMode = false;
    private bool isInVlanInterfaceMode = false;
    private string currentMode = "switch>";
    private string cliOutput = "";

    // Result panel marquee animation
    private Coroutine marqueeCoroutine = null;
    private const float MARQUEE_SPEED = 0.04f;   // seconds per character — adjust to taste
    private const float MARQUEE_PAUSE = 1.2f;    // pause at end before restarting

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

        // Validate management interface (VLAN 1) fields
        if (vlan1IPAddress_Text == null || vlan1Status_Text == null || vlan1Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some VLAN 1 interface fields not assigned");

        // Validate access port fields
        if (fa01IPAddress_Text == null || fa01Status_Text == null || fa01Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/1 access port fields not assigned");
        if (fa02IPAddress_Text == null || fa02Status_Text == null || fa02Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/2 access port fields not assigned");
        if (fa03IPAddress_Text == null || fa03Status_Text == null || fa03Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/3 access port fields not assigned");
        if (fa04IPAddress_Text == null || fa04Status_Text == null || fa04Protocol_Text == null)
            Debug.LogWarning("⚠️ SwitchConfigurationLevel3: Some Fa0/4 access port fields not assigned");

        InitializePanel();
    }

    private void OnEnable()
    {
        Debug.Log("✓ SwitchConfigurationLevel3.OnEnable() called - No validation (Level 2 style)");
        
        // Display CLI welcome message when panel opens
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = "Switch#\n";
            cliPromptText.text = cliOutput;
            Debug.Log("✓ Switch OnEnable: CLI initialized");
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

        Debug.Log("✓ Switch Access Ports table initialized (Fa0/1-Fa0/4, VLAN 1) - all RED (down)");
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
            UpdateResultPanel("❌ Switch Management Interface Not Configured\n\n" +
                             "Follow these steps:\n" +
                             "1. Type: config t\n" +
                             "   (enters configuration mode)\n" +
                             "2. Type: interface vlan 1\n" +
                             "   (selects management interface)\n" +
                             "3. Type: ip address 192.168.1.1 255.255.255.0\n" +
                             "   (sets switch management IP)\n\n" +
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
            if (!isInVlanInterfaceMode)
            {
                isInVlanInterfaceMode = true;
                currentMode = "switch(config-if)#";
                cliOutput += $"{currentMode}\n";
                commandResult = "✓ Entered VLAN 1 Interface Mode\n(Management Interface - connects PCs to network)";
                Debug.Log("✓ VLAN 1 interface mode enabled");
            }
            else
            {
                commandResult = "❌ Already in interface mode";
            }
            UpdateCLIDisplay();
            UpdateResultPanel(commandResult);
            return;
        }

        if (!isInVlanInterfaceMode)
        {
            commandResult = "❌ Must select interface first\n\nType: interface vlan 1\n(VLAN 1 = Management interface for switch)";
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
                   "• 192.168.1.1 = Management IP (Switch)\n" +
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

        return $"✓ VLAN 1 Interface Configured\n\n" +
               $"Management IP: {GATEWAY_IP}\n" +
               $"Subnet Mask: {SUBNET_MASK}\n\n" +
               "Switch is now ready for PC connections!";
    }

    /// <summary>
    /// Update result panel — collapses message to a single scrolling line (marquee).
    /// Keeps all existing multi-line message content but displays it as one flowing ticker.
    /// </summary>
    private void UpdateResultPanel(string message)
    {
        if (resultPanelText == null) return;

        // Collapse the multi-line message into a single line separated by  ·  spacers
        string singleLine = message
            .Replace("\r\n", " · ")
            .Replace("\n", " · ")
            .Replace("  ", " ")   // collapse double spaces left by bullet points
            .Trim();

        // Determine colour from the original message prefix (✓ / ❌ / else)
        Color textColor;
        if (message.StartsWith("✓"))
            textColor = Color.green;
        else if (message.StartsWith("❌"))
            textColor = Color.red;
        else
            textColor = new Color(1f, 1f, 0.5f); // light yellow

        resultPanelText.color = textColor;

        // Stop any running marquee and start a fresh one
        if (marqueeCoroutine != null)
            StopCoroutine(marqueeCoroutine);

        marqueeCoroutine = StartCoroutine(MarqueeText(singleLine));
    }

    /// <summary>
    /// Scrolls <paramref name="fullText"/> across resultPanelText one character at a time,
    /// then pauses before looping. Stops when a new message replaces it.
    /// </summary>
    private IEnumerator MarqueeText(string fullText)
    {
        // --- Reveal phase: type the text out character by character ---
        resultPanelText.text = "";
        for (int i = 1; i <= fullText.Length; i++)
        {
            resultPanelText.text = fullText.Substring(0, i);
            yield return new WaitForSeconds(MARQUEE_SPEED);
        }

        // --- Hold phase: pause so the player can read the full line ---
        yield return new WaitForSeconds(MARQUEE_PAUSE);

        // --- Scroll phase: shift the window left one char at a time ---
        // Build a padded version so the text slides off cleanly
        string padded = fullText + "   ";   // trailing spaces act as visual gap
        while (true)
        {
            for (int i = 0; i < padded.Length; i++)
            {
                resultPanelText.text = padded.Substring(i);
                yield return new WaitForSeconds(MARQUEE_SPEED);
            }
            // Brief gap before the text reappears from the start
            resultPanelText.text = "";
            yield return new WaitForSeconds(MARQUEE_PAUSE * 0.5f);

            // Retype from scratch for the next loop
            resultPanelText.text = "";
            for (int i = 1; i <= fullText.Length; i++)
            {
                resultPanelText.text = fullText.Substring(0, i);
                yield return new WaitForSeconds(MARQUEE_SPEED);
            }
            yield return new WaitForSeconds(MARQUEE_PAUSE);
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

            // Check PC1-PC4 configuration status and update corresponding access ports
            PCConfigurationLevel3 pcConfig = FindAnyObjectByType<PCConfigurationLevel3>();
            
            // Update Fa0/1 based on PC1 status
            bool pc1Configured = pcConfig != null && pcConfig.IsPC1Configured();
            UpdateAccessPortStatus(fa01IPAddress_Text, fa01Status_Text, fa01Protocol_Text, pc1Configured, "192.168.1.2", "Fa0/1 (PC1)");
            
            // Update Fa0/2 based on PC2 status
            bool pc2Configured = pcConfig != null && pcConfig.IsPC2Configured();
            UpdateAccessPortStatus(fa02IPAddress_Text, fa02Status_Text, fa02Protocol_Text, pc2Configured, "192.168.1.3", "Fa0/2 (PC2)");
            
            // Update Fa0/3 based on PC3 status
            bool pc3Configured = pcConfig != null && pcConfig.IsPC3Configured();
            UpdateAccessPortStatus(fa03IPAddress_Text, fa03Status_Text, fa03Protocol_Text, pc3Configured, "192.168.1.4", "Fa0/3 (PC3)");
            
            // Update Fa0/4 based on PC4 status
            bool pc4Configured = pcConfig != null && pcConfig.IsPC4Configured();
            UpdateAccessPortStatus(fa04IPAddress_Text, fa04Status_Text, fa04Protocol_Text, pc4Configured, "192.168.1.5", "Fa0/4 (PC4)");
        }
        else if (isInVlanInterfaceMode)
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

            Debug.Log("🟡 VLAN 1 Interface is being configured");
        }
    }

    /// <summary>
    /// Helper method to update individual access port status
    /// </summary>
    private void UpdateAccessPortStatus(TextMeshProUGUI ipText, TextMeshProUGUI statusText, TextMeshProUGUI protocolText, 
                                        bool isConfigured, string pcIP, string portName)
    {
        if (isConfigured)
        {
            // PC is configured - Port is UP
            if (ipText != null) 
            { 
                ipText.text = pcIP;
                ipText.color = Color.green;
            }
            if (statusText != null) 
            { 
                statusText.text = "UP ✓";
                statusText.color = Color.green;
            }
            if (protocolText != null) 
            { 
                protocolText.text = "UP ✓";
                protocolText.color = Color.green;
            }
            Debug.Log($"🟢 {portName}: UP");
        }
        else
        {
            // PC not configured - Port is DOWN
            if (ipText != null) 
            { 
                ipText.text = "unassigned";
                ipText.color = Color.white;
            }
            if (statusText != null) 
            { 
                statusText.text = "down";
                statusText.color = Color.red;
            }
            if (protocolText != null) 
            { 
                protocolText.text = "down";
                protocolText.color = Color.red;
            }
            Debug.Log($"🔴 {portName}: DOWN");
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
                                  $"Management IP (VLAN 1): {GATEWAY_IP}\n" +
                                  $"Subnet: {SUBNET_MASK}\n\n" +
                                  "Access Ports: Fa0/1-Fa0/4\n" +
                                  "Now configure PC IPs";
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
            Debug.Log("✓ Task 10 completed - advancing to Task 11 (Configure IPs)");
        }
    }

    /// <summary>
    /// Clear all configuration fields
    /// </summary>
    public void ClearConfigurationFields()
    {
        isInConfigMode = false;
        isInVlanInterfaceMode = false;
        isSwitchConfigured = false;
        currentMode = "switch>";
        cliOutput = "Switch#\n";

        // Stop any running marquee
        if (marqueeCoroutine != null)
        {
            StopCoroutine(marqueeCoroutine);
            marqueeCoroutine = null;
        }

        if (cliInputField != null)
            cliInputField.text = "";

        if (cliPromptText != null)
            cliPromptText.text = cliOutput;

        if (resultPanelText != null)
        {
            resultPanelText.text = "Ready · Type: config t";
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
    /// Get the configured management IP for PC configuration
    /// </summary>
    public string GetConfiguredManagementIP()
    {
        string result = isSwitchConfigured ? GATEWAY_IP : "";
        Debug.Log($"🔍 GetConfiguredManagementIP() called - isSwitchConfigured={isSwitchConfigured}, returning: '{result}'");
        return result;
    }

    /// <summary>
    /// Alias for GetConfiguredManagementIP - for compatibility with Level3Manager
    /// </summary>
    public string GetConfiguredGatewayIP()
    {
        return GetConfiguredManagementIP();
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
