using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// UNIFIED GAME FLOW CONTROLLER
/// Manages navigation between panels:
/// Loading Panel → Main Menu Panel → Level Selection Panel → Level Gameplay
/// 
/// LoadingScreen.cs handles all loading animation internally.
/// GameFlowController only handles:
/// - Show/hide panels based on user actions
/// - Level activation/deactivation
/// - Button routing
/// - Transition from Loading to Main Menu when user taps
/// </summary>
public class GameFlowController : MonoBehaviour
{
    [Header("UI Panels (GameObjects inside GameUI Canvas)")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject levelSelectionPanel;
    [SerializeField] private EvaluationPanelController evaluationPanelController;  // Reference to evaluation panel controller

    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;

    [Header("Level Selection")]
    [SerializeField] private TaskCardUI[] levelCards;
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private Button backButton;
    [SerializeField] private CardVisualSet cardVisuals;

    [Header("Level Canvases")]
    [SerializeField] private GameObject level1Canvas;
    [SerializeField] private GameObject level2Canvas;
    [SerializeField] private GameObject level3Canvas;
    [SerializeField] private GameObject level4Canvas;
    [SerializeField] private GameObject level5Canvas;

    // Level managers
    private Level1Manager level1Manager;
    private Level2Manager level2Manager;
    private Level3Manager level3Manager;
    private Level4Manager level4Manager;
    private Level5Manager level5Manager;
    private int currentActiveLevelId = 0;

    private void Awake()
    {
        // ── Performance optimizations (safe, no gameplay impact) ──────────────
        // Cap frame rate to prevent GPU from running at max speed (reduces heat).
        Application.targetFrameRate = 60;
        // Disable verbose logging in release builds (reduces per-frame CPU overhead).
#if !UNITY_EDITOR
        Debug.unityLogger.logEnabled = false;
#endif
        // Reduce GPU workload (no visual change in AR — models are simple lit meshes).
        QualitySettings.vSyncCount    = 0;                       // we cap FPS ourselves
        QualitySettings.pixelLightCount = 0;                      // no per-pixel lights needed
        QualitySettings.shadows       = ShadowQuality.Disable;   // no shadows in AR
        QualitySettings.antiAliasing  = 0;                        // skip AA on mobile
        // Prevent screen from sleeping during AR gameplay.
        Screen.sleepTimeout          = SleepTimeout.NeverSleep;
        // Disable backface raycasting (saves raycast computation, not needed here).
        Physics.queriesHitBackfaces   = false;

        GameState.InitializeIfNeeded();
    }

    private void Start()
    {
        // Find level managers (should be disabled at start)
        level1Manager = FindAnyObjectByType<Level1Manager>();
        level2Manager = FindAnyObjectByType<Level2Manager>();
        level3Manager = FindAnyObjectByType<Level3Manager>();
        level4Manager = FindAnyObjectByType<Level4Manager>();
        level5Manager = FindAnyObjectByType<Level5Manager>();

        if (level1Manager != null)
            level1Manager.enabled = false;
        if (level2Manager != null)
            level2Manager.enabled = false;
        if (level3Manager != null)
            level3Manager.enabled = false;
        if (level4Manager != null)
            level4Manager.enabled = false;
        if (level5Manager != null)
            level5Manager.enabled = false;

        // Find evaluation panel controller if not assigned in inspector
        if (evaluationPanelController == null)
        {
            evaluationPanelController = FindAnyObjectByType<EvaluationPanelController>();
            if (evaluationPanelController != null)
                Debug.Log("✓ EvaluationPanelController found automatically");
            else
                Debug.LogError("✗ EvaluationPanelController not found in scene!");
        }
        else
        {
            Debug.Log("✓ EvaluationPanelController assigned via Inspector");
        }

        // Initialize UI panels: show loading, hide others
        ShowPanel(loadingPanel);
        HidePanel(mainMenuPanel);
        HidePanel(levelSelectionPanel);

        // Subscribe to Main Menu buttons
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayClicked);

        // Subscribe to level buttons
        if (levelButtons != null && levelButtons.Length > 0)
        {
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int levelId = i + 1;
                if (levelButtons[i] != null)
                {
                    levelButtons[i].onClick.AddListener(() => OnLevelSelected(levelId));
                    Debug.Log($"✓ Level {levelId} button subscribed");
                }
            }
        }

