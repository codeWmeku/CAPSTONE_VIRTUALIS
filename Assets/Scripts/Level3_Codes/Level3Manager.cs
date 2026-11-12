using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Level 3: Advanced Network Configuration
/// Tasks: Place Router, Place PC1, Place PC2, Place Switch, Connect cables, Ping test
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
        ConfigureSwitch = 10,  // Configure switch management VLAN 1 IP
        ConfigureIPs = 11,     // Configure PC IPs sequentially
        PingTest = 12,
        Complete = 13  // Level complete - evaluation button shows
    }

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    [SerializeField] private ScrollRect checklistScrollRect;
    
    [SerializeField] private Button switchButton;
    [SerializeField] private Button pcButton;  // Single PC button for all 4 PCs
    [SerializeField] private Button stCableButton;
    [SerializeField] private Button coCableButton;
    [SerializeField] private Button pingButton;           // Button to test ping
    [SerializeField] private Button switchConfigButton;   // Button to open Switch Configuration panel
    [SerializeField] private Button pcConfigButton;       // Button to open PC Configuration panel
    [SerializeField] private Button undoButton;           // Button to undo the last completed task
    [SerializeField] private Button evaluationButton;     // Button to redirect to Evaluation
    [SerializeField] private CableAnimationToggle cableAnimationToggle;
    [SerializeField] private Button backButton;           // Button to return to Level Selection
    
    [SerializeField] private GameObject levelCanvas;      // The Level 3 gameplay canvas to activate
    
    [SerializeField] private GameObject switchPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel3 pcConfigurationPanel;  // Reference to PC Configuration UI
    [SerializeField] private SwitchConfigurationLevel3 switchConfigurationPanel;  // Reference to Switch Configuration UI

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
    private bool[] completedTasks = new bool[12];  // 12 tasks total (PlaceSwitch through PingTest)
    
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

    // Undo system
    private float lastUndoTime = 0f;
    private bool isUndoInProgress = false;

    // Collision checker for device overlap detection
    private CollisionChecker collisionChecker;

    private RotationSliderController rotationController;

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

        collisionChecker = FindAnyObjectByType<CollisionChecker>();
        if (collisionChecker == null)
        {
            Debug.LogWarning("CollisionChecker not found in scene!");
        }

        rotationController = GetComponent<RotationSliderController>();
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

        // CRITICAL: Ensure configuration panels are found and validated
        // Note: Panels should start INACTIVE in the Unity scene to avoid premature OnEnable calls
        if (switchConfigurationPanel != null)
        {
            Debug.Log($"✓ Switch configuration panel found, initial state: {switchConfigurationPanel.gameObject.activeSelf}");
            // Only close if it's somehow active (shouldn't be if scene is set up correctly)
            if (switchConfigurationPanel.gameObject.activeSelf)
            {
                Debug.LogWarning("⚠️ Switch panel was active in scene - closing it");
                switchConfigurationPanel.gameObject.SetActive(false);
            }
        }
        else
        {
            Debug.LogWarning("⚠️ switchConfigurationPanel is NULL - searching for it in scene...");
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
            if (switchConfigurationPanel != null)
            {
                Debug.Log("✓ Found SwitchConfigurationLevel3 via FindAnyObjectByType");
                if (switchConfigurationPanel.gameObject.activeSelf)
                {
                    switchConfigurationPanel.gameObject.SetActive(false);
                }
            }
            else
            {
                Debug.LogError("❌ SwitchConfigurationLevel3 NOT FOUND in scene! Panel will not work.");
            }
        }
        
        if (pcConfigurationPanel != null)
        {
            Debug.Log($"✓ PC configuration panel found, initial state: {pcConfigurationPanel.gameObject.activeSelf}");
            // Only close if it's somehow active (shouldn't be if scene is set up correctly)
            if (pcConfigurationPanel.gameObject.activeSelf)
            {
                Debug.LogWarning("⚠️ PC panel was active in scene - closing it");
                pcConfigurationPanel.gameObject.SetActive(false);
            }
        }
        else
        {
            Debug.LogWarning("⚠️ pcConfigurationPanel is NULL - searching for it in scene...");
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel3>();
            if (pcConfigurationPanel != null)
            {
                Debug.Log("✓ Found PCConfigurationLevel3 via FindAnyObjectByType");
                if (pcConfigurationPanel.gameObject.activeSelf)
                {
                    pcConfigurationPanel.gameObject.SetActive(false);
                }
            }
            else
            {
                Debug.LogError("❌ PCConfigurationLevel3 NOT FOUND in scene! Panel will not work.");
            }
        }

        // Attach button listeners
        if (switchButton != null)
        {
            switchButton.onClick.RemoveListener(OnSwitchButtonClicked);
            switchButton.onClick.AddListener(OnSwitchButtonClicked);
        }
        
        if (pcButton != null)
        {
            pcButton.onClick.RemoveListener(OnPCButtonClicked);
            pcButton.onClick.AddListener(OnPCButtonClicked);
        }

        if (stCableButton != null)
        {
            stCableButton.onClick.RemoveListener(OnSTCableButtonClicked);
            stCableButton.onClick.AddListener(OnSTCableButtonClicked);
        }

        if (coCableButton != null)
        {
            coCableButton.onClick.RemoveListener(OnCOCableButtonClicked);
            coCableButton.onClick.AddListener(OnCOCableButtonClicked);
        }

        if (evaluationButton != null)
        {
            evaluationButton.onClick.RemoveListener(OnEvaluationButtonClicked);
            evaluationButton.onClick.AddListener(OnEvaluationButtonClicked);
        }

        if (switchConfigButton != null)
        {
            switchConfigButton.onClick.RemoveListener(OnSwitchConfigButtonClicked);
            switchConfigButton.onClick.AddListener(OnSwitchConfigButtonClicked);
            Debug.Log("✓ Switch Config button listener added");
        }
        else
        {
            Debug.LogError("❌ switchConfigButton is NULL - not assigned in Unity Inspector!");
        }

        if (pcConfigButton != null)
        {
            pcConfigButton.onClick.RemoveListener(OnPCConfigButtonClicked);
            pcConfigButton.onClick.AddListener(OnPCConfigButtonClicked);
            Debug.Log("✓ PC Config button listener added");
        }
        else
        {
            Debug.LogError("❌ pcConfigButton is NULL - not assigned in Unity Inspector!");
        }

        if (undoButton != null)
        {
            undoButton.onClick.RemoveListener(OnUndoButtonClicked);
            undoButton.onClick.AddListener(OnUndoButtonClicked);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(OnBackButtonClicked);
            backButton.onClick.AddListener(OnBackButtonClicked);
        }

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
    /// Switch Config button clicked - open Switch Configuration panel
    /// </summary>
    private void OnSwitchConfigButtonClicked()
    {
        Debug.Log("🔧 Switch Config button clicked");
        Debug.Log($"🔍 Current task: {(int)currentTask} ({currentTask}), Required: {(int)TaskType.ConfigureSwitch} (ConfigureSwitch)");
        
        // Check if we're at least on Task 10 (ConfigureSwitch)
        if ((int)currentTask < (int)TaskType.ConfigureSwitch)
        {
            int tasksRemaining = (int)TaskType.ConfigureSwitch - (int)currentTask;
            string currentTaskName = currentTask.ToString();
            string errorMessage = $"❌ NOT AVAILABLE\n\nYou are at Task {(int)currentTask}: {currentTaskName}\n\n" +
                                 $"Complete {tasksRemaining} more task{(tasksRemaining > 1 ? "s" : "")} to unlock\n" +
                                 $"Switch Configuration (Task 10)";
            ShowValidationError(errorMessage);
            Debug.LogWarning($"⚠️ Switch config rejected - current task {(int)currentTask} < required task {(int)TaskType.ConfigureSwitch}");
            return;
        }
        
        Debug.Log("✓ Task validation passed, attempting to open Switch Configuration panel");
        
        // Find and open switch configuration panel
        if (switchConfigurationPanel == null)
        {
            Debug.Log("🔍 switchConfigurationPanel is null, searching for it...");
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
        }
        
        if (switchConfigurationPanel != null)
        {
            Debug.Log($"✓ Found SwitchConfigurationLevel3, current state: active={switchConfigurationPanel.gameObject.activeSelf}");
            switchConfigurationPanel.gameObject.SetActive(true);
            Debug.Log($"✓ SetActive(true) called, new state: active={switchConfigurationPanel.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("❌ SwitchConfigurationLevel3 panel not found in scene!");
        }
    }

    /// <summary>
    /// PC Config button clicked - open PC Configuration panel
    /// </summary>
    private void OnPCConfigButtonClicked()
    {
        Debug.Log("🔧 PC Config button clicked");
        Debug.Log($"🔍 Current task: {(int)currentTask} ({currentTask}), Required: {(int)TaskType.ConfigureIPs} (ConfigureIPs)");
        
        // Check if we're at least on Task 11 (ConfigureIPs)
        if ((int)currentTask < (int)TaskType.ConfigureIPs)
        {
            int tasksRemaining = (int)TaskType.ConfigureIPs - (int)currentTask;
            string currentTaskName = currentTask.ToString();
            string errorMessage = $"❌ NOT AVAILABLE\n\nYou are at Task {(int)currentTask}: {currentTaskName}\n\n" +
                                 $"Complete {tasksRemaining} more task{(tasksRemaining > 1 ? "s" : "")} to unlock\n" +
                                 $"PC Configuration (Task 11)";
            ShowValidationError(errorMessage);
            Debug.LogWarning($"⚠️ PC config rejected - current task {(int)currentTask} < required task {(int)TaskType.ConfigureIPs}");
            return;
        }
        
        Debug.Log("✓ Task validation passed, attempting to open PC Configuration panel");
        
        // Find and open PC configuration panel
        if (pcConfigurationPanel == null)
        {
            Debug.Log("🔍 pcConfigurationPanel is null, searching for it...");
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel3>();
        }
        
        if (pcConfigurationPanel != null)
        {
            Debug.Log($"✓ Found PCConfigurationLevel3, current state: active={pcConfigurationPanel.gameObject.activeSelf}");
            pcConfigurationPanel.OpenConfigurationForPC(1); // Start with PC1
            Debug.Log($"✓ OpenConfigurationForPC(1) called, new state: active={pcConfigurationPanel.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("❌ PCConfigurationLevel3 panel not found in scene!");
        }
    }

    /// <summary>
    /// Undo button clicked - undo the last completed task
    /// </summary>
    private void OnUndoButtonClicked()
    {
        // Debounce: prevent undo calls within 0.5 seconds of each other
        if (Time.time - lastUndoTime < 0.5f)
        {
            Debug.Log("⚠️ Undo debounced - wait before trying again");
            return;
        }
        
        Debug.Log("↶ Undo button clicked");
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

        // Find the last completed task
        int taskIndexToUndo = -1;
        for (int i = (int)currentTask - 1; i >= 0; i--)
        {
            if (completedTasks[i])
            {
                taskIndexToUndo = i;
                break;
            }
        }
        
        Debug.Log($"↶ Undo requested - currentTask: {currentTask}, last completed task: {taskIndexToUndo}");

        // Can't undo if no task was completed
        if (taskIndexToUndo < 0)
        {
            ShowValidationError("❌ UNDO ERROR\nNo completed task to undo");
            Debug.Log("⚠️ Cannot undo - no completed tasks found");
            isUndoInProgress = false;
            return;
        }

        TaskType taskToUndo = (TaskType)(taskIndexToUndo + 1);  // TaskType starts at 1, not 0
        Debug.Log($"↶ Undoing Task {(int)taskToUndo}");

        // Mark the task as incomplete
        completedTasks[taskIndexToUndo] = false;

        // Destroy ONLY the specific device or connection for this task
        if (taskToUndo == TaskType.PlaceSwitch)
        {
            if (switchDevice != null)
            {
                if (collisionChecker != null)
                    collisionChecker.UnregisterDevice(switchDevice);
                Destroy(switchDevice);
                switchDevice = null;
                Debug.Log("✓ Switch removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC1)
        {
            if (pc1Device != null)
            {
                if (collisionChecker != null)
                    collisionChecker.UnregisterDevice(pc1Device);
                Destroy(pc1Device);
                pc1Device = null;
                Debug.Log("✓ PC1 removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC2)
        {
            if (pc2Device != null)
            {
                if (collisionChecker != null)
                    collisionChecker.UnregisterDevice(pc2Device);
                Destroy(pc2Device);
                pc2Device = null;
                Debug.Log("✓ PC2 removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC3)
        {
            if (pc3Device != null)
            {
                if (collisionChecker != null)
                    collisionChecker.UnregisterDevice(pc3Device);
                Destroy(pc3Device);
                pc3Device = null;
                Debug.Log("✓ PC3 removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC4)
        {
            if (pc4Device != null)
            {
                if (collisionChecker != null)
                    collisionChecker.UnregisterDevice(pc4Device);
                Destroy(pc4Device);
                pc4Device = null;
                Debug.Log("✓ PC4 removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC1)
        {
            if (cableManager != null && pc1Device != null && switchDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc1Device, switchDevice);
                Debug.Log("✓ PC1 → Switch cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC2)
        {
            if (cableManager != null && pc2Device != null && switchDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc2Device, switchDevice);
                Debug.Log("✓ PC2 → Switch cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC3)
        {
            if (cableManager != null && pc3Device != null && switchDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc3Device, switchDevice);
                Debug.Log("✓ PC3 → Switch cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC4)
        {
            if (cableManager != null && pc4Device != null && switchDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc4Device, switchDevice);
                Debug.Log("✓ PC4 → Switch cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConfigureSwitch)
        {
            // Reset switch configuration completely
            if (switchConfigurationPanel != null)
            {
                switchConfigurationPanel.ResetForRetry();
                Debug.Log("✓ SwitchConfigurationLevel3: All fields cleared for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ SwitchConfigurationLevel3 not found for undo");
            }
            
            Debug.Log("✓ Switch configuration task undone - ready to reconfigure");
        }
        else if (taskToUndo == TaskType.ConfigureIPs)
        {
            // Reset PC configuration completely
            if (pcConfigurationPanel != null)
            {
                pcConfigurationPanel.ResetConfiguration();
                Debug.Log("✓ PCConfigurationLevel3: All fields cleared for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ PCConfigurationLevel3 not found for undo");
            }
            
            Debug.Log("✓ PC configuration task undone - ready to reconfigure");
        }
        else if (taskToUndo == TaskType.PingTest)
        {
            Debug.Log("↶ Resetting ping test - cables back to blue");
            PingTest pingTest = FindAnyObjectByType<PingTest>();
            if (pingTest != null)
            {
                pingTest.ResetCableColorsToBlue();
                pingTest.ClearPingTestUI();
                Debug.Log("✓ Ping test UI cleared");
            }
            Debug.Log("✓ Ping test reset");
        }

        // Go back to the task we just undid so user can redo it
        currentTask = taskToUndo;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;

        // Update UI to reflect undo state
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();

        // Save state to SessionManager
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
            
            Debug.Log($"✓ SessionManager: Task {(int)currentTask}, Progress: {progressPercentage}%");
        }

        Debug.Log("═══════════════════════════════════════════════════");
        Debug.Log($"✅ UNDO COMPLETE - Task {(int)taskToUndo} undone, ready to redo");
        Debug.Log("═══════════════════════════════════════════════════");
        
        // Deduct 1 point for using undo
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError("↶ Undo used");
            Debug.Log("📊 Score: -1 point for undo");
        }
        
        isUndoInProgress = false;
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
        completedTasks = new bool[12];  // 12 tasks total
        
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
        
        // Reset label counters for the next level
        PrefabLabelManager.GetOrCreate().ResetLevel();

        // Deselect any device being rotated
        if (rotationController != null)
            rotationController.ForceDeselect();
        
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

        // NEW: Reset switch configuration panel
        if (switchConfigurationPanel == null)
        {
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>(FindObjectsInactive.Include);
        }
        
        if (switchConfigurationPanel != null)
        {
            switchConfigurationPanel.ResetForRetry();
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
        if (cableAnimationToggle != null) cableAnimationToggle.Hide();
        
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
            switchDevice = PlacementUtils.InstantiateOnSurface(switchPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(switchDevice, "Switch", 1);
            if (switchDevice.GetComponent<RotationIndicator>() == null)
                switchDevice.AddComponent<RotationIndicator>();
            // Ports are now created manually in the prefab (LanPort1, LanPort2, LanPort3, LanPort4)
            Debug.Log("✓ Switch placed successfully (ports already in prefab)");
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
            pc1Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc1Device, "PC", 1);
            if (pc1Device.GetComponent<RotationIndicator>() == null)
                pc1Device.AddComponent<RotationIndicator>();
            // Ports already exist in prefab - no need to add them
            Debug.Log("✓ PC1 placed successfully");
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
            pc2Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc2Device, "PC", 2);
            if (pc2Device.GetComponent<RotationIndicator>() == null)
                pc2Device.AddComponent<RotationIndicator>();
            // Ports already exist in prefab - no need to add them
            Debug.Log("✓ PC2 placed successfully");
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
            pc3Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc3Device, "PC", 3);
            if (pc3Device.GetComponent<RotationIndicator>() == null)
                pc3Device.AddComponent<RotationIndicator>();
            // Ports already exist in prefab - no need to add them
            Debug.Log("✓ PC3 placed successfully");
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
            pc4Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc4Device, "PC", 4);
            if (pc4Device.GetComponent<RotationIndicator>() == null)
                pc4Device.AddComponent<RotationIndicator>();
            // Ports already exist in prefab - no need to add them
            Debug.Log("✓ PC4 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    /// <summary>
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
    private void UpdateTaskUI()
    {
        string taskInstruction = currentTask switch
        {
            TaskType.PlaceSwitch =>
                "📋 WORK ORDER #L3-01\n" +
                "Meridian Academy — Computer Lab\n\n" +
                "The school lab gets four new\n" +
                "student PCs this term. Before\n" +
                "any PC goes on a desk, rack the\n" +
                "switch that ties them together.\n\n" +
                "▶ Tap SWITCH, then tap the floor\n" +
                "  to position the switch.",

            TaskType.PlacePC1 =>
                "📋 WORK ORDER #L3-02\n" +
                "Meridian Academy — Station 1\n\n" +
                "Switch is up. Roll out the first\n" +
                "student workstation — Station 1\n" +
                "in the front-left corner.\n" +
                "It will get IP 192.168.1.2.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 1.",

            TaskType.PlacePC2 =>
                "📋 WORK ORDER #L3-03\n" +
                "Meridian Academy — Station 2\n\n" +
                "Station 1 is placed. Now set up\n" +
                "Station 2 across the aisle.\n" +
                "It will get IP 192.168.1.3.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 2.",

            TaskType.PlacePC3 =>
                "📋 WORK ORDER #L3-04\n" +
                "Meridian Academy — Station 3\n\n" +
                "Halfway done with placements.\n" +
                "Station 3 goes at the back-left.\n" +
                "It will get IP 192.168.1.4.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 3.",

            TaskType.PlacePC4 =>
                "📋 WORK ORDER #L3-05\n" +
                "Meridian Academy — Station 4\n\n" +
                "Last workstation! Station 4 at\n" +
                "the back-right completes the lab\n" +
                "layout. It gets IP 192.168.1.5.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 4.",

            TaskType.ConnectPC1 =>
                "📋 WORK ORDER #L3-06\n" +
                "Cabling: PC 1 → Switch Port 1\n\n" +
                "All four stations are placed.\n" +
                "Start cabling from Station 1.\n" +
                "PC-to-switch is always\n" +
                "Straight-Through cable.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from Switch port\n" +
                "  to PC1 NIC.",

            TaskType.ConnectPC2 =>
                "📋 WORK ORDER #L3-07\n" +
                "Cabling: PC 2 → Switch Port 2\n\n" +
                "Station 1 is wired. Move to\n" +
                "Station 2. Each PC gets its\n" +
                "own dedicated switch port.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from Switch port\n" +
                "  to PC2 NIC.",

            TaskType.ConnectPC3 =>
                "📋 WORK ORDER #L3-08\n" +
                "Cabling: PC 3 → Switch Port 3\n\n" +
                "Good progress. Cable Station 3\n" +
                "at the back of the lab now.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from Switch port\n" +
                "  to PC3 NIC.",

            TaskType.ConnectPC4 =>
                "📋 WORK ORDER #L3-09\n" +
                "Cabling: PC 4 → Switch Port 4\n\n" +
                "Last cable run — Station 4.\n" +
                "Once this is done all four\n" +
                "stations have physical links.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from Switch port\n" +
                "  to PC4 NIC.",

            TaskType.ConfigureSwitch =>
                "📋 WORK ORDER #L3-10\n" +
                "Switch Config — Management IP\n\n" +
                "All cables are in. Log in to\n" +
                "the switch and assign a\n" +
                "management IP on VLAN 1.\n" +
                "This will serve as the gateway\n" +
                "for every PC in the lab.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  Interface: VLAN 1\n" +
                "  IP: 192.168.1.1 / 255.255.255.0\n" +
                "  Tap SAVE.",

            TaskType.ConfigureIPs =>
                "📋 WORK ORDER #L3-11\n" +
                "PC Config — Assign Station IPs\n\n" +
                "Switch management is live.\n" +
                "Now assign static IPs to each\n" +
                "student station one by one.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  PC1: 192.168.1.2\n" +
                "  PC2: 192.168.1.3\n" +
                "  PC3: 192.168.1.4\n" +
                "  PC4: 192.168.1.5\n" +
                "  Gateway: 192.168.1.1\n" +
                "  Tap SAVE after each.",

            TaskType.PingTest =>
                "📋 WORK ORDER #L3-12\n" +
                "Sign-Off Test — Lab Connectivity\n\n" +
                "The teacher wants to see all\n" +
                "stations communicate before\n" +
                "the first class tomorrow.\n" +
                "Run a cross-lab ping test.\n\n" +
                "▶ Tap PING\n" +
                "  PC1 → PC3 and PC2 → PC4\n" +
                "  Cables turn green = pass.",

            TaskType.Complete =>
                "✅ TICKET CLOSED — Level 3 Done!\n\n" +
                "Meridian Academy computer lab\n" +
                "is fully wired and ready for\n" +
                "the first day of class.\n\n" +
                "What you just built:\n" +
                "  Star topology — 4 PCs, 1 switch\n" +
                "  Subnet: 192.168.1.0/24\n" +
                "  Gateway (VLAN 1): 192.168.1.1\n\n" +
                "▶ Tap EVALUATION to finish.",

            _ => "Unknown Task"
        };

        Debug.Log($"[LEVEL 3 - Task {(int)currentTask}] {taskInstruction}");

        originalTaskInstruction = taskInstruction;
        if (taskText != null)
        {
            taskText.text = taskInstruction;
            taskText.color = originalTaskTextColor;
        }

        UpdateChecklistUI();
    }

    /// <summary>
    /// Update progress percentage
    /// </summary>
    private void UpdateProgressUI()
    {
        // Total tasks: 12 (PlaceSwitch through PingTest)
        int totalTasks = 12;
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
            "Configure Switch",
            "Configure PCs",
            "Test Connection"
        };

        string checklist = "";
        for (int i = 0; i < taskNames.Length; i++)
        {
            bool isDone = (i < completedTasks.Length) && completedTasks[i];
            
            if (isDone)
            {
                // Green color for entire completed task with checkmark
                checklist += $"<color=green>{CHECKED} {STRIKETHROUGH}{taskNames[i]}{END_STRIKETHROUGH}</color>\n";
            }
            else
            {
                // White/default color for uncompleted tasks
                checklist += $"{UNCHECKED} {taskNames[i]}\n";
            }
        }

        checklistText.text = checklist.TrimEnd(); // Remove trailing newline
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
        yield return new WaitForEndOfFrame(); // Wait one frame for layout to update

        // Calculate scroll position based on current task with centered viewport
        int currentTaskLine = (int)currentTask - 1;
        float progress = (float)currentTaskLine / 11f; // 12 tasks = 11f
        float halfViewport = (302f / 800f) * 0.5f;
        float targetScrollPosition = Mathf.Max(0f, progress - halfViewport);
        targetScrollPosition = Mathf.Clamp01(targetScrollPosition);

        // Smooth scroll over 0.3 seconds
        float scrollTime = 0.3f;
        float elapsedTime = 0f;
        float startPosition = checklistScrollRect.verticalNormalizedPosition;
        float endPosition = 1f - targetScrollPosition; // Invert for vertical scrolling

        while (elapsedTime < scrollTime)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / scrollTime;
            t = Mathf.SmoothStep(0f, 1f, t); // Ease out animation
            checklistScrollRect.verticalNormalizedPosition = Mathf.Lerp(startPosition, endPosition, t);
            yield return null;
        }

        // Ensure final position is set precisely
        checklistScrollRect.verticalNormalizedPosition = endPosition;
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
            
            // Save task completion to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.MarkTaskCompleted(taskIndex);
                Debug.Log($"✓ SessionManager: Task {taskIndex} marked as completed");
            }
            
            AdvanceTask();
        }
    }

    /// <summary>
    /// Advance to the next task
    /// </summary>
    public void AdvanceTask()
    {
        // Move to next task (up to Task 13: Complete)
        if ((int)currentTask < 13)
        {
            currentTask = (TaskType)((int)currentTask + 1);
            Debug.Log($"▶ Advanced to Task {(int)currentTask}: {currentTask}");
        }

        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
        
        // Save current task and progress to SessionManager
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

        // AUTO-OPEN: Task 10 (ConfigureSwitch) - Open switch config panel automatically (like Level 2)
        if (currentTask == TaskType.ConfigureSwitch)
        {
            Debug.Log("📋 Task 10 reached - Auto-opening Switch Configuration panel");
            
            // Find and open switch configuration panel
            if (switchConfigurationPanel == null)
            {
                switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
            }
            
            if (switchConfigurationPanel != null)
            {
                switchConfigurationPanel.gameObject.SetActive(true);
                Debug.Log("🔧 Switch Configuration panel auto-opened for Task 10");
            }
            else
            {
                Debug.LogWarning("⚠️ SwitchConfigurationLevel3 panel not found in scene");
            }
        }

        // AUTO-OPEN: Task 11 (ConfigureIPs) - Open PC config panel automatically (like Level 2)
        if (currentTask == TaskType.ConfigureIPs)
        {
            Debug.Log("📋 Task 11 reached - Auto-opening PC Configuration panel");
            
            // Find and open PC configuration panel
            if (pcConfigurationPanel == null)
            {
                pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel3>();
            }
            
            if (pcConfigurationPanel != null)
            {
                // Start with PC1
                pcConfigurationPanel.OpenConfigurationForPC(1);
                Debug.Log("🖥️ PC Configuration panel auto-opened for Task 11 - starting with PC1");
            }
            else
            {
                Debug.LogWarning("⚠️ PCConfigurationLevel3 panel not found in scene");
            }
        }

        // If all tasks completed, show evaluation button
        if ((int)currentTask > (int)TaskType.PingTest)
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
    /// <summary>
    /// Check if all 4 PCs are configured
    /// </summary>
    public bool AreAllPCsConfigured()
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
        errorDisplayEndTime = Time.time + 1.5f; // Show for 1.5 seconds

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
        errorDisplayEndTime = Time.time + 1f; // Show for 1 second before auto-advancing
    }

    /// <summary>
    /// Mark switch as configured
    /// Called by SwitchConfigurationLevel3 after switch IP is configured
    /// </summary>
    public void SetSwitchConfigured(bool isConfigured)
    {
        Debug.Log($"📡 SetSwitchConfigured({isConfigured}) called");
        // Refresh gateway field visibility in PC configuration panel
        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.RefreshGatewayFieldVisibility();
            Debug.Log("✓ Gateway field visibility refreshed in PC configuration panel");
        }
    }

    /// <summary>
    /// Check if switch is configured
    /// </summary>
    public bool IsSwitchConfigured()
    {
        if (switchConfigurationPanel == null)
        {
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
        }
        
        bool result = switchConfigurationPanel != null && switchConfigurationPanel.IsSwitchConfigured();
        Debug.Log($"🔍 IsSwitchConfigured() returning: {result}");
        return result;
    }

    /// <summary>
    /// Get the configured gateway IP from switch configuration
    /// </summary>
    public string GetConfiguredGatewayIP()
    {
        if (switchConfigurationPanel == null)
        {
            switchConfigurationPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
        }
        
        string result = switchConfigurationPanel != null ? switchConfigurationPanel.GetConfiguredGatewayIP() : "";
        Debug.Log($"🔍 GetConfiguredGatewayIP() returning: '{result}'");
        return result;
    }

    /// <summary>
    /// Update port visibility for current task
    /// </summary>
    private void UpdatePortVisibility()
    {
        // Hide all ports first
        HideAllPorts();

        // Show ping button during Task 11 (PingTest) and keep it visible after success
        if (pingButton != null)
        {
            // Show button once PingTest task is reached, and keep it visible even after completion
            pingButton.gameObject.SetActive((int)currentTask >= (int)TaskType.PingTest);
        }

        // Show evaluation button ONLY after ALL tasks are truly completed
        if (evaluationButton != null)
        {
            bool allTasksCompleted = (int)currentTask > (int)TaskType.PingTest;
            evaluationButton.gameObject.SetActive(allTasksCompleted);
            if (cableAnimationToggle != null)
            {
                if (allTasksCompleted) cableAnimationToggle.Show();
                else                   cableAnimationToggle.Hide();
            }
        }

        // Show only the ports needed for current task
        switch (currentTask)
        {
            case TaskType.ConnectPC1:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC1");
                // Show ONLY LanPort1 on Switch + PC1_Port_In1
                ShowPort(switchDevice, "LanPort1", 0.12f);
                ShowPort(pc1Device, "PC_Port_In1");
                break;

            case TaskType.ConnectPC2:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC2");
                // Show ONLY LanPort2 on Switch + PC2_Port_In1
                ShowPort(switchDevice, "LanPort2", 0.12f);
                ShowPort(pc2Device, "PC_Port_In1");
                break;

            case TaskType.ConnectPC3:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC3");
                // Show ONLY LanPort3 on Switch + PC3_Port_In1
                ShowPort(switchDevice, "LanPort3", 0.12f);
                ShowPort(pc3Device, "PC_Port_In1");
                break;

            case TaskType.ConnectPC4:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC4");
                // Show ONLY LanPort4 on Switch + PC4_Port_In1
                ShowPort(switchDevice, "LanPort4", 0.12f);
                ShowPort(pc4Device, "PC_Port_In1");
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
        Debug.Log($"🔓 ShowAllPortsOnDevice: Found {ports.Length} ports on {deviceName}");
        
        foreach (Port port in ports)
        {
            port.SetPortVisible(true);
            port.SetPortEmphasized(true);  // ✅ Make ports glow/emphasized!
            Debug.Log($"  ⭐ Port emphasized: {port.GetPortName()}");
        }
    }

    /// <summary>
    /// Show a specific port by name on a device
    /// </summary>
    private void ShowPort(GameObject device, string portName, float scale = 0.06f)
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
            
            // Case-insensitive comparison for more reliable matching
            if (portNameTrimmed.Equals(portName.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                port.SetPortVisible(true);
                port.SetPortEmphasized(true);
                port.SetPortScale(scale);
                Debug.Log($"✅ Showing & emphasizing port: {portName} (scale: {scale})");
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
