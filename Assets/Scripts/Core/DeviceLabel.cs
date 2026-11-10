using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// World-space label that floats above a placed AR device.
///
/// Architecture:
///   • A child GameObject on the device tracks position only (follows the device).
///   • The visual root is parented to that tracker but rendered in WORLD scale
///     so the device's import-scale (e.g. 0.01) never affects label size.
///   • A World Space Canvas holds a pill-shaped background Image + TMP Text.
///     Canvas = no GraphicRaycaster, Image raycastTarget = false.
///   • LateUpdate billboards the visual root (yaw only, text stays upright).
///   • Position = top of the device's Renderer bounds + gap, computed in world space.
///   • Scale-with-distance keeps apparent size consistent (clamped min/max).
///   • 0.25 s scale+fade-in on spawn.
///
/// Usage:  DeviceLabel.Attach(device, "PC 2");
/// </summary>
public class DeviceLabel : MonoBehaviour
{
    // ── Design palette ────────────────────────────────────────────────────────

    static readonly Color BgColor         = new Color(0.08f, 0.08f, 0.12f, 0.82f); // dark pill bg
    static readonly Color TextCol         = new Color(1f,    1f,    1f,    1f);     // white text
    // per-type accent colours (orange = router, purple = PC, teal = switch, sky = wifi)
    static readonly Color AccentRouter    = new Color(1.00f, 0.55f, 0.10f, 1f);    // #FF8C1A orange
    static readonly Color AccentPC        = new Color(0.55f, 0.27f, 0.90f, 1f);    // #8C45E5 purple
    static readonly Color AccentSwitch    = new Color(0.07f, 0.75f, 0.65f, 1f);    // #12BFA6 teal
    static readonly Color AccentWiFi      = new Color(0.20f, 0.65f, 1.00f, 1f);    // #33A6FF sky-blue
    static readonly Color AccentDefault   = new Color(0.80f, 0.80f, 0.80f, 1f);    // grey fallback

    // ── Sizing ────────────────────────────────────────────────────────────────

    // Canvas pixels-per-unit. All UI sizes below are in these "points".
    const float PPU            = 100f;
    const float PillH          = 36f;   // pill height in points
    const float PillPadX       = 20f;   // horizontal padding each side
    const float AccentW        = 6f;    // left accent stripe width
    const float FontPt         = 18f;   // TMP font size in points
    // Physical world size of the canvas in metres (1 unit = 1/PPU metres)
    const float CanvasWorldH   = PillH / PPU;   // 0.36 m — scaled below
    // Desired apparent height at reference distance
    const float RefDist        = 1.5f;          // metres
    const float TargetHeight   = 0.08f;         // metres apparent height at RefDist
    const float MinScale       = 0.5f;
    const float MaxScale       = 3.0f;
    // Gap above the mesh bounds
    const float BoundsGap      = 0.04f;         // metres in world space

    // ── State ─────────────────────────────────────────────────────────────────

    private Canvas        _canvas;
    private RectTransform _pill;
    private TextMeshProUGUI _tmp;
    private Image         _bg;
    private Image         _accent;

    private Transform     _cam;
    private Transform     _device;        // the actual device root
    private float         _worldScale;    // base world-space uniform scale

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Attach a label to <paramref name="device"/> showing <paramref name="displayName"/>.
    /// Destroys any pre-existing label on the device first.
    /// </summary>
    public static DeviceLabel Attach(GameObject device, string displayName)
    {
        if (device == null)
        {
            Debug.LogWarning("[DeviceLabel] Attach: device is null.");
            return null;
        }

        // ── Prefab path: use the designer-built label if present ──────────────
        // If the prefab already has a DeviceLabelUI child (the World Space Canvas
        // the designer built), just push the text into it and return — no generated
        // label is created.
        DeviceLabelUI ui = device.GetComponentInChildren<DeviceLabelUI>(true);
        if (ui != null)
        {
            ui.SetText(displayName);
            return null; // prefab handles its own visuals
        }

        // ── Fallback path: generate a label at runtime ────────────────────────
        // Remove old label if the device was re-placed
        DeviceLabel old = device.GetComponentInChildren<DeviceLabel>(true);
        if (old != null) Destroy(old.gameObject);

        // A lightweight tracker parented to the device — inherits position only
        GameObject tracker = new GameObject("DeviceLabel");
        tracker.transform.SetParent(device.transform, false);
        tracker.transform.localPosition = Vector3.zero; // will be repositioned in Awake

        DeviceLabel label = tracker.AddComponent<DeviceLabel>();
        label._device    = device.transform;
        label._labelText = displayName;
        return label;
    }

