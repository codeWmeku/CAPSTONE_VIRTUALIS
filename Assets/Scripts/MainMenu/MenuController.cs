using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Consolidated Menu Navigation Controller
/// Manages three panels in a single Main_Menu scene:
/// Loading → MainMenu → TaskSelection (all as canvas panels)
/// </summary>
public class MenuController : MonoBehaviour
{
    [SerializeField] private CanvasGroup loadingPanel;
    [SerializeField] private CanvasGroup mainMenuPanel;
    [SerializeField] private CanvasGroup taskSelectionPanel;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("Task Selection Buttons")]
    [SerializeField] private Button backFromTaskSelectionButton;

    private void Awake()
    {
        // Ensure all panels reference CanvasGroup (or add them if missing)
        EnsureCanvasGroups();
    }

    private void Start()
    {
        // Initial state: show loading, hide others
        ShowPanel(loadingPanel);
        HidePanel(mainMenuPanel);
        HidePanel(taskSelectionPanel);

        // Subscribe to button events
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayClicked);
        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);
        if (backFromTaskSelectionButton != null)
            backFromTaskSelectionButton.onClick.AddListener(OnBackFromTaskSelection);

        // Start loading sequence
        StartCoroutine(LoadingSequence());
    }

    /// <summary>
    /// Loading screen → Main Menu transition
    /// </summary>
    private System.Collections.IEnumerator LoadingSequence()
    {
        yield return new WaitForSeconds(2f); // Simulate loading time
        HidePanel(loadingPanel);
        ShowPanel(mainMenuPanel);
        Debug.Log("✓ [MenuController] Loading complete, showing Main Menu");
    }

    /// <summary>
    /// Play button → Show Task Selection panel
    /// </summary>
    private void OnPlayClicked()
    {
        Debug.Log("▶ [MenuController] Play clicked - showing Task Selection");
        HidePanel(mainMenuPanel);
        ShowPanel(taskSelectionPanel);
    }

    /// <summary>
    /// Quit button → Exit game
    /// </summary>
    private void OnQuitClicked()
    {
        Debug.Log("✕ [MenuController] Quit clicked");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Back button in Task Selection → Return to Main Menu
    /// </summary>
    private void OnBackFromTaskSelection()
    {
        Debug.Log("◀ [MenuController] Back from Task Selection - showing Main Menu");
        HidePanel(taskSelectionPanel);
        ShowPanel(mainMenuPanel);
    }

    /// <summary>
    /// Show panel with fade-in effect
    /// </summary>
    private void ShowPanel(CanvasGroup panel)
    {
        if (panel == null) return;
        panel.gameObject.SetActive(true);
        panel.alpha = 1f;
        panel.interactable = true;
        panel.blocksRaycasts = true;
    }

    /// <summary>
    /// Hide panel with fade-out effect
    /// </summary>
    private void HidePanel(CanvasGroup panel)
    {
        if (panel == null) return;
        panel.alpha = 0f;
        panel.interactable = false;
        panel.blocksRaycasts = false;
        panel.gameObject.SetActive(false);
    }

    /// <summary>
    /// Ensure all required CanvasGroup components exist
    /// </summary>
    private void EnsureCanvasGroups()
    {
        if (loadingPanel == null && transform.Find("LoadingPanel"))
            loadingPanel = transform.Find("LoadingPanel").GetComponent<CanvasGroup>();
        if (mainMenuPanel == null && transform.Find("MainMenuPanel"))
            mainMenuPanel = transform.Find("MainMenuPanel").GetComponent<CanvasGroup>();
        if (taskSelectionPanel == null && transform.Find("TaskSelectionPanel"))
            taskSelectionPanel = transform.Find("TaskSelectionPanel").GetComponent<CanvasGroup>();

        Debug.Log($"[MenuController] Panels found - Loading: {loadingPanel != null}, MainMenu: {mainMenuPanel != null}, TaskSelection: {taskSelectionPanel != null}");
    }
}
