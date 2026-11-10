using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attach to the World-Space Canvas child (LabelCanvas) inside each device prefab.
///
/// Does exactly four things:
///   1. Styles the TMP text (color, bold, outline, underlay) once in Awake
///      using text.fontMaterial (a per-instance copy) so the shared font asset
///      and all other TMP texts in the game are never affected.
///   2. Recolors an existing Background Image child if one is present.
///      Never creates, resizes, or repositions any object.
///   3. Fades the label in (alpha only, via CanvasGroup) on the first SetText call.
///   4. Optionally billboards toward Camera.main (faceCamera = false by default).
///
/// HARD RULES:
///   • Never writes transform.localScale, localPosition, position, rotation,
///     or any RectTransform size — except the optional faceCamera rotation.
///   • fontMaterial (instance) used for all material property changes.
///   • No GraphicRaycaster or Collider added.
///   • Raycast Target stays off on text and any Image found.
/// </summary>
public class DeviceLabelUI : MonoBehaviour
{
    // ── Device type — drives default accent color ─────────────────────────────

    public enum DeviceType { None, Router, PC, Switch, WiFi }

    [Header("Device")]
    [SerializeField] private DeviceType _deviceType = DeviceType.None;

    // ── Text ──────────────────────────────────────────────────────────────────

    [Header("Text")]
    [SerializeField] private TMP_Text      _text;
    [SerializeField] private TMP_FontAsset _fontAsset;                           // assign Inter_18pt-Medium SDF
    [SerializeField] private Color         _textColor    = Color.white;

    [SerializeField] private bool          _bold         = true;

    // Outline — applied to the material instance so it doesn't affect other TMP objects
    [SerializeField] private bool          _outline      = true;
    [SerializeField] private float         _outlineWidth = 0.25f;
    [SerializeField] private Color         _outlineColor = new Color(0.063f, 0.078f, 0.094f, 1f); // #101418

    // Underlay (soft drop shadow) — lifts text off any background
    [SerializeField] private bool          _underlay     = true;
    [SerializeField] private Color         _underlayColor = new Color(0f, 0f, 0f, 0.65f);
    [SerializeField] private float         _underlayOffsetX = 0.5f;
    [SerializeField] private float         _underlayOffsetY = -0.5f;
    [SerializeField] private float         _underlayDilate  = 0f;
    [SerializeField] private float         _underlaySoftness = 0.1f;

    // ── Accent ────────────────────────────────────────────────────────────────

    [Header("Accent")]
    // Override this per prefab. If left at default (clear), the deviceType palette is used.
    [SerializeField] private Color         _accentColor  = Color.clear;

    // ── Background panel ──────────────────────────────────────────────────────

    [Header("Background")]
    // Applied to an existing Image child only — never creates or resizes anything.
    [SerializeField] private bool          _recolorBg    = true;
    [SerializeField] private Color         _bgColor      = new Color(0.078f, 0.078f, 0.169f, 0.75f); // #14142B ~75%

    // ── Billboard ─────────────────────────────────────────────────────────────

    [Header("Billboard")]
    [SerializeField] private bool          _faceCamera   = false;
    [SerializeField] private bool          _yawOnly      = true;

    // ── Animation ─────────────────────────────────────────────────────────────

    [Header("Animation")]
    [SerializeField] private float         _fadeInDuration = 0.2f;

    // ── Runtime state (no allocations in LateUpdate) ──────────────────────────

    private Transform   _cam;
    private CanvasGroup _cg;
    private bool        _hasText;
    private bool        _fadePlaying;

    // TMP material property IDs — cached once at class load, zero per-frame cost
    static readonly int PropOutlineColor    = Shader.PropertyToID("_OutlineColor");
    static readonly int PropOutlineWidth    = Shader.PropertyToID("_OutlineWidth");
    static readonly int PropUnderlayColor   = Shader.PropertyToID("_UnderlayColor");
    static readonly int PropUnderlayOffsetX = Shader.PropertyToID("_UnderlayOffsetX");
    static readonly int PropUnderlayOffsetY = Shader.PropertyToID("_UnderlayOffsetY");
    static readonly int PropUnderlayDilate  = Shader.PropertyToID("_UnderlayDilate");
    static readonly int PropUnderlaySoftness= Shader.PropertyToID("_UnderlaySoftness");

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Awake()
    {
        if (_text == null)
            _text = GetComponentInChildren<TMP_Text>(true);

        EnsureCanvasGroup();
        ApplyTextStyle();
        RecolorBackground();

        _cg.alpha = 0f; // invisible until SetText is called
    }

