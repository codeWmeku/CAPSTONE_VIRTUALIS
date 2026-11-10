using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles Router Network Configuration for Level 1
/// Professional networking panel for router interface with CLI prompt:
/// - Shows CLI-style command prompt
/// - User enters Cisco IOS commands to configure interface
/// - Commands like: config t, interface Fa0/1, ip address 192.168.1.1 255.255.255.0
/// 
/// Learning objectives:
/// - Router acts as gateway between networks
/// - Understanding Cisco IOS command structure
/// - Each interface on router needs its own IP
/// - Fa0/1 is the LAN gateway (192.168.1.1)
/// </summary>
public class RouterConfiguration : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI cliPromptText;         // CLI command output display
    [SerializeField] private TMP_InputField cliInputField;          // User command input
    [SerializeField] private TextMeshProUGUI resultPanelText;       // Result/feedback display (like PC config)
    [SerializeField] private Button submitCommandButton;            // Send/submit command button
    [SerializeField] private Button saveButton;                     // Save configuration button

    // Interfaces Table Fields - Fa0/0 (WAN)
    [SerializeField] private TextMeshProUGUI fa00IPAddress_Text;    // Fa0/0 IP Address cell
    [SerializeField] private TextMeshProUGUI fa00Status_Text;       // Fa0/0 Status cell
    [SerializeField] private TextMeshProUGUI fa00Protocol_Text;     // Fa0/0 Protocol cell

    // Interfaces Table Fields - Fa0/1 (LAN)
    [SerializeField] private TextMeshProUGUI fa01IPAddress_Text;    // Fa0/1 IP Address cell
    [SerializeField] private TextMeshProUGUI fa01Status_Text;       // Fa0/1 Status cell
    [SerializeField] private TextMeshProUGUI fa01Protocol_Text;     // Fa0/1 Protocol cell

    private Level1Manager level1Manager;
    private CableManager cableManager; // NEW: To check cable connections
    
    // Networking constants for Fa0/1 (LAN interface)
    private const string VALID_FA01_IP = "192.168.1.1";
    private const string VALID_SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 0.8f;
    
    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves
    private bool isRouterConfigured = false;  // Track if router is configured
    
    // CLI state tracking
    private bool isInConfigMode = false;      // Track if user is in config terminal mode
    private bool isInInterfaceMode = false;   // Track if user is in interface Fa0/1 mode
    private string currentMode = "router>";   // Current CLI mode prompt
    private string cliOutput = "";            // Accumulated CLI output

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();
        cableManager = FindAnyObjectByType<CableManager>(); // NEW: Get cable manager reference
        
        if (level1Manager == null)
            Debug.LogError("❌ RouterConfiguration: Level1Manager not found!");
        else
            Debug.Log("✓ RouterConfiguration: Level1Manager found");

        if (cableManager == null)
            Debug.LogWarning("⚠️ RouterConfiguration: CableManager not found - Fa0/0 status will not update dynamically");
        else
            Debug.Log("✓ RouterConfiguration: CableManager found");
        
        if (submitCommandButton != null)
        {
            submitCommandButton.onClick.AddListener(OnSubmitCommandClicked);
            Debug.Log("✓ RouterConfiguration: Submit command button listener added");
        }
        else
            Debug.LogError("❌ RouterConfiguration: Submit command button not assigned!");

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ RouterConfiguration: Save button listener added");
        }
        else
            Debug.LogError("❌ RouterConfiguration: Save button not assigned!");

        // Validate fields
        if (cliPromptText == null)
            Debug.LogError("❌ RouterConfiguration: CLI prompt text field not assigned!");
        if (cliInputField == null)
            Debug.LogError("❌ RouterConfiguration: CLI input field not assigned!");
        if (resultPanelText == null)
            Debug.LogWarning("⚠️ RouterConfiguration: Result panel text field not assigned (optional)");
        
        // Validate Interfaces table fields
        if (fa00IPAddress_Text == null || fa00Status_Text == null || fa00Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfiguration: Some Fa0/0 interface fields not assigned (optional)");
        if (fa01IPAddress_Text == null || fa01Status_Text == null || fa01Protocol_Text == null)
            Debug.LogWarning("⚠️ RouterConfiguration: Some Fa0/1 interface fields not assigned (optional)");
        
        // Initialize with defaults
        InitializePanel();
    }

    private void OnEnable()
    {
        // Display CLI welcome message when panel opens
        if (cliPromptText != null && string.IsNullOrEmpty(cliOutput))
        {
            cliOutput = "Router#\n";
            cliPromptText.text = cliOutput;
            Debug.Log("✓ OnEnable: Router CLI initialized");
        }
    }

    private void InitializePanel()
    {
        // Initialize Fa0/0 (WAN) - Always down
        if (fa00IPAddress_Text != null) fa00IPAddress_Text.text = "unassigned";
        if (fa00Status_Text != null) fa00Status_Text.text = "down";
        if (fa00Protocol_Text != null) fa00Protocol_Text.text = "down";

        // Initialize Fa0/1 (LAN) - Will be configured
        if (fa01IPAddress_Text != null) fa01IPAddress_Text.text = "unassigned";
        if (fa01Status_Text != null) fa01Status_Text.text = "down";
        if (fa01Protocol_Text != null) fa01Protocol_Text.text = "down";

        Debug.Log("✓ Router Interfaces table initialized");
    }

    private void OnSaveButtonClicked()
    {
        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log("🔘 Router configuration - Save button clicked");

        // Check if router was configured via CLI
        if (!isRouterConfigured)
        {
            ShowError("❌ Router Interface Not Configured\n\n" +
                     "Follow these steps:\n" +
                     "1. Type: config t\n" +
                     "   (enters configuration mode)\n" +
                     "2. Type: interface fa0/1\n" +
                     "   (selects LAN gateway interface)\n" +
                     "3. Type: ip address 192.168.1.1 255.255.255.0\n" +
                     "   (sets gateway IP and subnet)\n\n" +
                     "This gateway allows PCs to reach\nthe network and external devices.");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;

        Debug.Log("✓ All router configuration validations passed!");
        ShowSuccess(VALID_FA01_IP);
    }

    private void ShowError(string errorMessage)
    {
        if (level1Manager == null)
            return;

        level1Manager.ShowValidationError(errorMessage);
        
        // Track validation error in LevelScorer
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError(errorMessage.Replace("\n", " "));
            Debug.Log($"📊 Validation error tracked - Score: -1 point");
        }
        
        Debug.Log(errorMessage);
    }

    private void ShowSuccess(string routerIP)
    {
        if (level1Manager == null)
            return;

        level1Manager.ShowValidationSuccess($"✓ Router Configured\nFa0/1: {routerIP}");
        level1Manager.SetRouterConfigured(true);  // ← SET THE FLAG HERE
        Debug.Log($"✓ Router Configured - Fa0/1: {routerIP}");
        
        // Save configuration to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SaveRouterConfiguration(routerIP);
            Debug.Log($"✓ SessionManager: Router configuration saved");
        }

        // Refresh gateway field visibility in PC Configuration panel
        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        if (pcConfig != null)
        {
            pcConfig.RefreshGatewayFieldVisibility();
            Debug.Log("✓ RouterConfiguration: Called PCConfiguration.RefreshGatewayFieldVisibility()");
        }

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        // Reset the save flag so user can save again after undo
        isSavingInProgress = false;

        if (level1Manager != null)
        {
            level1Manager.AdvanceTaskPublic();
        }
    }

    private void OnSubmitCommandClicked()
    {
        if (cliInputField == null)
            return;

        string command = cliInputField.text.Trim().ToLower();
        cliInputField.text = ""; // Clear input field

        if (string.IsNullOrEmpty(command))
        {
            if (resultPanelText != null)
            {
                resultPanelText.text = "Please enter a command";
                resultPanelText.color = Color.yellow;
            }
            return;
        }

        Debug.Log($"📍 CLI Command received: {command}");
        ProcessCommand(command);
        UpdateInterfacesTable();  // ← UPDATE TABLE AFTER EACH COMMAND
    }

    /// <summary>
    /// Update the Interfaces status table based on current configuration state
    /// Updates individual cells for Fa0/0 (WAN) and Fa0/1 (LAN)
    /// Fa0/0 is UP only if WiFi→Router cable is connected
    /// </summary>
    private void UpdateInterfacesTable()
    {
        // Check if WiFi→Router cable is connected (for Fa0/0 status)
        bool wifiToRouterConnected = false;
        if (cableManager != null)
        {
            wifiToRouterConnected = cableManager.IsWiFiToRouterConnected();
        }

        // Update Fa0/0 (WAN - status depends on cable connection)
        if (fa00IPAddress_Text != null) fa00IPAddress_Text.text = "unassigned";
        
        if (fa00Status_Text != null) 
        {
            if (wifiToRouterConnected)
            {
                fa00Status_Text.text = "UP ✓";
                fa00Status_Text.color = Color.green;  // Green = UP (cable connected)
                Debug.Log("🟢 Fa0/0: UP (WiFi→Router cable connected)");
            }
            else
            {
                fa00Status_Text.text = "down";
                fa00Status_Text.color = Color.red;  // Red = down (cable not connected)
                Debug.Log("🔴 Fa0/0: DOWN (WiFi→Router cable disconnected)");
            }
        }
        
        if (fa00Protocol_Text != null) 
        {
            if (wifiToRouterConnected)
            {
                fa00Protocol_Text.text = "UP ✓";
                fa00Protocol_Text.color = Color.green;
            }
            else
            {
                fa00Protocol_Text.text = "down";
                fa00Protocol_Text.color = Color.red;
            }
        }

        // Update Fa0/1 (LAN - changes based on configuration state)
        if (isInInterfaceMode && !isRouterConfigured)
        {
            // Currently being configured
            if (fa01IPAddress_Text != null) 
            {
                fa01IPAddress_Text.text = "unassigned";
                fa01IPAddress_Text.color = Color.yellow;  // Yellow = configuring
            }
            if (fa01Status_Text != null) 
            {
                fa01Status_Text.text = "config";
                fa01Status_Text.color = Color.yellow;
            }
            if (fa01Protocol_Text != null) 
            {
                fa01Protocol_Text.text = "config";
                fa01Protocol_Text.color = Color.yellow;
            }
        }
        else if (isRouterConfigured)
        {
            // Successfully configured
            if (fa01IPAddress_Text != null) 
            {
                fa01IPAddress_Text.text = "192.168.1.1";
                fa01IPAddress_Text.color = Color.green;  // Green = configured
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
        }
        else
        {
            // Not yet touched
            if (fa01IPAddress_Text != null) 
            {
                fa01IPAddress_Text.text = "unassigned";
                fa01IPAddress_Text.color = Color.white;
            }
            if (fa01Status_Text != null) 
            {
                fa01Status_Text.text = "down";
                fa01Status_Text.color = Color.red;  // Red = down/not configured
            }
            if (fa01Protocol_Text != null) 
            {
                fa01Protocol_Text.text = "down";
                fa01Protocol_Text.color = Color.red;  // Red = down/not configured
            }
        }
    }

    private void ProcessCommand(string command)
    {
        // Add command to output with proper prompt prefix
        cliOutput += $"{currentMode} {command}\n";
        string commandResult = ""; // Track result for result panel

        // Parse and validate commands
        if (command == "config t" || command == "configure terminal")
        {
            if (!isInConfigMode)
            {
                isInConfigMode = true;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode} \n";
                commandResult = "✓ Entered Global Configuration Mode\n(Ready to configure interface)";
                Debug.Log("✓ Entered configuration mode");
            }
            else
            {
                commandResult = "❌ Already in configuration mode\n(Type 'exit' to return)";
                cliOutput += "❌ Already in configuration mode\n";
            }
        }
        else if (command == "interface fa0/1" && isInConfigMode)
        {
            if (!isInInterfaceMode)
            {
                isInInterfaceMode = true;
                currentMode = "router(config-if)#";
                cliOutput += $"{currentMode} \n";
                commandResult = "✓ Entered Interface Fa0/1 Mode\n(LAN Gateway Interface - for connecting PCs)";
                Debug.Log("✓ Entered interface Fa0/1 configuration mode");
            }
            else
            {
                commandResult = "❌ Already in interface mode";
                cliOutput += "❌ Already in interface mode\n";
            }
        }
        else if (command == "interface fa0/1" && !isInConfigMode)
        {
            commandResult = "❌ Must enter config mode first\nType: config t";
            cliOutput += "❌ Error: Not in configuration mode\n";
        }
        else if (command.StartsWith("ip address") && isInInterfaceMode)
        {
            commandResult = ValidateIPAddressCommand(command);
        }
        else if (command.StartsWith("ip address") && !isInInterfaceMode)
        {
            commandResult = "❌ Must select interface first\nType: interface fa0/1";
            cliOutput += "❌ Error: Not in interface mode\n";
        }
        else if (command == "exit")
        {
            if (isInInterfaceMode)
            {
                isInInterfaceMode = false;
                currentMode = "router(config)#";
                cliOutput += $"{currentMode} \n";
                commandResult = "✓ Exited Interface Mode";
                Debug.Log("✓ Exited interface mode");
            }
            else if (isInConfigMode)
            {
                isInConfigMode = false;
                currentMode = "router#";
                cliOutput += $"{currentMode} \n";
                commandResult = "✓ Exited Configuration Mode";
                Debug.Log("✓ Exited configuration mode");
            }
            else
            {
                commandResult = "❌ Already at root level\n(Type 'config t' to configure)";
                cliOutput += "❌ Already at root level\n";
            }
        }
        else if (command == "show interfaces" || command == "show run")
        {
            commandResult = "✓ Command executed";
            cliOutput += "Command output displayed\n";
        }
        else if (command == "help")
        {
            commandResult = "CONFIGURATION STEPS:\n\n" +
                           "1. config t\n" +
                           "2. interface fa0/1\n" +
                           "3. ip address 192.168.1.1 255.255.255.0\n\n" +
                           "Then click Save button";
            cliOutput += "Help: Configuration steps shown in result panel\n";
        }
        else if (isInConfigMode || isInInterfaceMode)
        {
            commandResult = $"❌ Unknown command\nTry: help";
            cliOutput += $"❌ Unknown command: {command}\n";
        }
        else
        {
            commandResult = $"❌ Unknown command\nType 'config t' to start";
            cliOutput += $"❌ Unknown command: {command}\n";
        }

        // Update CLI display
        if (cliPromptText != null)
        {
            cliPromptText.text = cliOutput;
            
            // Auto-scroll to bottom
            Canvas.ForceUpdateCanvases();
            ScrollRect scrollRect = cliPromptText.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 0f;
        }

        // Update result panel
        if (resultPanelText != null)
        {
            resultPanelText.text = commandResult;
            
            // Color code: green for success, red for error, yellow for info
            if (commandResult.StartsWith("✓"))
                resultPanelText.color = Color.green;
            else if (commandResult.StartsWith("❌"))
                resultPanelText.color = Color.red;
            else
                resultPanelText.color = new Color(1f, 1f, 0.5f); // Light yellow
        }
    }

    private string ValidateIPAddressCommand(string command)
    {
        // Expected format: "ip address 192.168.1.1 255.255.255.0"
        string[] parts = command.Split(' ');
        
        if (parts.Length != 4 || parts[0] != "ip" || parts[1] != "address")
        {
            cliOutput += "❌ Invalid syntax\n";
            return "❌ Invalid Command Syntax\n\n" +
                   "Correct format:\n" +
                   "ip address 192.168.1.1 255.255.255.0\n\n" +
                   "Where:\n" +
                   "• 192.168.1.1 = Gateway IP (Router)\n" +
                   "• 255.255.255.0 = Subnet Mask";
        }

        string ipAddress = parts[2];
        string subnetMask = parts[3];

        // Validate IP format
        if (!IsValidIPAddress(ipAddress))
        {
            cliOutput += $"❌ Invalid IP: {ipAddress}\n";
            return $"❌ Invalid IP Address: {ipAddress}\n\n" +
                   "Format: XXX.XXX.XXX.XXX\n" +
                   "Each number must be 0-255";
        }

        // Validate subnet mask format
        if (!IsValidIPAddress(subnetMask))
        {
            cliOutput += $"❌ Invalid subnet: {subnetMask}\n";
            return $"❌ Invalid Subnet Mask: {subnetMask}\n\n" +
                   "Format: XXX.XXX.XXX.XXX\n" +
                   "Each number must be 0-255";
        }

        // Check if IP and subnet are correct
        if (ipAddress != VALID_FA01_IP || subnetMask != VALID_SUBNET_MASK)
        {
            cliOutput += $"❌ Wrong IP/Subnet\n";
            return $"❌ Incorrect Gateway Configuration\n\n" +
                   $"Expected:\n" +
                   $"IP: {VALID_FA01_IP}\n" +
                   $"Subnet: {VALID_SUBNET_MASK}\n\n" +
                   $"You entered:\n" +
                   $"IP: {ipAddress}\n" +
                   $"Subnet: {subnetMask}";
        }

        // Success - configuration accepted
        cliOutput += $"✓ Interface Fa0/1 configured successfully\n";
        isRouterConfigured = true;  // ← SET FLAG HERE after successful validation
        currentMode = "router(config-if)#";
        cliOutput += $"{currentMode} \n";
        
        Debug.Log($"✓ Router Fa0/1 configured (CLI): {ipAddress} {subnetMask}");
        return $"✓ Gateway Successfully Configured\n\n" +
               $"Interface Fa0/1 (LAN Gateway):\n" +
               $"IP Address: {ipAddress}\n" +
               $"Subnet Mask: {subnetMask}\n\n" +
               $"Click Save to apply configuration.";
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

    /// <summary>
    /// Clear all configuration fields when undoing router configuration task
    /// </summary>
    public void ClearConfigurationFields()
    {
        if (cliInputField != null)
        {
            cliInputField.text = "";
        }

        if (cliPromptText != null)
        {
            cliOutput = "Router#\n";
            cliPromptText.text = cliOutput;
        }

        if (resultPanelText != null)
        {
            resultPanelText.text = "";
            resultPanelText.color = Color.white;
        }

        isRouterConfigured = false;
        isInConfigMode = false;
        isInInterfaceMode = false;
        currentMode = "router>";
        isSavingInProgress = false;
        
        // Update interfaces table to reset colors and text back to default white
        UpdateInterfacesTable();
        Debug.Log("✓ Interfaces table reset to default state");
        
        // Also hide gateway field in PC Configuration since router is no longer configured
        PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
        if (pcConfig != null)
        {
            pcConfig.ResetGatewayFieldVisibility();
            Debug.Log("✓ RouterConfiguration: Also reset gateway field visibility in PCConfiguration");
        }
        
        Debug.Log("✓ Router CLI configuration cleared and ready for re-entry");
    }

    /// <summary>
    /// Check if router configuration is complete (for undo logic)
    /// </summary>
    public bool IsRouterConfigured()
    {
        return isRouterConfigured;
    }
}
