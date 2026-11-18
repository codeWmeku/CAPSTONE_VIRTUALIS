﻿﻿﻿using UnityEngine;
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
        ConfigureRouters = 13,
        ConfigureIPs = 14,
        TestPC1toPC2 = 15,
        TestPC1toPC3 = 16,
        SimulateFailure = 17,
        TestAfterFailure = 18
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
    [SerializeField] private CableAnimationToggle cableAnimationToggle;
    [SerializeField] private Button undoButton;  // Undo button for task reversal
    [SerializeField] private Button backButton;  // Back button to return to level selection
    
    [SerializeField] private GameObject levelCanvas;
    [SerializeField] private GameObject routerPrefab;
    [SerializeField] private GameObject pcPrefab;
    [SerializeField] private PCConfigurationLevel4 pcConfigurationPanel;
    [SerializeField] private RouterConfigurationLevel4 routerConfigurationPanel;
    [SerializeField] private GameObject cableBgPanel;
    [SerializeField] private GameObject stCableIndicator;
    [SerializeField] private GameObject coCableIndicator;

    private ARInteractionHandler arInteractionHandler;
    private CableManager cableManager;
    private CollisionChecker collisionChecker;
    private TaskType currentTask = TaskType.PlaceRouter1;
    private bool[] completedTasks = new bool[18];
    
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
            Debug.Log("CollisionChecker added to Level4Manager");
        }

        rotationController = GetComponent<RotationSliderController>();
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
        if (configureButton != null)
        {
            configureButton.onClick.RemoveListener(OnConfigureButtonClicked);
            configureButton.onClick.AddListener(OnConfigureButtonClicked);
        }
        if (pingButton != null)
        {
            pingButton.onClick.RemoveListener(OnPingButtonClicked);
            pingButton.onClick.AddListener(OnPingButtonClicked);
        }
        if (evaluationButton != null)
        {
            evaluationButton.onClick.RemoveListener(OnEvaluationButtonClicked);
            evaluationButton.onClick.AddListener(OnEvaluationButtonClicked);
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
        // Route to the appropriate panel based on current task
        // Router config panel for tasks 1-13, PC config panel for tasks 14+
        if (currentTask <= TaskType.ConfigureRouters)
        {
            // Fallback: auto-find if Inspector reference is missing
            if (routerConfigurationPanel == null)
            {
                routerConfigurationPanel = FindAnyObjectByType<RouterConfigurationLevel4>(FindObjectsInactive.Include);
                Debug.Log(routerConfigurationPanel != null
                    ? "✓ RouterConfigurationLevel4 auto-found"
                    : "❌ RouterConfigurationLevel4 not found in scene!");
            }

            if (routerConfigurationPanel != null)
            {
                Debug.Log("Opening Router Configuration panel");
                routerConfigurationPanel.gameObject.SetActive(true);
                routerConfigurationPanel.OpenConfiguration();
            }
            else
            {
                Debug.LogError("Router Configuration panel not found!");
            }
            return;
        }

        // PC Configuration panel for ConfigureIPs and beyond
        // Fallback: auto-find if Inspector reference is missing
        if (pcConfigurationPanel == null)
        {
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel4>(FindObjectsInactive.Include);
            Debug.Log(pcConfigurationPanel != null
                ? "✓ PCConfigurationLevel4 auto-found"
                : "❌ PCConfigurationLevel4 not found in scene!");
        }

        if (pcConfigurationPanel != null)
        {
            Debug.Log("Opening PC Configuration panel for task: " + currentTask);
            pcConfigurationPanel.gameObject.SetActive(true);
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

        // Fallback: auto-find if Inspector reference is missing
        if (pcConfigurationPanel == null)
            pcConfigurationPanel = FindAnyObjectByType<PCConfigurationLevel4>(FindObjectsInactive.Include);

        if (pcConfigurationPanel == null)
        {
            Debug.LogError("PC Configuration panel not assigned!");
            ShowValidationError("PING ERROR\nConfiguration panel not found");
            return;
        }

        if (!AreAllDevicesConfigured())
        {
            ShowValidationError("PING ERROR\nAll devices must be configured first");
            Debug.Log("Not all devices configured");
            return;
        }

        // Open the panel for ping test display, then trigger the ping execution
        pcConfigurationPanel.gameObject.SetActive(true);
        pcConfigurationPanel.OpenConfiguration(currentTask);
        pcConfigurationPanel.OnPingButtonClicked();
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

        // SPECIAL CASE: If we're ON ConfigureRouters task, handle router configuration undo only
        if (currentTask == TaskType.ConfigureRouters)
        {
            Debug.Log("🔧 ON ConfigureRouters task - handling router configuration undo");

            // Try the dedicated router config panel first
            if (routerConfigurationPanel != null)
            {
                // Undo from Router 3 → 2 → 1 (reverse order)
                for (int i = 2; i >= 0; i--)
                {
                    if (routerConfigurationPanel.IsRouterConfigured(i))
                    {
                        Debug.Log($"↶ Undoing Router {i + 1}");

                        routerConfigurationPanel.ResetRouterConfig(i);

                        if (LevelScorer.Instance != null)
                        {
                            LevelScorer.Instance.AddError("↶ Undo used");
                            Debug.Log("📊 Score: -1 point for undo");
                        }

                        isUndoInProgress = false;
                        return;
                    }
                }

                ShowValidationError("❌ UNDO ERROR\nNo router configuration to undo");
                Debug.Log("⚠️ Cannot undo - no router configured yet");
                isUndoInProgress = false;
                return;
            }

            // Fallback to PCConfigurationLevel4 panel if router panel is not assigned
            if (pcConfigurationPanel != null)
            {
                for (int i = 3; i >= 1; i--)
                {
                    if (pcConfigurationPanel.IsDeviceConfigured(i))
                    {
                        Debug.Log($"↶ Undoing Router {i} (via PCConfig fallback)");
                        pcConfigurationPanel.ResetDeviceConfig(i);

                        if (LevelScorer.Instance != null)
                        {
                            LevelScorer.Instance.AddError("↶ Undo used");
                        }

                        isUndoInProgress = false;
                        return;
                    }
                }

                ShowValidationError("❌ UNDO ERROR\nNo router configuration to undo");
                isUndoInProgress = false;
                return;
            }

            ShowValidationError("❌ UNDO ERROR\nNo configuration panel found");
            isUndoInProgress = false;
            return;
        }

        // SPECIAL CASE: If we're ON ConfigureIPs task, handle PC configuration undo only
        if (currentTask == TaskType.ConfigureIPs && pcConfigurationPanel != null)
        {
            Debug.Log("🔧 ON ConfigureIPs task - handling PC configuration undo");

            // Undo from PC 3 → 2 → 1 (reverse order), using new PC indices 1-3
            for (int i = 3; i >= 1; i--)
            {
                if (pcConfigurationPanel.IsDeviceConfigured(i))
                {
                    Debug.Log($"↶ Undoing PC-{i:D2}");

                    pcConfigurationPanel.ResetDeviceConfig(i);

                    if (LevelScorer.Instance != null)
                    {
                        LevelScorer.Instance.AddError("↶ Undo used");
                    }

                    isUndoInProgress = false;
                    return;
                }
            }
            
            ShowValidationError("❌ UNDO ERROR\nNo PC configuration to undo");
            Debug.Log("⚠️ Cannot undo - no PC configured yet");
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
        
        completedTasks = new bool[18];
        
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
        
        // Reset label counters for the next level
        PrefabLabelManager.GetOrCreate().ResetLevel();

        // Deselect any device being rotated
        if (rotationController != null)
            rotationController.ForceDeselect();
        
        if (collisionChecker != null)
        {
            collisionChecker.ClearAllDevices();
        }
        
        if (cableManager != null)
        {
            cableManager.ClearAllConnections();
        }

        // Reset router configuration panel
        if (routerConfigurationPanel != null)
        {
            routerConfigurationPanel.ResetForRetry();
        }
        else
        {
            RouterConfigurationLevel4 routerConfig = FindAnyObjectByType<RouterConfigurationLevel4>(FindObjectsInactive.Include);
            if (routerConfig != null) routerConfig.ResetForRetry();
        }

        // Reset PC configuration panel
        if (pcConfigurationPanel != null)
        {
            pcConfigurationPanel.ResetForRetry();
        }
        else
        {
            PCConfigurationLevel4 pcConfig = FindAnyObjectByType<PCConfigurationLevel4>(FindObjectsInactive.Include);
            if (pcConfig != null) pcConfig.ResetForRetry();
        }

        if (evaluationButton != null)
        {
            evaluationButton.gameObject.SetActive(false);
        }
        if (cableAnimationToggle != null) cableAnimationToggle.Hide();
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

            router1Device = PlacementUtils.InstantiateOnSurface(routerPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(router1Device, "Router", 1);
            if (router1Device.GetComponent<RotationIndicator>() == null)
                router1Device.AddComponent<RotationIndicator>();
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

            router2Device = PlacementUtils.InstantiateOnSurface(routerPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(router2Device, "Router", 2);
            if (router2Device.GetComponent<RotationIndicator>() == null)
                router2Device.AddComponent<RotationIndicator>();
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

            router3Device = PlacementUtils.InstantiateOnSurface(routerPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(router3Device, "Router", 3);
            if (router3Device.GetComponent<RotationIndicator>() == null)
                router3Device.AddComponent<RotationIndicator>();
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

            pc1Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc1Device, "PC", 1);
            if (pc1Device.GetComponent<RotationIndicator>() == null)
                pc1Device.AddComponent<RotationIndicator>();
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

            pc2Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc2Device, "PC", 2);
            if (pc2Device.GetComponent<RotationIndicator>() == null)
                pc2Device.AddComponent<RotationIndicator>();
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

            pc3Device = PlacementUtils.InstantiateOnSurface(pcPrefab, pose.position, pose.rotation);
            PrefabLabelManager.GetOrCreate().Register(pc3Device, "PC", 3);
            if (pc3Device.GetComponent<RotationIndicator>() == null)
                pc3Device.AddComponent<RotationIndicator>();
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
            TaskType.PlaceRouter1 => "📋 WORK ORDER #L4-01\n" +
                                      "St. Helena Medical Center — Router 1\n\n" +
                                      "The hospital needs a fault-tolerant\n" +
                                      "mesh backbone so critical patient\n" +
                                      "data never drops if a link fails.\n" +
                                      "Start by placing the first router —\n" +
                                      "the core of the East Wing.\n\n" +
                                      "▶ Tap ROUTER, then tap the floor\n" +
                                      "  to position Router 1.",
            
            TaskType.PlaceRouter2 => "📋 WORK ORDER #L4-02\n" +
                                      "St. Helena Medical Center — Router 2\n\n" +
                                      "Router 1 is up. Place the second\n" +
                                      "router for the Central Wing.\n" +
                                      "This forms the first leg of the\n" +
                                      "mesh triangle between routers.\n\n" +
                                      "▶ Tap ROUTER, then tap the floor\n" +
                                      "  to position Router 2.",
            
            TaskType.PlaceRouter3 => "📋 WORK ORDER #L4-03\n" +
                                      "St. Helena Medical Center — Router 3\n\n" +
                                      "Last router — the West Wing node.\n" +
                                      "Once placed, the three routers\n" +
                                      "form a full mesh where each one\n" +
                                      "connects to the other two,\n" +
                                      "ensuring no single point of failure.\n\n" +
                                      "▶ Tap ROUTER, then tap the floor\n" +
                                      "  to position Router 3.",
            
            TaskType.PlacePC1 => "📋 WORK ORDER #L4-04\n" +
                                  "St. Helena Medical Center — PC 1\n\n" +
                                  "Routers are in place. Now add the\n" +
                                  "first workstation — a terminal in\n" +
                                  "the East Wing nurse station.\n" +
                                  "It will use IP 192.168.1.10 and\n" +
                                  "route through Router 1.\n\n" +
                                  "▶ Tap PC, then tap the floor\n" +
                                  "  to position PC 1.",
            
            TaskType.PlacePC2 => "📋 WORK ORDER #L4-05\n" +
                                  "St. Helena Medical Center — PC 2\n\n" +
                                  "East Wing is ready. Set up the\n" +
                                  "Central Wing nurse station terminal.\n" +
                                  "It will use IP 192.168.2.10 and\n" +
                                  "route through Router 2.\n\n" +
                                  "▶ Tap PC, then tap the floor\n" +
                                  "  to position PC 2.",
            
            TaskType.PlacePC3 => "📋 WORK ORDER #L4-06\n" +
                                  "St. Helena Medical Center — PC 3\n\n" +
                                  "Final workstation — West Wing\n" +
                                  "nurse station terminal.\n" +
                                  "It will use IP 192.168.3.10 and\n" +
                                  "route through Router 3.\n\n" +
                                  "▶ Tap PC, then tap the floor\n" +
                                  "  to position PC 3.",
            
            TaskType.ConnectPC1 => "📋 WORK ORDER #L4-07\n" +
                                    "Cabling: PC 1 → Router 1\n\n" +
                                    "All devices placed. Start wiring\n" +
                                    "the East Wing. PC-to-router links\n" +
                                    "use Straight-Through cable.\n\n" +
                                    "▶ Tap ST CABLE\n" +
                                    "  Drag from PC1 NIC Fa0/1\n" +
                                    "  to Router1 Fa0/0.",
            
            TaskType.ConnectPC2 => "📋 WORK ORDER #L4-08\n" +
                                    "Cabling: PC 2 → Router 2\n\n" +
                                    "East Wing is wired. Cable the\n" +
                                    "Central Wing link next.\n" +
                                    "Same cable type — Straight-Through.\n\n" +
                                    "▶ Tap ST CABLE\n" +
                                    "  Drag from PC2 NIC Fa0/1\n" +
                                    "  to Router2 Fa0/0.",
            
            TaskType.ConnectPC3 => "📋 WORK ORDER #L4-09\n" +
                                    "Cabling: PC 3 → Router 3\n\n" +
                                    "Central Wing done. Wire the last\n" +
                                    "PC-to-router link for the West Wing.\n" +
                                    "Once done all PCs have physical\n" +
                                    "links to their routers.\n\n" +
                                    "▶ Tap ST CABLE\n" +
                                    "  Drag from PC3 NIC Fa0/1\n" +
                                    "  to Router3 Fa0/0.",
            
            TaskType.ConnectR1R2 => "📋 WORK ORDER #L4-10\n" +
                                    "Mesh Link: Router 1 → Router 2\n\n" +
                                    "Now build the mesh backbone.\n" +
                                    "Router-to-router links use\n" +
                                    "Crossover cable. Start with the\n" +
                                    "East-to-Central inter-router link.\n\n" +
                                    "▶ Tap CO CABLE\n" +
                                    "  Drag from Router1 G0/1\n" +
                                    "  to Router2 G0/1.",
            
            TaskType.ConnectR1R3 => "📋 WORK ORDER #L4-11\n" +
                                    "Mesh Link: Router 1 → Router 3\n\n" +
                                    "First mesh leg is in. Connect\n" +
                                    "the East-to-West inter-router link.\n" +
                                    "This gives R1 two paths to reach\n" +
                                    "any point in the mesh.\n\n" +
                                    "▶ Tap CO CABLE\n" +
                                    "  Drag from Router1 G0/2\n" +
                                    "  to Router3 G0/1.",
            
            TaskType.ConnectR2R3 => "📋 WORK ORDER #L4-12\n" +
                                    "Mesh Link: Router 2 → Router 3\n\n" +
                                    "Final mesh link! Connect\n" +
                                    "Central-to-West. Now all three\n" +
                                    "routers form a full triangle —\n" +
                                    "traffic can reroute if any\n" +
                                    "single link goes down.\n\n" +
                                    "▶ Tap CO CABLE\n" +
                                    "  Drag from Router2 G0/2\n" +
                                    "  to Router3 G0/2.",
            
            TaskType.ConfigureRouters => "📋 WORK ORDER #L4-13\n" +
                                          "Router Config — Assign Gateway IPs\n\n" +
                                          "All cables are in. Log in to\n" +
                                          "each router via CLI and assign\n" +
                                          "a gateway IP on interface G0/0.\n" +
                                          "These IPs serve as default\n" +
                                          "gateways for the PCs on each subnet.\n\n" +
                                          "▶ Tap CONFIGURE\n" +
                                          "  CLI Steps per router:\n" +
                                          "  1. config t\n" +
                                          "  2. interface g0/0\n" +
                                          "  3. ip address 192.168.X.1 255.255.255.0\n" +
                                          "  4. Click SAVE\n\n" +
                                          "  Router 1: 192.168.1.1\n" +
                                          "  Router 2: 192.168.2.1\n" +
                                          "  Router 3: 192.168.3.1",
            
            TaskType.ConfigureIPs => "📋 WORK ORDER #L4-14\n" +
                                      "PC Config — Assign Station IPs\n\n" +
                                      "Router gateways are live. Now\n" +
                                      "assign static IPs and default\n" +
                                      "gateways to each workstation so\n" +
                                      "they can route through the mesh.\n\n" +
                                      "▶ Tap CONFIGURE\n" +
                                      "  PC1: 192.168.1.10  GW: 192.168.1.1\n" +
                                      "  PC2: 192.168.2.10  GW: 192.168.2.1\n" +
                                      "  PC3: 192.168.3.10  GW: 192.168.3.1\n" +
                                      "  Tap SAVE after each.",
            
            TaskType.TestPC1toPC2 => "📋 WORK ORDER #L4-15\n" +
                                      "Sign-Off Test — PC1 → PC2\n\n" +
                                      "Everything is wired and configured.\n" +
                                      "Verify cross-subnet routing by\n" +
                                      "pinging from PC1 to PC2 through\n" +
                                      "the mesh path: PC1 → R1 → R2 → PC2.\n\n" +
                                      "▶ Tap PING\n" +
                                      "  Target: 192.168.2.10\n" +
                                      "  Cables turn green = pass.",
            
            TaskType.TestPC1toPC3 => "📋 WORK ORDER #L4-16\n" +
                                      "Sign-Off Test — PC1 → PC3\n\n" +
                                      "First ping passed. Now test the\n" +
                                      "East-to-West path: PC1 → R1 → R3\n" +
                                      "→ PC3. This confirms the other\n" +
                                      "mesh leg routes correctly.\n\n" +
                                      "▶ Tap PING\n" +
                                      "  Target: 192.168.3.10\n" +
                                      "  Cables turn green = pass.",
            
            TaskType.SimulateFailure => "📋 WORK ORDER #L4-17\n" +
                                         "Fault Injection — R1 ↔ R2 Link Down\n\n" +
                                         "Both pings pass. Now the real test.\n" +
                                         "We're disabling the R1-R2 link to\n" +
                                         "simulate a cable cut. If the mesh\n" +
                                         "is built correctly, traffic will\n" +
                                         "reroute through R3 automatically.\n\n" +
                                         "▶ Wait for system to simulate\n" +
                                         "  the link failure...",
            
            TaskType.TestAfterFailure => "📋 WORK ORDER #L4-18\n" +
                                          "Failover Test — PC1 → PC2 (Rerouted)\n\n" +
                                          "R1-R2 is down. Ping PC1 to PC2\n" +
                                          "again. This time traffic must take\n" +
                                          "the failover path: PC1 → R1 → R3 →\n" +
                                          "R2 → PC2, proving mesh redundancy.\n\n" +
                                          "▶ Tap PING\n" +
                                          "  Target: 192.168.2.10\n" +
                                          "  Cables turn green = pass.",
            
            _ => "✅ TICKET CLOSED — Level 4 Done!\n\n" +
                 "St. Helena Medical Center now has\n" +
                 "a fully redundant mesh backbone.\n" +
                 "Patient data will keep flowing even\n" +
                 "if a link goes down.\n\n" +
                 "What you just built:\n" +
                 "  Mesh topology — 3 routers, 3 PCs\n" +
                 "  Subnets: 192.168.1/2/3.0/24\n" +
                 "  Failover verified via R3\n\n" +
                 "▶ Tap EVALUATION to finish."
        };

        taskText.text = instruction;
        taskText.color = originalTaskTextColor;
        originalTaskInstruction = instruction;
        UpdateChecklistUI();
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
            "Configure Routers",
            "Configure PCs",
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
                checklist += $"<color=green>{CHECKED} {STRIKETHROUGH}{taskNames[i]}{END_STRIKETHROUGH}</color>\n";
            }
            else
            {
                checklist += $"{UNCHECKED} {taskNames[i]}\n";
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
        float progress = (float)currentTaskLine / 17f; // 18 tasks = 17f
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
            // Only show configure button from ConfigureRouters (Task 13) onwards
            configureButton.gameObject.SetActive(currentTask >= TaskType.ConfigureRouters);
        }

        if (evaluationButton != null)
        {
            bool allTasksCompleted = currentTask > TaskType.TestAfterFailure;
            evaluationButton.gameObject.SetActive(allTasksCompleted);
            if (cableAnimationToggle != null)
            {
                if (allTasksCompleted) cableAnimationToggle.Show();
                else                   cableAnimationToggle.Hide();
            }
        }

        if (pingButton != null)
        {
            // Ping button only for ping test tasks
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
        if ((int)currentTask < 19)
        {
            currentTask = (TaskType)((int)currentTask + 1);
            Debug.Log($"Advanced to Task {(int)currentTask}");
            UpdateTaskUI();
            UpdateProgressUI();
            UpdatePortVisibility();

            // AUTO-OPEN: Task 13 (ConfigureRouters) — handled by the Configure button only
            // AUTO-OPEN: Task 14 (ConfigureIPs) — handled by the Configure button only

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