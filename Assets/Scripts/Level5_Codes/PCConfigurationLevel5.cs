using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// PC Configuration for Level 5 - Tree Topology
/// Configures 6 PCs with IP addresses in the same network: 192.168.1.0/24
/// All PCs are on the same subnet, so no default gateway needed
/// </summary>
public class PCConfigurationLevel5 : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI deviceHeaderText;
    [SerializeField] private TextMeshProUGUI instructionText;
    [SerializeField] private TMP_InputField hostNameField;
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button pingButton;

    private Level5Manager level5Manager;
    private int currentDeviceIndex = 0;
    private bool[] deviceConfigured = new bool[6];
    private string[] savedIPs = new string[6];
    private CableManager cableManager;
    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves

    private const string R1_IP = "192.168.1.1";
    private const string R2_IP = "192.168.1.2";
    private const string R3_IP = "192.168.1.3";
    private const string R4_IP = "192.168.1.4";
    private const string R5_IP = "192.168.1.5";
    private const string R6_IP = "192.168.1.6";
    private const string SUBNET_MASK = "255.255.255.0";

    private string[] deviceNames = new string[] { "PC 1", "PC 2", "PC 3", "PC 4", "PC 5", "PC 6" };
    private string[] interfaceNames = new string[] { "FastEthernet0", "FastEthernet0", "FastEthernet0", "FastEthernet0", "FastEthernet0", "FastEthernet0" };
    private string[] expectedIPs = new string[] { R1_IP, R2_IP, R3_IP, R4_IP, R5_IP, R6_IP };
    private string[] hostNames = new string[] { "CCSE-PC-01", "CCSE-PC-02", "CCSE-PC-03", "CCSE-PC-04", "CCSE-PC-05", "CCSE-PC-06" };
    
    private Color[] headerColors = new Color[] 
    { 
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f)
    };

    private const float SUCCESS_MESSAGE_DURATION = 2f;

    private void Start()
    {
        level5Manager = FindAnyObjectByType<Level5Manager>();
        cableManager = FindAnyObjectByType<CableManager>();
        
        if (level5Manager == null)
        {
            Debug.LogError("PCConfigurationLevel5: Level5Manager not found!");
            return;
        }
        
        if (cableManager == null)
        {
            Debug.LogWarning("PCConfigurationLevel5: CableManager not found!");
        }
        
        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveButtonClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseButtonClicked);

        if (pingButton != null)
            pingButton.onClick.AddListener(OnPingButtonClicked);

        for (int i = 0; i < savedIPs.Length; i++)
        {
            savedIPs[i] = "";
        }

        currentDeviceIndex = 0;
        UpdateDeviceHeader();
        UpdateInputFields();
        UpdateInstructions();
    }

    private void UpdateDeviceHeader()
    {
        if (deviceHeaderText != null)
        {
            deviceHeaderText.text = deviceNames[currentDeviceIndex];
            deviceHeaderText.color = headerColors[currentDeviceIndex];
            Debug.Log($"Header updated: {deviceNames[currentDeviceIndex]}");
        }
    }

    private void UpdateInstructions()
    {
        if (instructionText != null)
        {
            string deviceName = deviceNames[currentDeviceIndex];
            string interfaceName = interfaceNames[currentDeviceIndex];
            string expectedIP = expectedIPs[currentDeviceIndex];
            
            int configuredCount = 0;
            for (int i = 0; i < deviceConfigured.Length; i++)
            {
                if (deviceConfigured[i]) configuredCount++;
            }
            
            instructionText.text = $"Set {deviceName} IP Address\n" +
                                   $"Interface: {interfaceName}\n\n" +
                                   $"IP: {expectedIP}\n" +
                                   $"Subnet: {SUBNET_MASK}\n\n" +
                                   $"Progress: {configuredCount}/6 PCs";
            
            Debug.Log($"Instruction updated for {deviceName}: {expectedIP}");
        }
    }

    private void UpdateInputFields()
    {
        if (hostNameField != null)
        {
            hostNameField.text = hostNames[currentDeviceIndex];
            hostNameField.readOnly = true;
            hostNameField.interactable = false;
            Debug.Log($"Host-Name set to: {hostNames[currentDeviceIndex]}");
        }

        if (ipAddressField != null)
        {
            string savedInput = savedIPs[currentDeviceIndex];
            string expectedIP = expectedIPs[currentDeviceIndex];
            
            ipAddressField.text = savedInput;
            if (ipAddressField.placeholder != null)
            {
                ipAddressField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Enter {expectedIP}";
            }
            ipAddressField.Select();
            Debug.Log($"Input field updated for {deviceNames[currentDeviceIndex]}");
        }
        
        UpdateInstructions();
    }

    private void OnSaveButtonClicked()
    {
        // Prevent multiple concurrent saves
        if (isSavingInProgress)
        {
            Debug.LogWarning("⚠️ Save already in progress, ignoring duplicate click");
            return;
        }

        Debug.Log($"Save button clicked for {deviceNames[currentDeviceIndex]}");

        string ipAddress = ipAddressField != null ? ipAddressField.text.Trim() : "";
        string expectedIP = expectedIPs[currentDeviceIndex];

        Debug.Log($"Input IP: {ipAddress}, Expected: {expectedIP}");

        if (string.IsNullOrEmpty(ipAddress))
        {
            ShowError($"IP Address cannot be empty\nExpected: {expectedIP}");
            return;
        }

        if (ipAddress != expectedIP)
        {
            ShowError($"Incorrect IP Address\nCorrect IP: {expectedIP}");
            return;
        }

        // Mark save in progress to prevent duplicate clicks
        isSavingInProgress = true;

        Debug.Log($"{deviceNames[currentDeviceIndex]} configuration validated!");
        ShowSuccess();

        deviceConfigured[currentDeviceIndex] = true;
        savedIPs[currentDeviceIndex] = ipAddress;
        
        // Save IP configuration to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SaveIPConfiguration(deviceNames[currentDeviceIndex], ipAddress);
            Debug.Log($"✓ SessionManager: IP {ipAddress} saved for {deviceNames[currentDeviceIndex]}");
        }

        StartCoroutine(AdvanceAfterDelay());
    }

    private void SaveCurrentInput()
    {
        if (ipAddressField != null)
        {
            savedIPs[currentDeviceIndex] = ipAddressField.text;
        }
    }

    private void ShowError(string errorMessage)
    {
        if (level5Manager == null)
            return;

        level5Manager.ShowValidationError(errorMessage);
        Debug.Log(errorMessage);
    }

    private void ShowSuccess()
    {
        if (level5Manager == null)
            return;

        level5Manager.ShowValidationSuccess($"{deviceNames[currentDeviceIndex]} Configured");
        Debug.Log($"{deviceNames[currentDeviceIndex]} configured successfully");
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(SUCCESS_MESSAGE_DURATION);

        int configuredCount = 0;
        for (int i = 0; i < deviceConfigured.Length; i++)
        {
            if (deviceConfigured[i]) configuredCount++;
        }
        Debug.Log($"Progress: {configuredCount}/6 PCs configured");

        if (AreAllDevicesConfigured())
        {
            Debug.Log("ALL 6 PCs CONFIGURED!");
            SaveCurrentInput();
            gameObject.SetActive(false);
            Debug.Log("Configuration panel hidden");
            Debug.Log("Completing ConfigureIPs task");
            level5Manager.CompleteCurrentTask();
            Debug.Log("Task advancement complete");
        }
        else
        {
            bool foundNext = false;
            for (int i = 0; i < 6; i++)
            {
                if (!deviceConfigured[i])
                {
                    Debug.Log($"Advancing to {deviceNames[i]}");
                    SaveCurrentInput();
                    currentDeviceIndex = i;
                    UpdateDeviceHeader();
                    UpdateInputFields();
                    isSavingInProgress = false;  // Allow next save
                    foundNext = true;
                    level5Manager.UpdateTaskUI();
                    break;
                }
            }
            
            if (!foundNext)
            {
                Debug.LogError("ERROR: Could not find next unconfigured PC!");
            }
        }
    }

    public void OpenConfiguration(Level5Manager.TaskType currentTask = Level5Manager.TaskType.ConfigureIPs)
    {
        Debug.Log($"Opening configuration for task: {currentTask}");
        
        if (currentTask == Level5Manager.TaskType.TestConnectivity)
        {
            if (deviceHeaderText != null)
            {
                deviceHeaderText.text = "Network Test";
                deviceHeaderText.color = new Color(0.3f, 0.6f, 1f, 1f);
            }
            
            if (instructionText != null)
                instructionText.text = "Test Network Connectivity\n\nPC1 → PC3: 192.168.1.3\nPC1 → PC5: 192.168.1.5\nPC1 → PC6: 192.168.1.6\n\nExpected: All pings successful";
            
            if (hostNameField != null)
                hostNameField.gameObject.SetActive(false);
            if (ipAddressField != null)
                ipAddressField.gameObject.SetActive(false);
            if (saveButton != null)
                saveButton.gameObject.SetActive(false);
            if (pingButton != null)
                pingButton.gameObject.SetActive(true);
            if (closeButton != null)
                closeButton.gameObject.SetActive(true);
            
            Debug.Log("Ping test panel opened");
        }
        else
        {
            // Configuration mode - cycle through PCs
            for (int i = 0; i < 6; i++)
            {
                if (!deviceConfigured[i])
                {
                    currentDeviceIndex = i;
                    break;
                }
            }
            UpdateDeviceHeader();
            UpdateInputFields();
            ShowConfigurationFields();
            if (pingButton != null)
                pingButton.gameObject.SetActive(false);
            
            Debug.Log($"Configuration panel opened for {deviceNames[currentDeviceIndex]}");
        }
        
        gameObject.SetActive(true);
        Debug.Log("Configuration panel is now active");
    }

    private void ShowConfigurationFields()
    {
        if (hostNameField != null)
            hostNameField.gameObject.SetActive(true);
        if (ipAddressField != null)
            ipAddressField.gameObject.SetActive(true);
        if (saveButton != null)
            saveButton.gameObject.SetActive(true);
        if (closeButton != null)
            closeButton.gameObject.SetActive(true);
    }

    private bool AreAllDevicesConfigured()
    {
        for (int i = 0; i < deviceConfigured.Length; i++)
        {
            if (!deviceConfigured[i])
                return false;
        }
        return true;
    }

    public bool AreAllConfigured() => AreAllDevicesConfigured();

    public int GetCurrentDeviceIndex() => currentDeviceIndex;

    public bool IsDeviceConfigured(int index)
    {
        if (index >= 0 && index < deviceConfigured.Length)
            return deviceConfigured[index];
        return false;
    }

    public void SetPingSuccess()
    {
        if (deviceHeaderText != null)
        {
            deviceHeaderText.color = Color.green;
            Debug.Log("Ping test successful - header turned green");
        }
    }

    public void ResetForRetry()
    {
        for (int i = 0; i < deviceConfigured.Length; i++)
        {
            deviceConfigured[i] = false;
            savedIPs[i] = "";
        }
        currentDeviceIndex = 0;
        isSavingInProgress = false;
        UpdateDeviceHeader();
        UpdateInputFields();
        gameObject.SetActive(false);
        Debug.Log("PC Configuration reset");
    }

    public void ResetConfiguration()
    {
        ResetForRetry();
    }

    private void OnCloseButtonClicked()
    {
        Debug.Log("Configuration panel closed by user");
        SaveCurrentInput();
        gameObject.SetActive(false);
    }

    private void OnPingButtonClicked()
    {
        if (level5Manager == null || cableManager == null)
        {
            Debug.LogError("PCConfigurationLevel5: Missing Level5Manager or CableManager!");
            return;
        }

        Level5Manager.TaskType currentTask = level5Manager.GetCurrentTask();
        Debug.Log($"Ping button clicked for task: {currentTask}");

        if (!AreAllDevicesConfigured())
        {
            Debug.LogWarning("Not all PCs configured yet");
            level5Manager.ShowValidationError("PING ERROR - All 6 PCs must be configured first");
            return;
        }

        gameObject.SetActive(true);
        Debug.Log("Configuration panel activated to start ping test");

        if (currentTask == Level5Manager.TaskType.TestConnectivity)
        {
            StartCoroutine(PingTestSequence());
        }
    }

    private System.Collections.IEnumerator PingTestSequence()
    {
        Debug.Log(">>> PING TEST SEQUENCE STARTED");
        level5Manager.ShowValidationSuccess("Testing Connectivity...\nAnimating all paths...");
        
        // Animate all cables turning green sequentially
        yield return StartCoroutine(AnimateAllCablesGreen());
        
        Debug.Log(">>> Animation complete, showing success message");
        level5Manager.ShowValidationSuccess("✓ All Tests Successful!\nTree Topology Verified!");
        SetPingSuccess();

        Debug.Log(">>> Marking task as complete");
        if (level5Manager.GetCurrentTask() == Level5Manager.TaskType.TestConnectivity)
        {
            Debug.Log("✓✓✓ TestConnectivity COMPLETE ✓✓✓");
            level5Manager.CompleteCurrentTask();
        }
    }

    private System.Collections.IEnumerator AnimateAllCablesGreen()
    {
        Debug.Log("Starting ping animation - turning all cables green sequentially");
        
        if (cableManager == null)
        {
            Debug.LogError("ERROR: CableManager is NULL");
            yield break;
        }

        var connections = cableManager.GetConnections();
        
        if (connections.Count == 0)
        {
            Debug.LogError("ERROR: No connections found");
            yield break;
        }

        Debug.Log($"Total connections to animate: {connections.Count}");
        
        // Turn each cable green with a delay between them for sequential effect
        for (int i = 0; i < connections.Count; i++)
        {
            var cable = connections[i];
            if (cable.lineRenderer != null)
            {
                Debug.Log($"Preparing cable {i + 1}/{connections.Count} for green animation");
                
                // Delay before turning green to show sequence
                yield return new WaitForSeconds(0.6f);
                
                cable.lineRenderer.material.color = Color.green;
                
                string fromPortName = cable.fromPort != null ? cable.fromPort.name : "NULL";
                string toPortName = cable.toPort != null ? cable.toPort.name : "NULL";
                Debug.Log($"✓ [{i + 1}/{connections.Count}] Cable turned GREEN: {fromPortName} → {toPortName}");
            }
        }
        
        Debug.Log($"✓✓✓ ANIMATION COMPLETE - All {connections.Count} cables are now GREEN ✓✓✓");
    }

    /// <summary>
    /// Undo configuration for a specific device (used by undo system)
    /// </summary>
    public void UndoDeviceConfiguration(int deviceIndex)
    {
        if (deviceIndex < 0 || deviceIndex >= 6)
        {
            Debug.LogWarning($"⚠️ Invalid device index {deviceIndex}");
            return;
        }

        if (!deviceConfigured[deviceIndex])
        {
            Debug.Log($"⚠️ Device {deviceIndex} not configured yet, nothing to undo");
            return;
        }

        deviceConfigured[deviceIndex] = false;
        savedIPs[deviceIndex] = "";
        isSavingInProgress = false;

        // Update UI
        UpdateDeviceHeader();
        UpdateInstructions();
        UpdateInputFields();

        Debug.Log($"✓ PC{deviceIndex + 1} configuration undone");
    }
}
