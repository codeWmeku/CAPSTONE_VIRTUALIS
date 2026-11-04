using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;

public class Level4Manager : MonoBehaviour
{
    public enum TaskType
    {
        PlaceRouter1 = 1,
        PlaceRouter2 = 2,
        PlaceRouter3 = 3,
        PlacePC1 = 4,
        PlacePC2 = 5,
        PlacePC3 = 6,
        ConnectPC1 = 7,
        ConnectPC2 = 8,
        ConnectPC3 = 9,
        ConnectR1R2 = 10,
        ConnectR1R3 = 11,
        ConnectR2R3 = 12,
        ConfigureIPs = 13,
        TestPC1toPC2 = 14,
        TestPC1toPC3 = 15,
        SimulateFailure = 16,
        TestAfterFailure = 17
    }

    [SerializeField] private TextMeshProUGUI taskText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI checklistText;
    [SerializeField] private ScrollRect checklistScrollRect;
    
    [SerializeField] private Button routerButton;
    [SerializeField] private Button pcButton;
    [SerializeField] private Button stCableButton;
    [SerializeField] private Button coCableButton;
    [SerializeField] private Button configureButton;
    [SerializeField] private Button pingButton;
    [SerializeField] private Button evaluationButton;
    [SerializeField] private Button undoButton;  // Undo button for task reversal
    [SerializeField] private Button backButton;  // Back button to return to level selection
    
    [SerializeField] private GameObject levelCanvas;
    [SerializeField] private GameObject routerPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel4 pcConfigurationPanel;
    [SerializeField] private GameObject cableBgPanel;
    [SerializeField] private GameObject stCableIndicator;
    [SerializeField] private GameObject coCableIndicator;

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private TaskType currentTask = TaskType.PlaceRouter1;
    private bool[] completedTasks = new bool[17];
    
    private enum DeviceMode
    {
        None,
        PlacingRouter1,
        PlacingRouter2,
        PlacingRouter3,
        PlacingPC1,
        PlacingPC2,
        PlacingPC3
    }
    