    private void LateUpdate()
    {
        if (!_faceCamera) return;

        if (_cam == null)
        {
            if (Camera.main != null) _cam = Camera.main.transform;
            else return;
        }

        Vector3 toCamera = transform.position - _cam.position;
        if (_yawOnly) toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.0001f) return;

        // +Z points away from camera → Canvas front face (-Z) faces camera, no mirroring
        transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Set the label text. Fades in on the first non-empty call.
    /// Subsequent calls update the text without replaying the animation.
    /// </summary>
    public void SetText(string value)
    {
        if (_text == null) return;
        _text.text = value;

        if (!string.IsNullOrEmpty(value) && !_hasText)
        {
            _hasText = true;
            if (!_fadePlaying)
                StartCoroutine(FadeIn());
        }
    }

    // ── Styling — called once in Awake ────────────────────────────────────────

    private void EnsureCanvasGroup()
    {
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
        _cg.interactable   = false;
        _cg.blocksRaycasts = false; // never block taps
    }

    private void ApplyTextStyle()
    {
        if (_text == null) return;

        // Font asset
        if (_fontAsset != null) _text.font = _fontAsset;

        // Base properties (safe to set directly — not material-dependent)
        _text.color         = _textColor;
        _text.alignment     = TextAlignmentOptions.Center;
        _text.raycastTarget = false;

        if (_bold) _text.fontStyle |= FontStyles.Bold;

        // --- Material-instance properties (outline + underlay) ---
        // text.fontMaterial creates a per-instance copy so the shared asset
        // and every other TMP object in the game are NOT affected.
        if (!_outline && !_underlay) return;

        Material mat = _text.fontMaterial; // triggers instance creation

        if (_outline)
        {
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor(PropOutlineColor, _outlineColor);
            mat.SetFloat(PropOutlineWidth, _outlineWidth);
        }

        if (_underlay)
        {
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(PropUnderlayColor,    _underlayColor);
            mat.SetFloat(PropUnderlayOffsetX,  _underlayOffsetX);
            mat.SetFloat(PropUnderlayOffsetY,  _underlayOffsetY);
            mat.SetFloat(PropUnderlayDilate,   _underlayDilate);
            mat.SetFloat(PropUnderlaySoftness, _underlaySoftness);
        }
    }

    /// <summary>
    /// If a Background Image already exists under this Canvas, recolor it.
    /// Never creates, resizes, or repositions anything.
    /// </summary>
    private void RecolorBackground()
    {
        if (!_recolorBg) return;

        // Find the first Image child that is NOT the TMP renderer mesh
        // (TMP's MeshRenderer is not an Image, so GetComponentInChildren<Image> is safe)
        Image bg = GetComponentInChildren<Image>(true);
        if (bg == null) return; // no background — nothing to do

        bg.color         = _bgColor;
        bg.raycastTarget = false;
    }

    // ── Accent color resolution ───────────────────────────────────────────────

    private Color ResolvedAccent()
    {
        // Inspector override wins if it's not the default clear value
        if (_accentColor.a > 0.01f) return _accentColor;

        return _deviceType switch
        {
            DeviceType.Router => new Color(1.000f, 0.541f, 0.239f, 1f), // #FF8A3D
            DeviceType.PC     => new Color(0.659f, 0.333f, 0.969f, 1f), // #A855F7
            DeviceType.Switch => new Color(0.176f, 0.831f, 0.749f, 1f), // #2DD4BF
            DeviceType.WiFi   => new Color(0.220f, 0.741f, 0.973f, 1f), // #38BDF8
            _                 => new Color(0.700f, 0.700f, 0.700f, 1f), // neutral grey
        };
    }

    // ── Fade animation ────────────────────────────────────────────────────────

    private IEnumerator FadeIn()
    {
        _fadePlaying = true;
        float elapsed = 0f;
        while (elapsed < _fadeInDuration)
        {
            elapsed  += Time.deltaTime;
            _cg.alpha = Mathf.Clamp01(elapsed / _fadeInDuration);
            yield return null;
        }
        _cg.alpha    = 1f;
        _fadePlaying = false;
    }
}
