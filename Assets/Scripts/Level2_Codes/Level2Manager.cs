using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Level 2: Basic LAN Configuration
/// Tasks: Place Router, Place PC1, Place PC2, Connect cables, Configure IPs, Ping test
/// </summary>
public class Level2Manager : MonoBehaviour
{
    public enum TaskType
    {
        PlaceRouter = 1,
        PlacePC1 = 2,
        PlacePC2 = 3,
        ConnectPC1 = 4,
        ConnectPC2 = 5,
        ConfigureRouter = 6,    // NEW: Configure Router Fa0/0 interface
        ConfigureIPs = 7,       // Changed from 6 to 7
        PingTest = 8             // Changed from 7 to 8
    }

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    [SerializeField] private ScrollRect checklistScrollRect;
    
    [SerializeField] private Button routerButton;
    [SerializeField] private Button pcButton;  // Single PC button for both PC1 and PC2
    [SerializeField] private Button stCableButton;
    [SerializeField] private Button coCableButton;        // CO_Cable button for Level 2
    [SerializeField] private Button evaluationButton;     // Button to redirect to Evaluation scene
    [SerializeField] private CableAnimationToggle cableAnimationToggle;
    [SerializeField] private Button backButton;           // Button to return to Task Selection scene
    [SerializeField] private Button undoButton;           // Button to undo the last completed task
    
    [SerializeField] private GameObject levelCanvas;      // The Level 2 gameplay canvas to activate
    
    [SerializeField] private GameObject routerPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel2 pcConfigurationPanel;  // Reference to PC Configuration UI

    // Visual indicators for cable selection
    [SerializeField] private GameObject cableBgPanel;     // The Cable_Bg panel that contains buttons
    [SerializeField] private GameObject stCableIndicator;  // Child object with blue circle for ST_Cable
    [SerializeField] private GameObject coCableIndicator;  // Child object for CO_Cable

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private TaskType currentTask = TaskType.PlaceRouter;
    private bool[] completedTasks = new bool[8];  // Updated from 7 to 8 (added ConfigureRouter task)
    
    // Configuration state tracking
    private bool isRouterConfigured = false;
    
    // Device placement
    private enum DeviceMode
    {
        None,
        PlacingRouter,
        PlacingPC1,
        PlacingPC2
    }
    
    private DeviceMode currentMode = DeviceMode.None;
    private GameObject routerDevice;
    private GameObject pc1Device;
    private GameObject pc2Device;
    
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
    private bool isUndoInProgress = false;
    private float lastUndoTime = 0f; // Debounce undo calls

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

        collisionChecker = GetComponent<CollisionChecker>();
        if (collisionChecker == null)
        {
            collisionChecker = gameObject.AddComponent<CollisionChecker>();
            Debug.Log("✓ CollisionChecker added to Level2Manager");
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
            LevelScorer.Instance.StartLevel(2);
            Debug.Log("✓ Level 2 Scorer initialized (immediate)");
        }

