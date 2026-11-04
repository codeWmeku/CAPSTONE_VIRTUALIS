using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Mesh Network Configuration for Level 4
/// Configures 3 Routers and 3 PCs with their respective IPs
/// Auto-cycles through devices - after saving each config, moves to next unconfigured device
/// </summary>
public class PCConfigurationLevel4 : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI deviceHeaderText;
    [SerializeField] private TextMeshProUGUI instructionText;
    [SerializeField] private TMP_InputField hostNameField;
    [SerializeField] private TMP_InputField ipAddressField;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button pingButton;

    private Level4Manager level4Manager;
    private int currentDeviceIndex = 0;
    private bool[] deviceConfigured = new bool[6];
    private string[] savedIPs = new string[6];
    private CableManager cableManager;
    private bool hasDisabledR1toR2 = false;
    private CableManager.CableConnection disabledR1toR2Cable;
    private bool isSavingInProgress = false;  // Prevent multiple concurrent saves

    private const string R1_G0_0_IP = "192.168.1.1";
    private const string R2_G0_0_IP = "192.168.2.1";
    private const string R3_G0_0_IP = "192.168.3.1";
    private const string PC1_IP = "192.168.1.10";
    private const string PC2_IP = "192.168.2.10";
    private const string PC3_IP = "192.168.3.10";
    
    // Default Gateways - one for each subnet
    private const string PC1_GATEWAY = "192.168.1.1";   // Gateway for Subnet 1
    private const string PC2_GATEWAY = "192.168.2.1";   // Gateway for Subnet 2
    private const string PC3_GATEWAY = "192.168.3.1";   // Gateway for Subnet 3

    private string[] deviceNames = new string[] { "Router 1", "Router 2", "Router 3", "PC 1", "PC 2", "PC 3" };
    private string[] interfaceNames = new string[] { "G0/0", "G0/0", "G0/0", "FastEthernet0", "FastEthernet0", "FastEthernet0" };
    private string[] expectedIPs = new string[] { R1_G0_0_IP, R2_G0_0_IP, R3_G0_0_IP, PC1_IP, PC2_IP, PC3_IP };
    private string[] hostNames = new string[] { "CCSE-ROUTER-01", "CCSE-ROUTER-02", "CCSE-ROUTER-03", "CCSE-PC-01", "CCSE-PC-02", "CCSE-PC-03" };
    private string[] defaultGateways = new string[] { "", "", "", PC1_GATEWAY, PC2_GATEWAY, PC3_GATEWAY };
    
    private Color[] headerColors = new Color[] 
    { 
        new Color(1f, 0.3f, 0.3f, 1f),
        new Color(1f, 0.3f, 0.3f, 1f),
        new Color(1f, 0.3f, 0.3f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f),
        new Color(0.3f, 0.6f, 1f, 1f)
    };

    private const float SUCCESS_MESSAGE_DURATION = 2f;

    private void Start()
    {
        level4Manager = FindAnyObjectByType<Level4Manager>();
        cableManager = FindAnyObjectByType<CableManager>();
        
        if (level4Manager == null)
        {
            Debug.LogError("PCConfigurationLevel4: Level4Manager not found!");
            return;
        }
        
        if (cableManager == null)
        {
            Debug.LogWarning("PCConfigurationLevel4: CableManager not found!");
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

    private void Update()
    {
        // Handle SimulateFailure task - auto-disable the R1->R2 cable
        if (level4Manager != null && level4Manager.GetCurrentTask() == Level4Manager.TaskType.SimulateFailure)
        {
            // Only do this once per task
            if (!hasDisabledR1toR2)
            {
                AutoDisableR1toR2Connection();
                hasDisabledR1toR2 = true;
            }
        }
        else
        {
            // Reset flag when task changes
            hasDisabledR1toR2 = false;
        }
    }

    private void HighlightR1toR2Cable()
    {
        if (cableManager == null || level4Manager == null)
            return;

        GameObject router1 = level4Manager.GetRouter1Device();
        GameObject router2 = level4Manager.GetRouter2Device();

        if (router1 == null || router2 == null)
            return;

        int router1ID = router1.GetHashCode();
        int router2ID = router2.GetHashCode();

        var connections = cableManager.GetConnections();

        foreach (var conn in connections)
        {
            if (conn.lineRenderer == null)
                continue;

            GameObject connFromDevice = conn.fromPort?.transform.root.gameObject;
            GameObject connToDevice = conn.toPort?.transform.root.gameObject;

            if (connFromDevice == null || connToDevice == null)
                continue;

            int connFromID = connFromDevice.GetHashCode();
            int connToID = connToDevice.GetHashCode();

            // Check if this is the R1<->R2 connection
            if ((connFromID == router1ID && connToID == router2ID) ||
                (connFromID == router2ID && connToID == router1ID))
            {
                // Highlight in red
                conn.lineRenderer.material.color = new Color(1f, 0f, 0f, 1f); // Red
                conn.lineRenderer.widthMultiplier = 2f; // Make it thicker
            }
        }

        // Make the ports visible and highlight them
        Port router1OutPort = FindPortByName(router1, "Router1_Out");
        Port router2InPort = FindPortByName(router2, "Router2_In");

        if (router1OutPort != null)
        {
            router1OutPort.SetPortVisible(true);
            HighlightPort(router1OutPort);
        }

        if (router2InPort != null)
        {
            router2InPort.SetPortVisible(true);
            HighlightPort(router2InPort);
        }

        // Update instructions with clear actions
        if (instructionText != null)
        {
            instructionText.text = "NETWORK FAILURE SIMULATION\n\n" +
                                   "Click on the RED cable line\n" +
                                   "connecting Router1 to Router2\n\n" +
                                   "This will disable the connection\n" +
                                   "and simulate a network failure";
        }
    }

    private Port FindPortByName(GameObject device, string portName)
    {
        if (device == null)
            return null;

        Port[] ports = device.GetComponentsInChildren<Port>();
        foreach (var port in ports)
        {
            if (port.name == portName)
                return port;
        }
        return null;
    }

    private void HighlightPort(Port port)
    {
        if (port != null && port.gameObject != null)
        {
            // Make the port glow red
            Renderer renderer = port.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = new Color(1f, 0.3f, 0.3f, 1f); // Light red glow
            }
        }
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
                                   $"IP: {expectedIP}\n\n" +
                                   $"Progress: {configuredCount}/6 devices";
            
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
            Debug.LogWarning("?? Save already in progress, ignoring duplicate click");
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
            Debug.Log($"? SessionManager: IP {ipAddress} saved for {deviceNames[currentDeviceIndex]}");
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
        if (level4Manager == null)
            return;

        level4Manager.ShowValidationError(errorMessage);
        Debug.Log(errorMessage);
    }

    private void ShowSuccess()
    {
        if (level4Manager == null)
            return;

        level4Manager.ShowValidationSuccess($"{deviceNames[currentDeviceIndex]} Configured");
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
        Debug.Log($"Progress: {configuredCount}/6 devices configured");

        if (AreAllDevicesConfigured())
        {
            Debug.Log("ALL 6 DEVICES CONFIGURED!");
            SaveCurrentInput();
            gameObject.SetActive(false);
            Debug.Log("Configuration panel hidden");
            Debug.Log("Completing ConfigureIPs task");
            level4Manager.CompleteCurrentTask();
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
                    level4Manager.UpdateTaskUI();
                    break;
                }
            }
            
            if (!foundNext)
            {
                Debug.LogError("ERROR: Could not find next unconfigured device!");
            }
        }
    }

    public void OpenConfiguration(Level4Manager.TaskType currentTask = Level4Manager.TaskType.ConfigureIPs)
    {
        Debug.Log($"Opening configuration for task: {currentTask}");
        
        if (currentTask == Level4Manager.TaskType.TestPC1toPC2)
        {
            string pc1Name = hostNames[3];
            string pc2Name = hostNames[4];
            
            if (deviceHeaderText != null)
            {
                deviceHeaderText.text = $"{pc1Name} & {pc2Name}";
                deviceHeaderText.color = new Color(0.3f, 0.6f, 1f, 1f);
            }
            
            if (instructionText != null)
                instructionText.text = "Ping Test: PC1 to PC2\nPath: PC1 to R1 to R2 to PC2\nIP: 192.168.2.10";
            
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
            
            Debug.Log($"Ping test panel opened for {pc1Name} to {pc2Name}");
        }
        else if (currentTask == Level4Manager.TaskType.TestPC1toPC3)
        {
            string pc1Name = hostNames[3];
            string pc3Name = hostNames[5];
            
            if (deviceHeaderText != null)
            {
                deviceHeaderText.text = $"{pc1Name} & {pc3Name}";
                deviceHeaderText.color = new Color(0.3f, 0.6f, 1f, 1f);
            }
            
            if (instructionText != null)
                instructionText.text = "Ping Test: PC1 to PC3\nPath: PC1 to R1 to R3 to PC3\nIP: 192.168.3.10";
            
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
            
            Debug.Log($"Ping test panel opened for {pc1Name} to {pc3Name}");
        }
        else if (currentTask == Level4Manager.TaskType.TestAfterFailure)
        {
            string pc1Name = hostNames[3];
            string pc2Name = hostNames[4];
            
            if (deviceHeaderText != null)
            {
                deviceHeaderText.text = $"{pc1Name} & {pc2Name} (Failover)";
                deviceHeaderText.color = new Color(0.3f, 0.6f, 1f, 1f);
            }
            
            if (instructionText != null)
                instructionText.text = "Failover Test: PC1 to PC2\nPath: PC1 to R1 to R3 to R2 to PC2\nIP: 192.168.2.10";
            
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
            
            Debug.Log($"Ping test panel opened for failover");
        }
        else
        {
            // Configuration mode - cycle through devices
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

    /// <summary>
    /// Get the default gateway for a device by index
    /// Returns empty string for routers (no gateway needed)
    /// Returns subnet router IP for PCs
    /// </summary>
    public string GetDefaultGateway(int index)
    {
        if (index >= 0 && index < defaultGateways.Length)
        {
            return defaultGateways[index];
        }
        return "";
    }

    /// <summary>
    /// Get gateway display string (e.g., "Gateway: 192.168.1.1" or "No Gateway - Router")
    /// </summary>
    public string GetGatewayDisplay(int index)
    {
        string gateway = GetDefaultGateway(index);
        return string.IsNullOrEmpty(gateway) ? "(No Gateway - Router)" : $"Gateway: {gateway}";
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
        Debug.Log("Device Configuration reset");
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

    private void AutoDisableR1toR2Connection()
    {
        if (cableManager == null || level4Manager == null)
            return;

        GameObject router1 = level4Manager.GetRouter1Device();
        GameObject router2 = level4Manager.GetRouter2Device();

        if (router1 == null || router2 == null)
            return;

        int router1ID = router1.GetHashCode();
        int router2ID = router2.GetHashCode();

        var connections = cableManager.GetConnections();

        // Find and highlight the R1->R2 cable in RED (but don't remove it yet)
        for (int i = 0; i < connections.Count; i++)
        {
            var conn = connections[i];
            if (conn.lineRenderer == null)
                continue;

            GameObject connFromDevice = conn.fromPort?.transform.root.gameObject;
            GameObject connToDevice = conn.toPort?.transform.root.gameObject;

            if (connFromDevice == null || connToDevice == null)
                continue;

            int connFromID = connFromDevice.GetHashCode();
            int connToID = connToDevice.GetHashCode();

            // Check if this is the R1<->R2 connection
            if ((connFromID == router1ID && connToID == router2ID) ||
                (connFromID == router2ID && connToID == router1ID))
            {
                // Just turn it RED - don't remove it yet
                conn.lineRenderer.material.color = new Color(1f, 0f, 0f, 1f); // Red
                conn.lineRenderer.widthMultiplier = 2f; // Make it thicker
                
                // Store reference for later removal
                disabledR1toR2Cable = conn;
                
                Debug.Log("? R1 to R2 cable marked as DISABLED (shown in RED)");
                
                // Show message
                if (instructionText != null)
                {
                    instructionText.text = "? NETWORK FAILURE DETECTED\n\n" +
                                           "R1 to R2 connection disabled\n" +
                                           "(shown in RED)\n\n" +
                                           "System ready for failover test...";
                }
                
                level4Manager.ShowValidationSuccess("? NETWORK FAILURE DETECTED\n\nR1 to R2 connection disabled\n\nTesting failover path...");
                
                // Auto-advance after a moment
                StartCoroutine(AdvanceAfterDelay());
                return;
            }
        }
    }

    private void DisableR1toR2Connection(CableManager.CableConnection cable)
    {
        Debug.Log(">>> R1 to R2 CONNECTION DISABLED (marked in RED) <<<");

        // Just change color - don't remove
        if (cable.lineRenderer != null)
        {
            cable.lineRenderer.material.color = new Color(1f, 0f, 0f, 1f); // Red
            cable.lineRenderer.widthMultiplier = 2f;
            Debug.Log("? Cable marked as RED");
        }

        // Show message
        if (instructionText != null)
        {
            instructionText.text = "? FAILOVER TEST COMPLETE\n\n" +
                                   "R1?R2 cable disabled\n" +
                                   "(RED cable removed)\n\n" +
                                   "Level Complete!";
        }

        level4Manager.ShowValidationSuccess("? FAILOVER TEST SUCCESSFUL\n\nMesh network redundancy verified\n\nLevel Complete!");
    }

    private void RemoveDisabledR1toR2Cable()
    {
        // Delay the removal to ensure animation is complete
        StartCoroutine(DelayedRemovalOfDisabledCable());
    }

    private System.Collections.IEnumerator DelayedRemovalOfDisabledCable()
    {
        yield return new WaitForSeconds(1f);
        
        if (disabledR1toR2Cable.lineRenderer != null)
        {
            disabledR1toR2Cable.lineRenderer.enabled = false;
            Debug.Log("? Disabled R1?R2 cable removed after failover test");
        }

        // Remove from connections list
        try
        {
            var connections = cableManager.GetConnections();
            connections.Remove(disabledR1toR2Cable);
            Debug.Log("? Cable removed from connections list");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not remove cable: {e.Message}");
        }
    }

    private void OnPingButtonClicked()
    {
        if (level4Manager == null || cableManager == null)
        {
            Debug.LogError("PCConfigurationLevel4: Missing Level4Manager or CableManager!");
            return;
        }

        Level4Manager.TaskType currentTask = level4Manager.GetCurrentTask();
        Debug.Log($"Ping button clicked for task: {currentTask}");

        if (!AreAllDevicesConfigured())
        {
            Debug.LogWarning("Not all devices configured yet");
            level4Manager.ShowValidationError("PING ERROR - All 6 devices must be configured first");
            return;
        }

        if (!IsNetworkValidForCurrentTask())
        {
            level4Manager.ShowValidationError("PING FAILED - Network not properly configured");
            return;
        }

        gameObject.SetActive(true);
        Debug.Log("Configuration panel activated to start coroutine");

        switch (currentTask)
        {
            case Level4Manager.TaskType.TestPC1toPC2:
                StartCoroutine(PingPC1toPC2());
                break;

            case Level4Manager.TaskType.TestPC1toPC3:
                StartCoroutine(PingPC1toPC3());
                break;

            case Level4Manager.TaskType.TestAfterFailure:
                StartCoroutine(PingPC1toPC2Failover());
                break;

            default:
                Debug.LogError($"Ping not available for task: {currentTask}");
                break;
        }
    }

    private bool IsNetworkValidForCurrentTask()
    {
        if (level4Manager == null || cableManager == null)
            return false;

        Level4Manager.TaskType currentTask = level4Manager.GetCurrentTask();

        if (level4Manager.GetRouter1Device() == null ||
            level4Manager.GetRouter2Device() == null ||
            level4Manager.GetRouter3Device() == null ||
            level4Manager.GetPC1Device() == null ||
            level4Manager.GetPC2Device() == null ||
            level4Manager.GetPC3Device() == null)
        {
            Debug.Log("Not all devices placed");
            return false;
        }

        if (!level4Manager.AreAllDevicesConfigured())
        {
            Debug.Log("Devices not fully configured");
            return false;
        }

        if (currentTask == Level4Manager.TaskType.TestPC1toPC2)
        {
            if (!cableManager.IsPC1ToRouter1Connected() || !cableManager.IsRouter1ToRouter2Connected())
            {
                Debug.Log("PC1 to R1 to R2 path not complete");
                return false;
            }
        }

        if (currentTask == Level4Manager.TaskType.TestPC1toPC3)
        {
            if (!cableManager.IsPC1ToRouter1Connected() || !cableManager.IsRouter1ToRouter3Connected())
            {
                Debug.Log("PC1 to R1 to R3 path not complete");
                return false;
            }
        }

        if (currentTask == Level4Manager.TaskType.TestAfterFailure)
        {
            if (!cableManager.IsPC1ToRouter1Connected() ||
                !cableManager.IsRouter1ToRouter3Connected() ||
                !cableManager.IsRouter2ToRouter3Connected())
            {
                Debug.Log("Failover path R1 to R3 to R2 not complete");
                return false;
            }
        }

        Debug.Log("Network validation passed");
        return true;
    }

    private System.Collections.IEnumerator PingPC1toPC2()
    {
        Debug.Log(">>> PING PC1 to PC2 STARTED");
        level4Manager.ShowValidationSuccess("Testing PC1 to PC2\nPath: PC1 to R1 to R2 to PC2");
        
        // Run the full animation without interruption
        yield return StartCoroutine(TurnPingPathGreenSequential("PC1toPC2"));
        
        Debug.Log(">>> Animation complete, showing success message");
        // Only after animation completes, show success
        level4Manager.ShowValidationSuccess("PC1 to PC2 CONNECTED\nPath verified: PC1 to R1 to R2 to PC2");
        SetPingSuccess();

        Debug.Log(">>> Marking task as complete");
        // Panel stays open - no closing
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestPC1toPC2)
        {
            Debug.Log("??? TestPC1toPC2 COMPLETE ???");
            level4Manager.CompleteCurrentTask();
        }
    }

    private System.Collections.IEnumerator PingPC1toPC3()
    {
        Debug.Log(">>> PING PC1 to PC3 STARTED");
        level4Manager.ShowValidationSuccess("Testing PC1 to PC3\nPath: PC1 to R1 to R3 to PC3");
        
        // Run the full animation without interruption
        yield return StartCoroutine(TurnPingPathGreenSequential("PC1toPC3"));
        
        Debug.Log(">>> Animation complete, showing success message");
        // Only after animation completes, show success
        level4Manager.ShowValidationSuccess("PC1 to PC3 CONNECTED\nPath verified: PC1 to R1 to R3 to PC3");
        SetPingSuccess();

        Debug.Log(">>> Marking task as complete");
        // Panel stays open - no closing
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestPC1toPC3)
        {
            Debug.Log("??? TestPC1toPC3 COMPLETE ???");
            level4Manager.CompleteCurrentTask();
        }
    }

    private System.Collections.IEnumerator PingPC1toPC2Failover()
    {
        Debug.Log(">>> PING FAILOVER STARTED");
        level4Manager.ShowValidationSuccess("Testing failover path\nPC1 to R1 to R3 to R2 to PC2");
        
        // Run the full animation without interruption
        yield return StartCoroutine(TurnPingPathGreenSequential("PC1toPC2Failover"));
        
        Debug.Log(">>> Animation complete, showing success message");
        // Only after animation completes, show success
        level4Manager.ShowValidationSuccess("FAILOVER SUCCESSFUL\nPath: PC1 to R1 to R3 to R2 to PC2\nMesh redundancy verified");
        SetPingSuccess();

        // Now remove the RED cable that was disabled
        RemoveDisabledR1toR2Cable();

        Debug.Log(">>> Marking task as complete");
        // Panel stays open - no closing
        if (level4Manager.GetCurrentTask() == Level4Manager.TaskType.TestAfterFailure)
        {
            Debug.Log("??? TestAfterFailure COMPLETE ???");
            level4Manager.CompleteCurrentTask();
        }
    }

    private System.Collections.IEnumerator TurnPingPathGreenSequential(string pathType)
    {
        Debug.Log($"Starting ping animation for path: {pathType}");
        
        if (cableManager == null)
        {
            Debug.LogError("ERROR: CableManager is NULL");
            yield break;
        }

        var connections = cableManager.GetConnections();
        
        Debug.Log($"Total connections to animate: {connections.Count}");
        
        // Turn each cable green with a delay between them
        // Using a for loop instead of foreach to avoid collection modification issues
        for (int i = 0; i < connections.Count; i++)
        {
            var cable = connections[i];
            if (cable.lineRenderer != null)
            {
                Debug.Log($"Preparing cable {i + 1} for green animation");
                
                // Delay before turning green to show sequence
                yield return new WaitForSeconds(1f);
                
                cable.lineRenderer.material.color = Color.green;
                
                string fromPortName = cable.fromPort != null ? cable.fromPort.name : "NULL";
                string toPortName = cable.toPort != null ? cable.toPort.name : "NULL";
                Debug.Log($"? [{i + 1}] Cable turned GREEN: {fromPortName} ? {toPortName}");
            }
        }
        
        Debug.Log($"??? ANIMATION COMPLETE - All {connections.Count} cables are now GREEN ???");
    }

    /// <summary>
    /// Undo configuration for a specific device (used by undo system)
    /// </summary>
    public void ResetDeviceConfig(int deviceIndex)
    {
        if (deviceIndex < 0 || deviceIndex >= 6)
        {
            Debug.LogWarning($"?? Invalid device index {deviceIndex}");
            return;
        }

        if (!deviceConfigured[deviceIndex])
        {
            Debug.Log($"?? Device {deviceIndex} not configured yet, nothing to undo");
            return;
        }

        deviceConfigured[deviceIndex] = false;
        savedIPs[deviceIndex] = "";
        isSavingInProgress = false;

        // Update UI
        UpdateDeviceHeader();
        UpdateInstructions();
        UpdateInputFields();

        Debug.Log($"? Device {deviceIndex} ({deviceNames[deviceIndex]}) configuration undone");
    }
}
