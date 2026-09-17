using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Handles PC Network Configuration for Task 6
/// Validates Host-Name and IP Address inputs
/// Shows messages in Level1Manager's taskText
/// </summary>
public class PCConfiguration : MonoBehaviour
{
    [SerializeField] private TMP_InputField hostNameField;
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private Button saveButton;

    private Level1Manager level1Manager;
    private const string VALID_IP = "192.168.0.2";
    private const float SUCCESS_MESSAGE_DURATION = 2f;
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

        if (hostNameField == null)
            Debug.LogError("❌ PCConfiguration: Host-Name field not assigned!");
        
        if (ipAddressField == null)
            Debug.LogError("❌ PCConfiguration: IP Address field not assigned!");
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

        Debug.Log($"📝 Input values - Host-Name: '{hostName}', IP: '{ipAddress}'");

        if (string.IsNullOrEmpty(hostName))
        {
            ShowError("❌ Host-Name cannot be empty");
            return;
        }

        if (string.IsNullOrEmpty(ipAddress))
        {
            ShowError("❌ IP Address cannot be empty");
            return;
        }

        if (!IsValidHostName(hostName))
        {
            ShowError("❌ Host-Name invalid: use alphanumeric and hyphens only");
            return;
        }

        if (ipAddress != VALID_IP)
        {
            ShowError($"❌ Incorrect IP Address\nCorrect IP: {VALID_IP}");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;

        Debug.Log("✓ All validations passed!");
        ShowSuccess();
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
        Debug.Log(errorMessage);
    }

    private void ShowSuccess()
    {
        if (level1Manager == null)
            return;

        level1Manager.ShowValidationSuccess("✓ Configuration Complete");
        level1Manager.SetPCConfigured(true);  // Mark as configured
        Debug.Log("✓ Configuration Complete - Advancing to Task 7");
        
        // Save IP configuration to SessionManager
        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string hostName = hostNameField != null ? hostNameField.text.Trim() : "";
        if (SessionManager.Instance != null && !string.IsNullOrEmpty(ipAddress))
        {
            SessionManager.Instance.SaveIPConfiguration(hostName, ipAddress);
            Debug.Log($"✓ SessionManager: IP {ipAddress} saved for {hostName}");
        }

        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        if (level1Manager != null)
        {
            level1Manager.AdvanceTaskPublic();
        }
    }
}