    private DeviceMode currentMode = DeviceMode.None;
    private GameObject router1Device;
    private GameObject router2Device;
    private GameObject router3Device;
    private GameObject pc1Device;
    private GameObject pc2Device;
    private GameObject pc3Device;
    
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
            Debug.Log("CollisionChecker added to Level4Manager");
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
            LevelScorer.Instance.StartLevel(4);
            Debug.Log("Level 4 Scorer initialized");
        }

        Debug.Log("Level 4 Start complete");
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

        Debug.Log("AR initialized - Level 4 ready");
        arInitialized = true;

        flowController = FindAnyObjectByType<GameFlowController>();
        
        if (routerButton != null)
            routerButton.onClick.AddListener(OnRouterButtonClicked);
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
        Debug.Log("Level 4 initialized - Mesh Topology");
        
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
            case DeviceMode.PlacingRouter1:
                PlaceRouter1(hitPose);
                break;
            case DeviceMode.PlacingRouter2:
                PlaceRouter2(hitPose);
                break;
            case DeviceMode.PlacingRouter3:
                PlaceRouter3(hitPose);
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

    private void OnRouterButtonClicked()
    {
        if (isPlacementModeActive)
        {
            Debug.Log("Already in placement mode");
            return;
        }

        if (currentTask == TaskType.PlaceRouter1)
        {
            currentMode = DeviceMode.PlacingRouter1;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Router 1 placement mode active");
        }
        else if (currentTask == TaskType.PlaceRouter2)
        {
            currentMode = DeviceMode.PlacingRouter2;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Router 2 placement mode active");
        }
        else if (currentTask == TaskType.PlaceRouter3)
        {
            currentMode = DeviceMode.PlacingRouter3;
            isPlacementModeActive = true;
            placementModeStartTime = Time.time;
            Debug.Log("Router 3 placement mode active");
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
        bool isConfigurable = (currentTask == TaskType.ConfigureIPs || 
                               currentTask == TaskType.TestPC1toPC2 ||
                               currentTask == TaskType.TestPC1toPC3 ||
                               currentTask == TaskType.TestAfterFailure);

        if (!isConfigurable)
        {
            ShowValidationError("CONFIGURATION\nNot available for this task");
            Debug.Log($"Configuration called but current task is {currentTask}");
            return;
        }

        if (router1Device == null || router2Device == null || router3Device == null ||
            pc1Device == null || pc2Device == null || pc3Device == null)
        {
            ShowValidationError("CONFIGURATION ERROR\nAll devices must be placed first");
            return;
        }

        if (pcConfigurationPanel != null)
        {
            Debug.Log("Opening PC Configuration panel for task: " + currentTask);
            pcConfigurationPanel.OpenConfiguration(currentTask);
        }
        else
        {
            Debug.LogError("PC Configuration panel not found!");
        }
    }

    private void OnPingButtonClicked()
    {
        Debug.Log($"Ping button clicked for task: {currentTask}");

        if (pcConfigurationPanel == null)
        {
            Debug.LogError("PC Configuration panel not assigned!");
            ShowValidationError("PING ERROR\nConfiguration panel not found");
            return;
        }

        if (!AreAllDevicesConfigured())
        {
            ShowValidationError("PING ERROR\nAll 6 devices must be configured first");
            Debug.Log("Not all devices configured");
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

        // SPECIAL CASE: If we're ON ConfigureIPs task, handle device configuration undo only
        if (currentTask == TaskType.ConfigureIPs && pcConfigurationPanel != null)
        {
            Debug.Log("🔧 ON ConfigureIPs task - handling device configuration undo");
            
            // Check which devices are configured and undo the last one
            int[] configuredIndices = new int[3];
            for (int i = 0; i < 3; i++)
            {
                configuredIndices[i] = pcConfigurationPanel.IsDeviceConfigured(i) ? 1 : 0;
            }
            
            // Undo from device 3 → 2 → 1 (reverse order)
            for (int i = 2; i >= 0; i--)
            {
                if (configuredIndices[i] == 1)
                {
                    Debug.Log($"↶ Undoing Device {i + 1} (Device {i + 1} is saved)");
                    
                    // Clear this device's configuration
                    pcConfigurationPanel.ResetDeviceConfig(i);
                    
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

        // Undo device destruction
        if (taskToUndo == TaskType.PlaceRouter1 && router1Device != null)
        {
            Destroy(router1Device);
            router1Device = null;
            Debug.Log("✓ Router1 removed");
        }
        else if (taskToUndo == TaskType.PlaceRouter2 && router2Device != null)
        {
            Destroy(router2Device);
            router2Device = null;
            Debug.Log("✓ Router2 removed");
        }
        else if (taskToUndo == TaskType.PlaceRouter3 && router3Device != null)
        {
            Destroy(router3Device);
            router3Device = null;
            Debug.Log("✓ Router3 removed");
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
        // Undo cable connections
        else if (taskToUndo == TaskType.ConnectPC1 && cableManager != null && pc1Device != null && router1Device != null)
        {
            cableManager.RemoveConnectionsBetween(pc1Device, router1Device);
            Debug.Log("✓ PC1 → Router1 cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC2 && cableManager != null && pc2Device != null && router2Device != null)
        {
            cableManager.RemoveConnectionsBetween(pc2Device, router2Device);
            Debug.Log("✓ PC2 → Router2 cable removed");
        }
        else if (taskToUndo == TaskType.ConnectPC3 && cableManager != null && pc3Device != null && router3Device != null)
        {
            cableManager.RemoveConnectionsBetween(pc3Device, router3Device);
            Debug.Log("✓ PC3 → Router3 cable removed");
        }
        else if (taskToUndo == TaskType.ConnectR1R2 && cableManager != null && router1Device != null && router2Device != null)
        {
            cableManager.RemoveConnectionsBetween(router1Device, router2Device);
            Debug.Log("✓ Router1 → Router2 cable removed");
        }
        else if (taskToUndo == TaskType.ConnectR1R3 && cableManager != null && router1Device != null && router3Device != null)
        {
            cableManager.RemoveConnectionsBetween(router1Device, router3Device);
            Debug.Log("✓ Router1 → Router3 cable removed");
        }
        else if (taskToUndo == TaskType.ConnectR2R3 && cableManager != null && router2Device != null && router3Device != null)
        {
            cableManager.RemoveConnectionsBetween(router2Device, router3Device);
            Debug.Log("✓ Router2 → Router3 cable removed");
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
            // Reset level state
            ResetLevelState();
            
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

    public void ResetLevelState()
    {
        arInitialized = false;
        currentTask = TaskType.PlaceRouter1;
        currentMode = DeviceMode.None;
        isPlacementModeActive = false;
        
        completedTasks = new bool[17];
        
        if (router1Device != null) Destroy(router1Device);
        if (router2Device != null) Destroy(router2Device);
        if (router3Device != null) Destroy(router3Device);
        if (pc1Device != null) Destroy(pc1Device);
        if (pc2Device != null) Destroy(pc2Device);
        if (pc3Device != null) Destroy(pc3Device);
        router1Device = null;
        router2Device = null;
        router3Device = null;
        pc1Device = null;
        pc2Device = null;
        pc3Device = null;
        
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

        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
        }
        
        Debug.Log("Level 4 state fully reset");
    }

    public void ReinitializeUI()
    {
        Debug.Log("Reinitializing Level 4 UI");
        UpdateTaskUI();
        UpdateProgressUI();
        UpdatePortVisibility();
        
        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
        }
        
        Debug.Log("Level 4 UI reinitialized");
    }

    private void PlaceRouter1(Pose pose)
    {
        if (router1Device != null)
        {
            collisionChecker.UnregisterDevice(router1Device);
            Destroy(router1Device);
        }

        if (routerPrefab != null)
        {
            float routerRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, routerRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            router1Device = Instantiate(routerPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(router1Device);
            EnsureRouterPorts(router1Device);
            
            Debug.Log("Router 1 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlaceRouter2(Pose pose)
    {
        if (router2Device != null)
        {
            collisionChecker.UnregisterDevice(router2Device);
            Destroy(router2Device);
        }

        if (routerPrefab != null)
        {
            float routerRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, routerRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            router2Device = Instantiate(routerPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(router2Device);
            EnsureRouterPorts(router2Device);
            
            Debug.Log("Router 2 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlaceRouter3(Pose pose)
    {
        if (router3Device != null)
        {
            collisionChecker.UnregisterDevice(router3Device);
            Destroy(router3Device);
        }

        if (routerPrefab != null)
        {
            float routerRadius = 0.1f;
            if (!collisionChecker.CanPlaceDevice(pose.position, routerRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            router3Device = Instantiate(routerPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(router3Device);
            EnsureRouterPorts(router3Device);
            
            Debug.Log("Router 3 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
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
            float pcRadius = 0.08f;
            if (!collisionChecker.CanPlaceDevice(pose.position, pcRadius))
            {
                ShowValidationError("TOO CLOSE\nDevice too close to another");
                isPlacementModeActive = false;
                return;
            }

            pc1Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(pc1Device);
            EnsurePCPorts(pc1Device);
            
            Debug.Log("PC1 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlacePC2(Pose pose)
    {
        if (pc2Device != null)
        {
            collisionChecker.UnregisterDevice(pc2Device);
            Destroy(pc2Device);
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

            pc2Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(pc2Device);
            EnsurePCPorts(pc2Device);
            
            Debug.Log("PC2 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void PlacePC3(Pose pose)
    {
        if (pc3Device != null)
        {
            collisionChecker.UnregisterDevice(pc3Device);
            Destroy(pc3Device);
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

            pc3Device = Instantiate(pcPrefab, pose.position, pose.rotation);
            collisionChecker.RegisterDevice(pc3Device);
            EnsurePCPorts(pc3Device);
            
            Debug.Log("PC3 placed successfully");
            isPlacementModeActive = false;
            CompleteCurrentTask();
        }
    }

    private void EnsureRouterPorts(GameObject routerDevice)
    {
        if (routerDevice == null)
            return;

        Port[] existingPorts = routerDevice.GetComponentsInChildren<Port>();
        Debug.Log($"Router {routerDevice.name} has {existingPorts.Length} existing ports");

        EnsurePortExists(routerDevice, "Router_Port_Out");
        EnsurePortExists(routerDevice, "Router_Port_In");
        
        Debug.Log($"Router {routerDevice.name} initialized");
    }

    private void EnsurePCPorts(GameObject pcDevice)
    {
        if (pcDevice == null)
            return;

        Port[] existingPorts = pcDevice.GetComponentsInChildren<Port>();
        Debug.Log($"PC {pcDevice.name} has {existingPorts.Length} existing ports");

        EnsurePortExists(pcDevice, "PC_Port_In1");
    }

    private void EnsurePortExists(GameObject device, string portName)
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
        portObj.transform.localPosition = Vector3.zero;

        Port portComponent = portObj.AddComponent<Port>();
        portComponent.SetPortVisible(false);
        
        Debug.Log($"Created port {portName} on {device.name}");
    }

    private void CheckConnectionTasks()
    {
        if (cableManager == null)
            return;

        if (currentTask == TaskType.ConnectPC1)
        {
            if (pc1Device != null && router1Device != null && cableManager.IsPC1ToRouter1Connected())
            {
                Debug.Log("PC1 to Router1 connected");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC2)
        {
            if (pc2Device != null && router2Device != null && cableManager.IsPC2ToRouter2Connected())
            {
                Debug.Log("PC2 to Router2 connected");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectPC3)
        {
            if (pc3Device != null && router3Device != null && cableManager.IsPC3ToRouter3Connected())
            {
                Debug.Log("PC3 to Router3 connected");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectR1R2)
        {
            if (router1Device != null && router2Device != null && cableManager.IsRouter1ToRouter2Connected())
            {
                Debug.Log("Router1 to Router2 connected");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectR1R3)
        {
            if (router1Device != null && router3Device != null && cableManager.IsRouter1ToRouter3Connected())
            {
                Debug.Log("Router1 to Router3 connected");
                CompleteCurrentTask();
                return;
            }
        }

        if (currentTask == TaskType.ConnectR2R3)
        {
            if (router2Device != null && router3Device != null && cableManager.IsRouter2ToRouter3Connected())
            {
                Debug.Log("Router2 to Router3 connected");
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
            TaskType.PlaceRouter1 => "Place Router 1\n\n" +
                                     "Click the ROUTER button\n" +
                                     "Tap on the ground to place Router 1",
            
            TaskType.PlaceRouter2 => "Place Router 2\n\n" +
                                     "Click the ROUTER button\n" +
                                     "Tap on the ground to place Router 2",
            
            TaskType.PlaceRouter3 => "Place Router 3\n\n" +
                                     "Click the ROUTER button\n" +
                                     "Tap on the ground to place Router 3",
            
            TaskType.PlacePC1 => "Place PC 1\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 1",
            
            TaskType.PlacePC2 => "Place PC 2\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 2",
            
            TaskType.PlacePC3 => "Place PC 3\n\n" +
                                 "Click the PC button\n" +
                                 "Tap on the ground to place PC 3",
            
            TaskType.ConnectPC1 => "Connect PC 1 to Router 1\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC1 NIC Fa0/1\n" +
                                   "to Router1 Fa0/0",
            
            TaskType.ConnectPC2 => "Connect PC 2 to Router 2\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC2 NIC Fa0/1\n" +
                                   "to Router2 Fa0/0",
            
            TaskType.ConnectPC3 => "Connect PC 3 to Router 3\n\n" +
                                   "Select Straight-Through cable\n" +
                                   "Drag from PC3 NIC Fa0/1\n" +
                                   "to Router3 Fa0/0",
            
            TaskType.ConnectR1R2 => "Connect Router 1 to Router 2\n\n" +
                                    "Select Crossover cable\n" +
                                    "Drag from Router1 G0/1\n" +
                                    "to Router2 G0/1",
            
            TaskType.ConnectR1R3 => "Connect Router 1 to Router 3\n\n" +
                                    "Select Crossover cable\n" +
                                    "Drag from Router1 G0/2\n" +
                                    "to Router3 G0/1",
            
            TaskType.ConnectR2R3 => "Connect Router 2 to Router 3\n\n" +
                                    "Select Crossover cable\n" +
                                    "Drag from Router2 G0/2\n" +
                                    "to Router3 G0/2",
            
            TaskType.ConfigureIPs => GetConfigurationInstruction(),
            
            TaskType.TestPC1toPC2 => "Test PC1 to PC2 Connection\n\n" +
                                     "Open the configuration panel\n" +
                                     "Click the PING button\n\n" +
                                     "Expected Path:\n" +
                                     "PC1 → Router1 → Router2 → PC2\n" +
                                     "Target IP: 192.168.2.10",
            
            TaskType.TestPC1toPC3 => "Test PC1 to PC3 Connection\n\n" +
                                     "Open the configuration panel\n" +
                                     "Click the PING button\n\n" +
                                     "Expected Path:\n" +
                                     "PC1 → Router1 → Router3 → PC3\n" +
                                     "Target IP: 192.168.3.10",
            
            TaskType.SimulateFailure => "Simulate Network Failure\n\n" +
                                        "Router1 to Router2 connection\n" +
                                        "is being disabled...\n\n" +
                                        "Wait for system to complete...",
            
            TaskType.TestAfterFailure => "Test Failover Path\n\n" +
                                         "Open the configuration panel\n" +
                                         "Click the PING button\n\n" +
                                         "New Path (Failover):\n" +
                                         "PC1 → Router1 → Router3 → Router2 → PC2\n" +
                                         "Target IP: 192.168.2.10",
            
            _ => "✓ LEVEL 4 COMPLETE\n\n" +
                 "Successfully built and tested a\nMesh Topology network with failover redundancy!"
        };

        taskText.text = instruction;
        taskText.color = originalTaskTextColor;
        originalTaskInstruction = instruction;
        UpdateChecklistUI();
    }

    private string GetConfigurationInstruction()
    {
        if (pcConfigurationPanel == null)
            return "Click Configure button\nSet IP addresses for all devices";

        int deviceIndex = pcConfigurationPanel.GetCurrentDeviceIndex();
        
        string[] deviceLabels = new string[] 
        { 
            "Router 1", "Router 2", "Router 3", 
            "PC 1", "PC 2", "PC 3" 
        };
        
        string[] ipAddresses = new string[] 
        { 
            "192.168.1.1", "192.168.2.1", "192.168.3.1",
            "192.168.1.10", "192.168.2.10", "192.168.3.10"
        };
        
        int configuredCount = 0;
        for (int i = 0; i < 6; i++)
        {
            if (pcConfigurationPanel.IsDeviceConfigured(i))
                configuredCount++;
        }

        string deviceLabel = (deviceIndex < deviceLabels.Length) ? deviceLabels[deviceIndex] : "Device";
        string ipAddress = (deviceIndex < ipAddresses.Length) ? ipAddresses[deviceIndex] : "192.168.x.x";
        
        // Use gateway from PCConfigurationLevel4 instead of hardcoding
        string gateway = pcConfigurationPanel.GetGatewayDisplay(deviceIndex);

        return $"Click Configure button\n\nSet {deviceLabel}:\nIP: {ipAddress}\n{gateway}\n\nProgress: {configuredCount}/6 devices";
    }

    private void UpdateChecklistUI()
    {
        if (checklistText == null)
            return;

        string[] taskNames = new string[]
        {
            "Place Router 1",
            "Place Router 2", 
            "Place Router 3",
            "Place PC 1",
            "Place PC 2",
            "Place PC 3",
            "Connect PC1 to R1",
            "Connect PC2 to R2",
            "Connect PC3 to R3",
            "Connect R1 to R2",
            "Connect R1 to R3",
            "Connect R2 to R3",
            "Configure IPs",
            "Test PC1 to PC2",
            "Test PC1 to PC3",
            "Simulate Failure",
            "Test Failover Path"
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
        
        // Use a coroutine for smooth scrolling to the current task
        StartCoroutine(SmoothScrollToCurrentTask());
    }

    private System.Collections.IEnumerator SmoothScrollToCurrentTask()
    {
        yield return new WaitForEndOfFrame(); // Wait one frame for layout to update
        
        // Calculate scroll position based on current task with centered viewport
        int currentTaskLine = (int)currentTask - 1;
        float progress = (float)currentTaskLine / 16f; // 17 tasks = 16f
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

        if (configureButton != null)
        {
            bool showConfigureButton = (currentTask == TaskType.ConfigureIPs || 
                                       currentTask == TaskType.TestPC1toPC2 ||
                                       currentTask == TaskType.TestPC1toPC3 ||
                                       currentTask == TaskType.TestAfterFailure);
            configureButton.gameObject.SetActive(showConfigureButton);
        }

        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask > TaskType.TestAfterFailure;
            evaluationButton.gameObject.SetActive(allTasksCompleted);
        }

        if (pingButton != null)
        {
            bool showPingButton = (currentTask == TaskType.TestPC1toPC2 || 
                                  currentTask == TaskType.TestPC1toPC3 || 
                                  currentTask == TaskType.TestAfterFailure);
            pingButton.gameObject.SetActive(showPingButton);
        }

        switch (currentTask)
        {
            case TaskType.ConnectPC1:
                ShowPort(pc1Device, "PC_Port_In1");
                ShowPort(router1Device, "Router_Port_Out");
                break;
                
            case TaskType.ConnectPC2:
                ShowPort(pc2Device, "PC_Port_In1");
                ShowPort(router2Device, "Router_Port_Out");
                break;
                
            case TaskType.ConnectPC3:
                ShowPort(pc3Device, "PC_Port_In1");
                ShowPort(router3Device, "Router_Port_Out");
                break;

            case TaskType.ConnectR1R2:
                ShowPort(router1Device, "Router_Port_Out");
                ShowPort(router2Device, "Router_Port_In");
                break;
                
            case TaskType.ConnectR1R3:
                ShowPort(router1Device, "Router_Port_Out");
                ShowPort(router3Device, "Router_Port_In");
                break;
                
            case TaskType.ConnectR2R3:
                ShowPort(router2Device, "Router_Port_Out");
                ShowPort(router3Device, "Router_Port_In");
                break;
        }
    }

    private void HideAllPorts()
    {
        HideDevicePorts(router1Device);
        HideDevicePorts(router2Device);
        HideDevicePorts(router3Device);
        HideDevicePorts(pc1Device);
        HideDevicePorts(pc2Device);
        HideDevicePorts(pc3Device);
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

    private void ShowPort(GameObject device, string portName)
    {
        if (device == null)
            return;

        Port[] ports = device.GetComponentsInChildren<Port>();
        
        foreach (Port port in ports)
        {
            if (port.GetPortName().Trim() == portName.Trim())
            {
                port.SetPortVisible(true);
            }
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
        if ((int)currentTask < 18)
        {
            currentTask = (TaskType)((int)currentTask + 1);
            Debug.Log($"Advanced to Task {(int)currentTask}");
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
    }

    public TaskType GetCurrentTask() => currentTask;
    public GameObject GetRouter1Device() => router1Device;
    public GameObject GetRouter2Device() => router2Device;
    public GameObject GetRouter3Device() => router3Device;
    public GameObject GetPC1Device() => pc1Device;
    public GameObject GetPC2Device() => pc2Device;
    public GameObject GetPC3Device() => pc3Device;

    public bool AreAllDevicesConfigured()
    {
        return currentTask >= TaskType.TestPC1toPC2;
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
