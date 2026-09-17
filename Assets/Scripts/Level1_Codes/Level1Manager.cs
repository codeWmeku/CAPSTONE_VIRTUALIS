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
        PlaceWiFi = 1,
        PlaceRouter = 2,
        PlacePC = 3,
        ConnectWiFiToRouter = 4,
        ConnectRouterToPC = 5,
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
    [SerializeField] private Button backButton;           // Button to return to Task Selection scene

    [SerializeField] private GameObject levelCanvas;      // The Level 1 gameplay canvas to activate

    [SerializeField] private GameObject wifiPrefab;
    [SerializeField] private GameObject routerPrefab;
    [SerializeField] private GameObject pcPrefab;

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;

    // Visual indicators for cable selection
    [SerializeField] private GameObject cableBgPanel;     // The Cable_Bg panel that contains buttons
    [SerializeField] private GameObject stCableIndicator;  // Child object with blue circle for ST_Cable
    [SerializeField] private GameObject coCableIndicator;  // Child object for CO_Cable

    [SerializeField] private Material stCableMaterial; // Blue material for ST_Cable
    [SerializeField] private Material coCableMaterial; // Gray material for CO_Cable

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private DeviceMode currentMode = DeviceMode.None;
    private TaskType currentTask = TaskType.PlaceWiFi;

    // Placed devices
    private GameObject wifiDevice;
    private GameObject routerDevice;
    private GameObject pcDevice;

    // Track completed tasks
    private bool[] completedTasks = new bool[7];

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
            wifiButton.onClick.AddListener(OnWiFiButtonClicked);
        if (routerButton != null)
            routerButton.onClick.AddListener(OnRouterButtonClicked);
        if (pcButton != null)
            pcButton.onClick.AddListener(OnPCButtonClicked);
        if (stCableButton != null)
            stCableButton.onClick.AddListener(OnSTCableButtonClicked);
        if (coCableButton != null)
            coCableButton.onClick.AddListener(OnCOCableButtonClicked);
        
        if (evaluationButton != null)
        {
            evaluationButton.onClick.AddListener(OnEvaluationButtonClicked);
            Debug.Log("✓ Level1Manager: Evaluation button connected");
        }
        else
        {
            Debug.LogError("✗ Level1Manager: Evaluation button is NOT assigned in Inspector!");
        }
        
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);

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
        completedTasks = new bool[7];
        isPCConfigured = false;
        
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
        
        // Clear collision tracking
        if (collisionChecker != null)
        {
            collisionChecker.ClearAllDevices();
        }
        
        // Clear all cable connections
        Debug.Log("   Clearing cables...");
        if (cableManager != null)
        {
            cableManager.ClearAllConnections();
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
        if (wifiDevice != null)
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

            wifiDevice = Instantiate(wifiPrefab, pose.position, pose.rotation);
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

            routerDevice = Instantiate(routerPrefab, pose.position, pose.rotation);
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
        if (pcDevice != null)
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

            pcDevice = Instantiate(pcPrefab, pose.position, pose.rotation);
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
        // Mark current task as completed before advancing
        if ((int)currentTask - 1 >= 0 && (int)currentTask - 1 < completedTasks.Length)
        {
            completedTasks[(int)currentTask - 1] = true;
            
            // Save task completion to SessionManager
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.MarkTaskCompleted((int)currentTask - 1);
                Debug.Log($"✓ SessionManager: Task {(int)currentTask - 1} marked as completed");
            }
        }

        currentTask++;
        
        // Allow task to go beyond array length (e.g., task 8 after 7 tasks)
        // Don't cap it - let it advance so evaluation button can show
        Debug.Log($"✓ Advanced to Task {(int)currentTask}");
        
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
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
        errorDisplayEndTime = Time.time + 3f; // Show for 3 seconds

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
        errorDisplayEndTime = Time.time + 2f; // Show for 2 seconds before auto-advancing
    }

    private void UpdateTaskUI()
    {
        string taskInstruction = currentTask switch
        {
            TaskType.PlaceWiFi => "Click WiFi button, then tap to place\nWireless Access Point (AP)\n\n" +
                                  "WiFi broadcasts wireless signal enabling\ndevices to connect without cables.",
            
            TaskType.PlaceRouter => "Click Router button, then tap to place\nNetwork Router\n\n" +
                                    "Router manages traffic between WiFi and\nwired networks using routing tables.",
            
            TaskType.PlacePC => "Click PC button, then tap to place\nPersonal Computer\n\n" +
                                "PC connects to network via Network Interface Card (NIC) Fa0/1\nto send and receive data.",
            
            TaskType.ConnectWiFiToRouter => "Click Straight-Through Cable button\nDrag from WiFi port to Router Fa0/0\n\n" +
                                            "ST cable connects AP to Router FastEthernet input\nfor wireless signal handoff to network.",
            
            TaskType.ConnectRouterToPC => "Click Straight-Through Cable button\nDrag from Router Fa0/1 to PC NIC Fa0/1\n\n" +
                                          "ST cable connects Router output to PC Network Interface\nCompleting the network path.",
            
            TaskType.ConfigurePC => "Enter Host-Name and IP 192.168.0.2\n\n" +
                                    "Layer 3 addressing assigns unique identity\nallowing PC to communicate on network.",
            
            TaskType.TestConnection => "Click Ping Gateway button to test\nnetwork connectivity\n\n" +
                                       "Ping verifies end-to-end path from PC\nto Gateway through complete network.",
            
            _ => "Unknown Task"
        };

        // After Task 7 is complete or if advanced beyond, show completion message
        if (currentTask >= TaskType.TestConnection)
        {
            // Check if TestConnection task is actually completed before showing completion message
            if (completedTasks[(int)TaskType.TestConnection - 1])
            {
                taskInstruction = "✓ LEVEL 1 COMPLETE\n\n" +
                                 "Successfully configured network with static IP.\n" +
                                 "Click Evaluation to review your performance!";
                Debug.Log("🎉 All tasks completed - showing completion message");
            }
        }

        Debug.Log($"[LEVEL 1 - Task {(int)currentTask}] {taskInstruction}");

        originalTaskInstruction = taskInstruction;
        if (taskText != null)
        {
            taskText.text = taskInstruction;
            taskText.color = originalTaskTextColor;
        }
    }

    private void UpdateProgressUI()
    {
        // Total tasks: 7 (from PlaceWiFi=1 to TestConnection=7)
        int totalTasks = 7;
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
            "Configure PC IP",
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

        // Show configure button during Task 6 and keep it visible afterwards
        // This allows user to reconfigure PC settings at any time
        if (configureButton != null)
        {
            configureButton.gameObject.SetActive(currentTask >= TaskType.ConfigurePC);
            Debug.Log($"Configure button visibility: {(currentTask >= TaskType.ConfigurePC ? "VISIBLE" : "HIDDEN")} (currentTask: {(int)currentTask})");
        }

        // Show evaluation button ONLY if all tasks are completed (after TestConnection ping succeeds)
        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask > TaskType.TestConnection;
            if (evaluationButton != null)
                evaluationButton.gameObject.SetActive(allTasksCompleted);
            Debug.Log("Evaluation button: " + (allTasksCompleted ? "VISIBLE" : "HIDDEN") + " (currentTask: " + (int)currentTask + ")");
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
        errorDisplayEndTime = Time.time + 3f; // Display for 3 seconds
        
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
