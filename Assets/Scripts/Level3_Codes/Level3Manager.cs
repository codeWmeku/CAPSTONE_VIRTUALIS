using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Level 3: Advanced Network Configuration with DHCP
/// Tasks: Place Router, Place PC1, Place PC2, Place Switch, Connect cables, Configure DHCP, Ping test
/// Introduces DHCP server configuration for automatic IP assignment
/// </summary>
public class Level3Manager : MonoBehaviour
{
    public enum TaskType
    {
        PlaceSwitch = 1,
        PlacePC1 = 2,
        PlacePC2 = 3,
        PlacePC3 = 4,
        PlacePC4 = 5,
        ConnectPC1 = 6,
        ConnectPC2 = 7,
        ConnectPC3 = 8,
        ConnectPC4 = 9,
        ConfigureIPs = 10,
        PingTest = 11
    }

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    
    [SerializeField] private Button switchButton;
    [SerializeField] private Button pcButton;  // Single PC button for all 4 PCs
    [SerializeField] private Button stCableButton;
    [SerializeField] private Button coCableButton;
    [SerializeField] private Button configureButton;      // Button to open PC configuration
    [SerializeField] private Button pingButton;           // Button to test ping
    [SerializeField] private Button evaluationButton;     // Button to redirect to Evaluation
    [SerializeField] private Button backButton;           // Button to return to Level Selection
    
    [SerializeField] private GameObject levelCanvas;      // The Level 3 gameplay canvas to activate
    
    [SerializeField] private GameObject switchPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel3 pcConfigurationPanel;  // Reference to PC Configuration UI

    // Visual indicators for cable selection
    [SerializeField] private GameObject cableBgPanel;     // The Cable_Bg panel that contains buttons
    [SerializeField] private GameObject stCableIndicator;  // Child object with blue circle for ST_Cable
    [SerializeField] private GameObject coCableIndicator;  // Child object for CO_Cable

    [SerializeField] private Material stCableMaterial; // Blue material for ST_Cable
    [SerializeField] private Material coCableMaterial; // Gray material for CO_Cable

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private LevelScorer.LevelEvaluationData storedData;
    private TaskType currentTask = TaskType.PlaceSwitch;
    private bool[] completedTasks = new bool[11];
    
    // Device placement
    private enum DeviceMode
    {
        None,
        PlacingSwitch,
        PlacingPC1,
        PlacingPC2,
        PlacingPC3,
        PlacingPC4
    }
    
    private DeviceMode currentMode = DeviceMode.None;
    private GameObject switchDevice;
    private GameObject pc1Device;
    private GameObject pc2Device;
    private GameObject pc3Device;
    private GameObject pc4Device;
    
    // Placement mode management
    private bool isPlacementModeActive = false;
    private float placementModeStartTime = 0f;
    private const float PLACEMENT_MODE_DELAY = 0.2f;

    // Connection check cooldown
    private float lastConnectionCheckTime = 0f;
    private const float CONNECTION_CHECK_INTERVAL = 0.5f;

    // Checklist symbols
    private const string UNCHECKED = "[ ]";
    private const string CHECKED = "[✓]";
    private const string STRIKETHROUGH = "<s>";
    private const string END_STRIKETHROUGH = "</s>";

    // Error display system
    private float errorDisplayEndTime = 0f;
    private string originalTaskInstruction = "";
    private Color originalTaskTextColor = new Color(0x59 / 255f, 0x16 / 255f, 0x8B / 255f, 1f); // #59168B

    private void Awake()
    {
        arInteractionHandler = FindAnyObjectByType<ARInteractionHandler>();
        if (arInteractionHandler == null)
        {
            Debug.LogError("ARInteractionHandler not found in scene!");
            return;
        }

        cableManager = FindAnyObjectByType<CableManager>();
        if (cableManager == null)
        {
            Debug.LogWarning("CableManager not found in scene!");
        }
    }

    private void Start()
    {
        // CRITICAL: Initialize LevelScorer IMMEDIATELY before any gameplay interactions
        // Players might interact with UI before AR finishes loading, so we need scoring active now
        
        // Ensure LevelScorer exists - create if needed
        if (LevelScorer.Instance == null)
        {
            Debug.LogWarning("⚠️  LevelScorer.Instance is NULL - attempting to create it...");
            GameObject scorerGO = new GameObject("LevelScorer");
            LevelScorer scorer = scorerGO.AddComponent<LevelScorer>();
            DontDestroyOnLoad(scorerGO);
            Debug.Log("✓ Created LevelScorer GameObject");
        }
        
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.StartLevel(3);
            Debug.Log("✓ Level 3 Scorer initialized (immediate)");
        }

