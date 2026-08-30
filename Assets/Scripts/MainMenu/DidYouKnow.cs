using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attach this to the DidYouKnow GameObject in the Main Menu scene.
///
/// Finds children by name automatically:
///   Subtitle  — TMP showing the current fact
///   Num       — TMP showing "1/10"
///   DotRow    — container whose Image children are the dot indicators
///
/// Each dot swaps between the Line sprite (inactive) and the Linefill
/// sprite (active). Drag both sprites in the Inspector.
/// </summary>
public class DidYouKnow : MonoBehaviour
{
    [Header("Dot Sprites")]
    [Tooltip("The inactive dot sprite (Line.png).")]
    public Sprite lineSprite;
    [Tooltip("The active dot sprite (Linefill.png).")]
    public Sprite lineFillSprite;

    [Header("Timing")]
    [Tooltip("Seconds between automatic fact rotations.")]
    public float rotateInterval = 6f;

    // ── networking facts (exactly 10) ─────────────────────────────────────
    private static readonly string[] Facts =
    {
        "Ethernet was invented by Robert Metcalfe at Xerox PARC in 1973.",
        "A subnet mask of 255.255.255.0 allows up to 254 usable host addresses.",
        "The OSI model has 7 layers: Physical, Data Link, Network, Transport, Session, Presentation, and Application.",
        "TCP guarantees delivery and order of packets; UDP trades reliability for speed.",
        "IPv4 uses 32-bit addresses, giving roughly 4.3 billion unique addresses.",
        "IPv6 uses 128-bit addresses — enough for 340 undecillion unique addresses.",
        "A router operates at Layer 3 (Network), while a switch operates at Layer 2 (Data Link).",
        "DNS translates human-readable domain names into IP addresses automatically.",
        "The loopback address 127.0.0.1 always refers to the local machine itself.",
        "VLAN technology allows a single physical switch to act as multiple logical switches.",
    };

    // ── runtime state ─────────────────────────────────────────────────────
    private int   currentIndex = 0;
    private float timer        = 0f;

    private TextMeshProUGUI subtitleText;
    private TextMeshProUGUI numText;
    private List<Image>     dots = new();

    // ─────────────────────────────────────────────────────────────────────
    private void Start()
    {
        // Subtitle
        var subtitleTF = transform.Find("Subtitle");
        if (subtitleTF != null)
            subtitleText = subtitleTF.GetComponent<TextMeshProUGUI>();
        else
            Debug.LogWarning("[DidYouKnow] Child 'Subtitle' not found.");

        // Num counter
        var numTF = transform.Find("Num");
        if (numTF != null)
            numText = numTF.GetComponent<TextMeshProUGUI>();
        else
            Debug.LogWarning("[DidYouKnow] Child 'Num' not found.");

        // Dots inside Footer (the dot row container) — only use the first 10
        var dotRowTF = transform.Find("Footer");
        if (dotRowTF == null) dotRowTF = transform.Find("DotRow"); // fallback
        if (dotRowTF != null)
        {
            int count = Mathf.Min(dotRowTF.childCount, Facts.Length);
            for (int i = 0; i < count; i++)
            {
                var child = dotRowTF.GetChild(i);
                var img   = child.GetComponent<Image>();
                if (img == null) continue;

                dots.Add(img);

                // wire click
                int captured = i;
                var btn = child.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.AddListener(() =>
                    {
                        currentIndex = captured;
                        timer = 0f;
                        Refresh();
                    });
                }
            }
        }
        else
        {
            Debug.LogWarning("[DidYouKnow] Child 'Footer' (dot row) not found.");
        }

        Refresh();
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= rotateInterval)
        {
            timer = 0f;
            currentIndex = (currentIndex + 1) % Facts.Length;
            Refresh();
        }
    }

    // ── update all visible elements for the current fact ──────────────────
    private void Refresh()
    {
        if (subtitleText != null)
            subtitleText.text = Facts[currentIndex];

        if (numText != null)
            numText.text = (currentIndex + 1) + "/" + Facts.Length;

        for (int i = 0; i < dots.Count; i++)
        {
            bool active = (i == currentIndex);
            dots[i].sprite = active ? lineFillSprite : lineSprite;
        }
    }
}
