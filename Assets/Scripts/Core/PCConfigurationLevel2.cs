using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles PC Network Configuration for Level 2 Task 7
/// Dynamically configures PC1 and PC2 with their respective IPs
/// Shows which PC is being configured in UI
/// </summary>
public class PCConfigurationLevel2 : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI pcHeaderText;      // Shows "Configuring PC-01" or "PC-02"
    [SerializeField] private TMP_InputField hostNameField;     // Host-Name (read-only, auto-generated)
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private TMP_InputField gatewayField;      // Gateway field (read-only)
    [SerializeField] private GameObject gatewayFieldContainer; // Parent GameObject to hide/show gateway (NEW)
    [SerializeField] private Button saveButton;

    private Level2Manager level2Manager;
    private int currentPCIndex = 1;  // 1 for PC1, 2 for PC2
    private bool pc1Configured = false;
    private bool pc2Configured = false;
    private string pc1IPInput = "";  // Remember PC1 input
    private string pc2IPInput = "";  // Remember PC2 input
    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves

    // Correct IPs for each PC (same subnet as Level 3 and Level 5)
    private const string PC1_IP = "192.168.1.2";
    private const string PC2_IP = "192.168.1.3";
    private const string ROUTER_IP = "192.168.1.1";
    private const string GATEWAY_IP = "192.168.1.1";  // NEW: Gateway constant
    private const float SUCCESS_MESSAGE_DURATION = 2f;

    // Host names for each PC
    private const string PC1_HOSTNAME = "CCSEPC-01";
    private const string PC2_HOSTNAME = "CCSEPC-02";

    // Store configured IPs for ping test reference (NEW)
    private string configuredPC1IP = "";
    private string configuredPC2IP = "";

    private void Start()
    {
        level2Manager = FindAnyObjectByType<Level2Manager>();
        
        if (level2Manager == null)
        {
            Debug.LogError("❌ PCConfigurationLevel2: Level2Manager not found!");
            return;
        }
        
        Debug.Log("✓ PCConfigurationLevel2: Level2Manager found");
        
        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ PCConfigurationLevel2: Save button listener added");
        }
        else
            Debug.LogError("❌ PCConfigurationLevel2: Save button not assigned!");

        if (hostNameField == null)
            Debug.LogError("❌ PCConfigurationLevel2: Host-Name field not assigned!");

        if (ipAddressField == null)
            Debug.LogError("❌ PCConfigurationLevel2: IP Address field not assigned!");

        if (gatewayField == null)
            Debug.LogError("❌ PCConfigurationLevel2: Gateway field not assigned!");  // NEW

        if (pcHeaderText == null)
            Debug.LogError("❌ PCConfigurationLevel2: PC Header text not assigned!");

        // Start with PC1
        currentPCIndex = 1;
        UpdatePCHeader();
        UpdateInputFields();
    }

    /// <summary>
    /// VALIDATION: Check if this panel should be accessible (only for Task 7)
    /// </summary>
    private void OnEnable()
    {
        // Check if current task is ConfigureIPs (Task 7)
        if (level2Manager != null)
        {
            Level2Manager.TaskType currentTask = level2Manager.GetCurrentTask();
            if (currentTask != Level2Manager.TaskType.ConfigureIPs)
            {
                Debug.LogWarning($"⚠️ PC Configuration opened during Task {(int)currentTask}, not Task 7!");
                Debug.LogWarning("🔒 Disabling PC configuration panel - Task 7 not reached yet");
                gameObject.SetActive(false);
                return;
            }
            Debug.Log("✓ OnEnable: PC Configuration panel enabled for Task 7");
        }
    }

    /// <summary>
    /// Update the header to show which PC is being configured
    /// </summary>
    private void UpdatePCHeader()
    {
        if (pcHeaderText != null)
        {
            string pcName = currentPCIndex == 1 ? "PC-01" : "PC-02";
            string ipToSet = currentPCIndex == 1 ? PC1_IP : PC2_IP;
            
            // Show clearly which PC is being configured
            pcHeaderText.text = $"Configuring {pcName}\n(IP: {ipToSet})";
            pcHeaderText.color = currentPCIndex == 1 ? new Color(0.2f, 0.8f, 1f, 1f) : new Color(1f, 0.6f, 0.2f, 1f);
            
            Debug.Log($"📌 Configuring: {pcName} (IP: {ipToSet})");
        }
    }

    /// <summary>
    /// Clear or restore input fields based on saved state
    /// </summary>
    private void UpdateInputFields()
    {
        // Auto-set Host-Name field (read-only)
        if (hostNameField != null)
        {
            string hostName = currentPCIndex == 1 ? PC1_HOSTNAME : PC2_HOSTNAME;
            hostNameField.text = hostName;
            hostNameField.readOnly = true;  // Make it read-only
            hostNameField.interactable = false;  // Also disable interaction
            Debug.Log($"🔒 Host-Name set to: {hostName} (read-only)");
        }

        // Set IP Address field (editable)
        if (ipAddressField != null)
        {
            // Restore previous input or show placeholder
            if (currentPCIndex == 1)
            {
                ipAddressField.text = pc1IPInput;
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Enter {PC1_IP}";
            }
            else
            {
                ipAddressField.text = pc2IPInput;
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Enter {PC2_IP}";
            }
        }

        // Set Gateway field (read-only, populated by RefreshGatewayFieldVisibility)
        if (gatewayField != null && level2Manager != null && level2Manager.IsRouterConfigured())
        {
            // Router is configured - populate gateway IP (field should already be visible from RefreshGatewayFieldVisibility)
            gatewayField.text = GATEWAY_IP;
            gatewayField.readOnly = true;
            gatewayField.interactable = false;
            Debug.Log($"🔒 Gateway set to: {GATEWAY_IP} (from router config - read-only)");
        }
    }

    /// <summary>
    /// Save input before switching PCs
    /// </summary>
    private void SaveCurrentInput()
    {
        if (ipAddressField != null)
        {
            if (currentPCIndex == 1)
                pc1IPInput = ipAddressField.text;
            else
                pc2IPInput = ipAddressField.text;
        }
    }

    /// <summary>
    /// Save button clicked
    /// </summary>
    private void OnSaveButtonClicked()
    {
        // VALIDATION: Check if this is the right task
        if (level2Manager != null && level2Manager.GetCurrentTask() != Level2Manager.TaskType.ConfigureIPs)
        {
            ShowError("❌ NOT AVAILABLE\n\nPC configuration is only for Task 7\nComplete earlier tasks first");
            Debug.LogWarning("⚠️ Save rejected - current task is not ConfigureIPs");
            return;
        }

        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log($"🔘 Save button clicked for PC{currentPCIndex}");

        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string expectedIP = currentPCIndex == 1 ? PC1_IP : PC2_IP;

        Debug.Log($"📝 Input IP: '{ipAddress}', Expected: '{expectedIP}'");

        if (string.IsNullOrEmpty(ipAddress))
        {
            ShowError($"❌ IP Address cannot be empty\nExpected: {expectedIP}");
            return;
        }

        if (ipAddress != expectedIP)
        {
            ShowError($"❌ Incorrect IP Address\nCorrect IP: {expectedIP}");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;
        
        // Store configured IP for ping test reference (NEW)
        if (currentPCIndex == 1)
            configuredPC1IP = ipAddress;
        else
            configuredPC2IP = ipAddress;
        
        Debug.Log($"✓ PC{currentPCIndex} configuration validated!");
        Debug.Log($"✓ Stored IP: PC{currentPCIndex} = {ipAddress}"); // NEW: Log stored IP
        ShowSuccess();
    }

    /// <summary>
    /// <summary>
    /// Show error message
    /// </summary>
    private void ShowError(string errorMessage)
    {
        if (level2Manager == null)
            return;

        level2Manager.ShowValidationError(errorMessage);
        Debug.Log(errorMessage);
    }

    /// <summary>
    /// Show success message and advance
    /// </summary>
    private void ShowSuccess()
    {
        if (level2Manager == null)
            return;

        string pcName = currentPCIndex == 1 ? "PC-01" : "PC-02";
        level2Manager.ShowValidationSuccess($"✓ {pcName} Configuration Complete");
        Debug.Log($"✓ {pcName} configured successfully");

        // Mark this PC as configured
        if (currentPCIndex == 1)
            pc1Configured = true;
        else
            pc2Configured = true;
        
        // Save IP configuration to SessionManager
        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        if (SessionManager.Instance != null && !string.IsNullOrEmpty(ipAddress))
        {
            SessionManager.Instance.SaveIPConfiguration(pcName, ipAddress);
            Debug.Log($"✓ SessionManager: IP {ipAddress} saved for {pcName}");
        }

        // NEW: Update router interface table to show PC ports as UP
        RouterConfigurationLevel2 routerConfig = FindAnyObjectByType<RouterConfigurationLevel2>();
        if (routerConfig != null)
        {
            routerConfig.UpdateInterfaceTable();
            Debug.Log($"🔌 Router interface table updated after {pcName} configuration");
        }

        StartCoroutine(AdvanceAfterDelay());
    }

    /// <summary>
    /// After configuration, advance or switch to next PC
    /// </summary>
    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        // If both PCs configured, advance task but KEEP PANEL OPEN for Ping test
        if (pc1Configured && pc2Configured)
        {
            Debug.Log("✓ Both PCs configured! Completing Task 7 and advancing to Task 8...");
            level2Manager.CompleteCurrentTask();
            // Panel stays active - don't close it
        }
        // If only PC1 done, switch to PC2
        else if (pc1Configured && !pc2Configured)
        {
            Debug.Log("✓ PC1 done! Switching to PC2...");
            SaveCurrentInput();
            currentPCIndex = 2;
            UpdatePCHeader();
            UpdateInputFields();
            isSavingInProgress = false;  // Allow next save
        }
        // If only PC2 done, switch to PC1
        else if (pc2Configured && !pc1Configured)
        {
            Debug.Log("✓ PC2 done! Switching to PC1...");
            SaveCurrentInput();
            currentPCIndex = 1;
            UpdatePCHeader();
            UpdateInputFields();
            isSavingInProgress = false;  // Allow next save
        }
        else
        {
            Debug.Log("⏳ Waiting for PC configuration...");
        }
    }

    /// <summary>
    /// Public method to open configuration for specific PC (called from Level2Manager)
    /// </summary>
    public void OpenConfigurationForPC(int pcIndex)
    {
        // NEW: Check if router is configured first
        if (level2Manager != null && !level2Manager.IsRouterConfigured())
        {
            ShowError("❌ ROUTER NOT CONFIGURED\nConfigure router gateway first");
            Debug.LogWarning("⚠️ Cannot configure PC - router not configured yet");
            return;
        }
        
        currentPCIndex = pcIndex;
        UpdatePCHeader();
        UpdateInputFields();
        gameObject.SetActive(true);
        
        // NEW: Log the gateway being used
        string gatewayIP = level2Manager != null ? level2Manager.GetConfiguredGatewayIP() : "";
        Debug.Log($"🔧 Configuration panel opened for PC{pcIndex} (Gateway: {gatewayIP})");
    }

    /// <summary>
    /// Check if PC1 is configured
    /// </summary>
    public bool IsPC1Configured() => pc1Configured;

    /// <summary>
    /// Check if PC2 is configured
    /// </summary>
    public bool IsPC2Configured() => pc2Configured;

    /// <summary>
    /// Reset configuration state (for testing or restart)
    /// </summary>
    public void ResetConfiguration()
    {
        pc1Configured = false;
        pc2Configured = false;
        pc1IPInput = "";
        pc2IPInput = "";
        configuredPC1IP = "";  // NEW: Clear stored IPs
        configuredPC2IP = "";  // NEW: Clear stored IPs
        currentPCIndex = 1;
        isSavingInProgress = false;
        UpdatePCHeader();
        UpdateInputFields();
        gameObject.SetActive(false);
        Debug.Log("🔄 PC Configuration reset");
    }

    /// <summary>
    /// Called when level is retried - full reset
    /// </summary>
    public void ResetForRetry()
    {
        ResetConfiguration();
        Debug.Log("🔄 PCConfigurationLevel2 reset for retry");
    }

    /// <summary>
    /// NEW: Get the configured IP for a specific PC (for ping test reference)
    /// </summary>
    public string GetConfiguredPC1IP()
    {
        return configuredPC1IP;
    }

    /// <summary>
    /// NEW: Get the configured IP for PC2 (for ping test reference)
    /// </summary>
    public string GetConfiguredPC2IP()
    {
        return configuredPC2IP;
    }

    /// <summary>
    /// NEW: Check if both PCs are fully configured
    /// </summary>
    public bool AreBothPCsConfigured()
    {
        return pc1Configured && pc2Configured && !string.IsNullOrEmpty(configuredPC1IP) && !string.IsNullOrEmpty(configuredPC2IP);
    }

    /// <summary>
    /// NEW: Clear configuration fields when undoing ConfigureIPs task
    /// </summary>
    public void ClearConfigurationFields()
    {
        if (hostNameField != null)
            hostNameField.text = "";

        if (ipAddressField != null)
            ipAddressField.text = "";

        if (gatewayField != null)  // NEW
            gatewayField.text = "";

        pc1Configured = false;
        pc2Configured = false;
        configuredPC1IP = "";
        configuredPC2IP = "";
        pc1IPInput = "";
        pc2IPInput = "";
        currentPCIndex = 1;
        isSavingInProgress = false;
        
        UpdatePCHeader();
        UpdateInputFields();
        Debug.Log("✓ PC configuration fields cleared and ready for re-entry");
    }

    /// <summary>
    /// NEW: Refresh gateway field visibility when router configuration changes
    /// Called from RouterConfigurationLevel2 after router save succeeds (Level 1 pattern)
    /// </summary>
    public void RefreshGatewayFieldVisibility()
    {
        Level2Manager level2Mgr = FindAnyObjectByType<Level2Manager>();
        
        Debug.Log($"🔄 PCConfigurationLevel2 RefreshGatewayFieldVisibility - Checking router status...");
        
        if (level2Mgr != null && level2Mgr.IsRouterConfigured())
        {
            // Router is configured - show and populate the gateway
            if (gatewayFieldContainer != null)
            {
                gatewayFieldContainer.SetActive(true);
                Debug.Log("✓ RefreshGatewayFieldVisibility: Gateway field shown (Router configured)");
            }
            else if (gatewayField != null)
            {
                gatewayField.gameObject.SetActive(true);
                Debug.Log("✓ RefreshGatewayFieldVisibility: Gateway field shown directly (no container)");
            }

            if (gatewayField != null)
            {
                gatewayField.text = GATEWAY_IP;
                gatewayField.readOnly = true;
                gatewayField.interactable = false;
                Debug.Log($"✓ RefreshGatewayFieldVisibility: Gateway populated with {GATEWAY_IP}");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ RefreshGatewayFieldVisibility: Router NOT configured - cannot show gateway");
        }
    }
}

