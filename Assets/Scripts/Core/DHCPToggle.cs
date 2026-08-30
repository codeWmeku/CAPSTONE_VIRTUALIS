using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles DHCP Toggle for bonus learning
/// Allows users to switch between static and dynamic IP assignment
/// </summary>
public class DHCPToggle : MonoBehaviour
{
    [SerializeField] private Button dhcpButton;
    [SerializeField] private TMP_InputField hostNameField;
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private Button saveButton;
    [SerializeField] private TextMeshProUGUI dhcpStatusText; // Shows DHCP status info
    
    private Level1Manager level1Manager;
    private bool isDHCPEnabled = false;
    private const string DHCP_SERVER_IP = "192.168.0.1";
    private const string DHCP_ASSIGNED_IP = "192.168.0.100";
    private const string STATIC_IP = "192.168.0.2";

    private void Start()
    {
        level1Manager = FindAnyObjectByType<Level1Manager>();

        if (dhcpButton != null)
        {
            dhcpButton.onClick.AddListener(OnDHCPButtonClicked);
            Debug.Log("✓ DHCPToggle: DHCP button listener added");
        }
        else
            Debug.LogError("❌ DHCPToggle: DHCP button not assigned!");

        if (dhcpStatusText != null)
            dhcpStatusText.text = "";
    }

    private void OnDHCPButtonClicked()
    {
        isDHCPEnabled = !isDHCPEnabled;

        if (isDHCPEnabled)
            EnableDHCP();
        else
            DisableDHCP();
    }

    /// <summary>
    /// Enable DHCP mode - show auto-assigned IP
    /// </summary>
    private void EnableDHCP()
    {
        Debug.Log("🔄 DHCP Enabled - Switching to automatic IP assignment");

        // Disable manual input fields
        if (hostNameField != null)
            hostNameField.interactable = false;

        if (ipAddressField != null)
        {
            ipAddressField.interactable = false;
            ipAddressField.text = DHCP_ASSIGNED_IP;
        }

        // Disable save button (DHCP is automatic)
        if (saveButton != null)
            saveButton.interactable = false;

        // Show DHCP status
        if (dhcpStatusText != null)
        {
            dhcpStatusText.text = $"✓ DHCP Enabled\n" +
                                 $"DHCP Server: {DHCP_SERVER_IP}\n" +
                                 $"Assigned IP: {DHCP_ASSIGNED_IP}\n" +
                                 $"\nRouter automatically assigned this IP\nto the PC on the network.";
            dhcpStatusText.color = Color.green;
        }

        Debug.Log($"✓ DHCP Mode: IP automatically assigned as {DHCP_ASSIGNED_IP}");
    }

    /// <summary>
    /// Disable DHCP mode - return to static IP
    /// </summary>
    private void DisableDHCP()
    {
        Debug.Log("🔄 DHCP Disabled - Switching back to static IP assignment");

        // Re-enable manual input fields
        if (hostNameField != null)
            hostNameField.interactable = true;

        if (ipAddressField != null)
        {
            ipAddressField.interactable = true;
            ipAddressField.text = STATIC_IP;
        }

        // Re-enable save button
        if (saveButton != null)
            saveButton.interactable = true;

        // Clear DHCP status
        if (dhcpStatusText != null)
        {
            dhcpStatusText.text = "Static IP mode - Enter configuration manually";
            dhcpStatusText.color = Color.white;
        }

        Debug.Log("✓ Static Mode: Manual IP configuration enabled");
    }

    /// <summary>
    /// Get current DHCP status
    /// </summary>
    public bool IsDHCPEnabled() => isDHCPEnabled;

    /// <summary>
    /// Get current assigned IP (either DHCP or static)
    /// </summary>
    public string GetCurrentIP()
    {
        if (isDHCPEnabled)
            return DHCP_ASSIGNED_IP;
        
        return ipAddressField != null ? ipAddressField.text : STATIC_IP;
    }
}
