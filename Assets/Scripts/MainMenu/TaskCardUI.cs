using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attach to each Task card (Task1...Task5).
/// Icon sprites are unique per card (drag that level's own locked/unlocked/
/// completed color variant in the Inspector). Background, Status, and
/// TaskNum_Bg all pull from the shared CardVisualSet passed in from
/// TaskSelection, since those look the same across every card.
/// </summary>
public class TaskCardUI : MonoBehaviour
{
    [Header("Card References")]
    public Image background;
    public Image border;
    public Image icon;
    public Image numBg;                 // the TaskNum_Bg Image component
    public GameObject subTitleObject;
    public TextMeshProUGUI subTitleText;
    public TextMeshProUGUI numText;      // the number inside TaskNum_Bg
    public TextMeshProUGUI paragraphText;
    public Image status;                // the Status GameObject's own Image component

    [Header("Subtitle Label")]
    [Tooltip("The category name shown under the task title when unlocked (e.g. Switching, Topology, Advanced).")]
    public string subTitleLabel = "";

    [Header("This Card's Icon Color Variants")]
    [Tooltip("This level's icon in its unlocked/active color (e.g. purple router icon).")]
    public Sprite iconUnlockedSprite;
    [Tooltip("This level's icon in its completed color (e.g. green router icon).")]
    public Sprite iconCompletedSprite;
    [Tooltip("This level's icon in its locked color (e.g. gray router icon).")]
    public Sprite iconLockedSprite;

    [Header("Per-Card Text Color")]
    [Tooltip("Subtitle text color for this category (e.g. teal for Fundamentals, purple for Routing).")]
    public Color unlockedColor = Color.white;
    [Tooltip("If checked, use a different subtitle color once completed. If unchecked (default), subtitle keeps its category color even after completing.")]
    public bool useSeparateCompletedColor = false;
    [Tooltip("Only used if 'Use Separate Completed Color' is checked above.")]
    public Color completedColor = new Color(0.16f, 0.65f, 0.4f);
    [Tooltip("Subtitle text color when locked (unused since subtitle is hidden when locked, kept for reference).")]
    public Color lockedColor = new Color(0.6f, 0.62f, 0.66f);

    [Header("Status Pill Fixed Sizes")]
    [Tooltip("Width of the Status pill when showing 'Start Level'.")]
    public float statusStartWidth = 160f;
    [Tooltip("Width of the Status pill when showing 'Task Completed'.")]
    public float statusCompletedWidth = 190f;
    [Tooltip("Width of the Status pill when showing the lock icon.")]
    public float statusLockedWidth = 60f;
    [Tooltip("Height of the Status pill (same for all three states).")]
    public float statusHeight = 40f;

    private string originalParagraph;
    private bool cached;

    /// <summary>
    /// Auto-fills Unlocked Color based on this card's GameObject name, matching
    /// the categories from the mockup (Fundamentals=teal, Routing=purple,
    /// Switching=blue, Topology=orange, Advanced=red). Runs automatically when
    /// the component is first added; re-run anytime via the ⋮ context menu.
    /// These are close approximations — fine-tune with the eyedropper tool if
    /// you need an exact pixel match to your source mockup.
    /// </summary>
    private void Reset()
    {
        ApplySuggestedCategoryColor();
        ApplySuggestedSubtitleLabel();
    }

    [ContextMenu("Auto-Fill Suggested Category Color")]
    public void ApplySuggestedCategoryColor()
    {
        switch (gameObject.name)
        {
            case "Task1": unlockedColor = HexColor("#14B8A6"); break;
            case "Task2": unlockedColor = HexColor("#9333EA"); break;
            case "Task3": unlockedColor = HexColor("#2563EB"); break;
            case "Task4": unlockedColor = HexColor("#F97316"); break;
            case "Task5": unlockedColor = HexColor("#EF4444"); break;
            default:
                Debug.LogWarning($"[TaskCardUI] No suggested color mapped for '{gameObject.name}'. Set Unlocked Color manually.");
                break;
        }
    }

