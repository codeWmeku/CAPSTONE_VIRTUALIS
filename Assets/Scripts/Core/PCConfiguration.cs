using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles PC Network Configuration for Level 1
/// Professional networking panel with:
/// - Host-Name (editable)
/// - IP Address (editable, e.g., 192.168.1.2)
/// - Default Gateway (fixed, 192.168.1.1)
/// - Subnet Mask (editable, 255.255.255.0)
/// 
/// Learning objectives:
/// - Students understand basic IP configuration
/// - Gateway is the switch/router on the network
/// - Subnet mask defines network boundaries
/// </summary>
public class PCConfiguration : MonoBehaviour
{
    [SerializeField] private TMP_InputField hostNameField;
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private TMP_InputField gatewayField;          // Default Gateway (read-only)
    [SerializeField] private GameObject gatewayFieldContainer;     // Parent GameObject to hide/show gateway
    [SerializeField] private TMP_InputField subnetMaskField;       // Subnet Mask (editable)
    [SerializeField] private Button saveButton;

    private Level1Manager level1Manager;
    
    // Networking constants
    private const string VALID_IP = "192.168.1.2";
    private const string DEFAULT_GATEWAY = "192.168.1.1";
    private const string VALID_SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 0.8f;

    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();
        
        if (level1Manager == null)
            Debug.LogError("❌ PCConfiguration: Level1Manager not found!");
        else
            Debug.Log("✓ PCConfiguration: Level1Manager found");
        
        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ PCConfiguration: Save button listener added");
        }
        else
            Debug.LogError("❌ PCConfiguration: Save button not assigned!");

        // Validate all fields
        if (hostNameField == null)
            Debug.LogError("❌ PCConfiguration: Host-Name field not assigned!");
        if (ipAddressField == null)
            Debug.LogError("❌ PCConfiguration: IP Address field not assigned!");
        if (gatewayField == null)
            Debug.LogError("❌ PCConfiguration: Gateway field not assigned!");
        if (gatewayFieldContainer == null)
            Debug.LogWarning("⚠️ PCConfiguration: Gateway field container not assigned (optional - field will still be visible)");
        if (subnetMaskField == null)
            Debug.LogError("❌ PCConfiguration: Subnet Mask field not assigned!");
        
        // Initialize with defaults
        InitializePanel();
    }

    private void OnEnable()
    {
        // Only show gateway if router has been configured
        Level1Manager level1Mgr = FindAnyObjectByType<Level1Manager>();
        
        Debug.Log($"🔍 PCConfiguration OnEnable - Checking router status...");
        if (level1Mgr != null)
        {
            bool routerConfigured = level1Mgr.IsRouterConfigured();
            Debug.Log($"📊 Level1Manager found. IsRouterConfigured: {routerConfigured}");
        }
        else
        {
            Debug.LogError("❌ Level1Manager NOT found!");
        }
        
        if (level1Mgr != null && level1Mgr.IsRouterConfigured())
        {
            // Router is configured - show and populate the gateway
            if (gatewayFieldContainer != null)
            {
                gatewayFieldContainer.SetActive(true);
                Debug.Log("✓ OnEnable: Gateway field shown (Router configured)");
            }
            else if (gatewayField != null)
            {
                gatewayField.gameObject.SetActive(true);
                Debug.Log("✓ OnEnable: Gateway field shown directly (no container)");
            }

            if (gatewayField != null)
            {
                gatewayField.text = DEFAULT_GATEWAY;
                gatewayField.readOnly = true;
                gatewayField.interactable = false;
                Debug.Log($"✓ OnEnable: Gateway populated with {DEFAULT_GATEWAY}");
            }
        }
        else
        {
            // Router not yet configured - keep gateway hidden
            Debug.Log("⚠️ OnEnable: Router NOT configured - hiding gateway field");
            if (gatewayFieldContainer != null)
            {
                gatewayFieldContainer.SetActive(false);
                Debug.Log("⚠️ OnEnable: Gateway field hidden (Router not configured)");
            }
            else if (gatewayField != null)
            {
                gatewayField.gameObject.SetActive(false);
                Debug.Log("⚠️ OnEnable: Gateway field hidden directly");
            }
        }

        // Display configuration instructions when panel opens
        if (level1Manager != null)
        {
            level1Manager.UpdateConfigurationInstructions();
            Debug.Log("✓ OnEnable: Configuration instructions updated");
        }
    }

    private void InitializePanel()
    {
        // Hide gateway field until router is configured
        if (gatewayFieldContainer != null)
        {
            gatewayFieldContainer.SetActive(false);
            Debug.Log("✓ Gateway field hidden until router configuration is complete");
        }
        else if (gatewayField != null)
        {
            // If container not assigned, at least hide the field itself
            gatewayField.gameObject.SetActive(false);
            Debug.Log("✓ Gateway field hidden (no container assigned)");
        }

        // Note: Configuration instructions are displayed when the configuration panel is opened
        // for the ConfigurePC task via OnEnable(), not here at initialization
    }

    private void OnSaveButtonClicked()
    {
        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log("🔘 Save button clicked");

        string hostName = hostNameField != null ? hostNameField.text.Trim() : "";
        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string gateway = gatewayField != null ? gatewayField.text.Trim() : "";
        string subnetMask = subnetMaskField != null ? subnetMaskField.text.Trim() : "";

        Debug.Log($"📝 Configuration - Host-Name: '{hostName}', IP: '{ipAddress}', Gateway: '{gateway}', Subnet: '{subnetMask}'");

        // Validate Host-Name
        if (string.IsNullOrEmpty(hostName))
        {
            ShowError("❌ Host-Name cannot be empty\n(e.g., CCSE-01)");
            return;
        }

        if (!IsValidHostName(hostName))
        {
            ShowError("❌ Host-Name invalid\nUse alphanumeric and hyphens only\n(e.g., CCSE-01, PC-Lab-01)");
            return;
        }

        // Validate IP Address
        if (string.IsNullOrEmpty(ipAddress))
        {
            ShowError("❌ IP Address cannot be empty\n(e.g., 192.168.1.2)");
            return;
        }

        if (ipAddress != VALID_IP)
        {
            ShowError($"❌ Incorrect IP Address\nExpected: {VALID_IP}");
            return;
        }

        // Validate Gateway
        if (string.IsNullOrEmpty(gateway))
        {
            ShowError($"❌ Gateway not available\nRouter interface must be configured first\nwith IP address 192.168.1.1");
            return;
        }

        if (gateway != DEFAULT_GATEWAY)
        {
            ShowError($"❌ Gateway must be: {DEFAULT_GATEWAY}\n(Router interface on network)");
            return;
        }

        // Validate Subnet Mask
        if (string.IsNullOrEmpty(subnetMask))
        {
            ShowError("❌ Subnet Mask cannot be empty\n(e.g., 255.255.255.0)");
            return;
        }

        if (subnetMask != VALID_SUBNET_MASK)
        {
            ShowError($"❌ Incorrect Subnet Mask\nExpected: {VALID_SUBNET_MASK}\n(Class C network)");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;

        Debug.Log("✓ All network validations passed!");
        ShowSuccess(hostName, ipAddress, gateway, subnetMask);
    }

    private bool IsValidHostName(string hostName)
    {
        if (hostName.Length < 1 || hostName.Length > 63)
            return false;

        if (hostName.StartsWith("-") || hostName.EndsWith("-"))
            return false;

        foreach (char c in hostName)
        {
            if (!char.IsLetterOrDigit(c) && c != '-')
                return false;
        }

        return true;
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

    private void ShowSuccess(string hostName, string ipAddress, string gateway, string subnetMask)
    {
        if (level1Manager == null)
            return;

        level1Manager.ShowValidationSuccess($"✓ {hostName} Configured\nIP: {ipAddress} | GW: {gateway}");
        level1Manager.SetPCConfigured(true);
        Debug.Log($"✓ PC Configured - Host: {hostName}, IP: {ipAddress}, GW: {gateway}, Subnet: {subnetMask}");
        
        // Save configuration to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SaveIPConfiguration(hostName, ipAddress);
            Debug.Log($"✓ SessionManager: Configuration saved for {hostName}");
        }

        // Notify the router interface table so Fa0/1 shows UP with the PC's IP
        RouterConfiguration routerConfig = FindAnyObjectByType<RouterConfiguration>(FindObjectsInactive.Include);
        if (routerConfig != null)
            routerConfig.RefreshInterfaceTable();

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        // Keep isSavingInProgress = true so duplicate Save taps after success do nothing.
        // It resets only on ClearConfigurationFields() (undo/reset path).

        if (level1Manager != null)
        {
            // Advance to Task 7 (Ping Test) - the final task
            level1Manager.AdvanceTaskPublic();
            Debug.Log("✓ PC Configuration saved - Advancing to Task 7 (Ping Test)");
        }
    }

    /// <summary>
    /// Full reset for level retry — clears all fields and resets save state.
    /// </summary>
    public void ResetForRetry()
    {
        ClearConfigurationFields();
        ResetGatewayFieldVisibility();
        isSavingInProgress = false;
        Debug.Log("✓ PCConfiguration reset for retry");
    }

    /// <summary>
    /// Clear all configuration fields when undoing PC configuration task
    /// </summary>
    public void ClearConfigurationFields()
    {
        if (hostNameField != null)
        {
            hostNameField.text = "";
            Debug.Log("✓ Host-Name field cleared");
        }

        if (ipAddressField != null)
        {
            ipAddressField.text = "";
            Debug.Log("✓ IP Address field cleared");
        }

        if (subnetMaskField != null)
        {
            subnetMaskField.text = "";
            Debug.Log("✓ Subnet Mask field cleared");
        }

        // Keep gateway field visible and populated if router is still configured
        // Only clear the gateway text, but keep it showing
        if (gatewayField != null)
        {
            // Check if router is still configured
            Level1Manager level1Mgr = FindAnyObjectByType<Level1Manager>();
            if (level1Mgr != null && level1Mgr.IsRouterConfigured())
            {
                // Router is configured - repopulate gateway
                gatewayField.text = "192.168.1.1";
                gatewayField.readOnly = true;
                gatewayField.interactable = false;
                Debug.Log("✓ Gateway field remains populated (router still configured)");
            }
            else
            {
                // Router not configured - clear gateway
                gatewayField.text = "";
                Debug.Log("✓ Gateway field cleared");
            }
        }

        isSavingInProgress = false;
        Debug.Log("✓ PC configuration fields cleared and ready for re-entry");
    }

    /// <summary>
    /// Fully reset gateway field visibility (used when router config is undone)
    /// </summary>
    public void ResetGatewayFieldVisibility()
    {
        // Hide gateway field
        if (gatewayFieldContainer != null)
        {
            gatewayFieldContainer.SetActive(false);
        }
        else if (gatewayField != null)
        {
            gatewayField.gameObject.SetActive(false);
        }

        if (gatewayField != null)
        {
            gatewayField.text = "";
            Debug.Log("✓ Gateway field hidden and reset");
        }
    }

    /// <summary>
    /// Check if PC configuration is complete (for undo logic)
    /// Returns true if all required fields have been saved successfully
    /// </summary>
    public bool IsPCConfigured()
    {
        // Check if any field is empty - if so, not configured
        if (hostNameField == null || ipAddressField == null || gatewayField == null || subnetMaskField == null)
            return false;

        // If all fields are empty, not configured
        if (string.IsNullOrEmpty(hostNameField.text) && 
            string.IsNullOrEmpty(ipAddressField.text) && 
            string.IsNullOrEmpty(subnetMaskField.text))
            return false;

        // If fields have been filled and not cleared by undo, consider it configured
        bool hasHostName = !string.IsNullOrEmpty(hostNameField.text);
        bool hasIPAddress = !string.IsNullOrEmpty(ipAddressField.text) && ipAddressField.text == VALID_IP;
        bool hasSubnetMask = !string.IsNullOrEmpty(subnetMaskField.text) && subnetMaskField.text == VALID_SUBNET_MASK;

        return hasHostName && hasIPAddress && hasSubnetMask;
    }

    /// <summary>
    /// Get the configured IP address (used by ping test)
    /// </summary>
    public string GetConfiguredIP()
    {
        return ipAddressField != null ? ipAddressField.text : VALID_IP;
    }

    /// <summary>
    /// Refresh gateway field visibility after router configuration is saved.
    /// Call this from RouterConfiguration after router save succeeds.
    /// </summary>
    public void RefreshGatewayFieldVisibility()
    {
        Level1Manager level1Mgr = FindAnyObjectByType<Level1Manager>();
        
        Debug.Log($"🔄 PCConfiguration RefreshGatewayFieldVisibility - Checking router status...");
        
        if (level1Mgr != null && level1Mgr.IsRouterConfigured())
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
                gatewayField.text = DEFAULT_GATEWAY;
                gatewayField.readOnly = true;
                gatewayField.interactable = false;
                Debug.Log($"✓ RefreshGatewayFieldVisibility: Gateway populated with {DEFAULT_GATEWAY}");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ RefreshGatewayFieldVisibility: Router NOT configured - cannot show gateway");
        }
    }
}