        // DEFERRED: Initialize AR only when this level's canvas is shown (OnEnable)
        // This prevents freeze on Poco F7 by not initializing heavy AR systems during loading screen
        // See OnEnable() for actual AR initialization
        Debug.Log("⏳ Level 2 Start() complete - AR initialization deferred to OnEnable()");
    }

    private void OnEnable()
    {
        // Trigger AR initialization via DeferredARLoader when level becomes visible
        // This happens AFTER the loading screen completes
        if (!arInitialized)
        {
            Debug.Log("📱 Level 2 enabled - triggering deferred AR initialization");
            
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
        Debug.Log("✓ Level 2 AR initialization complete, starting level");
        InitializeLevel();
    }

    private void InitializeLevel()
    {
        // Reset level state in case of retry
        ResetLevelState();

        // NOTE: LevelScorer.StartLevel() is already called in Start()
        // No need to call it again here - we need it active BEFORE AR loads

        // NEW: Auto-find PC Configuration panel if not assigned
        if (pcConfigurationPanel == null)
        {
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel2>();
            if (pcConfigurationPanel != null)
                Debug.Log("✓ PCConfigurationLevel2 panel auto-found");
            else
                Debug.LogWarning("⚠️ PCConfigurationLevel2 panel not found in scene - will try to find it dynamically");
        }

        // Attach button listeners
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
            case DeviceMode.PlacingRouter:
                PlaceRouter(hitPose);
                break;
            case DeviceMode.PlacingPC1:
                PlacePC1(hitPose);
                break;
            case DeviceMode.PlacingPC2:
                PlacePC2(hitPose);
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
    /// Router button clicked
    /// </summary>
    private void OnRouterButtonClicked()
    {
        if (currentTask != TaskType.PlaceRouter)
        {
            ShowValidationError($"❌ INVALID ACTION\nRouter is required for Task 1");
            return;
        }

        if (isPlacementModeActive)
        {
            Debug.Log("⚠️ Already in placement mode");
            return;
        }

        currentMode = DeviceMode.PlacingRouter;
        isPlacementModeActive = true;
        placementModeStartTime = Time.time;
        Debug.Log("📡 Router placement mode active - Tap to place");
    }

    /// <summary>
    /// PC button clicked - intelligently places PC1 or PC2 based on current task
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
        // Enable dragging in CableManager (allow user to try, but validation will fail on Level 2)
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

        Debug.Log("🔘 CO_Cable (Crossover) mode selected - (will fail validation for Level 2)");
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
    /// Configure button clicked - open PC configuration panel
    /// </summary>
    /// <summary>
    /// Evaluation button clicked - complete level and return to main menu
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

    private void OnBackButtonClicked()
    {
        Debug.Log("Back button clicked - returning to Level Selection...");
        try
        {
            GameFlowController flowController = FindAnyObjectByType<GameFlowController>();
            if (flowController != null)
            {
                flowController.ReturnToLevelSelection();
                this.enabled = false;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to return to Level Selection: " + e.Message);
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

        TaskType taskToUndo = (TaskType)(taskIndexToUndo + 1);  // TaskType starts at 1, not 0
        Debug.Log($"↶ Undoing Task {(int)taskToUndo}");

        // Mark the task as incomplete
        completedTasks[taskIndexToUndo] = false;

        // Destroy ONLY the specific device or connection for this task
        if (taskToUndo == TaskType.PlaceRouter)
        {
            if (routerDevice != null)
            {
                collisionChecker.UnregisterDevice(routerDevice);
                Destroy(routerDevice);
                routerDevice = null;
                Debug.Log("✓ Router removed");
            }
        }
        else if (taskToUndo == TaskType.PlacePC1)
        {
            if (pc1Device != null)
            {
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
                collisionChecker.UnregisterDevice(pc2Device);
                Destroy(pc2Device);
                pc2Device = null;
                Debug.Log("✓ PC2 removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC1)
        {
            if (cableManager != null && pc1Device != null && routerDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc1Device, routerDevice);
                Debug.Log("✓ PC1 → Router cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConnectPC2)
        {
            if (cableManager != null && pc2Device != null && routerDevice != null)
            {
                cableManager.RemoveConnectionsBetween(pc2Device, routerDevice);
                Debug.Log("✓ PC2 → Router cable removed");
            }
        }
        else if (taskToUndo == TaskType.ConfigureRouter)
        {
            isRouterConfigured = false;
            
            // Reset router configuration completely
            RouterConfigurationLevel2 routerConfig = FindAnyObjectByType<RouterConfigurationLevel2>();
            if (routerConfig != null)
            {
                routerConfig.ClearConfigurationFields();
                Debug.Log("✓ RouterConfigurationLevel2: All fields cleared for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ RouterConfigurationLevel2 not found for undo");
            }
            
            Debug.Log("✓ Router configuration task undone - ready to reconfigure");
        }
        else if (taskToUndo == TaskType.ConfigureIPs)
        {
            // Reset PC configuration completely
            if (pcConfigurationPanel != null)
            {
                pcConfigurationPanel.ResetConfiguration();
                Debug.Log("✓ PCConfigurationLevel2: All fields cleared for undo");
            }
            else
            {
                Debug.LogWarning("⚠️ PCConfigurationLevel2 not found for undo");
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
    /// Reset all level state for retry
    /// </summary>
    public void ResetLevelState()
    {
        Debug.Log("🔄 Resetting Level 2 state...");
        
        // Reset AR initialization flag to allow re-initialization on retry
        arInitialized = false;
        Debug.Log("✓ AR re-initialization flag reset for retry");
        
        // Reset task tracking
        currentTask = TaskType.PlaceRouter;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        
        // Reset completed tasks - 8 tasks total
        completedTasks = new bool[8];
        
        // Clear placed devices
        if (routerDevice != null) Destroy(routerDevice);
        if (pc1Device != null) Destroy(pc1Device);
        if (pc2Device != null) Destroy(pc2Device);
        routerDevice = null;
        pc1Device = null;
        pc2Device = null;
        
        // Reset label counters for the next level
        PrefabLabelManager.GetOrCreate().ResetLevel();

        // Deselect any device being rotated
        if (rotationController != null)
            rotationController.ForceDeselect();
        
        // Clear collision tracking
        if (collisionChecker != null)
        {
            collisionChecker.ClearAllDevices();
        }
        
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
        
        // NEW: Reset router configuration panel
        RouterConfigurationLevel2 routerConfigPanel = FindAnyObjectByType<RouterConfigurationLevel2>();
        if (routerConfigPanel != null)
        {
            routerConfigPanel.ResetForRetry();
        }
        
        // Reset configuration states
        isRouterConfigured = false;
        
        Debug.Log("✓ Level 2 state reset complete");
    }

    public void ReinitializeUI()
    {
        Debug.Log("🔄 Reinitializing Level 2 UI...");
        UpdateTaskUI();
        UpdatePortVisibility();
        
        // CRITICAL: Explicitly hide evaluation button when resetting for replay
        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
            Debug.Log("✓ Evaluation button hidden for replay");
        }
        if (cableAnimationToggle != null) cableAnimationToggle.Hide();
        
        Debug.Log("✓ Level 2 UI reinitialized to Task 1");
    }

    /// <summary>
    /// Place Router at given pose with name label
    /// </summary>
    private void PlaceRouter(Pose pose)
    {
        if (routerDevice != null)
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
            if (routerDevice.GetComponent<RotationIndicator>() == null)
                routerDevice.AddComponent<RotationIndicator>();
            collisionChecker.RegisterDevice(routerDevice);
            
            Debug.Log("✓ Router placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
        else
        {
            Debug.LogError("Router prefab not assigned!");
        }
    }

    private void PlacePC1(Pose pose)
    {
        if (pc1Device != null)
        {
            collisionChecker.UnregisterDevice(pc1Device);
            Destroy(pc1Device);
        }

        if (pcPrefab != null)
        {
            // Check for collisions before placing
            float pcRadius = 0.08f; // Approximate radius for PC
            if (!collisionChecker.CanPlaceDevice(pose.position, pcRadius))
            {
                ShowValidationError("❌ TOO CLOSE\nDevice too close to another\nMove further away");
                Debug.Log("❌ PC1 placement blocked - collision detected");
                isPlacementModeActive = false; // Reset flag so user can try again
                return;
            }

            pc1Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc1Device, "PC", 1);
            if (pc1Device.GetComponent<RotationIndicator>() == null)
                pc1Device.AddComponent<RotationIndicator>();
            collisionChecker.RegisterDevice(pc1Device);
            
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
    /// Place PC2 at given pose with name label
    /// </summary>
    private void PlacePC2(Pose pose)
    {
        if (pc2Device != null)
        {
            collisionChecker.UnregisterDevice(pc2Device);
            Destroy(pc2Device);
        }

        if (pcPrefab != null)
        {
            // Check for collisions before placing
            float pcRadius = 0.08f; // Approximate radius for PC
            if (!collisionChecker.CanPlaceDevice(pose.position, pcRadius))
            {
                ShowValidationError("❌ TOO CLOSE\nDevice too close to another\nMove further away");
                Debug.Log("❌ PC2 placement blocked - collision detected");
                isPlacementModeActive = false; // Reset flag so user can try again
                return;
            }

            pc2Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc2Device, "PC", 2);
            if (pc2Device.GetComponent<RotationIndicator>() == null)
                pc2Device.AddComponent<RotationIndicator>();
            collisionChecker.RegisterDevice(pc2Device);
            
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
    /// Add a text label above a device showing its name
    /// </summary>
    private void AddDeviceLabel(GameObject device, string deviceName)
    {
        Debug.Log($"🏷️ AddDeviceLabel called for {deviceName}");
        
        if (deviceName == "Router")
        {
            // Router label - keep original settings (already configured perfectly)
            GameObject textObj = new GameObject("DeviceLabel");
            textObj.transform.SetParent(device.transform);
            textObj.transform.localPosition = Vector3.up * 2;
            textObj.transform.localRotation = Quaternion.identity;
            textObj.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);

            TextMesh textMesh = textObj.AddComponent<TextMesh>();
            textMesh.text = deviceName;
            textMesh.fontSize = 40;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = Color.white;

            MeshRenderer renderer = textObj.GetComponent<MeshRenderer>();
            renderer.material.color = Color.white;

            Debug.Log($"✓ Router label added (original settings)");
        }
        else if (deviceName == "PC1" || deviceName == "PC2")
        {
            // PC labels - adjusted settings
            GameObject textObj = new GameObject("DeviceLabel");
            textObj.transform.SetParent(device.transform);
            textObj.transform.localPosition = Vector3.up * 0.8f;
            textObj.transform.localRotation = Quaternion.identity;
            textObj.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);

            TextMesh textMesh = textObj.AddComponent<TextMesh>();
            textMesh.text = deviceName;
            textMesh.fontSize = 16;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = Color.white;

            MeshRenderer renderer = textObj.GetComponent<MeshRenderer>();
            renderer.material.color = Color.white;

            Debug.Log($"✓ {deviceName} label added (adjusted settings)");
        }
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

        // Task 4: Check if PC1→Router is connected
        if (currentTask == TaskType.ConnectPC1)
        {
            bool isConnected = cableManager.IsPC1ToRouterConnected();
            if (isConnected)
            {
                Debug.Log("✓ PC1 → Router connected! Advancing to Task 5...");
                CompleteCurrentTask();
                return;
            }
        }

        // Task 5: Check if PC2→Router is connected
        if (currentTask == TaskType.ConnectPC2)
        {
            bool isConnected = cableManager.IsPC2ToRouterConnected();
            if (isConnected)
            {
                Debug.Log("✓ PC2 → Router connected! Advancing to Task 6...");
                CompleteCurrentTask();
                return;
            }
        }
    }

    /// <summary>
    /// Update UI to show current task with detailed instructions
    /// </summary>
    private void UpdateTaskUI()
    {
        string taskInstruction = currentTask switch
        {
            TaskType.PlaceRouter =>
                "📋 WORK ORDER #L2-01\n" +
                "TechBridge HQ — IT Room, 2nd Floor\n\n" +
                "Two new hires start Monday and\n" +
                "both need wired internet at their\n" +
                "desks. Start by racking the router\n" +
                "that will serve their subnet.\n\n" +
                "▶ Tap ROUTER, then tap the floor\n" +
                "  to position the router.",

            TaskType.PlacePC1 =>
                "📋 WORK ORDER #L2-02\n" +
                "TechBridge HQ — Desk A\n\n" +
                "Router is in. Set up the first\n" +
                "workstation — this goes to\n" +
                "the new developer on Desk A.\n" +
                "She'll be on 192.168.1.2.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 1.",

            TaskType.PlacePC2 =>
                "📋 WORK ORDER #L2-03\n" +
                "TechBridge HQ — Desk B\n\n" +
                "Now the second workstation\n" +
                "for the new designer on Desk B.\n" +
                "He'll be on 192.168.1.3.\n" +
                "Keep some space between desks.\n\n" +
                "▶ Tap PC, then tap the floor\n" +
                "  to position PC 2.",

            TaskType.ConnectPC1 =>
                "📋 WORK ORDER #L2-04\n" +
                "Cabling: PC 1 → Router\n\n" +
                "Run a patch cable from Desk A\n" +
                "to the router. PC-to-router is\n" +
                "always Straight-Through — the\n" +
                "pin-out is 1:1 on both ends.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from PC1 NIC\n" +
                "  to Router port.",

            TaskType.ConnectPC2 =>
                "📋 WORK ORDER #L2-05\n" +
                "Cabling: PC 2 → Router\n\n" +
                "Same run for Desk B. Each PC\n" +
                "gets its own dedicated port on\n" +
                "the router — no sharing.\n\n" +
                "▶ Tap ST CABLE\n" +
                "  Drag from PC2 NIC\n" +
                "  to Router port.",

            TaskType.ConfigureRouter =>
                "📋 WORK ORDER #L2-06\n" +
                "Router Config — Gateway Address\n\n" +
                "Both cables are in. Now log in\n" +
                "and assign the router's gateway\n" +
                "IP. This is the address both PCs\n" +
                "will point to as their exit door.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  Interface: Fa0/0\n" +
                "  IP: 192.168.1.1 / 255.255.255.0\n" +
                "  Tap SAVE.",

            TaskType.ConfigureIPs =>
                "📋 WORK ORDER #L2-07\n" +
                "PC Config — Assign Static IPs\n\n" +
                "Gateway is live. Now give each\n" +
                "workstation its static address\n" +
                "so they can talk to each other\n" +
                "through the router.\n\n" +
                "▶ Tap CONFIGURE\n" +
                "  PC 1 → IP: 192.168.1.2\n" +
                "  PC 2 → IP: 192.168.1.3\n" +
                "  Gateway: 192.168.1.1\n" +
                "  Tap SAVE after each.",

            TaskType.PingTest =>
                "📋 WORK ORDER #L2-08\n" +
                "Sign-Off Test — PC1 ↔ PC2\n\n" +
                "Both PCs are configured. Before\n" +
                "the new hires arrive Monday, the\n" +
                "IT manager wants a ping test\n" +
                "logged — Desk A must reach Desk B.\n\n" +
                "▶ Tap PING\n" +
                "  PC1 → PC2: 192.168.1.3\n" +
                "  PC2 → PC1: 192.168.1.2\n" +
                "  Wait for green cables.",

            _ => "Unknown Task"
        };

        if (currentTask > TaskType.PingTest)
        {
            taskInstruction =
                "✅ TICKET CLOSED — Level 2 Done!\n\n" +
                "Both desks at TechBridge HQ\n" +
                "are live and talking to each other.\n\n" +
                "What you just built:\n" +
                "  PC1 ─── Router ─── PC2\n" +
                "  Subnet: 192.168.1.0/24\n" +
                "  Gateway: 192.168.1.1\n\n" +
                "▶ Tap EVALUATION to finish.";
            Debug.Log("🎉 All tasks completed - showing completion message");
        }

        Debug.Log($"[LEVEL 2 - Task {(int)currentTask}] {GetTaskName(currentTask)}");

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
    /// Get human-readable task name for logging
    /// </summary>
    private string GetTaskName(TaskType task)
    {
        return task switch
        {
            TaskType.PlaceRouter => "Place Router",
            TaskType.PlacePC1 => "Place PC1",
            TaskType.PlacePC2 => "Place PC2",
            TaskType.ConnectPC1 => "Connect PC1",
            TaskType.ConnectPC2 => "Connect PC2",
            TaskType.ConfigureRouter => "Configure Router",
            TaskType.ConfigureIPs => "Configure IPs",
            TaskType.PingTest => "Ping Test",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Update progress percentage
    /// </summary>
    private void UpdateProgressUI()
    {
        // Total tasks: 8 (updated to include ConfigureRouter)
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

    /// <summary>
    /// Update checklist display
    /// </summary>
    private void UpdateChecklistUI()
    {
        if (checklistText == null)
            return;

        string[] taskNames = new string[]
        {
            "1. Place Router",
            "2. Place PC1",
            "3. Place PC2",
            "4. Connect PC1 to Router (Straight-Through Cable)",
            "5. Connect PC2 to Router (Straight-Through Cable)",
            "6. Configure Router Gateway (Fa0/0: 192.168.1.1)",
            "7. Configure PC IPs (PC1: 192.168.1.2 | PC2: 192.168.1.3)",
            "8. Ping Test (PC1 ↔ PC2)"
        };

        string checklist = "";
        for (int i = 0; i < taskNames.Length; i++)
        {
            bool isDone = completedTasks[i];
            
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

    /// <summary>
    /// Mark current task as completed and advance
    /// </summary>
    public void CompleteCurrentTask()
    {
        int taskIndex = (int)currentTask - 1;
        if (taskIndex >= 0 && taskIndex < completedTasks.Length)
        {
            completedTasks[taskIndex] = true;
            Debug.Log($"✓ Marked Task {(int)currentTask} as completed");
            
            // Save task completion to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.MarkTaskCompleted(taskIndex);
                Debug.Log($"✓ SessionManager: Task {taskIndex} marked as completed");
            }
        }
        // Immediately update checklist to show the checkmark
        UpdateChecklistUI();
        AdvanceTask();
    }

    /// <summary>
    /// Advance to next task
    /// </summary>
    public void AdvanceTask()
    {
        // Allow advancing through all 8 tasks, plus one more to show completion
        if ((int)currentTask <= 8)
        {
            currentTask = (TaskType)((int)currentTask + 1);
            UpdateTaskUI();
            UpdatePortVisibility();
            Debug.Log($"✓ Advanced to Task {(int)currentTask}");
            
            // NEW: Open router configuration panel when Task 6 (ConfigureRouter) is reached
            if (currentTask == TaskType.ConfigureRouter)
            {
                RouterConfigurationLevel2 routerConfigPanel = FindAnyObjectByType<RouterConfigurationLevel2>();
                if (routerConfigPanel != null)
                {
                    routerConfigPanel.gameObject.SetActive(true);
                    Debug.Log("🔧 Router Configuration panel opened for Task 6");
                }
                else
                {
                    Debug.LogWarning("⚠️ RouterConfigurationLevel2 panel not found in scene");
                }
            }
            
            // NEW: Open PC configuration panel when Task 7 (ConfigureIPs) is reached
            if (currentTask == TaskType.ConfigureIPs)
            {
                // Auto-find PC configuration panel if not already assigned
                if (pcConfigurationPanel == null)
                {
                    pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel2>();
                }
                
                if (pcConfigurationPanel != null)
                {
                    // IMPORTANT: Reset PC configuration state when entering Task 7
                    pcConfigurationPanel.ResetConfiguration();
                    // Start with PC1
                    pcConfigurationPanel.OpenConfigurationForPC(1);
                    Debug.Log("🖥️ PC Configuration panel opened for Task 7 - starting with PC1");
                }
                else
                {
                    Debug.LogWarning("⚠️ PCConfigurationLevel2 panel not found in scene");
                }
            }
            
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
    }

    /// <summary>
    /// Public method to advance task (called by RouterConfigurationLevel2, similar to Level 1)
    /// </summary>
    public void AdvanceTaskPublic()
    {
        AdvanceTask();
    }

    /// <summary>
    /// Get current task
    /// </summary>
    public TaskType GetCurrentTask()
    {
        return currentTask;
    }

    public GameObject GetRouterDevice() => routerDevice;
    public GameObject GetPC1Device() => pc1Device;
    public GameObject GetPC2Device() => pc2Device;

    /// <summary>
    /// Check if router is configured (returns local flag set by SetRouterConfigured)
    /// </summary>
    public bool IsRouterConfigured()
    {
        return isRouterConfigured;
    }

    /// <summary>
    /// Called by RouterConfigurationLevel2 when router config is complete (following Level 1 pattern)
    /// </summary>
    public void SetRouterConfigured(bool configured)
    {
        isRouterConfigured = configured;
        Debug.Log($"🔧 Router Configuration state: {configured}");
    }

    /// <summary>
    /// NEW: Get the gateway IP from locally stored configuration
    /// </summary>
    public string GetConfiguredGatewayIP()
    {
        // Gateway IP is fixed once router is configured
        const string GATEWAY_IP = "192.168.1.1";
        string result = isRouterConfigured ? GATEWAY_IP : "";
        Debug.Log($"🔍 GetConfiguredGatewayIP() - isRouterConfigured={isRouterConfigured}, returning: '{result}'");
        return result;
    }

    /// <summary>
    /// Check if both PCs are configured with IP addresses
    /// </summary>
    public bool IsBothPCsConfigured()
    {
        if (pcConfigurationPanel == null)
            return false;
        
        return pcConfigurationPanel.IsPC1Configured() && pcConfigurationPanel.IsPC2Configured();
    }

    /// <summary>
    /// Show validation error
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

        Debug.Log($"❌ Validation Error: {errorMessage}");
    }

    /// <summary>
    /// Show validation success
    /// </summary>
    public void ShowValidationSuccess(string successMessage)
    {
        if (taskText == null)
            return;

        taskText.text = successMessage;
        taskText.color = Color.green;
        errorDisplayEndTime = Time.time + 1f; // Show for 1 second

        Debug.Log($"✓ Success: {successMessage}");
    }

    /// <summary>
    /// Show only the ports relevant to the current task
    /// </summary>
    private void UpdatePortVisibility()
    {
        // Hide all ports first
        HideAllPorts();

        // Show evaluation button ONLY if all tasks are completed (after PingTest - Task 8)
        if (evaluationButton != null)
        {
            bool allTasksCompleted = (int)currentTask > 8;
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
                // Show Router_Port_Out and PC_Port_In1 for PC1
                ShowPort(routerDevice, "Router_Port_Out");
                ShowPort(pc1Device, "PC_Port_In1");
                Debug.Log("👁️ Showing ports: Router_Port_Out → PC_Port_In1");
                break;

            case TaskType.ConnectPC2:
                Debug.Log("🔄 UpdatePortVisibility - Task: ConnectPC2");
                // Show Router_Port_In and PC_Port_In2 for PC2
                ShowPort(routerDevice, "Router_Port_In");
                ShowPort(pc2Device, "PC_Port_In2");
                Debug.Log("👁️ Showing ports: Router_Port_In → PC_Port_In2");
                break;

            default:
                Debug.Log($"🔄 UpdatePortVisibility - Task: {currentTask} (no ports shown)");
                // For other tasks (placement), hide all ports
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
            Debug.LogWarning($"⚠️ ShowAllPortsOnDevice: Device is null for {deviceName}");
            return;
        }

        Port[] ports = device.GetComponentsInChildren<Port>();
        Debug.Log($"🔓 ShowAllPortsOnDevice: Found {ports.Length} ports on {deviceName}");
        
        foreach (Port port in ports)
        {
            port.SetPortVisible(true);
            port.SetPortEmphasized(true);
            Debug.Log($"  ⭐ Port emphasized: {port.GetPortName()}");
        }
    }

    /// <summary>
    /// Hide all ports across all devices
    /// </summary>
    private void HideAllPorts()
    {
        if (routerDevice != null)
            HideDevicePorts(routerDevice);
        if (pc1Device != null)
            HideDevicePorts(pc1Device);
        if (pc2Device != null)
            HideDevicePorts(pc2Device);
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
            Debug.Log($"  - Checking port: '{portNameTrimmed}' (looking for '{portName.Trim()}')");
            
            // Case-insensitive comparison for more reliable matching
            if (portNameTrimmed.Equals(portName.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                port.SetPortVisible(true);
                port.SetPortEmphasized(true); // Emphasize it - yellow and bigger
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

}