    [ContextMenu("Auto-Fill Suggested Subtitle Label")]
    public void ApplySuggestedSubtitleLabel()
    {
        switch (gameObject.name)
        {
            case "Task1": subTitleLabel = "Fundamentals"; break;
            case "Task2": subTitleLabel = "Routing";      break;
            case "Task3": subTitleLabel = "Switching";    break;
            case "Task4": subTitleLabel = "Topology";     break;
            case "Task5": subTitleLabel = "Advanced";     break;
            default:
                Debug.LogWarning($"[TaskCardUI] No suggested subtitle mapped for '{gameObject.name}'. Set Sub Title Label manually.");
                break;
        }
    }

    private static Color HexColor(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.white;
    }

    private void CacheOriginals()
    {
        if (cached) return;
        if (paragraphText != null) originalParagraph = paragraphText.text;
        cached = true;
    }

    public void SetState(bool unlocked, bool completed, CardVisualSet visuals = null)
    {
        CacheOriginals();

        // A completed card is always logically unlocked — enforce that here so the
        // subtitle/paragraph can never disappear due to a mismatched call.
        unlocked = unlocked || completed;

        // --- Background ---
        if (background != null && visuals != null)
        {
            background.sprite = completed ? visuals.completedBg
                               : unlocked ? visuals.unlockedBg
                               : visuals.lockedBg;
        }

        // --- Border ---
        if (border != null && visuals != null)
        {
            border.sprite = completed ? visuals.completedBorder
                           : unlocked ? visuals.unlockedBorder
                           : visuals.lockedBorder;
        }

        // --- Task number badge ---
        if (numBg != null && visuals != null)
        {
            numBg.sprite = completed ? visuals.completedNumBg
                          : unlocked ? visuals.unlockedNumBg
                          : visuals.lockedNumBg;
            numBg.color = Color.white; // let each state's sprite show its own authored color
        }

        // --- Number text (shared 3-state color, independent of per-card category color) ---
        if (numText != null && visuals != null)
        {
            numText.color = completed ? visuals.numTextCompletedColor
                           : unlocked ? visuals.numTextUnlockedColor
                           : visuals.numTextLockedColor;
        }

        // --- Status icon (always visible now — shows the lock version when locked) ---
        if (status != null && visuals != null)
        {
            status.gameObject.SetActive(true);
            status.sprite = completed ? visuals.completedStatus
                           : unlocked ? visuals.startStatus
                           : visuals.lockedStatus;

            // Use fixed widths set in the Inspector for each state, so sizing
            // is predictable regardless of sprite PPU or anchor configuration.
            if (status.sprite != null)
            {
                RectTransform statusRect = status.rectTransform;
                float targetWidth = completed ? statusCompletedWidth
                                  : unlocked  ? statusStartWidth
                                  : statusLockedWidth;
                statusRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
                statusRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,   statusHeight);
            }
        }

        // --- Icon (this card's own color variant) - ALWAYS USE PER-CARD SPRITES ---
        if (icon != null)
        {
            icon.sprite = completed ? iconCompletedSprite
                         : unlocked ? iconUnlockedSprite
                         : iconLockedSprite;
        }

        // --- Text content ---
        if (unlocked)
        {
            Color subtitleColor = (completed && useSeparateCompletedColor) ? completedColor : unlockedColor;
            subtitleColor.a = 1f;

            if (subTitleObject != null) subTitleObject.SetActive(true);
            if (subTitleText != null)
            {
                subTitleText.gameObject.SetActive(true);
                subTitleText.text = subTitleLabel;
                subTitleText.color = subtitleColor;
                subTitleText.alpha = 1f;
            }
            if (paragraphText != null) paragraphText.text = originalParagraph;
        }
        else
        {
            if (subTitleObject != null) subTitleObject.SetActive(false);
            if (paragraphText != null) paragraphText.text = "Complete previous level";
        }
    }
}