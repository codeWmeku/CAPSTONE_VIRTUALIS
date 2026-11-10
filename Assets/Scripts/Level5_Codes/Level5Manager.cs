using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Tree Topology Configuration for Level 5
/// Configures 4 Switches (Main + 3 Department) and 6 PCs in a hierarchical tree structure
/// All PCs are on the same network: 192.168.1.0/24
/// </summary>
public class Level5Manager : MonoBehaviour
{
    /// <summary>
    /// TREE TOPOLOGY NETWORK STRUCTURE FOR LEVEL 5:
    /// 
    /// A tree topology is a hierarchical network structure where devices are arranged
    /// in a parent-child relationship, resembling an inverted tree.
    /// 
    /// LEVEL 5 STRUCTURE:
    ///                         [Main Switch]
    ///                              |
    ///          ____________|_______|________
    ///         |                    |          |
    ///    [Admin Switch]      [Lab Switch]  [Library Switch]
    ///         |                    |          |
    ///      _____|                  |__        |__
    ///     |     |                  |  |      |  |
    ///   [PC1] [PC2]            [PC3] [PC4] [PC5] [PC6]
    ///
    /// NETWORK SETUP:
    /// - Main Switch: Central hub connecting to 3 department switches
    /// - Each Department Switch: Connects to 2 PCs
    /// - All devices on same network: 192.168.1.0/24
    /// - No default gateway needed (single network, no routing)
    ///
    /// CONNECTIONS REQUIRED (9 total):
    /// SWITCH-TO-SWITCH (3):
    ///   1. Main Switch → Admin Switch (using LanPort1 on each)
    ///   2. Main Switch → Lab Switch (using LanPort2→LanPort1)
    ///   3. Main Switch → Library Switch (using LanPort3→LanPort1)
    ///
    /// PC-TO-SWITCH (6):
    ///   4. PC1 → Admin Switch (using PC_Port_In1 → LanPort2)
    ///   5. PC2 → Admin Switch (using PC_Port_In1 → LanPort3)
    ///   6. PC3 → Lab Switch (using PC_Port_In1 → LanPort2)
    ///   7. PC4 → Lab Switch (using PC_Port_In1 → LanPort3)
    ///   8. PC5 → Library Switch (using PC_Port_In1 → LanPort2)
    ///   9. PC6 → Library Switch (using PC_Port_In1 → LanPort3)
    /// </summary>
    public enum TaskType
    {
        PlaceMainSwitch = 1,
        PlaceAdministrationSwitch = 2,
        PlaceLaboratorySwitch = 3,
        PlaceLibrarySwitch = 4,
        PlacePC1 = 5,
        PlacePC2 = 6,
        PlacePC3 = 7,
        PlacePC4 = 8,
        PlacePC5 = 9,
        PlacePC6 = 10,
        ConnectMainToAdmin = 11,
        ConnectMainToLab = 12,
        ConnectMainToLibrary = 13,
        ConnectPC1 = 14,
        ConnectPC2 = 15,
        ConnectPC3 = 16,
        ConnectPC4 = 17,
        ConnectPC5 = 18,
        ConnectPC6 = 19,
        ConfigureSwitches = 20,   // Configure VLAN 1 on all 4 switches
        ConfigureIPs = 21,        // Configure IPs on all 6 PCs
        TestConnectivity = 22
    }

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    [SerializeField] private ScrollRect checklistScrollRect;
    
    [SerializeField] private Button switchButton;
    [SerializeField] private Button pcButton;
    [SerializeField] private Button stCableButton;
    [SerializeField] private Button coCableButton;
    [SerializeField] private Button configureButton;
    [SerializeField] private Button pingButton;
    [SerializeField] private Button evaluationButton;
    [SerializeField] private Button undoButton;  // Undo button for task reversal
    [SerializeField] private Button backButton;
    
    [SerializeField] private GameObject levelCanvas;
    [SerializeField] private GameObject switchPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel5 pcConfigurationPanel;
    [SerializeField] private SwitchConfigurationLevel5 switchConfigurationPanel;
    [SerializeField] private GameObject cableBgPanel;
    [SerializeField] private GameObject stCableIndicator;
    [SerializeField] private GameObject coCableIndicator;

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private TaskType currentTask = TaskType.PlaceMainSwitch;
    private bool[] completedTasks = new bool[22];
    
    private enum DeviceMode
    {
        None,
        PlacingMainSwitch,
        PlacingAdminSwitch,
        PlacingLabSwitch,
        PlacingLibrarySwitch,
        PlacingPC1,
        PlacingPC2,
        PlacingPC3,
        PlacingPC4,
        PlacingPC5,
        PlacingPC6
    }
    
    private DeviceMode currentMode = DeviceMode.None;
    private GameObject mainSwitch;
    private GameObject adminSwitch;
    private GameObject labSwitch;
    private GameObject librarySwitch;
    private GameObject pc1Device, pc2Device, pc3Device, pc4Device, pc5Device, pc6Device;
    
    private bool isPlacementModeActive = false;
    private float placementModeStartTime = 0f;
    private const float PLACEMENT_MODE_DELAY = 0.2f;
    private float lastConnectionCheckTime = 0f;
    private const float CONNECTION_CHECK_INTERVAL = 0.5f;

    // Undo system variables
    private bool isUndoInProgress = false;
    private float lastUndoTime = 0f;
    private const float UNDO_COOLDOWN = 0.5f;

    private const string UNCHECKED = "[ ]";
    private const string CHECKED = "[X]";
    private const string STRIKETHROUGH = "<s>";
    private const string END_STRIKETHROUGH = "</s>";

    private float errorDisplayEndTime = 0f;
    private string originalTaskInstruction = "";
    private Color originalTaskTextColor = new Color(0x59 / 255f, 0x16 / 255f, 0x8B / 255f, 1f);

    private bool arInitialized = false;
    private GameFlowController flowController;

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

