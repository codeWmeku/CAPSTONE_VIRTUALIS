using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingScreen : MonoBehaviour
{
    [Header("Logo Cycling (optional)")]
    [Tooltip("Leave empty if you only want a single static logo.")]
    public Sprite[] logos;
    public Image logoImage;

    [Header("UI References")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subTitleText;
    public TextMeshProUGUI statusText;
    public Image progressBarFill;
    public TextMeshProUGUI percentText;
    public TextMeshProUGUI footerText;

    [Header("Settings")]
    public float stageDuration = 1.2f;
    public float fillSpeed = 4f;
    public bool autoStart = true;

    [Header("Press Anywhere To Continue")]
    [Tooltip("If true, waits for a tap/click after loading finishes instead of calling onLoadComplete immediately.")]
    public bool waitForInputAfterLoad = true;
    [Tooltip("Text shown once loading finishes and it's waiting for input.")]
    public string readyMessage = "Ready to Start!";
    [Tooltip("Optional second line under the status text, e.g. 'Tap anywhere to continue'. Leave null if you don't have a separate text object for this.")]
    public TextMeshProUGUI promptText;
    public string promptMessage = "Tap anywhere to continue";
    [Tooltip("How fast the prompt text pulses in/out while waiting (0 = no pulsing).")]
    public float promptPulseSpeed = 2f;

    [Header("Callbacks")]
    [Tooltip("UnityEvent called when loading is complete. Use this to transition panels in GameFlowController.")]
    public UnityEngine.Events.UnityEvent onLoadComplete;
    
    [Tooltip("DEPRECATED: Scene loading is now handled by GameFlowController panel transitions. Leave this empty.")]
    public string sceneToLoad = "";  // No longer used - for backward compatibility only

    private readonly string[] stageTexts =
    {
        "Initializing AR Environment.",
        "Loading Network Devices..",
        "Connecting Cables...",
        "Preparing Workspace..",
        "Ready to Start!"
    };

    private readonly float[] stagePercents = { 0.10f, 0.30f, 0.50f, 0.70f, 1.00f };

    private int currentStage = 0;
    private int currentLogo = 0;
    private float currentFill = 0f;
    private float targetFill = 0f;
    private bool running = false;
    private bool waitingForInput = false;
    private float loadCompleteTime = 0f;  // Track when loading completed
    private const float INPUT_TIMEOUT = 5f;  // Auto-proceed after 5 seconds if no input detected

    void Start()
    {
        if (autoStart)
        {
            BeginLoading();
        }
    }

    void Update()
    {
        if (waitingForInput)
        {
            if (promptText != null && promptPulseSpeed > 0f)
            {
                float a = 0.5f + 0.5f * Mathf.Sin(Time.time * promptPulseSpeed);
                SetAlpha(promptText, Mathf.Lerp(0.4f, 1f, a));
            }

            // Check for input with fallback methods
            if (AnyInputThisFrame())
            {
                Debug.Log("✓ Input detected - proceeding from loading screen");
                ProceedFromLoading();
                return;
            }

            // SAFETY: Auto-proceed after INPUT_TIMEOUT seconds if no input detected
            // This prevents the freeze on devices where touch input isn't detected properly
            if (Time.time - loadCompleteTime > INPUT_TIMEOUT)
            {
                Debug.LogWarning($"⚠️ No input detected after {INPUT_TIMEOUT} seconds - auto-proceeding from loading screen");
                ProceedFromLoading();
                return;
            }
        }

        if (!running) return;

        currentFill = Mathf.Lerp(currentFill, targetFill, Time.deltaTime * fillSpeed);
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = currentFill;
        }
        if (percentText != null)
        {
            percentText.text = Mathf.RoundToInt(currentFill * 100f) + "%";
        }
    }

    static bool AnyInputThisFrame()
    {
        // Primary: New Input System (preferred but sometimes fails on certain devices)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Debug.Log("✓ Mouse input detected");
            return true;
        }
        
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Debug.Log("✓ Touchscreen input detected");
            return true;
        }

        // Fallback: Legacy Input System (works on all devices including Poco F7)
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("✓ Input detected via legacy Input system");
            return true;
        }

        return false;
    }

    public void BeginLoading()
    {
        currentStage = 0;
        currentLogo = 0;
        currentFill = 0f;
        targetFill = stagePercents[0];
        running = true;

        if (statusText != null) statusText.text = stageTexts[0];
        if (percentText != null) percentText.text = "0%";
        if (logos != null && logos.Length > 0 && logoImage != null)
        {
            logoImage.sprite = logos[0];
        }

        StopAllCoroutines();
        StartCoroutine(StageLoop());
    }

    IEnumerator StageLoop()
    {
        yield return new WaitForSeconds(stageDuration);

        while (currentStage < stageTexts.Length - 1)
        {
            currentStage++;
            targetFill = stagePercents[currentStage];

            if (statusText != null)
            {
                statusText.text = stageTexts[currentStage];
            }

            if (logos != null && logos.Length > 0 && logoImage != null)
            {
                currentLogo = (currentLogo + 1) % logos.Length;
                StartCoroutine(FadeLogoTo(logos[currentLogo]));
            }

            yield return new WaitForSeconds(stageDuration);
        }

        currentFill = targetFill;
        if (progressBarFill != null) progressBarFill.fillAmount = currentFill;
        if (percentText != null) percentText.text = Mathf.RoundToInt(currentFill * 100f) + "%";
        if (statusText != null) statusText.text = readyMessage;
        if (promptText != null) promptText.text = promptMessage;

        running = false;
        loadCompleteTime = Time.time;  // Record when loading completed for timeout check

        if (waitForInputAfterLoad)
        {
            Debug.Log("📋 Loading complete - waiting for input (timeout: " + INPUT_TIMEOUT + "s)");
            waitingForInput = true;
        }
        else
        {
            Debug.Log("📋 Loading complete - auto-proceeding (waitForInputAfterLoad = false)");
            onLoadComplete?.Invoke();
        }
    }

    IEnumerator FadeLogoTo(Sprite next)
    {
        float fadeDuration = 0.3f;

        yield return StartCoroutine(FadeImage(logoImage, 1f, 0f, fadeDuration));
        logoImage.sprite = next;
        yield return StartCoroutine(FadeImage(logoImage, 0f, 1f, fadeDuration));
    }

    IEnumerator FadeImage(Graphic g, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(g, Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetAlpha(g, to);
    }

    static void SetAlpha(Graphic g, float alpha)
    {
        Color c = g.color;
        c.a = alpha;
        g.color = c;
    }

    /// <summary>
    /// Helper method to proceed from loading screen and trigger callbacks
    /// </summary>
    private void ProceedFromLoading()
    {
        waitingForInput = false;
        onLoadComplete?.Invoke();

        // Scene loading is now handled by GameFlowController
        // Only load scene if sceneToLoad is explicitly set (for backward compatibility)
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}