    // ── Stored label text (set before Awake) ──────────────────────────────────

    private string _labelText = "";

    public void SetText(string text)
    {
        _labelText = text;
        if (_tmp != null) _tmp.text = text;
    }

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Awake()
    {
        CacheCamera();
        PositionAboveBounds();
        BuildCanvas();
        StartCoroutine(AnimateIn());
    }

    private void OnEnable()  => CacheCamera();

    private void LateUpdate()
    {
        if (_cam == null) CacheCamera();
        if (_device == null || _canvas == null) return;

        // Keep tracker world position above device bounds every frame
        PositionAboveBounds();

        // Yaw-only billboard: rotate so canvas faces camera, keeping up-axis vertical
        Vector3 toCam = _cam.position - transform.position;
        toCam.y = 0f;  // yaw only
        if (toCam.sqrMagnitude > 0.0001f)
            _canvas.transform.rotation = Quaternion.LookRotation(-toCam, Vector3.up);

        // Scale with distance so apparent size stays consistent
        float dist   = Vector3.Distance(_cam.position, transform.position);
        float scale  = _worldScale * (dist / RefDist);
        scale = Mathf.Clamp(scale, _worldScale * MinScale, _worldScale * MaxScale);
        _canvas.transform.localScale = Vector3.one * scale;
    }

    // ── Position above mesh ───────────────────────────────────────────────────

    private void PositionAboveBounds()
    {
        if (_device == null) return;

        Renderer[] renderers = _device.GetComponentsInChildren<Renderer>(false);
        if (renderers.Length == 0)
        {
            // No renderers yet — place above pivot with a small offset
            transform.position = _device.position + Vector3.up * 0.15f;
            return;
        }

        float topY = float.MinValue;
        foreach (Renderer r in renderers)
        {
            // Skip child DeviceLabel renderers to avoid measuring our own canvas
            if (r.GetComponentInParent<DeviceLabel>() != null) continue;
            float y = r.bounds.max.y;
            if (y > topY) topY = y;
        }

        transform.position = new Vector3(
            _device.position.x,
            topY + BoundsGap,
            _device.position.z);
    }

    // ── Canvas + UI construction ──────────────────────────────────────────────

