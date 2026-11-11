using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Handles device placement from button clicks
/// Manages WiFi, Router, and PC placement with task flow
/// </summary>
public class Level1Manager : MonoBehaviour
{
    public enum TaskType
    {
        PlaceWiFi = 0,
        PlaceRouter = 1,
        PlacePC = 2,
        ConnectWiFiToRouter = 3,
        ConnectRouterToPC = 4,
        ConfigureRouter = 5,      // NEW: Configure router interface with IP 192.168.1.1
        ConfigurePC = 6,
        TestConnection = 7
    }

    public enum DeviceMode
    {
        None,
        PlacingWiFi,
        PlacingRouter,
        PlacingPC
    }

    [SerializeField] private Button wifiButton;
    [SerializeField] private Button routerButton;
    [SerializeField] private Button pcButton;
    [SerializeField] private Button stCableButton;        // Button to select ST_Cable for connections
    [SerializeField] private Button coCableButton;        // Button to select CO_Cable (Crossover) - will validate for Task 4/5
    [SerializeField] private Button configureButton;      // Button to open PC configuration
    [SerializeField] private Button evaluationButton;     // Button to redirect to Evaluation scene
    [SerializeField] private CableAnimationToggle cableAnimationToggle;
    [SerializeField] private Button backButton;           // Button to return to Task Selection scene
    [SerializeField] private Button undoButton;           // Button to undo the last completed task

    [SerializeField] private GameObject levelCanvas;      // The Level 1 gameplay canvas to activate

    [SerializeField] private GameObject wifiPrefab;
    [SerializeField] private GameObject routerPrefab;
    [SerializeField] private GameObject pcPrefab;

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private PCConfiguration pcConfigurationPanel;  // PC Configuration panel with gateway, subnet mask
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    [SerializeField] private ScrollRect checklistScrollRect;

    // Visual indicators for cable selection
    [SerializeField] private GameObject cableBgPanel;     // The Cable_Bg panel that contains buttons
    [SerializeField] private GameObject stCableIndicator;  // Child object witwh blue circle for ST_Cable
    [SerializeField] private GameObject coCableIndicator;  // Child object for CO_Cable

    [SerializeField] private Material stCableMaterial; // Blue material for ST_Cable
    [SerializeField] private Material coCableMaterial; // Gray material for CO_Cable

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private RotationSliderController rotationController;
    private DeviceMode currentMode = DeviceMode.None;
    private TaskType currentTask = TaskType.PlaceWiFi;

    // Placed devices
    private GameObject wifiDevice;
    private GameObject routerDevice;
    private GameObject pcDevice;

    // Track completed tasks
    private bool[] completedTasks = new bool[8];

    // Checklist symbols
    private const string UNCHECKED = "[ ]";
    private const string CHECKED = "[✓]";
    private const string STRIKETHROUGH = "<s>";
    private const string END_STRIKETHROUGH = "</s>";

    // Error display system
    private float errorDisplayEndTime = 0f;
    private string originalTaskInstruction = "";
    private Color originalTaskTextColor = new Color(0x59 / 255f, 0x16 / 255f, 0x8B / 255f, 1f); // #59168B

    // Connection check cooldown to reduce spam
    private float lastConnectionCheckTime = 0f;
    private const float CONNECTION_CHECK_INTERVAL = 0.5f; // Check every 0.5 seconds instead of every frame

    // Placement mode cooldown to prevent immediate placement on button click
    private float placementModeStartTime = 0f;
    private const float PLACEMENT_MODE_DELAY = 0.2f; // Wait 0.2 seconds before allowing placement
    private bool isPlacementModeActive = false; // Flag to prevent re-entering placement mode
    private bool isUndoInProgress = false;
    private float lastUndoTime = 0f; // Prevent any changes during undo

