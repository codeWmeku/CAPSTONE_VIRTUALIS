using UnityEngine;
using TMPro;

/// <summary>
/// PC Configuration panel for Level 3 - DHCP Configuration
/// Handles configuration of DHCP server on Router
/// </summary>
public class PCConfigurationLevel3 : MonoBehaviour
{
    [SerializeField] private TMP_InputField hostNameField;         // Host-Name (editable)
    [SerializeField] private TMP_InputField ipAddressField;        // IP Address (editable)
    [SerializeField] private TMP_InputField dnsServerField;        // DNS Server (read-only: 8.8.8.8)
    [SerializeField] private TMP_InputField subnetMaskField;       // Subnet Mask (read-only: 255.255.255.0)

    private Level3Manager level3Manager;
    private int currentPCIndex = 0;

    private void Start()
    {
        level3Manager = FindAnyObjectByType<Level3Manager>();
    }

    /// <summary>
    /// Open configuration panel for a specific PC
    /// </summary>
    public void OpenConfigurationForPC(int pcIndex)
    {
        currentPCIndex = pcIndex;
        gameObject.SetActive(true);
        Debug.Log($"🔧 Opened configuration panel for PC{pcIndex}");
    }

    /// <summary>
    /// Validate and submit configuration
    /// </summary>
    public void SubmitConfiguration()
    {
        // Validate Host-Name (any non-empty string)
        string hostName = hostNameField?.text ?? "";
        if (string.IsNullOrWhiteSpace(hostName))
        {
            string errorMessage = "❌ INVALID HOST-NAME\nEnter a computer name (e.g., PC1)";
            level3Manager?.ShowValidationError(errorMessage);
            Debug.Log(errorMessage);
            return;
        }

        // Validate DNS Server
        string dnsServer = dnsServerField?.text ?? "";
        if (!IsValidIP(dnsServer))
        {
            string errorMessage = "❌ INVALID DNS SERVER\nExpected: 8.8.8.8";
            level3Manager?.ShowValidationError(errorMessage);
            Debug.Log(errorMessage);
            return;
        }

        // Validate Subnet Mask
        string subnetMask = subnetMaskField?.text ?? "";
        if (subnetMask != "255.255.255.0")
        {
            string errorMessage = "❌ INVALID SUBNET MASK\nExpected: 255.255.255.0";
            level3Manager?.ShowValidationError(errorMessage);
            Debug.Log(errorMessage);
            return;
        }

        // Configuration successful
        string pcName = currentPCIndex == 1 ? "PC1" : currentPCIndex == 2 ? "PC2" : currentPCIndex == 3 ? "PC3" : "PC4";
        level3Manager?.ShowValidationSuccess($"✓ {pcName} Configuration Complete");
        Debug.Log($"✓ PC{currentPCIndex} configuration successful");

        // Move to next PC if needed, otherwise advance task
        if (currentPCIndex < 4)
        {
            OpenConfigurationForPC(currentPCIndex + 1);  // Configure next PC
        }
        else
        {
            // All 4 PCs configured - advance task
            level3Manager?.CompleteCurrentTask();
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Validate IP address format
    /// </summary>
    private bool IsValidIP(string ip)
    {
        if (string.IsNullOrEmpty(ip))
            return false;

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
    /// Close configuration panel
    /// </summary>
    public void CloseConfiguration()
    {
        gameObject.SetActive(false);
        Debug.Log("Configuration panel closed");
    }

    /// <summary>
    /// Check if all PCs are configured
    /// </summary>
    public bool AreAllPCsConfigured()
    {
        // Check if all editable fields have valid values
        return !string.IsNullOrEmpty(hostNameField?.text) &&
               !string.IsNullOrEmpty(ipAddressField?.text) &&
               !string.IsNullOrEmpty(dnsServerField?.text) &&
               !string.IsNullOrEmpty(subnetMaskField?.text);
    }

    /// <summary>
    /// Reset configuration for retry
    /// </summary>
    public void ResetForRetry()
    {
        if (hostNameField != null) hostNameField.text = "";
        if (ipAddressField != null) ipAddressField.text = "";
        if (dnsServerField != null) dnsServerField.text = "";
        if (subnetMaskField != null) subnetMaskField.text = "";
        
        gameObject.SetActive(false);
        Debug.Log("✓ Level 3 PC Configuration reset");
    }
}