        // Subscribe to back button
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackFromLevelSelection);
            Debug.Log("✓ Back button subscribed");
        }

        Debug.Log("✓ GameFlowController initialized - LoadingScreen.cs will call OnLoadingComplete()");
    }

    // ===== LOADING PANEL → MAIN MENU =====

    /// <summary>
    /// Called by LoadingScreen.cs via UnityEvent when loading is complete and user taps
    /// This transitions from Loading Panel to Main Menu Panel
    /// 
    /// In LoadingScreen.cs, set the onLoadComplete callback to call this method:
    /// GameFlowManager.GameFlowController.OnLoadingComplete()
    /// </summary>
    public void OnLoadingComplete()
    {
        Debug.Log("✓ Loading complete (from LoadingScreen) - transitioning to Main Menu");
        HidePanel(loadingPanel);
        ShowPanel(mainMenuPanel);
    }

    // ===== MAIN MENU FLOW =====

    private void OnPlayClicked()
    {
        Debug.Log("▶ Play clicked - showing Level Selection");
        HidePanel(mainMenuPanel);
        ShowPanel(levelSelectionPanel);
        
        // Refresh level card visuals to show locked/unlocked states
        RefreshLevelCardStates();
    }

    private void RefreshLevelCardStates()
    {
        if (levelCards == null || levelCards.Length == 0)
        {
            Debug.LogWarning("⚠️ No level cards assigned!");
            return;
        }

        for (int i = 0; i < levelCards.Length; i++)
        {
            if (levelCards[i] == null)
                continue;

            int levelId = i + 1;
            bool isUnlocked = GameState.IsLevelUnlocked(levelId);
            bool isCompleted = GameState.IsLevelCompleted(levelId);

            // Update button interactable state
            if (levelButtons != null && i < levelButtons.Length && levelButtons[i] != null)
            {
                levelButtons[i].interactable = isUnlocked;
            }

            // Update card visual state (pass CardVisualSet for number background and text colors)
            levelCards[i].SetState(isUnlocked, isCompleted, cardVisuals);

            Debug.Log($"[LevelSelection] Level {levelId}: Unlocked={isUnlocked}, Completed={isCompleted}");
        }
    }

    // ===== LEVEL SELECTION FLOW =====

    /// <summary>
    /// Called by LevelSelectionController when a level button is clicked
    /// LevelSelectionController handles button clicks, GameFlowController handles level activation
    /// </summary>
    public void OnLevelSelected(int levelId)
    {
        Debug.Log($"📍 OnLevelSelected called with levelId: {levelId}");
        
        if (!GameState.IsLevelUnlocked(levelId))
        {
            Debug.LogWarning($"❌ Level {levelId} is locked!");
            return;
        }

        Debug.Log($"🎮 Level {levelId} selected");
        GameState.SavePlayerLocation($"Level_{levelId}", levelId);
        
        // Save current level to SessionManager
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.SetCurrentLevel(levelId);
            Debug.Log($"✓ SessionManager: Saved current level {levelId}");
        }

        // CRITICAL: Always reset LevelScorer when a level is selected from the menu
        // This ensures the level starts fresh from 0%, regardless of:
        // - Whether it was previously completed
        // - Whether it's being replayed
        // - Whether a different level was active before
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.Reset();
            Debug.Log("✓ LevelScorer reset for fresh level start");
        }

        // Deactivate previous level if any
        if (currentActiveLevelId > 0)
        {
            Debug.Log($"   Deactivating previous level {currentActiveLevelId}");
            DeactivateLevel(currentActiveLevelId);
        }

        // Hide UI and activate the selected level
        HidePanel(levelSelectionPanel);
        ActivateLevel(levelId);
        currentActiveLevelId = levelId;
        
        Debug.Log($"   ✓ Now at Level {currentActiveLevelId} - Fresh start from 0%");
    }

    public void OnBackFromLevelSelection()
    {
        Debug.Log("◀ Back from Level Selection - showing Main Menu");
        HidePanel(levelSelectionPanel);
        ShowPanel(mainMenuPanel);
    }

    // ===== LEVEL ACTIVATION/DEACTIVATION =====

    private void ActivateLevel(int levelId)
    {
        Debug.Log($"▶️ Activating Level {levelId}...");
        Debug.Log($"   level1Canvas assigned: {level1Canvas != null}");
        Debug.Log($"   level2Canvas assigned: {level2Canvas != null}");
        Debug.Log($"   level3Canvas assigned: {level3Canvas != null}");
        Debug.Log($"   level4Canvas assigned: {level4Canvas != null}");
        Debug.Log($"   level5Canvas assigned: {level5Canvas != null}");
        Debug.Log($"   level1Manager assigned: {level1Manager != null}");
        Debug.Log($"   level2Manager assigned: {level2Manager != null}");
        Debug.Log($"   level3Manager assigned: {level3Manager != null}");
        Debug.Log($"   level4Manager assigned: {level4Manager != null}");
        Debug.Log($"   level5Manager assigned: {level5Manager != null}");

        // CRITICAL: Reset LevelScorer when activating a new level (if not already reset)
        // This prevents old evaluation data from showing up
        // BUT: Don't reset on the first activation - let StartLevel() be called first
        if (LevelScorer.Instance != null)
        {
            var currentData = LevelScorer.Instance.GetCurrentData();
            // Only reset if:
            // 1. We have valid data (levelNumber != 0)
            // 2. We're switching to a DIFFERENT level
            if (currentData.levelNumber != 0 && currentData.levelNumber != levelId)
            {
                Debug.Log("Switching from Level " + currentData.levelNumber + " to Level " + levelId);
                LevelScorer.Instance.Reset();
                // After reset, we'll call StartLevel in the level manager's Start()
            }
            // If levelNumber is 0 or we're activating the same level, don't reset
            // The level manager will call StartLevel() in its Start() method
        }

        // Deactivate all level canvases first
        if (level1Canvas != null) level1Canvas.SetActive(false);
        if (level2Canvas != null) level2Canvas.SetActive(false);
        if (level3Canvas != null) level3Canvas.SetActive(false);
        if (level4Canvas != null) level4Canvas.SetActive(false);
        if (level5Canvas != null) level5Canvas.SetActive(false);

        switch (levelId)
        {
            case 1:
                // IMPORTANT: Activate canvas and manager FIRST, then reset state
                // This allows Start() to run and call StartLevel() BEFORE ResetLevelState() is called
                if (level1Canvas != null)
                {
                    level1Canvas.SetActive(true);
                    Debug.Log("✓ Level 1 Canvas activated");
                }
                else
                {
                    Debug.LogError("❌ level1Canvas is null!");
                }
                
                if (level1Manager != null)
                {
                    level1Manager.enabled = true;
                    Debug.Log("✓ Level 1 Manager activated - Start() will initialize LevelScorer");
                }
                else
                {
                    Debug.LogError("❌ Level1Manager is null!");
                }
                
                // Reset state when loading from level selection (fresh start or replay)
                if (level1Manager != null)
                {
                    level1Manager.ResetLevelState();
                    level1Manager.ReinitializeUI();
                    Debug.Log("✓ Level 1 state reset and UI reinitialized for fresh start");
                }
                break;

            case 2:
                // Activate canvas and manager FIRST
                if (level2Canvas != null)
                {
                    level2Canvas.SetActive(true);
                    Debug.Log("✓ Level 2 Canvas activated");
                }
                else
                {
                    Debug.LogError("❌ level2Canvas is null!");
                }
                
                if (level2Manager != null)
                {
                    level2Manager.enabled = true;
                    Debug.Log("✓ Level 2 Manager activated - Start() will initialize LevelScorer");
                }
                else
                {
                    Debug.LogError("❌ Level2Manager is null!");
                }
                
                // Reset state when loading from level selection (fresh start or replay)
                if (level2Manager != null)
                {
                    level2Manager.ResetLevelState();
                    level2Manager.ReinitializeUI();
                    Debug.Log("✓ Level 2 state reset and UI reinitialized for fresh start");
                }
                break;

            case 3:
                // Activate canvas and manager FIRST
                if (level3Canvas != null)
                {
                    level3Canvas.SetActive(true);
                    Debug.Log("✓ Level 3 Canvas activated");
                }
                else
                {
                    Debug.LogError("❌ level3Canvas is null!");
                }
                
                if (level3Manager != null)
                {
                    level3Manager.enabled = true;
                    Debug.Log("✓ Level 3 Manager activated - Start() will initialize LevelScorer");
                }
                else
                {
                    Debug.LogError("❌ Level3Manager is null!");
                }
                
                // Reset state when loading from level selection (fresh start or replay)
                if (level3Manager != null)
                {
                    level3Manager.ResetLevelState();
                    level3Manager.ReinitializeUI();
                    Debug.Log("✓ Level 3 state reset and UI reinitialized for fresh start");
                }
                break;

            case 4:
                // Activate canvas and manager FIRST
                if (level4Canvas != null)
                {
                    level4Canvas.SetActive(true);
                    Debug.Log("✓ Level 4 Canvas activated");
                }
                else
                {
                    Debug.LogError("❌ level4Canvas is null!");
                }
                
                if (level4Manager != null)
                {
                    level4Manager.enabled = true;
                    Debug.Log("✓ Level 4 Manager activated - Start() will initialize LevelScorer");
                }
                else
                {
                    Debug.LogError("❌ Level4Manager is null!");
                }
                
                // Reset state when loading from level selection (fresh start or replay)
                if (level4Manager != null)
                {
                    level4Manager.ResetLevelState();
                    level4Manager.ReinitializeUI();
                    Debug.Log("✓ Level 4 state reset and UI reinitialized for fresh start");
                }
                break;

            case 5:
                // Activate canvas and manager FIRST
                if (level5Canvas != null)
                {
                    level5Canvas.SetActive(true);
                    Debug.Log("✓ Level 5 Canvas activated");
                }
                else
                {
                    Debug.LogError("❌ level5Canvas is null!");
                }
                
                if (level5Manager != null)
                {
                    level5Manager.enabled = true;
                    Debug.Log("✓ Level 5 Manager activated - Start() will initialize LevelScorer");
                }
                else
                {
                    Debug.LogError("❌ Level5Manager is null!");
                }
                
                // Reset state when loading from level selection (fresh start or replay)
                if (level5Manager != null)
                {
                    level5Manager.ResetLevelState();
                    level5Manager.ReinitializeUI();
                    Debug.Log("✓ Level 5 state reset and UI reinitialized for fresh start");
                }
                break;

            default:
                Debug.LogError($"❌ Unknown level ID: {levelId}");
                break;
        }
    }

    private void DeactivateLevel(int levelId)
    {
        Debug.Log($"⏹️ Deactivating Level {levelId}...");

        switch (levelId)
        {
            case 1:
                if (level1Manager != null)
                {
                    // Reset state and clean up before disabling
                    level1Manager.ResetLevelState();
                    level1Manager.enabled = false;
                    Debug.Log("✓ Level 1 Manager deactivated (state reset)");
                }
                if (level1Canvas != null)
                {
                    level1Canvas.SetActive(false);
                    Debug.Log("✓ Level 1 Canvas deactivated");
                }
                break;

            case 2:
                if (level2Manager != null)
                {
                    // Reset state and clean up before disabling
                    level2Manager.ResetLevelState();
                    level2Manager.enabled = false;
                    Debug.Log("✓ Level 2 Manager deactivated (state reset)");
                }
                if (level2Canvas != null)
                {
                    level2Canvas.SetActive(false);
                    Debug.Log("✓ Level 2 Canvas deactivated");
                }
                break;

            case 3:
                if (level3Manager != null)
                {
                    // Reset state and clean up before disabling
                    level3Manager.ResetLevelState();
                    level3Manager.enabled = false;
                    Debug.Log("✓ Level 3 Manager deactivated (state reset)");
                }
                if (level3Canvas != null)
                {
                    level3Canvas.SetActive(false);
                    Debug.Log("✓ Level 3 Canvas deactivated");
                }
                break;

            case 4:
                if (level4Manager != null)
                {
                    // Reset state and clean up before disabling
                    level4Manager.ResetLevelState();
                    level4Manager.enabled = false;
                    Debug.Log("✓ Level 4 Manager deactivated (state reset)");
                }
                if (level4Canvas != null)
                {
                    level4Canvas.SetActive(false);
                    Debug.Log("✓ Level 4 Canvas deactivated");
                }
                break;

            case 5:
                if (level5Manager != null)
                {
                    // Reset state and clean up before disabling
                    level5Manager.ResetLevelState();
                    level5Manager.enabled = false;
                    Debug.Log("✓ Level 5 Manager deactivated (state reset)");
                }
                if (level5Canvas != null)
                {
                    level5Canvas.SetActive(false);
                    Debug.Log("✓ Level 5 Canvas deactivated");
                }
                break;
        }
    }

    // ===== PUBLIC CALLBACKS (called from Level Managers) =====

    public void RetryCurrentLevel()
    {
        Debug.Log($"🔄 Retrying Level {currentActiveLevelId}...");
        
        if (currentActiveLevelId <= 0)
        {
            Debug.LogWarning("❌ No active level to retry!");
            return;
        }
        
        // CRITICAL: Reset LevelScorer BEFORE resetting level state
        if (LevelScorer.Instance != null)
        {
            LevelScorer.Instance.Reset();
            Debug.Log("✓ LevelScorer reset for retry");
            
            // RE-START the level scorer with correct level number
            LevelScorer.Instance.StartLevel(currentActiveLevelId);
            Debug.Log($"✓ LevelScorer re-initialized for Level {currentActiveLevelId}");
        }
        
        // Reset the current level (destroys prefabs, resets state)
        if (currentActiveLevelId == 1 && level1Manager != null)
        {
            level1Manager.ResetLevelState();
            Debug.Log("✓ Level 1 state reset for retry");
        }
        else if (currentActiveLevelId == 2 && level2Manager != null)
        {
            level2Manager.ResetLevelState();
            Debug.Log("✓ Level 2 state reset for retry");
        }
        else if (currentActiveLevelId == 3 && level3Manager != null)
        {
            level3Manager.ResetLevelState();
            Debug.Log("✓ Level 3 state reset for retry");
        }
        else if (currentActiveLevelId == 4 && level4Manager != null)
        {
            level4Manager.ResetLevelState();
            Debug.Log("✓ Level 4 state reset for retry");
        }
        else if (currentActiveLevelId == 5 && level5Manager != null)
        {
            level5Manager.ResetLevelState();
            Debug.Log("✓ Level 5 state reset for retry");
        }
        
        // Re-activate the level canvas and manager
        if (currentActiveLevelId == 1)
        {
            if (level1Canvas != null)
            {
                level1Canvas.SetActive(true);
                Debug.Log("✓ Level 1 Canvas re-activated");
            }
            if (level1Manager != null)
            {
                // Reinitialize UI first before re-enabling
                level1Manager.ReinitializeUI();
                
                // Disable and re-enable to trigger Start() again
                level1Manager.enabled = false;
                level1Manager.enabled = true;
                Debug.Log("✓ Level 1 Manager re-enabled for retry");
            }
        }
        else if (currentActiveLevelId == 2)
        {
            if (level2Canvas != null)
            {
                level2Canvas.SetActive(true);
                Debug.Log("✓ Level 2 Canvas re-activated");
            }
            if (level2Manager != null)
            {
                // Reinitialize UI first before re-enabling
                level2Manager.ReinitializeUI();
                
                // Disable and re-enable to trigger Start() again
                level2Manager.enabled = false;
                level2Manager.enabled = true;
                Debug.Log("✓ Level 2 Manager re-enabled for retry");
            }
        }
        else if (currentActiveLevelId == 3)
        {
            if (level3Canvas != null)
            {
                level3Canvas.SetActive(true);
                Debug.Log("✓ Level 3 Canvas re-activated");
            }
            if (level3Manager != null)
            {
                // Reinitialize UI first before re-enabling
                level3Manager.ReinitializeUI();
                
                // Disable and re-enable to trigger Start() again
                level3Manager.enabled = false;
                level3Manager.enabled = true;
                Debug.Log("✓ Level 3 Manager re-enabled for retry");
            }
        }
        else if (currentActiveLevelId == 4)
        {
            if (level4Canvas != null)
            {
                level4Canvas.SetActive(true);
                Debug.Log("✓ Level 4 Canvas re-activated");
            }
            if (level4Manager != null)
            {
                // Reinitialize UI first before re-enabling
                level4Manager.ReinitializeUI();
                
                // Disable and re-enable to trigger Start() again
                level4Manager.enabled = false;
                level4Manager.enabled = true;
                Debug.Log("✓ Level 4 Manager re-enabled for retry");
            }
        }
        else if (currentActiveLevelId == 5)
        {
            if (level5Canvas != null)
            {
                level5Canvas.SetActive(true);
                Debug.Log("✓ Level 5 Canvas re-activated");
            }
            if (level5Manager != null)
            {
                // Reinitialize UI first before re-enabling
                level5Manager.ReinitializeUI();
                
                // Disable and re-enable to trigger Start() again
                level5Manager.enabled = false;
                level5Manager.enabled = true;
                Debug.Log("✓ Level 5 Manager re-enabled for retry");
            }
        }
        
        Debug.Log($"✓ Level {currentActiveLevelId} retrying - canvas reactivated, UI reset to Task 1");
    }

    public void ReturnToMainMenu()
    {
        Debug.Log("◀ Returning to Main Menu from Level...");
        
        // Hide evaluation panel if visible
        if (evaluationPanelController != null)
        {
            evaluationPanelController.HideEvaluation();
            Debug.Log("✓ Evaluation panel hidden");
        }
        
        if (currentActiveLevelId > 0)
        {
            DeactivateLevel(currentActiveLevelId);
            currentActiveLevelId = 0;
        }
        HideAllLevelCanvases();
        ShowPanel(mainMenuPanel);
    }

    public void ReturnToLevelSelection()
    {
        Debug.Log("◀ Returning to Level Selection from Level...");
        Debug.Log($"  levelSelectionPanel assigned: {levelSelectionPanel != null}");
        Debug.Log($"  currentActiveLevelId: {currentActiveLevelId}");
        
        // FIRST: Hide evaluation panel if visible
        if (evaluationPanelController != null)
        {
            evaluationPanelController.HideEvaluation();
            Debug.Log("✓ Evaluation panel hidden");
        }
        else
        {
            Debug.LogWarning("⚠️ evaluationPanelController is NULL");
        }
        
        // SECOND: Hide all level canvases FIRST (before deactivating manager)
        Debug.Log("  Hiding all level canvases...");
        HideAllLevelCanvases();
        
        // THIRD: Deactivate the current level manager (this will reset state)
        if (currentActiveLevelId > 0)
        {
            Debug.Log($"  Deactivating level {currentActiveLevelId}");
            // Only call DeactivateLevel to reset the manager, but canvas is already hidden
            switch (currentActiveLevelId)
            {
                case 1:
                    if (level1Manager != null)
                    {
                        level1Manager.ResetLevelState();
                        level1Manager.enabled = false;
                        Debug.Log("✓ Level 1 Manager deactivated");
                    }
                    break;
                case 2:
                    if (level2Manager != null)
                    {
                        level2Manager.ResetLevelState();
                        level2Manager.enabled = false;
                        Debug.Log("✓ Level 2 Manager deactivated");
                    }
                    break;
                case 3:
                    if (level3Manager != null)
                    {
                        level3Manager.ResetLevelState();
                        level3Manager.enabled = false;
                        Debug.Log("✓ Level 3 Manager deactivated");
                    }
                    break;
                case 4:
                    if (level4Manager != null)
                    {
                        level4Manager.ResetLevelState();
                        level4Manager.enabled = false;
                        Debug.Log("✓ Level 4 Manager deactivated");
                    }
                    break;
                case 5:
                    if (level5Manager != null)
                    {
                        level5Manager.ResetLevelState();
                        level5Manager.enabled = false;
                        Debug.Log("✓ Level 5 Manager deactivated");
                    }
                    break;
            }
            currentActiveLevelId = 0;
        }
        
        // FOURTH: Show level selection panel
        Debug.Log("  Showing level selection panel...");
        ShowPanel(levelSelectionPanel);
        
        // FIFTH: Refresh level card states
        Debug.Log("  Refreshing level card states...");
        RefreshLevelCardStates();
        
        Debug.Log("✓ ReturnToLevelSelection complete");
    }

    // ===== EVALUATION FLOW =====

    /// <summary>
    /// Called when evaluation button is clicked during gameplay
    /// Finalizes scoring and shows evaluation panel
    /// </summary>
    public void OnEvaluationButtonClicked()
    {
        Debug.Log("📊 GameFlowController: Evaluation button clicked - finalizing results...");
        
        // Get and save the evaluation data NOW before anything gets disabled
        LevelScorer.LevelEvaluationData savedData = null;
        
        Debug.Log("📊 Checking LevelScorer...");
        if (LevelScorer.Instance != null)
        {
            Debug.Log("✓ LevelScorer.Instance exists");
            bool isActive = LevelScorer.Instance.IsLevelActive();
            Debug.Log("📊 LevelScorer.IsLevelActive: " + isActive);
            
            if (isActive)
            {
                savedData = LevelScorer.Instance.CompleteLevel();
                Debug.Log("✓ Level completed - Score: " + (savedData != null ? savedData.totalScore.ToString() : "NULL"));
            }
            else
            {
                Debug.Log("⚠️ Level not active, getting current data anyway...");
                savedData = LevelScorer.Instance.GetCurrentData();
            }
        }
        else
        {
            Debug.LogError("✗ LevelScorer.Instance is NULL!");
        }
        
        // Hide level gameplay
        Debug.Log("📊 Hiding level canvases...");
        HideAllLevelCanvases();
        
        // Show evaluation panel
        if (evaluationPanelController != null)
        {
            Debug.Log("✓ EvaluationPanelController found");
            
            // Pass the saved data to the evaluation panel
            if (savedData != null)
            {
                evaluationPanelController.StoreEvaluationData(savedData);
                Debug.Log("✓ Data stored in EvaluationPanelController - Score: " + savedData.totalScore + ", Errors: " + savedData.errorCount);
            }
            else
            {
                Debug.LogError("✗ savedData is NULL - cannot store!");
            }
            
            Debug.Log("📊 Calling ShowEvaluation()...");
            evaluationPanelController.ShowEvaluation();
            Debug.Log("✓ Evaluation Panel shown");
        }
        else
        {
            Debug.LogError("✗ EvaluationPanelController not found!");
        }
    }

    // ===== PANEL VISIBILITY HELPERS =====

    private void ShowPanel(GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogWarning("⚠️ Trying to show null panel!");
            return;
        }
        panel.SetActive(true);
        Debug.Log($"✓ Panel shown: {panel.name}");
    }

    private void HidePanel(GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogWarning("⚠️ Trying to hide null panel!");
            return;
        }
        panel.SetActive(false);
        Debug.Log($"✓ Panel hidden: {panel.name}");
    }

    private void HideAllLevelCanvases()
    {
        if (level1Canvas != null) level1Canvas.SetActive(false);
        if (level2Canvas != null) level2Canvas.SetActive(false);
        if (level3Canvas != null) level3Canvas.SetActive(false);
        if (level4Canvas != null) level4Canvas.SetActive(false);
        if (level5Canvas != null) level5Canvas.SetActive(false);
    }

    // ===== DEBUG HELPERS =====

    [ContextMenu("DEBUG - Complete Next Level")]
    private void DebugCompleteNextLevel()
    {
        Debug.Log("Debug helper - use GameState directly");
    }

    [ContextMenu("DEBUG - Reset All Progress")]
    private void DebugResetProgress()
    {
        Debug.Log("Debug helper - use GameState directly");
    }

    [ContextMenu("DEBUG - Unlock All Levels")]
    private void DebugUnlockAll()
    {
        Debug.Log("Debug helper - use GameState directly");
    }
}