        collisionChecker = GetComponent<CollisionChecker>();
        if (collisionChecker == null)
        {
            collisionChecker = gameObject.AddComponent<CollisionChecker>();
            Debug.Log("CollisionChecker added to Level5Manager");
        }
    }

    private void Start()
    {
        if (LevelScorer.Instance == null)
        {
            Debug.LogWarning("LevelScorer.Instance is NULL");
            GameObject scorerGO = new GameObject("LevelScorer");
            LevelScorer scorer = scorerGO.AddComponent<LevelScorer>();
            DontDestroyOnLoad(scorerGO);
            Debug.Log("Created LevelScorer GameObject");
        }
        
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.StartLevel(5);
            Debug.Log("Level 5 Scorer initialized");
        }

        Debug.Log("Level 5 Start complete");
    }

    private void OnEnable()
    {
        if (arInitialized)
        {
            Debug.Log("AR already initialized");
            ReinitializeUI();
            return;
        }

        StartCoroutine(WaitForARInitialization());
    }

    private System.Collections.IEnumerator WaitForARInitialization()
    {
        Debug.Log("Waiting for AR initialization");
        yield return new WaitForSeconds(1f);

        Debug.Log("AR initialized - Level 5 ready");
        arInitialized = true;

        flowController = FindAnyObjectByType<GameFlowController>();
        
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
        if (pingButton != null)
            pingButton.onClick.AddListener(OnPingButtonClicked);
        if (evaluationButton != null)
            evaluationButton.onClick.AddListener(OnEvaluationButtonClicked);
        if (undoButton != null)
            undoButton.onClick.AddListener(OnUndoButtonClicked);
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);

        InitializeLevel();
    }

    private void InitializeLevel()
    {
        Debug.Log("Level 5 initialized - Tree Topology");

        // Resolve switch config panel
        if (switchConfigurationPanel == null)
        {
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel5>(FindObjectsInactive.Include);
            if (switchConfigurationPanel != null)
                Debug.Log("✓ SwitchConfigurationLevel5 auto-found at init");
            else
                Debug.LogError("❌ SwitchConfigurationLevel5 NOT FOUND in scene!");
        }

        // Resolve PC config panel — find even if inactive
        if (pcConfigurationPanel == null)
        {
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel5>(FindObjectsInactive.Include);
            if (pcConfigurationPanel != null)
                Debug.Log("✓ PCConfigurationLevel5 auto-found at init");
            else
                Debug.LogError("❌ PCConfigurationLevel5 NOT FOUND in scene!");
        }

        // Turn off both cable indicators at startup
        if (stCableIndicator != null)
            stCableIndicator.SetActive(false);
        if (coCableIndicator != null)
            coCableIndicator.SetActive(false);
        
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
    }

    private void Update()
    {
        if (errorDisplayEndTime > 0 && Time.time > errorDisplayEndTime)
        {
            if (taskText != null)
            {
                taskText.text = originalTaskInstruction;
                taskText.color = originalTaskTextColor;
            }
            errorDisplayEndTime = 0;
        }

        if (isPlacementModeActive && Time.time - placementModeStartTime < PLACEMENT_MODE_DELAY)
        {
            return;
        }

        if (isPlacementModeActive)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                HandleTap(Mouse.current.position.ReadValue());
            }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                HandleTap(Touchscreen.current.primaryTouch.position.ReadValue());
            }
        }

        if (Time.time - lastConnectionCheckTime > CONNECTION_CHECK_INTERVAL)
        {
            CheckConnectionTasks();
            lastConnectionCheckTime = Time.time;
        }
    }

    private void HandleTap(Vector2 screenPosition)
    {
        Debug.Log($"Tap detected at: {screenPosition}");

        if (IsPointerOverUIElement(screenPosition))
        {
            Debug.Log("Tap hit UI element - ignoring placement");
            return;
        }

        if (!arInteractionHandler.TryGetARHitPose(screenPosition, out Pose hitPose))
        {
            ShowValidationError("NO AR PLANE\nEnsure AR plane is detected");
            Debug.Log("No AR plane detected at tap position");
            return;
        }

        Debug.Log($"AR plane detected at: {hitPose.position}");

        switch (currentMode)
        {
            case DeviceMode.PlacingMainSwitch:
                PlaceMainSwitch(hitPose);
                break;
            case DeviceMode.PlacingAdminSwitch:
                PlaceAdministrationSwitch(hitPose);
                break;
            case DeviceMode.PlacingLabSwitch:
                PlaceLaboratorySwitch(hitPose);
                break;
            case DeviceMode.PlacingLibrarySwitch:
                PlaceLibrarySwitch(hitPose);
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
            case DeviceMode.PlacingPC5:
                PlacePC5(hitPose);
                break;
            case DeviceMode.PlacingPC6:
                PlacePC6(hitPose);
                break;
        }

        currentMode = DeviceMode.None;
    }

    private bool IsPointerOverUIElement(Vector2 screenPosition)
    {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = screenPosition;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    private void OnSwitchButtonClicked()
    {
        if (isPlacementModeActive)
        {
            Debug.Log("Already in placement mode");
            return;
        }

        if (currentTask == TaskType.PlaceMainSwitch)
        {
            currentMode = DeviceMode.PlacingMainSwitch;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Main Switch placement mode active");
        }
        else if (currentTask == TaskType.PlaceAdministrationSwitch)
        {
            currentMode = DeviceMode.PlacingAdminSwitch;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Administration Switch placement mode active");
        }
        else if (currentTask == TaskType.PlaceLaboratorySwitch)
        {
            currentMode = DeviceMode.PlacingLabSwitch;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Laboratory Switch placement mode active");
        }
        else if (currentTask == TaskType.PlaceLibrarySwitch)
        {
            currentMode = DeviceMode.PlacingLibrarySwitch;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Library Switch placement mode active");
        }
    }

    private void OnPCButtonClicked()
    {
        if (isPlacementModeActive)
        {
            Debug.Log("Already in placement mode");
            return;
        }

        if (currentTask == TaskType.PlacePC1)
        {
            currentMode = DeviceMode.PlacingPC1;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 1 placement mode active");
        }
        else if (currentTask == TaskType.PlacePC2)
        {
            currentMode = DeviceMode.PlacingPC2;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 2 placement mode active");
        }
        else if (currentTask == TaskType.PlacePC3)
        {
            currentMode = DeviceMode.PlacingPC3;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 3 placement mode active");
        }
        else if (currentTask == TaskType.PlacePC4)
        {
            currentMode = DeviceMode.PlacingPC4;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 4 placement mode active");
        }
        else if (currentTask == TaskType.PlacePC5)
        {
            currentMode = DeviceMode.PlacingPC5;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 5 placement mode active");
        }
        else if (currentTask == TaskType.PlacePC6)
        {
            currentMode = DeviceMode.PlacingPC6;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("PC 6 placement mode active");
        }
    }

    private void OnSTCableButtonClicked()
    {
        if (cableManager != null)
        {
            cableManager.SetCableType(true);
            cableManager.EnableDragging();
            UpdateCableIndicators(true);
            Debug.Log("ST Cable mode active");
        }
    }

    private void OnCOCableButtonClicked()
    {
        if (cableManager != null)
        {
            cableManager.SetCableType(false);
            cableManager.EnableDragging();
            UpdateCableIndicators(false);
            Debug.Log("CO Cable mode active");
        }
    }

    private void UpdateCableIndicators(bool isSTCableSelected)
    {
        if (stCableIndicator != null)
            stCableIndicator.SetActive(isSTCableSelected);
        if (coCableIndicator != null)
            coCableIndicator.SetActive(!isSTCableSelected);
    }

    private void OnConfigureButtonClicked()
    {
        bool isConfigurable = (currentTask == TaskType.ConfigureSwitches ||
                               currentTask == TaskType.ConfigureIPs ||
                               currentTask == TaskType.TestConnectivity);

        if (!isConfigurable)
        {
            ShowValidationError("CONFIGURATION\nNot available for this task");
            return;
        }

        if (pc1Device == null || pc2Device == null || pc3Device == null ||
            pc4Device == null || pc5Device == null || pc6Device == null)
        {
            ShowValidationError("CONFIGURATION ERROR\nAll PCs must be placed first");
            return;
        }

        // ── Switch configuration (Task 20) ─────────────────────────────
        if (currentTask == TaskType.ConfigureSwitches)
        {
            if (switchConfigurationPanel == null)
                switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel5>(FindObjectsInactive.Include);

            if (switchConfigurationPanel != null)
            {
                Debug.Log("Opening Switch Configuration panel");
                switchConfigurationPanel.OpenConfiguration();
            }
            else
                Debug.LogError("SwitchConfigurationLevel5 panel not found!");
            return;
        }

        // ── PC configuration (Task 21) and ping (Task 22) ──────────────
        if (pcConfigurationPanel == null)
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel5>(FindObjectsInactive.Include);

        if (pcConfigurationPanel != null)
        {
            Debug.Log("Opening PC Configuration panel for task: " + currentTask);
            pcConfigurationPanel.OpenConfiguration(currentTask);
        }
        else
            Debug.LogError("PCConfigurationLevel5 panel not found!");
    }

    private void OnPingButtonClicked()
    {
        Debug.Log($"Ping button clicked for task: {currentTask}");

        if (pcConfigurationPanel == null)
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel5>(FindObjectsInactive.Include);

        if (pcConfigurationPanel == null)
        {
            Debug.LogError("PC Configuration panel not found!");
            ShowValidationError("PING ERROR\nConfiguration panel not found");
            return;
        }

        if (!AreAllDevicesConfigured())
        {
            ShowValidationError("PING ERROR\nAll 6 PCs must be configured first");
            return;
        }

        pcConfigurationPanel.OpenConfiguration(currentTask);
        Debug.Log("Ping test executing");
    }

    private void OnEvaluationButtonClicked()
    {
        Debug.Log("Evaluation button clicked");

        if (LevelScorer.Instance != null)
        {
            if (flowController != null)
            {
                flowController.OnEvaluationButtonClicked();
            }
        }
    }

    private void OnUndoButtonClicked()
    {
        if (Time.time - lastUndoTime < UNDO_COOLDOWN)
        {
            Debug.Log("⚠️ Undo debounced - wait before trying again");
            return;
        }
        lastUndoTime = Time.time;
        UndoCurrentTask();
    }

    private void UndoCurrentTask()
    {
        if (isUndoInProgress)
        {
            Debug.Log("⚠️ Undo already in progress - ignoring duplicate call");
            return;
        }

        isUndoInProgress = true;

        // SPECIAL CASE: If we're ON ConfigureIPs task, handle PC configuration undo only
        if (currentTask == TaskType.ConfigureIPs && pcConfigurationPanel != null)
        {
            Debug.Log("🔧 ON ConfigureIPs task - handling PC configuration undo");
            
            // Find the LAST SAVED PC and undo it, show it for redo
            // Order check: PC6 → PC5 → PC4 → PC3 → PC2 → PC1
            for (int i = 5; i >= 0; i--)
            {
                if (pcConfigurationPanel.IsDeviceConfigured(i))
                {
                    Debug.Log($"↶ Undoing PC{i + 1} (PC{i + 1} is saved)");
                    pcConfigurationPanel.UndoDeviceConfiguration(i);
                    
                    if (LevelScorer.Instance != null)
                    {
                        LevelScorer.Instance.AddError("↶ Undo used");
                        Debug.Log("📊 Score: -1 point for undo");
                    }
                    
                    isUndoInProgress = false;
                    return;
                }
            }
            
            // No devices are configured - cannot undo ConfigureIPs task
            ShowValidationError("❌ UNDO ERROR\nNo device configuration to undo");
            Debug.Log("⚠️ Cannot undo - no device configured yet");
            isUndoInProgress = false;
            return;
        }

        // Standard undo for other tasks (placement, cables, etc.)
        int taskIndexToUndo = (int)currentTask - 1;
        
        if (taskIndexToUndo < 1)
        {
            ShowValidationError("❌ UNDO ERROR\nAlready at first task");
            Debug.Log("⚠️ Cannot undo - already at Task 1");
            isUndoInProgress = false;
            return;
        }

        int arrayIndex = taskIndexToUndo - 1;
        if (arrayIndex < 0 || arrayIndex >= completedTasks.Length)
        {
            ShowValidationError("❌ UNDO ERROR\nInvalid task index");
            Debug.Log($"⚠️ Cannot undo - invalid task index {arrayIndex}");
            isUndoInProgress = false;
            return;
        }

        if (!completedTasks[arrayIndex])
        {
            ShowValidationError("❌ UNDO ERROR\nTask not completed yet");
            Debug.Log($"⚠️ Cannot undo - Task {taskIndexToUndo} not marked as completed");
            isUndoInProgress = false;
            return;
        }

        TaskType taskToUndo = (TaskType)taskIndexToUndo;
        completedTasks[arrayIndex] = false;

        // Undo device destruction (switches and PCs)
        if (taskToUndo == TaskType.PlaceMainSwitch && mainSwitch != null)
        {
            Destroy(mainSwitch);
            mainSwitch = null;
            Debug.Log("✓ Main Switch removed");
        }
        else if (taskToUndo == TaskType.PlaceAdministrationSwitch && adminSwitch != null)
        {
            Destroy(adminSwitch);
            adminSwitch = null;
            Debug.Log("✓ Admin Switch removed");
        }
        else if (taskToUndo == TaskType.PlaceLaboratorySwitch && labSwitch != null)
        {
            Destroy(labSwitch);
            labSwitch = null;
            Debug.Log("✓ Lab Switch removed");
        }
        else if (taskToUndo == TaskType.PlaceLibrarySwitch && librarySwitch != null)
        {
            Destroy(librarySwitch);
            librarySwitch = null;
            Debug.Log("✓ Library Switch removed");
        }
        else if (taskToUndo == TaskType.PlacePC1 && pc1Device != null)
        {
            Destroy(pc1Device);
            pc1Device = null;
            Debug.Log("✓ PC1 removed");
        }
        else if (taskToUndo == TaskType.PlacePC2 && pc2Device != null)
        {
            Destroy(pc2Device);
            pc2Device = null;
            Debug.Log("✓ PC2 removed");
        }
        else if (taskToUndo == TaskType.PlacePC3 && pc3Device != null)
        {
            Destroy(pc3Device);
            pc3Device = null;
            Debug.Log("✓ PC3 removed");
        }
        else if (taskToUndo == TaskType.PlacePC4 && pc4Device != null)
        {
            Destroy(pc4Device);
            pc4Device = null;
            Debug.Log("✓ PC4 removed");
        }
        else if (taskToUndo == TaskType.PlacePC5 && pc5Device != null)
        {
            Destroy(pc5Device);
            pc5Device = null;
            Debug.Log("✓ PC5 removed");
        }
        else if (taskToUndo == TaskType.PlacePC6 && pc6Device != null)
        {
            Destroy(pc6Device);
            pc6Device = null;
            Debug.Log("✓ PC6 removed");
        }
        // Undo cable connections (tree topology)
        else if (taskToUndo == TaskType.ConnectMainToAdmin && cableManager != null && mainSwitch != null && adminSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(mainSwitch, adminSwitch);
            Debug.Log("✓ Main → Admin cable removed");
        }
        else if (taskToUndo == TaskType.ConnectMainToLab && cableManager != null && mainSwitch != null && labSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(mainSwitch, labSwitch);
            Debug.Log("✓ Main → Lab cable removed");
        }
        else if (taskToUndo == TaskType.ConnectMainToLibrary && cableManager != null && mainSwitch != null && librarySwitch != null)
        {
            cableManager.RemoveConnectionsBetween(mainSwitch, librarySwitch);
            Debug.Log("✓ Main → Library cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC1 && cableManager != null && pc1Device != null && adminSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc1Device, adminSwitch);
            Debug.Log("✓ PC1 → Admin cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC2 && cableManager != null && pc2Device != null && adminSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc2Device, adminSwitch);
            Debug.Log("✓ PC2 → Admin cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC3 && cableManager != null && pc3Device != null && labSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc3Device, labSwitch);
            Debug.Log("✓ PC3 → Lab cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC4 && cableManager != null && pc4Device != null && labSwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc4Device, labSwitch);
            Debug.Log("✓ PC4 → Lab cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC5 && cableManager != null && pc5Device != null && librarySwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc5Device, librarySwitch);
            Debug.Log("✓ PC5 → Library cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC6 && cableManager != null && pc6Device != null && librarySwitch != null)
        {
            cableManager.RemoveConnectionsBetween(pc6Device, librarySwitch);
            Debug.Log("✓ PC6 → Library cable removed");
        }
        else if (taskToUndo == TaskType.TestConnectivity)
        {
            // Reset cable colors after ping test
            PingTest pingTest = FindAnyObjectByType<PingTest>();
            if (pingTest != null)
            {
                pingTest.ResetCableColorsToBlue();
                Debug.Log("✓ Test connectivity reset - cables back to blue");
            }
        }

        // Update current task to the undone task
        currentTask = taskToUndo;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;

        // Update UI
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();

        // Save to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SetCurrentTask((int)currentTask);
            int tasksCompleted = 0;
            for (int i = 0; i < completedTasks.Length; i++)
                if (completedTasks[i]) tasksCompleted++;
            float progressPercentage = (tasksCompleted * 100f) / completedTasks.Length;
            SessionManager.Instance.SetProgressPercentage(progressPercentage);
        }

        Debug.Log($"✅ Undo complete - back to Task {(int)currentTask}");
        
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError("↶ Undo used");
            Debug.Log("📊 Score: -1 point for undo");
        }
        
        isUndoInProgress = false;
    }

    public void OnBackButtonClicked()
    {
        Debug.Log("🔙 Returning to Level Selection...");
        try
        {
            ResetLevelState();
            
            GameFlowController flowController = FindAnyObjectByType<GameFlowController>();
            if (flowController != null)
            {
                flowController.ReturnToLevelSelection();
                this.enabled = false;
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

    public void ResetLevelState()
    {
        arInitialized = false;
        currentTask = TaskType.PlaceMainSwitch;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        
        completedTasks = new bool[22];
        
        if (mainSwitch != null) Destroy(mainSwitch);
        if (adminSwitch != null) Destroy(adminSwitch);
        if (labSwitch != null) Destroy(labSwitch);
        if (librarySwitch != null) Destroy(librarySwitch);
        if (pc1Device != null) Destroy(pc1Device);
        if (pc2Device != null) Destroy(pc2Device);
        if (pc3Device != null) Destroy(pc3Device);
        if (pc4Device != null) Destroy(pc4Device);
        if (pc5Device != null) Destroy(pc5Device);
        if (pc6Device != null) Destroy(pc6Device);
        
        mainSwitch = null;
        adminSwitch = null;
        labSwitch = null;
        librarySwitch = null;
        pc1Device = null;
        pc2Device = null;
        pc3Device = null;
        pc4Device = null;
        pc5Device = null;
        pc6Device = null;
        
        if (collisionChecker != null)
        {
            collisionChecker.ClearAllDevices();
        }
        
        if (cableManager != null)
        {
            cableManager.ClearAllConnections();
        }

        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.ResetForRetry();
        }

        if (switchConfigurationPanel != null)
        {
            switchConfigurationPanel.ResetForRetry();
        }

        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
        }
        
        Debug.Log("Level 5 state fully reset");
    }

    public void ReinitializeUI()
    {
        Debug.Log("Reinitializing Level 5 UI");
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
        
        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
        }
        
        Debug.Log("Level 5 UI reinitialized");
    }

    private void PlaceMainSwitch(Pose pose)
    {
        if (mainSwitch != null)
        {
            collisionChecker.UnregisterDevice(mainSwitch);
            Destroy(mainSwitch);
        }

        if (switchPrefab != null)
        {
            float switchRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, switchRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            mainSwitch = PlacementUtils.InstantiateOnSurface(switchPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(mainSwitch);
            EnsureSwitchPorts(mainSwitch);
            
            Debug.Log("Main Switch placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlaceAdministrationSwitch(Pose pose)
    {
        if (adminSwitch != null)
        {
            collisionChecker.UnregisterDevice(adminSwitch);
            Destroy(adminSwitch);
        }

        if (switchPrefab != null)
        {
            float switchRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, switchRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            adminSwitch = PlacementUtils.InstantiateOnSurface(switchPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(adminSwitch);
            EnsureSwitchPorts(adminSwitch);
            
            Debug.Log("Administration Switch placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlaceLaboratorySwitch(Pose pose)
    {
        if (labSwitch != null)
        {
            collisionChecker.UnregisterDevice(labSwitch);
            Destroy(labSwitch);
        }

        if (switchPrefab != null)
        {
            float switchRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, switchRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            labSwitch = PlacementUtils.InstantiateOnSurface(switchPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(labSwitch);
            EnsureSwitchPorts(labSwitch);
            
            Debug.Log("Laboratory Switch placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlaceLibrarySwitch(Pose pose)
    {
        if (librarySwitch != null)
        {
            collisionChecker.UnregisterDevice(librarySwitch);
            Destroy(librarySwitch);
        }

        if (switchPrefab != null)
        {
            float switchRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, switchRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            librarySwitch = PlacementUtils.InstantiateOnSurface(switchPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(librarySwitch);
            EnsureSwitchPorts(librarySwitch);
            
            Debug.Log("Library Switch placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlacePC1(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC1, ref pc1Device, "PC 1");
    private void PlacePC2(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC2, ref pc2Device, "PC 2");
    private void PlacePC3(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC3, ref pc3Device, "PC 3");
    private void PlacePC4(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC4, ref pc4Device, "PC 4");
    private void PlacePC5(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC5, ref pc5Device, "PC 5");
    private void PlacePC6(Pose pose) => PlacePC(pose, DeviceMode.PlacingPC6, ref pc6Device, "PC 6");

    private void PlacePC(Pose pose, DeviceMode mode, ref GameObject pcDevice, string pcName)
    {
        if (pcDevice != null)
        {
            collisionChecker.UnregisterDevice(pcDevice);
            Destroy(pcDevice);
        }

        if (pcPrefab != null)
        {
            float pcRadius = 0.08f;
            if (!collisionChecker.CanPlaceDevice(pose.position, pcRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            pcDevice = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(pcDevice);
            EnsurePCPorts(pcDevice);
            
            Debug.Log($"{pcName} placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void EnsureSwitchPorts(GameObject switchDevice)
    {
        if (switchDevice == null)
            return;

        Port[] existingPorts = switchDevice.GetComponentsInChildren<Port>();
        Debug.Log($"Switch {switchDevice.name} has {existingPorts.Length} existing ports");

        // Level 5 uses LanPort1, LanPort2, LanPort3, LanPort4 from the switch prefab
        // These ports should already exist in the prefab, but ensure they're there
        EnsurePortExists(switchDevice, "LanPort1", new Vector3(0.1f, 0.05f, 0));      // Right side, top
        EnsurePortExists(switchDevice, "LanPort2", new Vector3(0.1f, -0.05f, 0));     // Right side, middle-top
        EnsurePortExists(switchDevice, "LanPort3", new Vector3(0.1f, -0.15f, 0));     // Right side, middle-bottom
        EnsurePortExists(switchDevice, "LanPort4", new Vector3(0.1f, -0.25f, 0));     // Right side, bottom
        
        Debug.Log($"✓ Switch {switchDevice.name} initialized with LanPort1-4 at correct positions");
    }

    private void EnsurePCPorts(GameObject pcDevice)
    {
        if (pcDevice == null)
            return;

        Port[] existingPorts = pcDevice.GetComponentsInChildren<Port>();
        Debug.Log($"PC {pcDevice.name} has {existingPorts.Length} existing ports");
        
        // List all ports found for debugging
        if (existingPorts.Length > 0)
        {
            foreach (Port port in existingPorts)
            {
                Debug.Log($"  ✓ Found port: '{port.GetPortName()}'");
            }
        }

        // Level 5 uses PC_Port_In1 from the PC prefab
        // This is the ethernet connection point for the PC
        // Position: Front side of the PC model (0, 0, 0.1f)
        EnsurePortExists(pcDevice, "PC_Port_In1", new Vector3(0, 0, 0.1f));
        
        Debug.Log($"✓ PC {pcDevice.name} initialized with PC_Port_In1 at correct position");
    }

    private void EnsurePortExists(GameObject device, string portName, Vector3 localPosition)
    {
        Port[] ports = device.GetComponentsInChildren<Port>();
        foreach (Port port in ports)
        {
            if (port.GetPortName().Trim() == portName.Trim())
            {
                Debug.Log($"Port {portName} already exists on {device.name}");
                return;
            }
        }

        GameObject portObj = new GameObject(portName);
        portObj.transform.SetParent(device.transform);
        portObj.transform.localPosition = localPosition;  // Position port at specified location

        Port portComponent = portObj.AddComponent<Port>();
        
        // Initialize the port with name and create visual sphere immediately
        // This is synchronous and ensures the visual is ready before we hide it
        portComponent.InitializeRuntimePort(portName);
        
        // Hide the port initially - it will be shown when needed for current task
        portComponent.SetPortVisible(false);
        
        Debug.Log($"✅ Created port {portName} on {device.name} at position {localPosition}");
    }

    private void CheckConnectionTasks()
    {
        if (cableManager == null)
            return;

        // Check individual cable connections and auto-advance tasks
        if (currentTask == TaskType.ConnectMainToAdmin)
        {
            if (mainSwitch != null && adminSwitch != null && cableManager.IsSwitchToSwitchConnected(mainSwitch, adminSwitch))
            {
                Debug.Log("✓ Main Switch → Admin Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectMainToLab)
        {
            if (mainSwitch != null && labSwitch != null && cableManager.IsSwitchToSwitchConnected(mainSwitch, labSwitch))
            {
                Debug.Log("✓ Main Switch → Lab Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectMainToLibrary)
        {
            if (mainSwitch != null && librarySwitch != null && cableManager.IsSwitchToSwitchConnected(mainSwitch, librarySwitch))
            {
                Debug.Log("✓ Main Switch → Library Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC1)
        {
            if (pc1Device != null && adminSwitch != null && cableManager.IsPCToSwitchConnected(pc1Device, adminSwitch))
            {
                Debug.Log("✓ PC 1 → Admin Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC2)
        {
            if (pc2Device != null && adminSwitch != null && cableManager.IsPCToSwitchConnected(pc2Device, adminSwitch))
            {
                Debug.Log("✓ PC 2 → Admin Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC3)
        {
            if (pc3Device != null && labSwitch != null && cableManager.IsPCToSwitchConnected(pc3Device, labSwitch))
            {
                Debug.Log("✓ PC 3 → Lab Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC4)
        {
            if (pc4Device != null && labSwitch != null && cableManager.IsPCToSwitchConnected(pc4Device, labSwitch))
            {
                Debug.Log("✓ PC 4 → Lab Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC5)
        {
            if (pc5Device != null && librarySwitch != null && cableManager.IsPCToSwitchConnected(pc5Device, librarySwitch))
            {
                Debug.Log("✓ PC 5 → Library Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC6)
        {
            if (pc6Device != null && librarySwitch != null && cableManager.IsPCToSwitchConnected(pc6Device, librarySwitch))
            {
                Debug.Log("✓ PC 6 → Library Switch connected!");
                CompleteCurrentTask();
                return;
            }
        }
    }

    public void UpdateTaskUI()
    {
        if (taskText == null)
            return;

        string instruction = currentTask switch
        {
            TaskType.PlaceMainSwitch => "Place Main Switch\n\n" +
                                        "Click the SWITCH button\n" +
                                        "Tap on the ground to place Main Switch",
            
            TaskType.PlaceAdministrationSwitch => "Place Administration Switch\n\n" +
                                                  "Click the SWITCH button\n" +
                                                  "Tap on the ground to place Administration Switch",
            
            TaskType.PlaceLaboratorySwitch => "Place Laboratory Switch\n\n" +
                                              "Click the SWITCH button\n" +
                                              "Tap on the ground to place Laboratory Switch",
            
            TaskType.PlaceLibrarySwitch => "Place Library Switch\n\n" +
                                           "Click the SWITCH button\n" +
                                           "Tap on the ground to place Library Switch",
            
            TaskType.PlacePC1 => "Place PC 1\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 1",
            
            TaskType.PlacePC2 => "Place PC 2\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 2",
            
            TaskType.PlacePC3 => "Place PC 3\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 3",
            
            TaskType.PlacePC4 => "Place PC 4\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 4",
            
            TaskType.PlacePC5 => "Place PC 5\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 5",
            
            TaskType.PlacePC6 => "Place PC 6\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 6",
            
            TaskType.ConnectMainToAdmin => "Connect Main Switch to Administration Switch\n\n" +
                                           "Select Crossover Cable\n" +
                                           "Drag from Main Switch Fa0/1\n" +
                                           "to Admin Switch Fa0/0",
            
            TaskType.ConnectMainToLab => "Connect Main Switch to Laboratory Switch\n\n" +
                                         "Select Crossover Cable\n" +
                                         "Drag from Main Switch Fa0/2\n" +
                                         "to Lab Switch Fa0/0",
            
            TaskType.ConnectMainToLibrary => "Connect Main Switch to Library Switch\n\n" +
                                             "Select Crossover Cable\n" +
                                             "Drag from Main Switch Fa0/3\n" +
                                             "to Library Switch Fa0/0",
            
            TaskType.ConnectPC1 => "Connect PC 1 to Administration Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC1 NIC Fa0/1\n" +
                                   "to Admin Switch Fa0/1",
            
            TaskType.ConnectPC2 => "Connect PC 2 to Administration Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC2 NIC Fa0/1\n" +
                                   "to Admin Switch Fa0/2",
            
            TaskType.ConnectPC3 => "Connect PC 3 to Laboratory Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC3 NIC Fa0/1\n" +
                                   "to Lab Switch Fa0/1",
            
            TaskType.ConnectPC4 => "Connect PC 4 to Laboratory Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC4 NIC Fa0/1\n" +
                                   "to Lab Switch Fa0/2",
            
            TaskType.ConnectPC5 => "Connect PC 5 to Library Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC5 NIC Fa0/1\n" +
                                   "to Library Switch Fa0/1",
            
            TaskType.ConnectPC6 => "Connect PC 6 to Library Switch\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC6 NIC Fa0/1\n" +
                                   "to Library Switch Fa0/2",
            
            TaskType.ConfigureSwitches =>
                                   "📋 WORK ORDER #L5-20\n" +
                                   "Switch Config — VLAN 1 Management IPs\n\n" +
                                   "Assign a management IP to each\n" +
                                   "switch's VLAN 1 interface so the\n" +
                                   "network can be remotely managed.\n\n" +
                                   "▶ Tap CONFIGURE\n" +
                                   "  CLI Steps per switch:\n" +
                                   "  config t\n" +
                                   "  interface vlan 1\n" +
                                   "  ip address <IP> 255.255.255.0\n" +
                                   "  Tap SAVE\n\n" +
                                   "  Main SW:    192.168.1.1\n" +
                                   "  Admin SW:   192.168.1.2\n" +
                                   "  Lab SW:     192.168.1.3\n" +
                                   "  Library SW: 192.168.1.4",

            TaskType.ConfigureIPs =>
                                   "📋 WORK ORDER #L5-21\n" +
                                   "PC Config — Assign Station IPs\n\n" +
                                   "Assign static IPs and gateway\n" +
                                   "to each workstation.\n\n" +
                                   "▶ Tap CONFIGURE\n" +
                                   "  PC-01: 192.168.1.10  GW: 192.168.1.1\n" +
                                   "  PC-02: 192.168.1.11  GW: 192.168.1.1\n" +
                                   "  PC-03: 192.168.1.20  GW: 192.168.1.1\n" +
                                   "  PC-04: 192.168.1.21  GW: 192.168.1.1\n" +
                                   "  PC-05: 192.168.1.30  GW: 192.168.1.1\n" +
                                   "  PC-06: 192.168.1.31  GW: 192.168.1.1\n" +
                                   "  Tap SAVE after each.",

            TaskType.TestConnectivity =>
                                   "📋 WORK ORDER #L5-22\n" +
                                   "Sign-Off Test — Tree Connectivity\n\n" +
                                   "Verify all devices can communicate\n" +
                                   "through the tree topology.\n\n" +
                                   "▶ Tap PING\n" +
                                   "  PC-01 → PC-03 (192.168.1.20)\n" +
                                   "  PC-01 → PC-05 (192.168.1.30)\n" +
                                   "  PC-01 → PC-06 (192.168.1.31)\n" +
                                   "  All traffic routes via Main Switch.",
            
            _ => "✓ LEVEL 5 COMPLETE\n\n" +
                 "Successfully built and tested a\nTree Topology network!"
        };

        taskText.text = instruction;
        taskText.color = originalTaskTextColor;
        originalTaskInstruction = instruction;
        UpdateChecklistUI();
    }

    private string GetConfigurationInstruction()
    {
        if (pcConfigurationPanel == null)
            return "Click Configure button\nSet IP addresses for all PCs";

        int deviceIndex = pcConfigurationPanel.GetCurrentDeviceIndex();
        
        string[] pcLabels = new string[] 
        { 
            "PC 1", "PC 2", "PC 3", "PC 4", "PC 5", "PC 6"
        };
        
        string[] ipAddresses = new string[] 
        { 
            "192.168.1.1", "192.168.1.2", "192.168.1.3",
            "192.168.1.4", "192.168.1.5", "192.168.1.6"
        };
        
        int configuredCount = 0;
        for (int i = 0; i < 6; i++)
        {
            if (pcConfigurationPanel.IsDeviceConfigured(i))
                configuredCount++;
        }

        string pcLabel = (deviceIndex < pcLabels.Length) ? pcLabels[deviceIndex] : "PC";
        string ipAddress = (deviceIndex < ipAddresses.Length) ? ipAddresses[deviceIndex] : "192.168.1.x";

        return $"Click Configure button\n\nSet {pcLabel} IP Address to:\n{ipAddress}\n\nProgress: {configuredCount}/6 PCs";
    }

    private void UpdateChecklistUI()
    {
        if (checklistText == null)
            return;

        string[] taskNames = new string[]
        {
            "Place Main Switch",
            "Place Administration Switch",
            "Place Laboratory Switch",
            "Place Library Switch",
            "Place PC 1",
            "Place PC 2",
            "Place PC 3",
            "Place PC 4",
            "Place PC 5",
            "Place PC 6",
            "Connect Main → Admin",
            "Connect Main → Lab",
            "Connect Main → Library",
            "Connect PC 1",
            "Connect PC 2",
            "Connect PC 3",
            "Connect PC 4",
            "Connect PC 5",
            "Connect PC 6",
            "Configure Switches (VLAN 1)",
            "Configure PC IPs",
            "Test Connectivity"
        };

        string checklist = "";
        for (int i = 0; i < taskNames.Length; i++)
        {
            bool isDone = (i < completedTasks.Length) && completedTasks[i];
            
            if (isDone)
            {
                checklist += $"<color=green>[{CHECKED}] {STRIKETHROUGH}{taskNames[i]}{END_STRIKETHROUGH}</color>\n";
            }
            else
            {
                checklist += $"[{UNCHECKED}] {taskNames[i]}\n";
            }
        }

        checklistText.text = checklist.TrimEnd();
        AutoScrollChecklist();
    }

    private void AutoScrollChecklist()
    {
        if (checklistScrollRect == null)
            return;

        // Disable elastic scrolling to prevent bounce-back
        checklistScrollRect.elasticity = 0f;
        
        StartCoroutine(SmoothScrollToCurrentTask());
    }

    private System.Collections.IEnumerator SmoothScrollToCurrentTask()
    {
        yield return new WaitForEndOfFrame();
        
        // Calculate scroll position based on current task with centered viewport
        int currentTaskLine = (int)currentTask - 1;
        float progress = (float)currentTaskLine / 21f; // 22 tasks = 21f
        float halfViewport = (302f / 800f) * 0.5f;
        float targetScrollPosition = Mathf.Max(0f, progress - halfViewport);
        targetScrollPosition = Mathf.Clamp01(targetScrollPosition);
        
        float scrollTime = 0.3f;
        float elapsedTime = 0f;
        float startPosition = checklistScrollRect.verticalNormalizedPosition;
        float endPosition = 1f - targetScrollPosition; // Invert for proper scrolling
        
        while (elapsedTime < scrollTime)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / scrollTime;
            // Use smooth step for comfortable scrolling
            t = Mathf.SmoothStep(0f, 1f, t);
            checklistScrollRect.verticalNormalizedPosition = Mathf.Lerp(startPosition, endPosition, t);
            yield return null;
        }
        
        // Ensure final position is exact
        checklistScrollRect.verticalNormalizedPosition = endPosition;
    }

    private void UpdateProgressUI()
    {
        if (progressText == null)
            return;

        int tasksCompleted = 0;
        for (int i = 0; i < completedTasks.Length; i++)
        {
            if (completedTasks[i])
                tasksCompleted++;
        }

        int percentage = (tasksCompleted * 100) / completedTasks.Length;
        progressText.text = $"{percentage}%";
    }

    private void UpdatePortVisibility()
    {
        HideAllPorts();

        // Show configure button for switch config, PC config, and test tasks
        if (configureButton != null)
        {
            bool showConfigureButton = (currentTask == TaskType.ConfigureSwitches ||
                                        currentTask == TaskType.ConfigureIPs ||
                                        currentTask == TaskType.TestConnectivity);
            configureButton.gameObject.SetActive(showConfigureButton);
        }

        // Show ping button only during TestConnectivity
        if (pingButton != null)
        {
            bool showPingButton = currentTask == TaskType.TestConnectivity;
            pingButton.gameObject.SetActive(showPingButton);
        }

        // Show evaluation button after all tasks complete
        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask > TaskType.TestConnectivity;
            evaluationButton.gameObject.SetActive(allTasksCompleted);
        }

        // Show only the ports needed for current cable connection task
        switch (currentTask)
        {
            // Switch-to-Switch connections (Main switch uses LanPort1 for outgoing)
            case TaskType.ConnectMainToAdmin:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectMainToAdmin");
                ShowPort(mainSwitch, "LanPort1");      // Main switch output
                ShowPort(adminSwitch, "LanPort1");     // Admin switch input
                break;

            case TaskType.ConnectMainToLab:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectMainToLab");
                ShowPort(mainSwitch, "LanPort2");      // Main switch output
                ShowPort(labSwitch, "LanPort1");       // Lab switch input
                break;

            case TaskType.ConnectMainToLibrary:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectMainToLibrary");
                ShowPort(mainSwitch, "LanPort3");      // Main switch output
                ShowPort(librarySwitch, "LanPort1");   // Library switch input
                break;

            // PC-to-Admin Switch connections (Admin switch LanPort2 and LanPort3)
            case TaskType.ConnectPC1:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC1");
                ShowPort(pc1Device, "PC_Port_In1");
                ShowPort(adminSwitch, "LanPort2");
                break;

            case TaskType.ConnectPC2:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC2");
                ShowPort(pc2Device, "PC_Port_In1");
                ShowPort(adminSwitch, "LanPort3");
                break;

            // PC-to-Lab Switch connections (Lab switch LanPort2 and LanPort3)
            case TaskType.ConnectPC3:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC3");
                ShowPort(pc3Device, "PC_Port_In1");
                ShowPort(labSwitch, "LanPort2");
                break;

            case TaskType.ConnectPC4:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC4");
                ShowPort(pc4Device, "PC_Port_In1");
                ShowPort(labSwitch, "LanPort3");
                break;

            // PC-to-Library Switch connections (Library switch LanPort2 and LanPort3)
            case TaskType.ConnectPC5:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC5");
                ShowPort(pc5Device, "PC_Port_In1");
                ShowPort(librarySwitch, "LanPort2");
                break;

            case TaskType.ConnectPC6:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC6");
                ShowPort(pc6Device, "PC_Port_In1");
                ShowPort(librarySwitch, "LanPort3");
                break;

            default:
                Debug.Log($"🔄 UpdatePortVisibility - Task: {currentTask} (no ports shown)");
                break;
        }
    }

    /// <summary>
    /// Show a specific port by name on a device (with emphasis)
    /// </summary>
    private void ShowPort(GameObject device, string portName)
    {
        if (device == null)
        {
            Debug.LogWarning($"⚠️ ShowPort: Device is null for port {portName}");
            return;
        }

        Port[] ports = device.GetComponentsInChildren<Port>();
        Debug.Log($"🔍 ShowPort: Looking for '{portName.Trim()}' in device '{device.name}' - found {ports.Length} ports total");
        
        bool found = false;
        foreach (Port port in ports)
        {
            string portNameTrimmed = port.GetPortName().Trim();
            Debug.Log($"  - Checking port: '{portNameTrimmed}' (looking for '{portName.Trim()}')");
            
            // Case-insensitive comparison
            if (portNameTrimmed.Equals(portName.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                port.SetPortVisible(true);
                port.SetPortEmphasized(true); // Make port glow/highlighted with yellow circle
                Debug.Log($"✅ Showing & emphasizing port: {portName}");
                found = true;
            }
        }
        
        if (!found)
        {
            Debug.LogWarning($"❌ Port '{portName.Trim()}' not found in device '{device.name}'");
            // Debug: List all available ports
            Debug.Log($"   Available ports on {device.name}:");
            foreach (Port port in ports)
            {
                Debug.Log($"     - '{port.GetPortName()}'");
            }
        }
    }

    private void HideAllPorts()
    {
        HideDevicePorts(mainSwitch);
        HideDevicePorts(adminSwitch);
        HideDevicePorts(labSwitch);
        HideDevicePorts(librarySwitch);
        HideDevicePorts(pc1Device);
        HideDevicePorts(pc2Device);
        HideDevicePorts(pc3Device);
        HideDevicePorts(pc4Device);
        HideDevicePorts(pc5Device);
        HideDevicePorts(pc6Device);
    }

    private void HideDevicePorts(GameObject device)
    {
        if (device == null)
            return;

        Port[] ports = device.GetComponentsInChildren<Port>();
        foreach (Port port in ports)
        {
            port.SetPortVisible(false);
        }
    }

    public void CompleteCurrentTask()
    {
        int taskIndex = (int)currentTask - 1;
        if (taskIndex >= 0 && taskIndex < completedTasks.Length)
        {
            completedTasks[taskIndex] = true;
            Debug.Log($"Task {(int)currentTask} marked as complete");
            
            // Save task completion to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.MarkTaskCompleted(taskIndex);
                Debug.Log($"✓ SessionManager: Task {taskIndex} marked as completed");
            }
            
            AdvanceTask();
        }
    }

    public void AdvanceTask()
    {
        if ((int)currentTask < 23)
        {
            currentTask = (TaskType)((int)currentTask + 1);
            Debug.Log($"Advanced to Task {(int)currentTask}");
            UpdateTaskUI();
            UpdateProgressUI();
            UpdatePortVisibility();
            
            // Save current task to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.SetCurrentTask((int)currentTask);
                
                // Calculate and save progress percentage
                int tasksCompleted = 0;
                for (int i = 0; i < completedTasks.Length; i++)
                {
                    if (completedTasks[i])
                        tasksCompleted++;
                }
                float progressPercentage = (tasksCompleted * 100f) / completedTasks.Length;
                SessionManager.Instance.SetProgressPercentage(progressPercentage);
                
                Debug.Log($"✓ SessionManager: Saved Task {(int)currentTask}, Progress: {progressPercentage}%");
            }
        }
    }

    public TaskType GetCurrentTask() => currentTask;
    public GameObject GetMainSwitchDevice() => mainSwitch;
    public GameObject GetAdminSwitchDevice() => adminSwitch;
    public GameObject GetLabSwitchDevice() => labSwitch;
    public GameObject GetLibrarySwitchDevice() => librarySwitch;
    public GameObject GetPC1Device() => pc1Device;
    public GameObject GetPC2Device() => pc2Device;
    public GameObject GetPC3Device() => pc3Device;
    public GameObject GetPC4Device() => pc4Device;
    public GameObject GetPC5Device() => pc5Device;
    public GameObject GetPC6Device() => pc6Device;

    public bool AreAllDevicesConfigured()
    {
        return currentTask >= TaskType.TestConnectivity;
    }

    public void ShowValidationError(string errorMessage)
    {
        if (taskText == null)
            return;

        taskText.text = errorMessage;
        taskText.color = Color.red;
        errorDisplayEndTime = Time.time + 3f;

        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError(errorMessage);
        }
    }

    public void ShowValidationSuccess(string successMessage)
    {
        if (taskText == null)
            return;

        taskText.text = successMessage;
        taskText.color = Color.green;
        errorDisplayEndTime = Time.time + 3f;
    }
}
