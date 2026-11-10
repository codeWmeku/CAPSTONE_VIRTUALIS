using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Toggle button for cable running-light and lightning animations.
/// Attach to the animation toggle button GameObject in the HUD.
/// Shown alongside the Evaluation button once all level tasks are done.
///
/// IMPORTANT — Unity setup:
///   The button's GameObject should start ACTIVE in the scene.
///   This script hides it immediately in Awake so it starts invisible,
///   but Awake still runs and wires everything correctly.
///   If you start it inactive, Awake won't run and nothing will work.
/// </summary>
public class CableAnimationToggle : MonoBehaviour
{
    [SerializeField] private Button          toggleButton;
    [SerializeField] private TextMeshProUGUI buttonLabel;

    private CableManager cableManager;
    private bool         animationsActive = false;
    private bool         initialized      = false;

    private void Awake()
    {
        Initialize();
        // Hide immediately — we start active so Awake runs, then hide
        gameObject.SetActive(false);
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

    public void Show()
    {
        Initialize(); // safe to call multiple times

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
