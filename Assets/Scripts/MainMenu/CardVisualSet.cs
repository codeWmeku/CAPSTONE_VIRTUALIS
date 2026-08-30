using UnityEngine;

/// <summary>
/// One set of shared sprites, used by every card, for the parts that are
/// the same look across all tasks (background, status icon, number badge).
/// Assign these once on the TaskSelection component.
/// </summary>
[System.Serializable]
public class CardVisualSet
{
    [Header("Card Background (TaskSelect_...)")]
    public Sprite lockedBg;
    public Sprite unlockedBg;
    public Sprite completedBg;

    [Header("Card Border")]
    public Sprite lockedBorder;
    public Sprite unlockedBorder;
    public Sprite completedBorder;

    [Header("Status Icon")]
    public Sprite lockedStatus;      // Lock_Status
    public Sprite startStatus;       // Start_Level
    public Sprite completedStatus;   // Task_Completed

    [Header("Task Number Background")]
    public Sprite lockedNumBg;       // Gray_TaskNumBg
    public Sprite unlockedNumBg;     // Purp_TaskNumBg
    public Sprite completedNumBg;    // NumBg (or your completed variant)

    [Header("Number Text Color (shared across all cards, not per-category)")]
    public Color numTextLockedColor = new Color(0.6f, 0.62f, 0.66f);
    public Color numTextUnlockedColor = Color.white;
    public Color numTextCompletedColor = Color.white;
}