        // DEFERRED: Initialize AR only when this level's canvas is shown (OnEnable)
        // This prevents freeze on Poco F7 by not initializing heavy AR systems during loading screen
        // See OnEnable() for actual AR initialization
        Debug.Log("⏳ Level 3 Start() complete - AR initialization deferred to OnEnable()");
    }

    private void OnEnable()
    {
        // Trigger AR initialization via DeferredARLoader when level becomes visible
        // This happens AFTER the loading screen completes
        if (!arInitialized)
        {
            Debug.Log("📱 Level 3 enabled - triggering deferred AR initialization");
            
            DeferredARLoader arLoader = FindAnyObjectByType<DeferredARLoader>();
            if (arLoader != null)
            {
                if (!arLoader.IsARInitialized)
                {
                    Debug.Log("🔄 Calling DeferredARLoader.InitializeARManually()");
                    arLoader.InitializeARManually();
                }
                else
                {
                    Debug.Log("✓ AR already initialized by DeferredARLoader");
                }
            }
            else
            {
                Debug.LogWarning("⚠️ DeferredARLoader not found in scene - AR may not initialize properly");
            }
            
            // Begin level initialization
            StartCoroutine(WaitForARInitialization());
        }
    }

    private bool arInitialized = false;

    private System.Collections.IEnumerator WaitForARInitialization()
    {
        Debug.Log("⏳ Waiting for AR Foundation to be ready...");
        
        // Wait for DeferredARLoader to finish initializing
        DeferredARLoader arLoader = FindAnyObjectByType<DeferredARLoader>();
        float timeout = 15f;  // Max 15 seconds to wait
        float elapsed = 0f;
        
        while (elapsed < timeout && (arLoader == null || !arLoader.IsARInitialized))
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        if (arLoader != null && arLoader.IsARInitialized)
        {
            Debug.Log("✓ AR Foundation is ready");
        }
        else if (elapsed >= timeout)
        {
            Debug.LogWarning("⚠️ AR initialization timeout - proceeding anyway");
        }
        
        // Reset AR Session to ensure clean state for this level
        try
        {
            ARSession arSession = FindAnyObjectByType<ARSession>();
            if (arSession != null)
            {
                arSession.Reset();
                Debug.Log("✓ AR Session reset on level load");
            }
            else
            {
                Debug.LogWarning("⚠️ AR Session not found");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"⚠️ Could not reset AR Session: {e.Message}");
        }

        // Ensure AR Camera Manager is enabled
        try
        {
            ARCameraManager arCameraManager = FindAnyObjectByType<ARCameraManager>();
            if (arCameraManager != null)
            {
                arCameraManager.enabled = true;
                arCameraManager.gameObject.SetActive(true);
                Debug.Log("✓ AR Camera Manager enabled");
            }
            else
            {
                Debug.LogWarning("⚠️ AR Camera Manager not found");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"⚠️ Could not enable AR Camera: {e.Message}");
        }

        // Ensure AR Plane Manager is enabled
        try
        {
            ARPlaneManager arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
            if (arPlaneManager != null)
            {
                arPlaneManager.enabled = true;
                arPlaneManager.gameObject.SetActive(true);
                Debug.Log("✓ AR Plane Manager enabled");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"⚠️ Could not enable AR Plane Manager: {e.Message}");
        }

        arInteractionHandler = FindAnyObjectByType<ARInteractionHandler>();
        if (arInteractionHandler == null)
        {
            Debug.LogWarning("⚠️ ARInteractionHandler not found");
        }
        else
        {
            Debug.Log("✓ ARInteractionHandler found");
        }

        // Mark AR as fully initialized
        arInitialized = true;
        Debug.Log("✓ Level 3 AR initialization complete, starting level");
        InitializeLevel();
    }

    private void InitializeLevel()
    {
        // Reset level state in case of retry
        ResetLevelState();

        // NOTE: LevelScorer.StartLevel() is already called in Start()
        // No need to call it again here - we need it active BEFORE AR loads

        // Attach button listeners
        if (switchButton != null)
            switchButton.onClick.AddListener(OnSwitchButtonClicked);
        
        if (pcButton != null)
            pcButton.onClick.AddListener(OnPCButtonClicked);

        if (stCableButton != null)
            stCableButton.onClick.AddListener(OnSTCableButtonClicked);

        if (coCableButton != null)
            coCableButton.onClick.AddListener(OnCOCableButtonClicked);

        if (configureButton != null)
            configureButton.onClick.AddListener(OnConfigureButtonClicked);

        if (evaluationButton != null)
            evaluationButton.onClick.AddListener(OnEvaluationButtonClicked);

        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);

        // Debug: Check if fields are assigned
        Debug.Log($"taskText assigned: {taskText != null}");
        Debug.Log($"progressText assigned: {progressText != null}");
        Debug.Log($"checklistText assigned: {checklistText != null}");

        // Initialize original color
        if (taskText != null)
            originalTaskTextColor = taskText.color;

        // Initialize cable indicators - Both OFF at start
        if (stCableIndicator != null)
            stCableIndicator.SetActive(false);
        if (coCableIndicator != null)
            coCableIndicator.SetActive(false);

        UpdateTaskUI();
    }

    private void Update()
    {
        // Check for automatic task advancement (connections)
        CheckConnectionTasks();

        // Reset error message after 3 seconds
        if (errorDisplayEndTime > 0 && Time.time >= errorDisplayEndTime)
        {
            if (taskText != null)
            {
                taskText.text = originalTaskInstruction;
                taskText.color = originalTaskTextColor;
            }
            errorDisplayEndTime = 0f;
        }

        // Handle AR taps for placement
        if (currentMode != DeviceMode.None)
        {
            // Only allow placement after delay
            if (Time.time - placementModeStartTime >= PLACEMENT_MODE_DELAY)
            {
                // Use new Input System - Mouse for editor, Touchscreen for mobile
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    HandlePlacementTap(Mouse.current.position.ReadValue());
                }

                // Mobile touch support
                if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                {
                    HandlePlacementTap(Touchscreen.current.primaryTouch.position.ReadValue());
                }
            }
        }
    }

    /// <summary>
    /// Handle placement tap at screen position
    /// </summary>
    private void HandlePlacementTap(Vector2 screenPosition)
    {
        Debug.Log($"Tap detected at: {screenPosition}");

        // Check if tap hit UI element - if so, ignore it
        if (IsPointerOverUIElement(screenPosition))
        {
            Debug.Log("⚠️ Tap hit UI element - ignoring placement");
            return;
        }

        // Get AR pose from tap
        if (!arInteractionHandler.TryGetARHitPose(screenPosition, out Pose hitPose))
        {
            ShowValidationError("❌ NO AR PLANE\nEnsure AR plane is detected\n(lighting icon visible)");
            Debug.Log("❌ No AR plane detected at tap position");
            return;
        }

        Debug.Log($"✓ AR plane detected at: {hitPose.position}");

        switch (currentMode)
        {
            case DeviceMode.PlacingSwitch:
                PlaceSwitch(hitPose);
                break;
            case DeviceMode.PlacingPC1:
                PlacePC1(hitPose);
                break;
            case DeviceMode.PlacingPC2:
                PlacePC2(hitPose);
                break;
            case DeviceMode.PlacingPC3:
                PlacePC3(hitPose);
                break;
            case DeviceMode.PlacingPC4:
                PlacePC4(hitPose);
                break;
        }

        currentMode = DeviceMode.None; // Reset mode after placement
    }

    /// <summary>
    /// Check if pointer is over UI element
    /// </summary>
    private bool IsPointerOverUIElement(Vector2 screenPosition)
    {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = screenPosition;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    /// <summary>
    /// Switch button clicked
    /// </summary>
    private void OnSwitchButtonClicked()
    {
        if (currentTask != TaskType.PlaceSwitch)
        {
            ShowValidationError($"❌ INVALID ACTION\nSwitch is required for Task 1");
            return;
        }

        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode");
            return;
        }

        currentMode = DeviceMode.PlacingSwitch;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log("� Switch placement mode active - Tap to place");
    }

    /// <summary>
    /// PC button clicked - intelligently places PC1, PC2, PC3, or PC4 based on current task
    /// </summary>
    private void OnPCButtonClicked()
    {
        // Determine which PC to place based on current task
        if (currentTask == TaskType.PlacePC1)
        {
            if (pc1Device != null)
            {
                ShowValidationError("❌ PC1 ALREADY PLACED\nMove to next task");
                return;
            }
            StartPCPlacement(DeviceMode.PlacingPC1, "PC1");
        }
        else if (currentTask == TaskType.PlacePC2)
        {
            if (pc2Device != null)
            {
                ShowValidationError("❌ PC2 ALREADY PLACED\nMove to next task");
                return;
            }
            StartPCPlacement(DeviceMode.PlacingPC2, "PC2");
        }
        else if (currentTask == TaskType.PlacePC3)
        {
            if (pc3Device != null)
            {
                ShowValidationError("❌ PC3 ALREADY PLACED\nMove to next task");
                return;
            }
            StartPCPlacement(DeviceMode.PlacingPC3, "PC3");
        }
        else if (currentTask == TaskType.PlacePC4)
        {
            if (pc4Device != null)
            {
                ShowValidationError("❌ PC4 ALREADY PLACED\nMove to next task");
                return;
            }
            StartPCPlacement(DeviceMode.PlacingPC4, "PC4");
        }
        else
        {
            ShowValidationError($"❌ INVALID ACTION\nPC placement not required now");
            return;
        }
    }

    /// <summary>
    /// Helper to start PC placement mode
    /// </summary>
    private void StartPCPlacement(DeviceMode mode, string pcName)
    {
        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode");
            return;
        }

        currentMode = mode;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log($"💻 {pcName} placement mode active - Tap to place");
    }

    /// <summary>
    /// ST Cable button clicked - enable cable dragging
    /// </summary>
    private void OnSTCableButtonClicked()
    {
        // Enable dragging in CableManager
        if (cableManager != null)
        {
            cableManager.SetCableType(true); // true = ST_Cable
            cableManager.EnableDragging();
        }
        else
        {
            Debug.LogError("❌ CableManager not found!");
            return;
        }

        // Update visual indicators
        UpdateCableIndicators(true); // true = ST_Cable selected

        Debug.Log("📘 ST_Cable (Straight-Through) mode active - Drag from port to port to connect");
    }

    /// <summary>
    /// CO Cable button clicked - enable cable dragging with CO_Cable
    /// </summary>
    private void OnCOCableButtonClicked()
    {
        // Enable dragging in CableManager (allow user to try, but validation will fail)
        if (cableManager != null)
        {
            cableManager.SetCableType(false); // false = CO_Cable
            cableManager.EnableDragging();
        }
        else
        {
            Debug.LogError("❌ CableManager not found!");
            return;
        }

        // Update visual indicators
        UpdateCableIndicators(false); // false = CO_Cable selected

        Debug.Log("🔘 CO_Cable (Crossover) mode selected - (will fail validation for Level 3)");
    }

    /// <summary>
    /// Toggle visual indicator between ST_Cable and CO_Cable
    /// </summary>
    private void UpdateCableIndicators(bool isSTCableSelected)
    {
        if (stCableIndicator != null)
            stCableIndicator.SetActive(isSTCableSelected);
        
        if (coCableIndicator != null)
            coCableIndicator.SetActive(!isSTCableSelected);
        
        Debug.Log($"🔌 Cable indicator: {(isSTCableSelected ? "ST_Cable (Blue) ON" : "CO_Cable (Grey) ON")}");
    }

    /// <summary>
    /// Configure button clicked - open PC configuration panel for IP configuration
    /// </summary>
    private void OnConfigureButtonClicked()
    {
        // Configuration is only during Task 10
        if (currentTask != TaskType.ConfigureIPs)
        {
            ShowValidationError("❌ CONFIGURATION\nNot available for this task");
            Debug.Log("❌ Configuration is not the current task");
            return;
        }

        // Validate all 4 PCs are placed
        if (pc1Device == null || pc2Device == null || pc3Device == null || pc4Device == null)
        {
            ShowValidationError("❌ CONFIGURATION ERROR\nAll 4 PCs must be placed first");
            Debug.Log("❌ All 4 PCs must be placed before configuration");
            return;
        }

        // Open configuration panel for PC1 first
        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.OpenConfigurationForPC(1);
            Debug.Log("🔧 PC Configuration panel opened for PC1");
        }
        else
        {
            Debug.LogError("❌ PC Configuration panel not found!");
        }
    }

    /// <summary>
    /// Evaluation button clicked - complete level and show evaluation
    /// </summary>
    private void OnEvaluationButtonClicked()
    {
        Debug.Log("Evaluation button clicked");
        try
        {
            GameFlowController flowController = FindAnyObjectByType<GameFlowController>();
            if (flowController != null)
            {
                flowController.OnEvaluationButtonClicked();
            }
            else
            {
                Debug.LogError("GameFlowController not found!");
            }
            
            this.enabled = false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to start evaluation: " + e.Message);
        }
    }

    public void OnBackButtonClicked()
    {
        Debug.Log("🔙 Returning to Level Selection...");
        try
        {
            // Get GameFlowController and return to level selection
            GameFlowController flowController = FindAnyObjectByType<GameFlowController>();
            if (flowController != null)
            {
                flowController.ReturnToLevelSelection();
                this.enabled = false; // Disable this manager
            }
            else
            {
                Debug.LogError("❌ GameFlowController not found!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to return to Level Selection: {e.Message}");
        }
    }

    /// <summary>
    /// Reset all level state for retry
    /// </summary>
    public void ResetLevelState()
    {
        Debug.Log("🔄 Resetting Level 3 state...");
        
        // Reset AR initialization flag to allow re-initialization on retry
        arInitialized = false;
        Debug.Log("✓ AR re-initialization flag reset for retry");
        
        // Reset task tracking
        currentTask = TaskType.PlaceSwitch;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        
        // Reset completed tasks
        completedTasks = new bool[11];
        
        // Clear placed devices
        if (switchDevice != null) Destroy(switchDevice);
        if (pc1Device != null) Destroy(pc1Device);
        if (pc2Device != null) Destroy(pc2Device);
        if (pc3Device != null) Destroy(pc3Device);
        if (pc4Device != null) Destroy(pc4Device);
        switchDevice = null;
        pc1Device = null;
        pc2Device = null;
        pc3Device = null;
        pc4Device = null;
        
        // Clear all cable connections
        if (cableManager != null)
        {
            cableManager.ClearAllConnections();
        }

        // Reset PC configuration panel
        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.ResetForRetry();
        }
        
        Debug.Log("✓ Level 3 state reset complete");
    }

    public void ReinitializeUI()
    {
        Debug.Log("🔄 Reinitializing Level 3 UI...");
        UpdateTaskUI();
        UpdatePortVisibility();
        
        // CRITICAL: Explicitly hide evaluation button when resetting for replay
        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
            Debug.Log("✓ Evaluation button hidden for replay");
        }
        
        Debug.Log("✓ Level 3 UI reinitialized to Task 1");
    }

    /// <summary>
    /// Place Switch at given pose
    /// </summary>
    private void PlaceSwitch(Pose pose)
    {
        if (switchDevice != null)
            Destroy(switchDevice);

        if (switchPrefab != null)
        {
            switchDevice = Instantiate(switchPrefab, pose.position, pose.rotation);
            AddSwitchPorts(switchDevice);
            Debug.Log("✓ Switch placed successfully with ports");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("Switch prefab not assigned!");
        }
    }

    /// <summary>
    /// Place PC1 at given pose
    /// </summary>
    private void PlacePC1(Pose pose)
    {
        if (pc1Device != null)
            Destroy(pc1Device);

        if (pcPrefab != null)
        {
            pc1Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            AddPCPorts(pc1Device, "PC1");
            Debug.Log("✓ PC1 placed successfully with ports");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    /// <summary>
    /// Place PC2 at given pose
    /// </summary>
    private void PlacePC2(Pose pose)
    {
        if (pc2Device != null)
            Destroy(pc2Device);

        if (pcPrefab != null)
        {
            pc2Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            AddPCPorts(pc2Device, "PC2");
            Debug.Log("✓ PC2 placed successfully with ports");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    /// <summary>
    /// Place PC3 at given pose
    /// </summary>
    private void PlacePC3(Pose pose)
    {
        if (pc3Device != null)
            Destroy(pc3Device);

        if (pcPrefab != null)
        {
            pc3Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            AddPCPorts(pc3Device, "PC3");
            Debug.Log("✓ PC3 placed successfully with ports");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    /// <summary>
    /// Place PC4 at given pose
    /// </summary>
    private void PlacePC4(Pose pose)
    {
        if (pc4Device != null)
            Destroy(pc4Device);

        if (pcPrefab != null)
        {
            pc4Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            AddPCPorts(pc4Device, "PC4");
            Debug.Log("✓ PC4 placed successfully with ports");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    /// <summary>
    /// Add port components to a Switch device (has multiple ports)
    /// </summary>
    private void AddSwitchPorts(GameObject switchDevice)
    {
        if (switchDevice == null)
        {
            Debug.LogWarning($"⚠️ AddSwitchPorts: Device is null");
            return;
        }

        // Create output port
        GameObject portOutObj = new GameObject("Switch_Port_Out");
        portOutObj.transform.SetParent(switchDevice.transform);
        portOutObj.transform.localPosition = new Vector3(0.1f, 0, 0);
        
        Port portOut = portOutObj.AddComponent<Port>();
        SphereCollider colliderOut = portOutObj.AddComponent<SphereCollider>();
        colliderOut.radius = 0.05f;
        colliderOut.isTrigger = true;
        
        Debug.Log($"✓ Created port Switch_Port_Out");

        // Create input port
        GameObject portInObj = new GameObject("Switch_Port_In");
        portInObj.transform.SetParent(switchDevice.transform);
        portInObj.transform.localPosition = new Vector3(-0.1f, 0, 0);
        
        Port portIn = portInObj.AddComponent<Port>();
        SphereCollider colliderIn = portInObj.AddComponent<SphereCollider>();
        colliderIn.radius = 0.05f;
        colliderIn.isTrigger = true;
        
        Debug.Log($"✓ Created port Switch_Port_In");
    }

    /// <summary>
    /// Add port components to a PC device
    /// </summary>
    private void AddPCPorts(GameObject pcDevice, string pcName)
    {
        if (pcDevice == null)
        {
            Debug.LogWarning($"⚠️ AddPCPorts: Device is null for {pcName}");
            return;
        }

        // Create port 1
        GameObject port1Obj = new GameObject("PC_Port_In1");
        port1Obj.transform.SetParent(pcDevice.transform);
        port1Obj.transform.localPosition = new Vector3(0.1f, 0, 0);
        
        Port port1 = port1Obj.AddComponent<Port>();
        SphereCollider collider1 = port1Obj.AddComponent<SphereCollider>();
        collider1.radius = 0.05f;
        collider1.isTrigger = true;
        
        Debug.Log($"✓ Created port PC_Port_In1 for {pcName}");

        // Create port 2
        GameObject port2Obj = new GameObject("PC_Port_In2");
        port2Obj.transform.SetParent(pcDevice.transform);
        port2Obj.transform.localPosition = new Vector3(-0.1f, 0, 0);
        
        Port port2 = port2Obj.AddComponent<Port>();
        SphereCollider collider2 = port2Obj.AddComponent<SphereCollider>();
        collider2.radius = 0.05f;
        collider2.isTrigger = true;
        
        Debug.Log($"✓ Created port PC_Port_In2 for {pcName}");
    }

    /// <summary>
    /// Check for cable connections and advance tasks automatically
    /// </summary>
    private void CheckConnectionTasks()
    {
        if (cableManager == null)
            return;

        // Only check connections every 0.5 seconds to reduce spam
        if (Time.time - lastConnectionCheckTime < CONNECTION_CHECK_INTERVAL)
            return;

        lastConnectionCheckTime = Time.time;

        // Task 6: Check if Switch→PC1 is connected
        if (currentTask == TaskType.ConnectPC1)
        {
            bool isConnected = cableManager.IsSwitchToPC1Connected();
            if (isConnected)
            {
                Debug.Log("✓ Switch → PC1 connected! Advancing to Task 7...");
                CompleteCurrentTask();
                return;
            }
        }

        // Task 7: Check if Switch→PC2 is connected
        if (currentTask == TaskType.ConnectPC2)
        {
            bool isConnected = cableManager.IsSwitchToPC2Connected();
            if (isConnected)
            {
                Debug.Log("✓ Switch → PC2 connected! Advancing to Task 8...");
                CompleteCurrentTask();
                return;
            }
        }

        // Task 8: Check if Switch→PC3 is connected
        if (currentTask == TaskType.ConnectPC3)
        {
            bool isConnected = cableManager.IsSwitchToPC3Connected();
            if (isConnected)
            {
                Debug.Log("✓ Switch → PC3 connected! Advancing to Task 9...");
                CompleteCurrentTask();
                return;
            }
        }

        // Task 9: Check if Switch→PC4 is connected
        if (currentTask == TaskType.ConnectPC4)
        {
            bool isConnected = cableManager.IsSwitchToPC4Connected();
            if (isConnected)
            {
                Debug.Log("✓ Switch → PC4 connected! Advancing to Task 10...");
                CompleteCurrentTask();
                return;
            }
        }
    }

    /// <summary>
    /// Update UI to show current task
    /// </summary>
    private void UpdateTaskUI()
    {
        string taskInstruction = currentTask switch
        {
            TaskType.PlaceSwitch => "Click Switch button, then tap to place\nNetwork Switch\n\n" +
                                   "Central switch connects all 4 PCs\nin a star topology.",
            
            TaskType.PlacePC1 => "Click PC button, then tap to place\nPersonal Computer 1\n\n" +
                                "PC1 connects to the central switch.",
            
            TaskType.PlacePC2 => "Click PC button, then tap to place\nPersonal Computer 2\n\n" +
                                "PC2 connects to the central switch.",
            
            TaskType.PlacePC3 => "Click PC button, then tap to place\nPersonal Computer 3\n\n" +
                                "PC3 connects to the central switch.",
            
            TaskType.PlacePC4 => "Click PC button, then tap to place\nPersonal Computer 4\n\n" +
                                "PC4 connects to the central switch.",
            
            TaskType.ConnectPC1 => "Click Straight-Through Cable button\nDrag from Switch to PC1\n\n" +
                                  "Connect PC1 to switch port.",
            
            TaskType.ConnectPC2 => "Click Straight-Through Cable button\nDrag from Switch to PC2\n\n" +
                                  "Connect PC2 to switch port.",
            
            TaskType.ConnectPC3 => "Click Straight-Through Cable button\nDrag from Switch to PC3\n\n" +
                                  "Connect PC3 to switch port.",
            
            TaskType.ConnectPC4 => "Click Straight-Through Cable button\nDrag from Switch to PC4\n\n" +
                                  "Connect PC4 to switch port.",
            
            TaskType.ConfigureIPs => "Configure IP addresses:\n\n" +
                                    "PC1: 192.168.20.2\nPC2: 192.168.20.3\n" +
                                    "PC3: 192.168.20.4\nPC4: 192.168.20.5\n" +
                                    "Subnet: 255.255.255.0",
            
            TaskType.PingTest => "Click Ping button on PC1\nTest connectivity to PC3\n\n" +
                                "Verify the star topology works correctly.",
            
            _ => "Unknown Task"
        };

        // After Task 11, show completion message
        if ((int)currentTask > 11)
        {
            taskInstruction = "✓ LEVEL 3 COMPLETE\n\n" +
                             "Successfully built and tested a\nStar Topology network!";
        }

        Debug.Log($"[LEVEL 3 - Task {(int)currentTask}] {taskInstruction}");

        originalTaskInstruction = taskInstruction;
        if (taskText != null)
        {
            taskText.text = taskInstruction;
            taskText.color = originalTaskTextColor;
        }

        UpdateProgressUI();
        UpdatePortVisibility();
    }

    /// <summary>
    /// Update progress percentage
    /// </summary>
    private void UpdateProgressUI()
    {
        // Total tasks: 11
        int totalTasks = 11;
        int completedCount = 0;
        for (int i = 0; i < completedTasks.Length; i++)
            if (completedTasks[i]) completedCount++;

        int progressPercent = (completedCount * 100) / totalTasks;

        if (progressText != null)
            progressText.text = $"{progressPercent}%";

        UpdateChecklistUI();
        Debug.Log($"[PROGRESS] {completedCount}/{totalTasks} tasks completed - {progressPercent}%");
    }

    /// <summary>
    /// Update checklist display
    /// </summary>
    private void UpdateChecklistUI()
    {
        if (checklistText == null)
            return;

        string[] taskNames = new string[]
        {
            "Place Switch",
            "Place PC1",
            "Place PC2",
            "Place PC3",
            "Place PC4",
            "Connect PC1 → Switch",
            "Connect PC2 → Switch",
            "Connect PC3 → Switch",
            "Connect PC4 → Switch",
            "Configure IPs",
            "Test Connection"
        };

        string checklist = "";
        for (int i = 0; i < taskNames.Length; i++)
        {
            bool isDone = completedTasks[i];
            
            if (isDone)
            {
                // Green color for entire completed task with checkmark
                checklist += $"<color=green>[{CHECKED}] {STRIKETHROUGH}{taskNames[i]}{END_STRIKETHROUGH}</color>\n";
            }
            else
            {
                // White/default color for uncompleted tasks
                checklist += $"[{UNCHECKED}] {taskNames[i]}\n";
            }
        }

        checklistText.text = checklist.TrimEnd(); // Remove trailing newline
    }

    /// <summary>
    /// Complete current task and advance to next
    /// </summary>
    public void CompleteCurrentTask()
    {
        int taskIndex = (int)currentTask - 1;
        if (taskIndex >= 0 && taskIndex < completedTasks.Length)
        {
            completedTasks[taskIndex] = true;
            AdvanceTask();
        }
    }

    /// <summary>
    /// Advance to the next task
    /// </summary>
    public void AdvanceTask()
    {
        // Move to next task
        if ((int)currentTask < 9)
        {
            currentTask = (TaskType)((int)currentTask + 1);
        }

        UpdateTaskUI();

        // If all tasks completed, show evaluation button
        if ((int)currentTask > 9)
        {
            Debug.Log("🎉 All tasks completed! Showing evaluation button...");
        }
    }

    /// <summary>
    /// Get current task
    /// </summary>
    public TaskType GetCurrentTask() => currentTask;

    /// <summary>
    /// Get device references (for external scripts)
    /// </summary>
    public GameObject GetSwitchDevice() => switchDevice;
    public GameObject GetPC1Device() => pc1Device;
    public GameObject GetPC2Device() => pc2Device;
    public GameObject GetPC3Device() => pc3Device;
    public GameObject GetPC4Device() => pc4Device;

    /// <summary>
    /// Check if both PCs are configured
    /// </summary>
    public bool IsBothPCsConfigured()
    {
        if (pcConfigurationPanel == null)
            return false;
        return pcConfigurationPanel.AreAllPCsConfigured();
    }

    /// <summary>
    /// Display validation error in red via taskText
    /// </summary>
    public void ShowValidationError(string errorMessage)
    {
        if (taskText == null)
            return;

        taskText.text = errorMessage;
        taskText.color = Color.red;
        errorDisplayEndTime = Time.time + 3f; // Show for 3 seconds

        // Track error in LevelScorer
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError(errorMessage);
        }
    }

    /// <summary>
    /// Display validation success in green via taskText
    /// </summary>
    public void ShowValidationSuccess(string successMessage)
    {
        if (taskText == null)
            return;

        taskText.text = successMessage;
        taskText.color = Color.green;
        errorDisplayEndTime = Time.time + 2f; // Show for 2 seconds before auto-advancing
    }

    /// <summary>
    /// Update port visibility for current task
    /// </summary>
    private void UpdatePortVisibility()
    {
        // Hide all ports first
        HideAllPorts();

        // Show configure button only during Task 10 (ConfigureIPs)
        if (configureButton != null)
        {
            configureButton.gameObject.SetActive(currentTask == TaskType.ConfigureIPs);
        }

        // Show ping button only during Task 11 (PingTest)
        if (pingButton != null)
        {
            pingButton.gameObject.SetActive(currentTask == TaskType.PingTest);
        }

        // Show evaluation button ONLY if all tasks are completed
        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask >= TaskType.PingTest;
            evaluationButton.gameObject.SetActive(allTasksCompleted);
            Debug.Log("Evaluation button: " + (allTasksCompleted ? "VISIBLE" : "HIDDEN") + " (currentTask: " + (int)currentTask + ")");
        }

        // Show only the ports needed for current task
        switch (currentTask)
        {
            case TaskType.ConnectPC1:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC1");
                ShowAllPortsOnDevice(switchDevice, "Switch");
                ShowAllPortsOnDevice(pc1Device, "PC1");
                break;

            case TaskType.ConnectPC2:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC2");
                ShowAllPortsOnDevice(switchDevice, "Switch");
                ShowAllPortsOnDevice(pc2Device, "PC2");
                break;

            case TaskType.ConnectPC3:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC3");
                ShowAllPortsOnDevice(switchDevice, "Switch");
                ShowAllPortsOnDevice(pc3Device, "PC3");
                break;

            case TaskType.ConnectPC4:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC4");
                ShowAllPortsOnDevice(switchDevice, "Switch");
                ShowAllPortsOnDevice(pc4Device, "PC4");
                break;

            default:
                Debug.Log($"🔄 UpdatePortVisibility - Task: {currentTask} (no ports shown)");
                break;
        }
    }

    /// <summary>
    /// Show all ports on a device
    /// </summary>
    private void ShowAllPortsOnDevice(GameObject device, string deviceName)
    {
        if (device == null)
        {
            Debug.LogWarning($"⚠️ ShowAllPortsOnDevice: Device {deviceName} is null");
            return;
        }

        Port[] ports = device.GetComponentsInChildren<Port>();
        foreach (Port port in ports)
        {
            port.SetPortVisible(true);
        }
        Debug.Log($"👁️ Showing all ports on {deviceName}");
    }

    /// <summary>
    /// Hide all ports across all devices
    /// </summary>
    private void HideAllPorts()
    {
        if (switchDevice != null)
            HideDevicePorts(switchDevice);
        if (pc1Device != null)
            HideDevicePorts(pc1Device);
        if (pc2Device != null)
            HideDevicePorts(pc2Device);
        if (pc3Device != null)
            HideDevicePorts(pc3Device);
        if (pc4Device != null)
            HideDevicePorts(pc4Device);
    }

    /// <summary>
    /// Hide all ports on a specific device
    /// </summary>
    private void HideDevicePorts(GameObject device)
    {
        Port[] ports = device.GetComponentsInChildren<Port>();
        foreach (Port port in ports)
        {
            port.SetPortVisible(false);
        }
    }
}
