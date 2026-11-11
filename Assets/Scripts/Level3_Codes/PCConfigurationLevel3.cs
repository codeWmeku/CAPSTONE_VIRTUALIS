using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// PC Network Configuration for Level 3 Task 10
/// Dynamically configures PC1, PC2, PC3, PC4 with their respective IPs
/// Shows which PC is being configured in UI
/// Similar to Level2Manager but for 4 PCs instead of 2
/// </summary>
public class PCConfigurationLevel3 : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI pcHeaderText;         // Shows "Configuring PC-01", "PC-02", etc.
    [SerializeField] private TMP_InputField hostNameField;        // Host-Name (read-only, auto-generated)
    [SerializeField] private TMP_InputField ipAddressField;        // IP Address field (editable)
    [SerializeField] private Button saveButton;                    // Save button

    private Level3Manager level3Manager;
    private int currentPCIndex = 1;  // 1 for PC1, 2 for PC2, 3 for PC3, 4 for PC4
    private bool pc1Configured = false;
    private bool pc2Configured = false;
    private bool pc3Configured = false;
    private bool pc4Configured = false;
    private string pc1IPInput = "";  // Remember PC1 input
    private string pc2IPInput = "";  // Remember PC2 input
    private string pc3IPInput = "";  // Remember PC3 input
    private string pc4IPInput = "";  // Remember PC4 input
    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves

    // Correct IPs for each PC in star topology (same subnet as Level 5)
    private const string PC1_IP = "192.168.1.2";
    private const string PC2_IP = "192.168.1.3";
    private const string PC3_IP = "192.168.1.4";
    private const string PC4_IP = "192.168.1.5";
    private const string GATEWAY_IP = "192.168.1.1";  // Default gateway (Switch)
    private const string SUBNET_MASK = "255.255.255.0";
    private const float SUCCESS_MESSAGE_DURATION = 0.8f;

    // Host names for each PC
    private const string PC1_HOSTNAME = "CCSE-01";
    private const string PC2_HOSTNAME = "CCSE-02";
    private const string PC3_HOSTNAME = "CCSE-03";
    private const string PC4_HOSTNAME = "CCSE-04";

    private void Start()
    {
        level3Manager = FindAnyObjectByType<Level3Manager>();
        
        if (level3Manager == null)
        {
            Debug.LogError("❌ PCConfigurationLevel3: Level3Manager not found!");
            return;
        }
        
        Debug.Log("✓ PCConfigurationLevel3: Level3Manager found");
        
        if (saveButton != null)
        {
            saveButton.onClick.AddListener(OnSaveButtonClicked);
            Debug.Log("✓ PCConfigurationLevel3: Save button listener added");
        }
        else
            Debug.LogError("❌ PCConfigurationLevel3: Save button not assigned!");

        if (hostNameField == null)
            Debug.LogError("❌ PCConfigurationLevel3: Host-Name field not assigned!");

        if (ipAddressField == null)
            Debug.LogError("❌ PCConfigurationLevel3: IP Address field not assigned!");

        if (pcHeaderText == null)
            Debug.LogError("❌ PCConfigurationLevel3: PC Header text not assigned!");

        // Start with PC1
        currentPCIndex = 1;
        UpdatePCHeader();
        UpdateInputFields();
    }

    /// <summary>
    /// Called when panel is enabled - no validation needed (Level 2 style)
    /// </summary>
    private void OnEnable()
    {
        Debug.Log("✓ PCConfigurationLevel3.OnEnable() called - No validation (Level 2 style)");
    }

    /// <summary>
    /// Update the header to show which PC is being configured
    /// </summary>
    private void UpdatePCHeader()
    {
        if (pcHeaderText != null)
        {
            string pcName = $"PC-{currentPCIndex:D2}";
            string ipToSet = GetIPForPC(currentPCIndex);
            
            // Match Level 2 format: "Configuring PC-XX\n(IP: xxx.xxx.xxx.xxx)"
            pcHeaderText.text = $"Configuring {pcName}\n(IP: {ipToSet})";
            
            // Color code each PC
            Color[] colors = new Color[]
            {
                new Color(0.2f, 0.8f, 1f, 1f),   // PC1: Cyan
                new Color(1f, 0.6f, 0.2f, 1f),   // PC2: Orange
                new Color(0.2f, 1f, 0.6f, 1f),   // PC3: Green
                new Color(1f, 0.2f, 0.6f, 1f)    // PC4: Magenta
            };
            pcHeaderText.color = colors[currentPCIndex - 1];
            
            Debug.Log($"📌 Header updated: Configuring {pcName} (IP: {ipToSet})");
        }
    }

    /// <summary>
    /// Get correct IP for a specific PC
    /// </summary>
    private string GetIPForPC(int pcIndex)
    {
        return pcIndex switch
        {
            1 => PC1_IP,
            2 => PC2_IP,
            3 => PC3_IP,
            4 => PC4_IP,
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Get host name for a specific PC
    /// </summary>
    private string GetHostNameForPC(int pcIndex)
    {
        return pcIndex switch
        {
            1 => PC1_HOSTNAME,
            2 => PC2_HOSTNAME,
            3 => PC3_HOSTNAME,
            4 => PC4_HOSTNAME,
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Clear or restore input fields based on saved state
    /// </summary>
    private void UpdateInputFields()
    {
        // Auto-set Host-Name field (read-only)
        if (hostNameField != null)
        {
            string hostName = GetHostNameForPC(currentPCIndex);
            hostNameField.text = hostName;
            hostNameField.readOnly = true;  // Make it read-only
            hostNameField.interactable = false;  // Also disable interaction
            Debug.Log($"🔒 Host-Name set to: {hostName} (read-only)");
        }

        // Set IP Address field (editable)
        if (ipAddressField != null)
        {
            string savedInput = GetSavedIPInput(currentPCIndex);
            string expectedIP = GetIPForPC(currentPCIndex);
            
            ipAddressField.text = savedInput;
            ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Enter {expectedIP}";
        }
    }

    /// <summary>
    /// Refresh gateway field visibility based on switch configuration status
    /// Called by Level3Manager after switch is configured
    /// </summary>
    public void RefreshGatewayFieldVisibility()
    {
        Debug.Log("🔄 RefreshGatewayFieldVisibility() called");
        // For now, this is a placeholder for future enhancement
        // Gateway field visibility logic can be added here when needed
    }

    /// <summary>
    /// Get saved input for a PC
    /// </summary>
    private string GetSavedIPInput(int pcIndex)
    {
        return pcIndex switch
        {
            1 => pc1IPInput,
            2 => pc2IPInput,
            3 => pc3IPInput,
            4 => pc4IPInput,
            _ => ""
        };
    }

    /// <summary>
    /// Save current input before switching PCs
    /// </summary>
    private void SaveCurrentInput()
    {
        if (ipAddressField != null)
        {
            switch (currentPCIndex)
            {
                case 1: pc1IPInput = ipAddressField.text; break;
                case 2: pc2IPInput = ipAddressField.text; break;
                case 3: pc3IPInput = ipAddressField.text; break;
                case 4: pc4IPInput = ipAddressField.text; break;
            }
        }
    }

    /// <summary>
    /// Save button clicked
    /// </summary>
    private void OnSaveButtonClicked()
    {
        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log($"🔘 Save button clicked for PC{currentPCIndex}");

        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string expectedIP = GetIPForPC(currentPCIndex);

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

        Debug.Log($"✓ PC{currentPCIndex} configuration validated!");
        ShowSuccess();
    }

    /// <summary>
    /// Show error message
    /// </summary>
    private void ShowError(string errorMessage)
    {
        if (level3Manager == null)
            return;

        level3Manager.ShowValidationError(errorMessage);
        Debug.Log(errorMessage);
    }

    /// <summary>
    /// Show success message and advance
    /// </summary>
    private void ShowSuccess()
    {
        if (level3Manager == null)
            return;

        string pcName = $"PC-{currentPCIndex:D2}";
        level3Manager.ShowValidationSuccess($"✓ {pcName} Configuration Complete");
        Debug.Log($"✓ PC{currentPCIndex} configured successfully");

        // Mark this PC as configured
        switch (currentPCIndex)
        {
            case 1: pc1Configured = true; break;
            case 2: pc2Configured = true; break;
            case 3: pc3Configured = true; break;
            case 4: pc4Configured = true; break;
        }
        
        // Update switch interface table to show this port as UP
        SwitchConfigurationLevel3 switchConfig = FindAnyObjectByType<SwitchConfigurationLevel3>();
        if (switchConfig != null)
        {
            switchConfig.UpdateInterfaceTable();
            Debug.Log($"🔌 Switch interface table updated after PC{currentPCIndex} configuration");
        }
        
        // Save IP configuration to SessionManager
        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        if (SessionManager.Instance != null && !string.IsNullOrEmpty(ipAddress))
        {
            SessionManager.Instance.SaveIPConfiguration(pcName, ipAddress);
            Debug.Log($"✓ SessionManager: IP {ipAddress} saved for {pcName}");
        }

        StartCoroutine(AdvanceAfterDelay());
    }

    /// <summary>
    /// After configuration, advance or switch to next PC
    /// </summary>
    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        // If all 4 PCs configured, advance task but KEEP PANEL OPEN for Ping test
        if (pc1Configured && pc2Configured && pc3Configured && pc4Configured)
        {
            Debug.Log("✓ All 4 PCs configured! Panel stays open for Ping test...");
            level3Manager.CompleteCurrentTask();
            // Panel stays active - don't close it
        }
        // If not all done, switch to next unconfigured PC
        else
        {
            for (int i = 1; i <= 4; i++)
            {
                bool isConfigured = i switch
                {
                    1 => pc1Configured,
                    2 => pc2Configured,
                    3 => pc3Configured,
                    4 => pc4Configured,
                    _ => false
                };

                if (!isConfigured)
                {
                    Debug.Log($"✓ Moving to PC{i}...");
                    SaveCurrentInput();
                    currentPCIndex = i;
                    UpdatePCHeader();
                    UpdateInputFields();
                    isSavingInProgress = false;  // Allow next save
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Public method to open configuration for specific PC (called from Level3Manager)
    /// </summary>
    public void OpenConfigurationForPC(int pcIndex)
    {
        Debug.Log($"🔧 OpenConfigurationForPC({pcIndex}) called");
        currentPCIndex = pcIndex;
        UpdatePCHeader();
        UpdateInputFields();
        Debug.Log($"📌 About to call SetActive(true) - this will trigger OnEnable()");
        gameObject.SetActive(true);
        Debug.Log($"✓ SetActive(true) completed, panel state: active={gameObject.activeSelf}");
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
    /// Check if PC3 is configured
    /// </summary>
    public bool IsPC3Configured() => pc3Configured;

    /// <summary>
    /// Check if PC4 is configured
    /// </summary>
    public bool IsPC4Configured() => pc4Configured;

    /// <summary>
    /// Returns the configured IP for a given PC index (1–4).
    /// Falls back to the expected IP constant if called before save.
    /// </summary>
    public string GetConfiguredIP(int pcIndex)
    {
        return pcIndex switch
        {
            1 => PC1_IP,
            2 => PC2_IP,
            3 => PC3_IP,
            4 => PC4_IP,
            _ => ""
        };
    }

    /// <summary>
    /// Check if all 4 PCs are configured
    /// </summary>
    public bool AreAllPCsConfigured()
    {
        return pc1Configured && pc2Configured && pc3Configured && pc4Configured;
    }

    public void ResetConfiguration()
    {
        pc1Configured = false;
        pc2Configured = false;
        pc3Configured = false;
        pc4Configured = false;
        pc1IPInput = "";
        pc2IPInput = "";
        pc3IPInput = "";
        pc4IPInput = "";
        currentPCIndex = 1;
        isSavingInProgress = false;
        UpdatePCHeader();
        UpdateInputFields();
        // Don't auto-close panel on reset - let Level3Manager control visibility
        // gameObject.SetActive(false);
        Debug.Log("🔄 PC Configuration reset");
    }

    /// <summary>
    /// Called when level is retried - full reset
    /// </summary>
    public void ResetForRetry()
    {
        ResetConfiguration();
        Debug.Log("🔄 PCConfigurationLevel3 reset for retry");
    }
}