    private void BuildCanvas()
    {
        // ── Visual root: a child of the tracker, rendered in world space ──────
        GameObject canvasGO = new GameObject("LabelCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvasGO.transform.localPosition = Vector3.zero;

        // World space canvas — no GraphicRaycaster so it never blocks taps
        _canvas = canvasGO.AddComponent<Canvas>();
        _canvas.renderMode       = RenderMode.WorldSpace;
        _canvas.sortingLayerName = "Default";
        _canvas.sortingOrder     = 10;   // draw on top

        // Size: 1 unit = 1/PPU metres in world space
        // We set the base scale so CanvasWorldH metres = TargetHeight at distance RefDist
        _worldScale = TargetHeight / CanvasWorldH;
        canvasGO.transform.localScale = Vector3.one * _worldScale;

        // ── Pill background ───────────────────────────────────────────────────
        _pill = new GameObject("Pill").AddComponent<RectTransform>();
        _pill.SetParent(canvasGO.transform, false);
        _pill.sizeDelta    = new Vector2(100f, PillH); // width updated after text
        _pill.localPosition = Vector3.zero;

        _bg = _pill.gameObject.AddComponent<Image>();
        _bg.color         = BgColor;
        _bg.raycastTarget = false;

        // Rounded pill via Unity's built-in sprite with 9-slice (requires a round sprite)
        // We use TMP's sprite atlas fallback: just use a solid rect with rounded via
        // CanvasRenderer — that's fine for a dark overlay. Assign sprite in Awake if needed.
        // Sprite approach: use the circle sprite from TMP resources if available
        Sprite roundSprite = GetRoundedSprite();
        if (roundSprite != null)
        {
            _bg.sprite = roundSprite;
            _bg.type   = Image.Type.Sliced;
        }

        // ── Accent stripe (left edge coloured bar) ────────────────────────────
        GameObject accentGO = new GameObject("Accent");
        RectTransform accentRT = accentGO.AddComponent<RectTransform>();
        accentRT.SetParent(_pill, false);
        accentRT.anchorMin  = new Vector2(0, 0);
        accentRT.anchorMax  = new Vector2(0, 1);
        accentRT.offsetMin  = Vector2.zero;
        accentRT.offsetMax  = new Vector2(AccentW, 0);

        _accent = accentGO.AddComponent<Image>();
        _accent.color         = GetAccentColor(_labelText);
        _accent.raycastTarget = false;

        // ── TMP text ──────────────────────────────────────────────────────────
        GameObject textGO = new GameObject("LabelText");
        RectTransform textRT = textGO.AddComponent<RectTransform>();
        textRT.SetParent(_pill, false);
        textRT.anchorMin   = Vector2.zero;
        textRT.anchorMax   = Vector2.one;
        // Inset from accent stripe and add right padding
        textRT.offsetMin   = new Vector2(AccentW + PillPadX, 0);
        textRT.offsetMax   = new Vector2(-PillPadX, 0);

        _tmp = textGO.AddComponent<TextMeshProUGUI>();
        _tmp.text               = _labelText;
        _tmp.fontSize           = FontPt;
        _tmp.alignment          = TextAlignmentOptions.MidlineLeft;
        _tmp.color              = TextCol;
        _tmp.fontStyle          = FontStyles.Bold;
        _tmp.overflowMode       = TextOverflowModes.Ellipsis;
        _tmp.textWrappingMode   = TextWrappingModes.NoWrap;
        _tmp.raycastTarget      = false;

        // Load project font — Inter Medium is in Assets/TextMesh Pro/Fonts/
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) _tmp.font = font;

        // Size pill width to text after a one-frame delay (text mesh not built yet in Awake)
        StartCoroutine(FitPillToText());
    }

    private IEnumerator FitPillToText()
    {
        yield return null; // wait one frame for TMP to compute preferred width

        float textW = _tmp.preferredWidth;
        float pillW = AccentW + PillPadX + textW + PillPadX;
        pillW = Mathf.Max(pillW, PillH * 2.5f); // minimum reasonable width

        _pill.sizeDelta = new Vector2(pillW, PillH);
    }

    // ── Appear animation ──────────────────────────────────────────────────────

    private IEnumerator AnimateIn()
    {
        if (_canvas == null) yield break;

        const float duration = 0.22f;
        float elapsed = 0f;

        // Start from zero scale + transparent
        Vector3 baseScale = _canvas.transform.localScale;
        SetAlpha(0f);
        _canvas.transform.localScale = Vector3.zero;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t  = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            _canvas.transform.localScale = baseScale * t;
            SetAlpha(t);
            yield return null;
        }

        _canvas.transform.localScale = baseScale;
        SetAlpha(1f);
    }

    private void SetAlpha(float a)
    {
        if (_bg     != null) _bg.color     = new Color(_bg.color.r,     _bg.color.g,     _bg.color.b,     BgColor.a * a);
        if (_accent != null) _accent.color = new Color(_accent.color.r, _accent.color.g, _accent.color.b, a);
        if (_tmp    != null) _tmp.color    = new Color(TextCol.r,       TextCol.g,       TextCol.b,        a);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Color GetAccentColor(string name)
    {
        if (string.IsNullOrEmpty(name)) return AccentDefault;
        string lower = name.ToLowerInvariant();
        if (lower.Contains("router"))  return AccentRouter;
        if (lower.Contains("pc"))      return AccentPC;
        if (lower.Contains("switch"))  return AccentSwitch;
        if (lower.Contains("wifi") || lower.Contains("wi-fi")) return AccentWiFi;
        return AccentDefault;
    }

    private static Sprite GetRoundedSprite()
    {
        // TMP ships a rounded rect sprite we can borrow for the pill bg
        Sprite s = Resources.Load<Sprite>("Sprites/UISprite");
        if (s == null) s = Resources.Load<Sprite>("UI/Skin/UISprite");
        return s; // null is fine — falls back to a solid rect
    }

    private void CacheCamera()
    {
        if (Camera.main != null) _cam = Camera.main.transform;
    }
}
