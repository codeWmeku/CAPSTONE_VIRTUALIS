using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Toggle button for cable running-light and lightning animations.
/// Shown alongside the Evaluation button once all level tasks are done.
///
/// Unity setup:
///   The button's GameObject can start either ACTIVE or INACTIVE in the scene.
///   The level manager calls Show() / Hide() to control visibility.
///   No special setup required — just assign toggleButton and buttonLabel.
/// </summary>
public class CableAnimationToggle : MonoBehaviour
{
    [SerializeField] private Button          toggleButton;
    [SerializeField] private TextMeshProUGUI buttonLabel;

    private CableManager cableManager;
    private bool         animationsActive = false;
    private bool         initialized      = false;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        // Wire up listeners — runs even when starting inactive because
        // Awake fires on first activation (which may be triggered by Show()).
        // We do NOT hide here anymore — the level manager controls visibility.
        Initialize();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;

        cableManager = FindAnyObjectByType<CableManager>();

        if (toggleButton != null)
            toggleButton.onClick.AddListener(OnToggleClicked);
        else
            Debug.LogWarning("CableAnimationToggle: Toggle button not assigned!");

        UpdateLabel();
    }

    // ── Toggle logic ───────────────────────────────────────────────────────

    private void OnToggleClicked()
    {
        if (cableManager == null)
            cableManager = FindAnyObjectByType<CableManager>();

        if (cableManager == null)
        {
            Debug.LogWarning("CableAnimationToggle: CableManager not found!");
            return;
        }

        animationsActive = !animationsActive;
        cableManager.SetCableAnimationsActive(animationsActive);
        UpdateLabel();

        Debug.Log($"[CableAnimationToggle] Animations {(animationsActive ? "ON" : "OFF")}");
    }

    private void UpdateLabel()
    {
        if (buttonLabel != null)
            buttonLabel.text = animationsActive ? "Anim: ON" : "Anim: OFF";
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public void Show()
    {
        Initialize();

        if (cableManager == null)
            cableManager = FindAnyObjectByType<CableManager>();

        animationsActive = false;
        if (cableManager != null)
            cableManager.SetCableAnimationsActive(false);

        UpdateLabel();
        gameObject.SetActive(true);
        Debug.Log("[CableAnimationToggle] Shown — animations OFF by default");
    }

    public void Hide()
    {
        if (cableManager == null)
            cableManager = FindAnyObjectByType<CableManager>();

        if (cableManager != null)
            cableManager.SetCableAnimationsActive(false);

        animationsActive = false;
        gameObject.SetActive(false);
    }
}