    // PC Configuration tracking
    private bool isPCConfigured = false;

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
            Debug.Log("✓ CollisionChecker added to Level1Manager");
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
            LevelScorer.Instance.StartLevel(1);
            Debug.Log("✓ Level 1 Scorer initialized (immediate) - levelActive = " + LevelScorer.Instance.IsLevelActive());
        }
        else
        {
            Debug.LogError("❌ LevelScorer.Instance is STILL NULL! This is a critical error!");
        }

        // DEFERRED: Initialize AR only when this level's canvas is shown (OnEnable)
        // This prevents freeze on Poco F7 by not initializing heavy AR systems during loading screen
        // See OnEnable() for actual AR initialization
        Debug.Log("⏳ Level 1 Start() complete - AR initialization deferred to OnEnable()");
    }

    private void OnEnable()
    {
        // Trigger AR initialization via DeferredARLoader when level becomes visible
        // This happens AFTER the loading screen completes
        if (!arInitialized)
        {
            Debug.Log("📱 Level 1 enabled - triggering deferred AR initialization");
            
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
        Debug.Log("✓ Level 1 AR initialization complete, starting level");
        InitializeLevel();
    }

    private void InitializeLevel()
    {
        // Reset level state in case of retry
        ResetLevelState();

        // NOTE: LevelScorer.StartLevel() is already called in Start()
        // No need to call it again here - we need it active BEFORE AR loads

        // Subscribe button clicks
        if (wifiButton != null)
        {
            wifiButton.onClick.RemoveListener(OnWiFiButtonClicked);
            wifiButton.onClick.AddListener(OnWiFiButtonClicked);
        }
        if (routerButton != null)
        {
            routerButton.onClick.RemoveListener(OnRouterButtonClicked);
            routerButton.onClick.AddListener(OnRouterButtonClicked);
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
            Debug.Log("✓ Level1Manager: Evaluation button connected");
        }
        else
        {
            Debug.LogError("✗ Level1Manager: Evaluation button is NOT assigned in Inspector!");
        }
        
        if (backButton != null)
        {
            backButton.onClick.RemoveListener(OnBackButtonClicked);
            backButton.onClick.AddListener(OnBackButtonClicked);
        }
        
        if (undoButton != null)
        {
            undoButton.onClick.RemoveListener(OnUndoButtonClicked);
            undoButton.onClick.AddListener(OnUndoButtonClicked);
        }

        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility(); // Initialize port visibility based on starting task
        
        // Initialize cable indicators - Both OFF at start
        if (stCableIndicator != null)
            stCableIndicator.SetActive(false);
        if (coCableIndicator != null)
            coCableIndicator.SetActive(false);
        
        // Store original task text color (#59168B)
        if (taskText != null)
        {
            taskText.color = originalTaskTextColor;
        }
    }

    private void Update()
    {
        // Check for automatic task advancement (connections) - always check!
        CheckConnectionTasks();

        // Handle error message timeout
        if (Time.time >= errorDisplayEndTime && errorDisplayEndTime > 0)
        {
            errorDisplayEndTime = 0f;
            // Revert to original task instruction
            if (taskText != null)
            {
                taskText.text = originalTaskInstruction;
                taskText.color = originalTaskTextColor;
            }
        }

        // Listen for taps only if a placement mode is active AND enough time has passed since button click
        if (currentMode == DeviceMode.None)
            return;

        // Prevent immediate placement on button click - wait for user to lift finger
        if (Time.time - placementModeStartTime < PLACEMENT_MODE_DELAY)
            return;

        // Use new Input System
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            HandleTap(Mouse.current.position.ReadValue());
        }

        // Mobile touch support
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            HandleTap(Touchscreen.current.primaryTouch.position.ReadValue());
        }
    }

    private void OnWiFiButtonClicked()
    {
        if (isUndoInProgress)
        {
            Debug.Log("⚠️ Cannot click buttons during undo");
            return;
        }

        if (currentTask != TaskType.PlaceWiFi)
        {
            ShowError($"❌ INVALID ACTION\nWiFi is required for Task 1");
            return;
        }
        
        // Prevent rapid button clicks
        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode - ignore duplicate click");
            return;
        }
        
        currentMode = DeviceMode.PlacingWiFi;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log("🌐 WiFi placement mode active - Tap to place");
    }

    private void OnRouterButtonClicked()
    {
        if (isUndoInProgress)
        {
            Debug.Log("⚠️ Cannot click buttons during undo");
            return;
        }

        if (currentTask != TaskType.PlaceRouter)
        {
            ShowError($"❌ INVALID ACTION\nRouter is required for Task 2");
            return;
        }
        
        // Prevent rapid button clicks
        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode - ignore duplicate click");
            return;
        }
        
        currentMode = DeviceMode.PlacingRouter;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log("📡 Router placement mode active - Tap to place");
    }

    private void OnPCButtonClicked()
    {
        if (isUndoInProgress)
        {
            Debug.Log("⚠️ Cannot click buttons during undo");
            return;
        }

        if (currentTask != TaskType.PlacePC)
        {
            ShowError($"❌ INVALID ACTION\nPC is required for Task 3");
            return;
        }
        
        // Prevent rapid button clicks
        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode - ignore duplicate click");
            return;
        }
        
        currentMode = DeviceMode.PlacingPC;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log("💻 PC placement mode active - Tap to place");
    }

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
        }
        
        // Update visual indicators
        UpdateCableIndicators(true); // true = ST_Cable selected
        
        Debug.Log("📘 ST_Cable (Straight-Through) mode active - Drag from port to port to connect");
    }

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
        }
        
        // Update visual indicators
        UpdateCableIndicators(false); // false = CO_Cable selected
        
        Debug.Log("🔘 CO_Cable (Crossover) mode selected - (will fail validation for Tasks 4/5)");
    }

    private void OnEvaluationButtonClicked()
    {
        Debug.Log("📋 Evaluation button clicked - Starting evaluation flow");
        try
        {
            GameFlowController flowController = FindAnyObjectByType<GameFlowController>();
            if (flowController != null)
            {
                Debug.Log("✓ GameFlowController found - calling OnEvaluationButtonClicked()");
                // Call the evaluation flow BEFORE disabling this manager
                // This ensures LevelScorer data is still active
                flowController.OnEvaluationButtonClicked();
            }
            else
            {
                Debug.LogError("✗ GameFlowController not found!");
            }
            
            // NOW disable this manager after evaluation is triggered
            this.enabled = false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("✗ Failed to start evaluation: " + e.Message);
            Debug.LogException(e);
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

        TaskType taskToUndo = (TaskType)taskIndexToUndo;
        Debug.Log($"↶ Undoing Task {(int)taskToUndo}");

        // Mark the task as incomplete
        completedTasks[taskIndexToUndo] = false;

        // Destroy ONLY the specific device or connection for this task
        if (taskToUndo == TaskType.PlaceWiFi)
        {
            if (wifiDevice != null)
            {
                collisionChecker.UnregisterDevice(wifiDevice);
                Destroy(wifiDevice);
                wifiDevice = null;
                Debug.Log("✓ WiFi removed");
            }
        }
        else if (taskToUndo == TaskType.PlaceRouter)
        {
            if (routerDevice != null)
            {
                collisionChecker.UnregisterDevice(routerDevice);
                Destroy(routerDevice);
                routerDevice = null;
                Debug.Log("✓ Router removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC)
        {
            if (pcDevice != null)
            {
                collisionChecker.UnregisterDevice(pcDevice);
                Destroy(pcDevice);
                pcDevice = null;
                Debug.Log("✓ PC removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectWiFiToRouter)
        {
            if (cableManager != null && wifiDevice != null && routerDevice != null)
            {
                cableManager.RemoveConnectionsBetween(wifiDevice, routerDevice);
                Debug.Log("✓ WiFi → Router cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectRouterToPC)
        {
            if (cableManager != null && routerDevice != null && pcDevice != null)
            {
                cableManager.RemoveConnectionsBetween(routerDevice, pcDevice);
                Debug.Log("✓ Router → PC cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConfigureRouter)
        {
            isRouterConfigured = false;
            
            // Reset router configuration completely
            RouterConfiguration routerConfig = FindAnyObjectByType<RouterConfiguration>();
            if (routerConfig != null)
            {
                routerConfig.ClearConfigurationFields();
                Debug.Log("✓ RouterConfiguration: All fields cleared for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ RouterConfiguration not found for undo");
            }
            
            Debug.Log("✓ Router configuration task undone - ready to reconfigure");
        }
        else if (taskToUndo == TaskType.ConfigurePC)
        {
            isPCConfigured = false;
            
            // Reset PC configuration completely
            PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>();
            if (pcConfig != null)
            {
                pcConfig.ClearConfigurationFields();
                pcConfig.ResetGatewayFieldVisibility(); // Reset gateway visibility when undoing PC config
                Debug.Log("✓ PCConfiguration: All fields cleared and gateway reset for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ PCConfiguration not found for undo");
            }
            
            // Note: Router config flag is NOT reset here - it remains configured
            // User only needs to reconfigure PC, not the router
            Debug.Log("✓ PC configuration task undone - ready to reconfigure");
        }
        else if (taskToUndo == TaskType.TestConnection)
        {
            Debug.Log("↶ Resetting ping test - cables back to blue");
            PingTest pingTest = FindAnyObjectByType<PingTest>();
            if (pingTest != null)
            {
                pingTest.ResetCableColorsToBlue();
                pingTest.ClearPingTestUI(); // NEW: Clear ping result text and target IP field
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
    /// Helper method to get task name for logging
    /// </summary>
    private string GetTaskName(TaskType task)
    {
        return task switch
        {
            TaskType.PlaceWiFi => "Place WiFi",
            TaskType.PlaceRouter => "Place Router",
            TaskType.PlacePC => "Place PC",
            TaskType.ConnectWiFiToRouter => "Connect WiFi to Router",
            TaskType.ConnectRouterToPC => "Connect Router to PC",
            TaskType.ConfigureRouter => "Configure Router",
            TaskType.ConfigurePC => "Configure PC",
            TaskType.TestConnection => "Test Connection",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Reset all level state for retry
    /// </summary>
    public void ResetLevelState()
    {
        Debug.Log("🔄 Resetting Level 1 state...");
        
        // Reset AR initialization flag to allow re-initialization on retry
        arInitialized = false;
        Debug.Log("✓ AR re-initialization flag reset for retry");
        
        // Reset task tracking
        currentTask = TaskType.PlaceWiFi;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        completedTasks = new bool[8];
        isPCConfigured = false;
        isRouterConfigured = false;
        
        // Destroy all placed devices
        Debug.Log("   Destroying devices...");
        if (wifiDevice != null) 
        {
            Destroy(wifiDevice);
            wifiDevice = null;
        }
        if (routerDevice != null) 
        {
            Destroy(routerDevice);
            routerDevice = null;
        }
        if (pcDevice != null) 
        {
            Destroy(pcDevice);
            pcDevice = null;
        }
        
        // Reset label counters for the next level
        PrefabLabelManager.GetOrCreate().ResetLevel();
        
        // Clear collision tracking
        if (collisionChecker != null)
        {
            collisionChecker.ClearAllDevices();
        }

        // Deselect any selected object
        if (rotationController != null)
        {
            rotationController.ForceDeselect();
        }
        
        // Clear all cable connections
        Debug.Log("   Clearing cables...");
        if (cableManager != null)
        {
            cableManager.ClearAllConnections();
        }

        // Reset router configuration panel
        RouterConfiguration routerConfig = FindAnyObjectByType<RouterConfiguration>(FindObjectsInactive.Include);
        if (routerConfig != null)
        {
            routerConfig.ClearConfigurationFields();
            Debug.Log("✓ RouterConfiguration reset");
        }

        // Reset PC configuration panel
        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.ResetForRetry();
            Debug.Log("✓ PCConfiguration reset");
        }
        else
        {
            PCConfiguration pcConfig = FindAnyObjectByType<PCConfiguration>(FindObjectsInactive.Include);
            if (pcConfig != null)
            {
                pcConfig.ResetForRetry();
                Debug.Log("✓ PCConfiguration reset (auto-found)");
            }
        }
        
        Debug.Log("✓ Level 1 state fully reset");
    }

    public void ReinitializeUI()
    {
        Debug.Log("🔄 Reinitializing Level 1 UI...");
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
        
        // CRITICAL: Explicitly hide evaluation button when resetting for replay
        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
            Debug.Log("✓ Evaluation button hidden for replay");
        }
        if (cableAnimationToggle != null) cableAnimationToggle.Hide();
        
        Debug.Log("✓ Level 1 UI reinitialized to Task 1");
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

    private void HandleTap(Vector2 screenPosition)
    {
        Debug.Log($"Tap detected at: {screenPosition}");

        // Check if tap hit UI element (button) - if so, ignore it
        if (IsPointerOverUIElement(screenPosition))
        {
            Debug.Log("⚠️ Tap hit UI element - ignoring placement");
            return;
        }

        if (!arInteractionHandler.TryGetARHitPose(screenPosition, out Pose hitPose))
        {
            ShowError("❌ PLACEMENT ERROR\nNo AR plane found - ensure AR is tracking surfaces");
            Debug.Log("❌ No AR plane detected at tap position - AR may not be initialized");
            // DO NOT reset currentMode - let user try again!
            return;
        }

        Debug.Log($"✓ AR plane detected at: {hitPose.position}");

        switch (currentMode)
        {
            case DeviceMode.PlacingWiFi:
                PlaceWiFi(hitPose);
                break;
            case DeviceMode.PlacingRouter:
                PlaceRouter(hitPose);
                break;
            case DeviceMode.PlacingPC:
                PlacePC(hitPose);
                break;
        }

        currentMode = DeviceMode.None; // Reset mode after successful placement
    }

    /// <summary>
    /// Check if pointer is over UI element (button, text, etc)
    /// </summary>
    private bool IsPointerOverUIElement(Vector2 screenPosition)
    {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = screenPosition;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    private void PlaceWiFi(Pose pose)
    {
        // Only destroy old WiFi if we're placing a NEW one (not undoing)
        // Undo will handle WiFi destruction separately
        if (wifiDevice != null && isPlacementModeActive)
        {
            collisionChecker.UnregisterDevice(wifiDevice);
            Destroy(wifiDevice);
        }

        if (wifiPrefab != null)
        {
            // Check for collisions before placing
            float wifiRadius = 0.08f; // Approximate radius for WiFi router
            if (!collisionChecker.CanPlaceDevice(pose.position, wifiRadius))
            {
                ShowValidationError("❌ TOO CLOSE\nDevice too close to another\nMove further away");
                Debug.Log("❌ WiFi placement blocked - collision detected");
                isPlacementModeActive = false; // Reset flag so user can try again
                return;
            }

            wifiDevice = PlacementUtils.InstantiateOnSurface(wifiPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(wifiDevice, "WiFi", 1);
            
            // Add rotation capability
            if (wifiDevice.GetComponent<RotationIndicator>() == null)
            {
                wifiDevice.AddComponent<RotationIndicator>();
            }
            
            collisionChecker.RegisterDevice(wifiDevice);
            
            Debug.Log("✓ WiFi placed successfully");
            isPlacementModeActive = false; // Reset flag
            AdvanceTask();
        }
        else
        {
            Debug.LogError("WiFi prefab not assigned!");
        }
    }

    private void PlaceRouter(Pose pose)
    {
        // Only destroy old Router if we're placing a NEW one (not undoing)
        // Undo will handle Router destruction separately
        if (routerDevice != null && isPlacementModeActive)
        {
            collisionChecker.UnregisterDevice(routerDevice);
            Destroy(routerDevice);
        }

        if (routerPrefab != null)
        {
            // Check for collisions before placing
            float routerRadius = 0.1f; // Approximate radius for router
            if (!collisionChecker.CanPlaceDevice(pose.position, routerRadius))
            {
                ShowValidationError("❌ TOO CLOSE\nDevice too close to another\nMove further away");
                Debug.Log("❌ Router placement blocked - collision detected");
                isPlacementModeActive = false; // Reset flag so user can try again
                return;
            }

            routerDevice = PlacementUtils.InstantiateOnSurface(routerPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(routerDevice, "Router", 1);
            
            // Add rotation capability
            if (routerDevice.GetComponent<RotationIndicator>() == null)
            {
                routerDevice.AddComponent<RotationIndicator>();
            }
            
            collisionChecker.RegisterDevice(routerDevice);
            
            Debug.Log("✓ Router placed successfully");
            isPlacementModeActive = false; // Reset flag
            AdvanceTask();
        }
        else
        {
            Debug.LogError("Router prefab not assigned!");
        }
    }

    private void PlacePC(Pose pose)
    {
        // Only destroy old PC if we're placing a NEW one (not undoing)
        // Undo will handle PC destruction separately
        if (pcDevice != null && isPlacementModeActive)
        {
            collisionChecker.UnregisterDevice(pcDevice);
            Destroy(pcDevice);
        }

        if (pcPrefab != null)
        {
            // Check for collisions before placing
            float pcRadius = 0.08f; // Approximate radius for PC
            if (!collisionChecker.CanPlaceDevice(pose.position, pcRadius))
            {
                ShowValidationError("❌ TOO CLOSE\nDevice too close to another\nMove further away");
                Debug.Log("❌ PC placement blocked - collision detected");
                isPlacementModeActive = false; // Reset flag so user can try again
                return;
            }

            pcDevice = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pcDevice, "PC", 1);
            
            // Add rotation capability
            if (pcDevice.GetComponent<RotationIndicator>() == null)
            {
                pcDevice.AddComponent<RotationIndicator>();
            }
            
            collisionChecker.RegisterDevice(pcDevice);
            
            Debug.Log("✓ PC placed successfully");
            isPlacementModeActive = false; // Reset flag
            AdvanceTask();
        }
        else
        {
            Debug.LogError("PC prefab not assigned!");
        }
    }

    private void AdvanceTask()
    {
        // Mark current task as completed before advancing (now 0-indexed so just cast to int)
        if ((int)currentTask >= 0 && (int)currentTask < completedTasks.Length)
        {
            completedTasks[(int)currentTask] = true;
            
            // Save task completion to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.MarkTaskCompleted((int)currentTask);
                Debug.Log($"✓ SessionManager: Task {(int)currentTask} marked as completed");
            }
        }

        currentTask++;
        
        // Allow task to go beyond array length (e.g., task 7 after 6 tasks since 0-indexed)
        // Don't cap it - let it advance so evaluation button can show
        Debug.Log($"✓ Advanced to Task {(int)currentTask}");
        
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
        
        // Automatically open PC Configuration panel when advancing to ConfigurePC task (task 6)
        if ((int)currentTask == (int)TaskType.ConfigurePC && pcConfigurationPanel != null)
        {
            pcConfigurationPanel.gameObject.SetActive(true);
            Debug.Log("✓ PC Configuration panel opened automatically");
        }

        // IMPORTANT: Do NOT auto-advance beyond Task 7 (TestConnection/Ping)
        // Task 7 requires user to manually click Ping button
        // Only advance to completion (show evaluation button) after ping succeeds
        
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
    }

    /// <summary>
    /// Public method for external scripts to advance to next task
    /// </summary>
    public void AdvanceTaskPublic()
    {
        AdvanceTask();
    }

    /// <summary>
    /// Show validation error in red via taskText (called from PCConfiguration)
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
    /// Show validation success in green via taskText (called from PCConfiguration)
    /// </summary>
    public void ShowValidationSuccess(string successMessage)
    {
        if (taskText == null)
            return;

        taskText.text = successMessage;
        taskText.color = Color.green;
        errorDisplayEndTime = Time.time + 1f; // Show for 1 second before auto-advancing
    }

    private void UpdateTaskUI()
    {
        string taskInstruction = currentTask switch
        {
            TaskType.PlaceWiFi =>
                "📋 WORK ORDER #L1-01\n" +
                "Hillview Office — Ground Floor\n\n" +
                "The receptionist just called — nobody\n" +
                "on the ground floor has Wi-Fi.\n\n" +
                "Your first job: mount the Wireless\n" +
                "Access Point near the front desk.\n\n" +
                "▶ Tap WIFI, then tap the floor\n" +
                "  to position the access point.",

            TaskType.PlaceRouter =>
                "📋 WORK ORDER #L1-02\n" +
                "Hillview Office — Server Closet\n\n" +
                "Good — the AP is up. Now it needs\n" +
                "something to route traffic through.\n\n" +
                "Grab the edge router from the rack\n" +
                "and place it in the server closet.\n\n" +
                "▶ Tap ROUTER, then tap the floor\n" +
                "  to position the router.",

            TaskType.PlacePC =>
                "📋 WORK ORDER #L1-03\n" +
                "Hillview Office — Reception Desk\n\n" +
                "The router is racked. Now set up\n" +
                "the reception desktop PC — this\n" +
                "will be the first wired endpoint\n" +
                "on the network.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position the computer.",

            TaskType.ConnectWiFiToRouter =>
                "📋 WORK ORDER #L1-04\n" +
                "Cabling: AP → Router\n\n" +
                "The AP needs a wired uplink to\n" +
                "the router. Use a Straight-Through\n" +
                "cable — same device type on both\n" +
                "ends (AP out → Router Fa0/0).\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from the AP port\n" +
                "  to the Router Fa0/0 port.",

            TaskType.ConnectRouterToPC =>
                "📋 WORK ORDER #L1-05\n" +
                "Cabling: Router → Reception PC\n\n" +
                "Run a patch cable from the router\n" +
                "down to the reception desk.\n" +
                "Straight-Through again — router\n" +
                "to PC is always ST.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from Router Fa0/1\n" +
                "  to PC NIC Fa0/1.",

            TaskType.ConfigureRouter =>
                "📋 WORK ORDER #L1-06\n" +
                "Router Config — Gateway IP\n\n" +
                "Physical cabling done. Now log in\n" +
                "to the router CLI and assign the\n" +
                "gateway IP on interface G0/0.\n\n" +
                "This address (192.168.1.1) is what\n" +
                "every device on the floor will use\n" +
                "as its default gateway.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  Enter IP: 192.168.1.1\n" +
                "  Tap SAVE.",

            TaskType.ConfigurePC =>
                "📋 WORK ORDER #L1-07\n" +
                "PC Config — Reception Desk\n\n" +
                "Router is live. Now give the\n" +
                "reception PC its network identity:\n" +
                "a static IP on the same subnet\n" +
                "as the router gateway.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  IP Address: 192.168.1.2\n" +
                "  Gateway: 192.168.1.1\n" +
                "  Subnet: 255.255.255.0\n" +
                "  Tap SAVE.",

            TaskType.TestConnection =>
                "📋 WORK ORDER #L1-08\n" +
                "Sign-Off Test — Ping the Gateway\n\n" +
                "Before you close this ticket, the\n" +
                "client needs proof the PC can reach\n" +
                "the router. Run a ping from the\n" +
                "reception PC to the gateway.\n\n" +
                "A successful reply = network live.\n\n" +
                "▶ Tap PING\n" +
                "  Target: 192.168.1.1\n" +
                "  Wait for green reply.",

            _ => "Unknown Task"
        };

        if (currentTask > TaskType.TestConnection)
        {
            taskInstruction =
                "✅ TICKET CLOSED — Level 1 Done!\n\n" +
                "Hillview ground floor is online.\n" +
                "The reception PC has internet\n" +
                "access through the AP and router.\n\n" +
                "What you just built:\n" +
                "  AP → Router → PC\n" +
                "  Single subnet: 192.168.1.0/24\n" +
                "  Gateway: 192.168.1.1\n\n" +
                "▶ Tap EVALUATION to finish.";
            Debug.Log("🎉 All tasks completed - showing completion message");
        }

        Debug.Log($"[LEVEL 1 - Task {(int)currentTask}] {taskInstruction}");

        originalTaskInstruction = taskInstruction;
        if (taskText != null)
        {
            taskText.text = taskInstruction;
            taskText.color = originalTaskTextColor;
        }

        UpdateChecklistUI();
    }

    /// <summary>
    /// Update task text with PC configuration instructions
    /// Called when PCConfiguration panel is opened
    /// </summary>
    public void UpdateConfigurationInstructions()
    {
        string configInstructions = 
            "<b>PC Network Configuration</b>\n\n" +
            
            "<b>Network:</b> 192.168.1.0/24\n" +
            "  • Gateway (Router): 192.168.1.1\n" +
            "  • This PC: 192.168.1.2\n\n" +
            
            "<b>1. Host-Name</b>\n" +
            "  Enter a unique name (e.g., CCSE-01)\n\n" +
            
            "<b>2. IP Address: 192.168.1.2</b>\n" +
            "  • Why? Same subnet as gateway (192.168.1.0)\n" +
            "  • Gateway routes traffic for this PC\n\n" +
            
            "<b>3. Gateway: 192.168.1.1</b> (Auto-filled)\n" +
            "  • The router exit point for network traffic\n\n" +
            
            "<b>4. Subnet Mask: 255.255.255.0</b>\n" +
            "  • Determines which IPs are on local network\n" +
            "  • This PC can reach 192.168.1.1 directly";

        if (taskText != null)
        {
            taskText.text = configInstructions;
            taskText.color = originalTaskTextColor;
            Debug.Log("✓ Configuration instructions displayed in task text");
        }
    }

    private void UpdateProgressUI()
    {
        // Total tasks: 8 (from PlaceWiFi=0 to TestConnection=7)
        int totalTasks = 8;
        int completedCount = 0;
        for (int i = 0; i < completedTasks.Length; i++)
            if (completedTasks[i]) completedCount++;

        int progressPercent = (completedCount * 100) / totalTasks;

        if (progressText != null)
            progressText.text = $"{progressPercent}%";

        UpdateChecklistUI();
        Debug.Log($"[PROGRESS] {completedCount}/{totalTasks} tasks completed - {progressPercent}%");
    }

    private void UpdateChecklistUI()
    {
        if (checklistText == null)
            return;

        string[] taskNames = new string[]
        {
            "Place Internet/WiFi",
            "Place Router",
            "Place PC",
            "Connect WiFi → Router",
            "Connect Router → PC",
            "Configure Router IP",
            "Configure PC IP",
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
        float progress = (float)currentTaskLine / 7f; // 8 tasks = 7f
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

    private void CheckConnectionTasks()
    {
        if (cableManager == null)
            return;

        // Only check connections every 0.5 seconds to reduce spam
        if (Time.time - lastConnectionCheckTime < CONNECTION_CHECK_INTERVAL)
            return;

        lastConnectionCheckTime = Time.time;

        // Task 4: Check if WiFi→Router is connected
        if (currentTask == TaskType.ConnectWiFiToRouter)
        {
            bool isConnected = cableManager.IsWiFiToRouterConnected();
            if (isConnected)
            {
                Debug.Log("✓ WiFi → Router connected! Advancing to Task 5...");
                AdvanceTask();
                return;
            }
        }

        // Task 5: Check if Router→PC is connected
        if (currentTask == TaskType.ConnectRouterToPC)
        {
            bool isConnected = cableManager.IsRouterToPCConnected();
            if (isConnected)
            {
                Debug.Log("✓ Router → PC connected! Advancing to Task 6...");
                AdvanceTask();
                return;
            }
        }
    }

    /// <summary>
    /// Show only the ports relevant to the current task
    /// </summary>
    private void UpdatePortVisibility()
    {
        // Hide all ports first
        HideAllPorts();

        // Configure button is now part of a parent panel that holds both PC and Router config buttons
        // Button visibility is managed by the parent panel, not by task progression
        // (Removed automatic button show/hide logic)

        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask > TaskType.TestConnection;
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
            case TaskType.ConnectWiFiToRouter:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectWiFiToRouter");
                // Show WiFi_Port_Out and Router_Port_In
                ShowPort(wifiDevice, "WiFi_Port_Out");
                ShowPort(routerDevice, "Router_Port_In");
                Debug.Log("👁️ Showing ports for WiFi → Router connection");
                break;

            case TaskType.ConnectRouterToPC:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectRouterToPC");
                // Show Router_Port_Out and PC ports
                ShowPort(routerDevice, "Router_Port_Out");
                ShowPort(pcDevice, "PC_Port_In1");
                ShowPort(pcDevice, "PC_Port_In2");
                Debug.Log("👁️ Showing ports for Router → PC connection");
                break;

            default:
                Debug.Log($"🔄 UpdatePortVisibility - Task: {currentTask} (no ports shown)");
                // For other tasks (placement), hide all ports
                break;
        }
    }

    /// <summary>
    /// Hide all ports across all devices
    /// </summary>
    private void HideAllPorts()
    {
        if (wifiDevice != null)
            HideDevicePorts(wifiDevice);
        if (routerDevice != null)
            HideDevicePorts(routerDevice);
        if (pcDevice != null)
            HideDevicePorts(pcDevice);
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

    /// <summary>
    /// Show a specific port by name on a device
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
            Debug.Log($"  - Checking port: '{portNameTrimmed}'");
            if (portNameTrimmed == portName.Trim())
            {
                port.SetPortVisible(true);
                Debug.Log($"✅ Showing port: {portName}");
                found = true;
            }
        }
        
        if (!found)
        {
            Debug.LogWarning($"❌ Port '{portName.Trim()}' not found in device '{device.name}'");
        }
    }

    // Public getters
    public GameObject GetWiFiDevice() => wifiDevice;
    public GameObject GetRouterDevice() => routerDevice;
    public GameObject GetPCDevice() => pcDevice;
    public TaskType GetCurrentTask() => currentTask;

    /// <summary>
    /// Called by PCConfiguration when PC config is complete
    /// </summary>
    public void SetPCConfigured(bool configured)
    {
        isPCConfigured = configured;
        Debug.Log($"🔧 PC Configuration state: {configured}");
    }

    /// <summary>
    /// Check if PC is configured
    /// </summary>
    public bool IsPCConfigured()
    {
        return isPCConfigured;
    }

    // Track router configuration state
    private bool isRouterConfigured = false;

    /// <summary>
    /// Called by RouterConfiguration when router config is complete
    /// </summary>
    public void SetRouterConfigured(bool configured)
    {
        isRouterConfigured = configured;
        Debug.Log($"🔧 Router Configuration state: {configured}");
    }

    /// <summary>
    /// Check if router is configured
    /// </summary>
    public bool IsRouterConfigured()
    {
        return isRouterConfigured;
    }

    /// <summary>
    /// Display an error message in red for 3 seconds, then revert to original instruction
    /// Also logs error to LevelScorer for scoring
    /// </summary>
    private void ShowError(string errorMessage)
    {
        if (taskText == null)
            return;

        taskText.text = errorMessage;
        taskText.color = Color.red; // Red color for errors
        errorDisplayEndTime = Time.time + 1.5f; // Display for 1.5 seconds
        
        // Log error to LevelScorer (-1 point)
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.AddError(errorMessage);
        }
        
        Debug.Log(errorMessage);
    }

    /// <summary>
    /// Display connection error from CableManager
    /// Also logs error to LevelScorer for scoring
    /// </summary>
    public void ShowConnectionError(string errorMessage)
    {
        ShowError(errorMessage);
    }

    /// <summary>
}
