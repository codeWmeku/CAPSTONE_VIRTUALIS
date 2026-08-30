using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Attach to the "ModulesViewer" GameObject (direct child of Canvas).
/// Set it inactive by default.
///
/// Hierarchy it expects (all paths relative to ModulesViewer):
///
///   ModuleVIewer_Bg/TopBar/Back_Btn       Button  — wired to Close()
///   ModuleVIewer_Bg/TopBar/Title          TMP     — module name
///   ModuleVIewer_Bg/TopBar/Subtitle       TMP     — section title
///   ModuleVIewer_Bg/TopBar/Counter        TMP     — "1 / 6"
///   ModuleVIewer_Bg/ProgressBar/ProgressBarFill   RectTransform fill
///   ModuleVIewer_Bg/Scroll View           ScrollRect
///   ModuleVIewer_Bg/Scroll View/Viewport/Content  content blocks spawned here
///   Footer/Prev_Btn                       Button
///   Footer/Next_Btn                       Button + Image
///   Footer/Dots                           HorizontalLayoutGroup  — dot template cloned here
///   Footer/Dots/Dot1                      Image + Button  — used as dot template
///
/// Call:  ModuleViewer.Open(moduleId, moduleTitle);
/// </summary>
public class ModuleViewer : MonoBehaviour
{
    [Header("Font")]
    public TMP_FontAsset fontAsset;

    [Header("Nav Button Sprites")]
    [Tooltip("Next button sprite (normal state)")]
    public Sprite nextNormalSprite;
    [Tooltip("Next button sprite when on the last section (Done)")]
    public Sprite nextDoneSprite;
    [Tooltip("Prev button sprite when active (section 2+)")]
    public Sprite prevActiveSprite;
    [Tooltip("Prev button sprite when disabled (section 1)")]
    public Sprite prevDisabledSprite;

    [Header("Dot Sprites")]
    public Sprite dotInactiveSprite;
    public Sprite dotActiveSprite;
    public Sprite dotCompletedSprite;

    // ── colours ────────────────────────────────────────────────────────────
    private static readonly Color C_Purple      = Hex("#6D28D9");
    private static readonly Color C_Green       = Hex("#16A34A");
    private static readonly Color C_White       = Color.white;
    private static readonly Color C_White90     = new Color(1f, 1f, 1f, 0.90f);
    private static readonly Color C_White70     = new Color(1f, 1f, 1f, 0.70f);
    private static readonly Color C_White15     = new Color(1f, 1f, 1f, 0.15f);
    private static readonly Color C_White10     = new Color(1f, 1f, 1f, 0.10f);
    // heading accent
    private static readonly Color C_PurpleLight = Hex("#C4B5FD");
    // callout tints — semi-transparent so they show on purple bg
    private static readonly Color C_InfoBg      = new Color(0.22f, 0.44f, 0.90f, 0.20f);
    private static readonly Color C_InfoBorder  = Hex("#93C5FD");
    private static readonly Color C_WarnBg      = new Color(0.90f, 0.70f, 0.10f, 0.20f);
    private static readonly Color C_WarnBorder  = Hex("#FCD34D");
    private static readonly Color C_SuccessBg   = new Color(0.13f, 0.77f, 0.37f, 0.20f);
    private static readonly Color C_SuccBorder  = Hex("#6EE7B7");
    private static readonly Color C_TipBg       = new Color(0.90f, 0.62f, 0.10f, 0.20f);
    private static readonly Color C_TipBorder   = Hex("#FCD34D");
    private static readonly Color C_DiagramBg   = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color C_DiagramText = Hex("#4ADE80");
    private static readonly Color C_BadgeBg     = new Color(1f, 1f, 1f, 0.20f);

    // ── runtime state ──────────────────────────────────────────────────────
    private int    moduleId;
    private string moduleTitle;
    private List<ModuleSection> sections = new();
    private int    currentIndex = 0;

    // ── cached UI refs ─────────────────────────────────────────────────────
    private TextMeshProUGUI  tmpTitle;
    private TextMeshProUGUI  tmpSubtitle;
    private TextMeshProUGUI  tmpCounter;
    private RectTransform    progressFill;
    private ScrollRect       scrollRect;
    private RectTransform    contentRoot;
    private Button           prevBtn;
    private Image            prevBtnImg;
    private Button           nextBtn;
    private Image            nextBtnImg;
    private Transform        dotsParent;
    private GameObject       dotTemplate;       // Dot1 — cloned per section
    private List<Image>      dots = new();

    // ── singleton ─────────────────────────────────────────────────────────
    private static ModuleViewer instance;

    public static void Open(int id, string title)
    {
        if (instance == null)
        {
            Debug.LogWarning("[ModuleViewer] No instance in scene.");
            return;
        }
        instance.OpenViewer(id, title);
    }

    private void Awake() => instance = this;

    private void Start()
    {
        CacheRefs();
        gameObject.SetActive(false);
    }

    // ── cache all scene refs once ─────────────────────────────────────────
    private void CacheRefs()
    {
        // Top bar
        var backTF = transform.Find("ModuleVIewer_Bg/TopBar/Back_Btn");
        if (backTF != null)
        {
            var btn = backTF.GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(Close);
        }

        tmpTitle    = GetTMP("ModuleVIewer_Bg/TopBar/Title");
        tmpSubtitle = GetTMP("ModuleVIewer_Bg/TopBar/Subtitle");
        tmpCounter  = GetTMP("ModuleVIewer_Bg/TopBar/Counter");

        // Progress bar fill
        var fillTF = transform.Find("ModuleVIewer_Bg/ProgressBar/ProgressBarFill");
        if (fillTF != null) progressFill = fillTF.GetComponent<RectTransform>();

        // Scroll view
        var svTF = transform.Find("ModuleVIewer_Bg/Scroll View");
        if (svTF != null) scrollRect = svTF.GetComponent<ScrollRect>();

        // Content container
        var contentTF = transform.Find("ModuleVIewer_Bg/Scroll View/Viewport/Content");
        if (contentTF != null) contentRoot = contentTF.GetComponent<RectTransform>();

        // Nav buttons
        var prevTF = transform.Find("Footer/Prev_Btn");
        if (prevTF != null)
        {
            prevBtn    = prevTF.GetComponent<Button>();
            prevBtnImg = prevTF.GetComponent<Image>();
            if (prevBtn != null) prevBtn.onClick.AddListener(GoPrev);
        }

        var nextTF = transform.Find("Footer/Next_Btn");
        if (nextTF != null)
        {
            nextBtn    = nextTF.GetComponent<Button>();
            nextBtnImg = nextTF.GetComponent<Image>();
            if (nextBtn != null) nextBtn.onClick.AddListener(GoNext);
        }

        // Dots — grab container and template, then hide template
        var dotsTF = transform.Find("Footer/Dots");
        if (dotsTF != null)
        {
            dotsParent = dotsTF;
            var tmplTF = dotsTF.Find("Dot1");
            if (tmplTF != null)
            {
                // Instantiate template as a persistent prefab-like copy parented
                // to this GO so it survives SetActive(false) on the viewer
                dotTemplate = Instantiate(tmplTF.gameObject, transform);
                dotTemplate.name = "_DotTemplate";
                dotTemplate.SetActive(false);
            }
        }
    }

    // ── open ──────────────────────────────────────────────────────────────
    private void OpenViewer(int id, string title)
    {
        moduleId    = id;
        moduleTitle = title;
        gameObject.SetActive(true);
        StartCoroutine(LoadAndShow());
    }

    private void Close()
    {
        gameObject.SetActive(false);
        
        // Redirect back to ModulesView
        var modulesView = transform.parent?.Find("ModulesView");
        if (modulesView != null)
        {
            modulesView.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[ModuleViewer] 'ModulesView' not found in parent.");
        }
    }

    // ── load JSON ─────────────────────────────────────────────────────────
    private IEnumerator LoadAndShow()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "module_content.json");
        string json = null;

#if UNITY_ANDROID && !UNITY_EDITOR
        using var req = UnityWebRequest.Get(path);
        yield return req.SendWebRequest();
        if (req.result == UnityWebRequest.Result.Success)
            json = req.downloadHandler.text;
        else
            Debug.LogWarning("[ModuleViewer] " + req.error);
#else
        if (File.Exists(path))
            json = File.ReadAllText(path);
        else
            Debug.LogWarning("[ModuleViewer] module_content.json not found at: " + path);
        yield return null;
#endif

        sections.Clear();
        if (!string.IsNullOrEmpty(json))
        {
            var file = ModuleContentParser.Parse(json);
            if (file?.modules != null)
                foreach (var m in file.modules)
                    if (m.id == moduleId)
                    {
                        sections = m.sections ?? new List<ModuleSection>();
                        Debug.Log($"[ModuleViewer] Loaded module {moduleId}: {sections.Count} sections");
                        if (sections.Count > 0 && sections[0].content != null)
                            foreach (var b in sections[0].content)
                                Debug.Log($"  block type={b.type} items={b.items?.Count ?? 0} text='{b.text}'");
                        break;
                    }
        }

        currentIndex = 0;
        BuildDots();
        ShowSection(0);
    }

    // ── navigation ────────────────────────────────────────────────────────
    private void ShowSection(int index)
    {
        if (sections.Count == 0) return;
        currentIndex = Mathf.Clamp(index, 0, sections.Count - 1);
        var sec = sections[currentIndex];

        // top bar text
        if (tmpTitle    != null) tmpTitle.text    = moduleTitle;
        if (tmpSubtitle != null) tmpSubtitle.text = sec.title;
        if (tmpCounter  != null) tmpCounter.text  = (currentIndex + 1) + " / " + sections.Count;

        // progress fill — controlled by anchorMax.x (0 = empty, 1 = full)
        if (progressFill != null)
        {
            float pct = (float)(currentIndex + 1) / sections.Count;
            progressFill.anchorMin = new Vector2(0f, 0f);
            progressFill.anchorMax = new Vector2(pct, 1f);
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
        }

        // prev button — swap sprite so it's clearly visible/invisible
        if (prevBtn != null)
        {
            bool canPrev = currentIndex > 0;
            prevBtn.interactable = canPrev;
            if (prevBtnImg != null)
                prevBtnImg.sprite = (canPrev && prevActiveSprite != null)
                    ? prevActiveSprite
                    : (prevDisabledSprite != null ? prevDisabledSprite : prevBtnImg.sprite);
        }

        // next / done button — swap sprite on last section
        bool isLast = currentIndex == sections.Count - 1;
        if (nextBtnImg != null)
        {
            if (isLast && nextDoneSprite != null)
                nextBtnImg.sprite = nextDoneSprite;
            else if (!isLast && nextNormalSprite != null)
                nextBtnImg.sprite = nextNormalSprite;
        }

        // dots
        for (int i = 0; i < dots.Count; i++)
        {
            var dotImg = dots[i];
            var dotRT  = dotImg.rectTransform;
            if (i == currentIndex)
            {
                if (dotActiveSprite != null)   dotImg.sprite = dotActiveSprite;
                dotRT.sizeDelta = new Vector2(60f, dotRT.sizeDelta.y);
            }
            else if (i < currentIndex)
            {
                if (dotCompletedSprite != null) dotImg.sprite = dotCompletedSprite;
                dotRT.sizeDelta = new Vector2(27f, dotRT.sizeDelta.y);
            }
            else
            {
                if (dotInactiveSprite != null)  dotImg.sprite = dotInactiveSprite;
                dotRT.sizeDelta = new Vector2(27f, dotRT.sizeDelta.y);
            }
        }

        // content blocks
        SpawnContentBlocks(sec);

        // scroll to top
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void GoNext()
    {
        if (currentIndex >= sections.Count - 1) Close();
        else ShowSection(currentIndex + 1);
    }

    private void GoPrev()
    {
        if (currentIndex > 0) ShowSection(currentIndex - 1);
    }

    // ── build nav dots from Dot1 template ─────────────────────────────────
    private void BuildDots()
    {
        if (dotsParent == null || dotTemplate == null) return;

        // remove all existing dots except the template
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < dotsParent.childCount; i++)
            toDestroy.Add(dotsParent.GetChild(i).gameObject);
        foreach (var go in toDestroy)
            Destroy(go);

        dots.Clear();

        for (int i = 0; i < sections.Count; i++)
        {
            var dot = Instantiate(dotTemplate, dotsParent);
            dot.name = "Dot_" + (i + 1);
            dot.SetActive(true);

            var img = dot.GetComponent<Image>();
            if (img != null) dots.Add(img);

            // wire click
            int captured = i;
            var btn = dot.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    currentIndex = captured;
                    ShowSection(captured);
                });
            }
        }
    }

    // ── spawn content blocks ──────────────────────────────────────────────
    private void SpawnContentBlocks(ModuleSection sec)
    {
        if (contentRoot == null) return;

        // clear old blocks
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);

        // ensure Content has the layout components needed to stack blocks
        if (contentRoot.GetComponent<VerticalLayoutGroup>() == null)
        {
            var vlg = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding            = new RectOffset(32, 32, 20, 20);
            vlg.spacing            = 18f;
            vlg.childForceExpandWidth  = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth  = true;
            vlg.childControlHeight = true;
        }

        if (contentRoot.GetComponent<ContentSizeFitter>() == null)
        {
            var csf = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
        }

        // add a subtle dark card behind all content so text is readable
        if (contentRoot.GetComponent<Image>() == null)
            contentRoot.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f);

        if (sec.content == null) return;

        foreach (var block in sec.content)
        {
            switch (block.type)
            {
                case "paragraph": BuildParagraph(block);  break;
                case "heading":   BuildHeading(block);    break;
                case "callout":   BuildCallout(block);    break;
                case "tip":       BuildTip(block);        break;
                case "keypoints": BuildKeypoints(block);  break;
                case "diagram":   BuildDiagram(block);    break;
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
    }

    // ── block builders ────────────────────────────────────────────────────

    private void BuildParagraph(ContentBlock block)
    {
        var go  = NewBlock("Paragraph");
        var tmp = go.AddComponent<TextMeshProUGUI>();
        ApplyFont(tmp);
        tmp.text               = block.text;
        tmp.fontSize           = 36f;
        tmp.color              = C_White90;
        tmp.textWrappingMode   = TextWrappingModes.Normal;
        AutoSize(go);
    }

    private void BuildHeading(ContentBlock block)
    {
        var row = NewHRow("Heading");
        AddLE(row, minH: 60f);

        var strip = NewChild("Strip", row.transform);
        strip.AddComponent<Image>().color = C_PurpleLight;
        AddLE(strip, minW: 8f, fixW: true);

        var gap = NewChild("Gap", row.transform);
        gap.AddComponent<Image>().color = Color.clear;
        AddLE(gap, minW: 16f, fixW: true);

        var textGO = NewChild("Text", row.transform);
        AddLE(textGO, flexW: true);
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        ApplyFont(tmp);
        tmp.text               = block.text;
        tmp.fontSize           = 40f;
        tmp.fontStyle          = FontStyles.Bold;
        tmp.color              = C_White;
        tmp.textWrappingMode   = TextWrappingModes.Normal;
        AutoSize(textGO);
        AutoSize(row);
    }

    private void BuildCallout(ContentBlock block)
    {
        Color bg, border;
        string icon;
        switch (block.variant)
        {
            case "warning": bg = C_WarnBg;    border = C_WarnBorder; icon = "!";  break;
            case "success": bg = C_SuccessBg; border = C_SuccBorder; icon = "OK"; break;
            default:        bg = C_InfoBg;    border = C_InfoBorder; icon = "i";  break;
        }
        BuildCalloutRow("Callout", bg, border, icon, block.text);
    }

    private void BuildTip(ContentBlock block)
        => BuildCalloutRow("Tip", C_TipBg, C_TipBorder, "TIP", block.text);

    private void BuildCalloutRow(string name, Color bg, Color border, string icon, string text)
    {
        var outer = NewBlock(name);
        outer.AddComponent<Image>().color = bg;
        AddLE(outer, minH: 60f);
        AutoSize(outer);

        var vlg = outer.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 8, 6, 6);
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = true;

        var row = NewHRow("Row", outer.transform);
        AutoSize(row);

        var strip = NewChild("Strip", row.transform);
        strip.AddComponent<Image>().color = border;
        AddLE(strip, minW: 6f, fixW: true);

        var padL = NewChild("PadL", row.transform);
        padL.AddComponent<Image>().color = Color.clear;
        AddLE(padL, minW: 10f, fixW: true);

        var iconGO = NewChild("Icon", row.transform);
        AddLE(iconGO, minW: 60f, fixW: true);
        var iconTMP = iconGO.AddComponent<TextMeshProUGUI>();
        ApplyFont(iconTMP);
        iconTMP.text      = icon;
        iconTMP.fontSize  = 30f;
        iconTMP.color     = border;
        iconTMP.alignment = TextAlignmentOptions.MidlineLeft;

        var padR = NewChild("PadR", row.transform);
        padR.AddComponent<Image>().color = Color.clear;
        AddLE(padR, minW: 8f, fixW: true);

        var txtGO = NewChild("Text", row.transform);
        AddLE(txtGO, flexW: true);
        var tmp = txtGO.AddComponent<TextMeshProUGUI>();
        ApplyFont(tmp);
        tmp.text               = text;
        tmp.fontSize           = 32f;
        tmp.color              = C_White90;
        tmp.textWrappingMode   = TextWrappingModes.Normal;
        AutoSize(txtGO);
    }

    private void BuildKeypoints(ContentBlock block)
    {
        if (block.items == null || block.items.Count == 0) return;

        var container = NewBlock("Keypoints");
        container.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.20f);
        var vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.padding            = new RectOffset(16, 16, 14, 14);
        vlg.spacing            = 14f;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = true;
        AutoSize(container);

        for (int i = 0; i < block.items.Count; i++)
        {
            var row = NewHRow("KP_" + i, container.transform);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            AutoSize(row);

            var badge = NewChild("Badge", row.transform);
            AddLE(badge, minW: 36f, minH: 36f, fixW: true);
            badge.AddComponent<Image>().color = C_BadgeBg;

            // TMP must be on a child — Unity won't allow Image + TMP on same GO
            var badgeLabel = NewChild("BadgeLabel", badge.transform);
            var badgeRT = badgeLabel.GetComponent<RectTransform>();
            badgeRT.anchorMin = Vector2.zero;
            badgeRT.anchorMax = Vector2.one;
            badgeRT.offsetMin = badgeRT.offsetMax = Vector2.zero;
            var numTMP = badgeLabel.AddComponent<TextMeshProUGUI>();
            ApplyFont(numTMP);
            numTMP.text      = (i + 1).ToString();
            numTMP.fontSize  = 22f;
            numTMP.color     = C_White;
            numTMP.fontStyle = FontStyles.Bold;
            numTMP.alignment = TextAlignmentOptions.Center;

            var gap = NewChild("Gap", row.transform);
            gap.AddComponent<Image>().color = Color.clear;
            AddLE(gap, minW: 10f, fixW: true);

            var txtGO = NewChild("Text", row.transform);
            AddLE(txtGO, flexW: true);
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(tmp);
            tmp.text               = block.items[i];
            tmp.fontSize           = 32f;
            tmp.color              = C_White90;
            tmp.textWrappingMode   = TextWrappingModes.Normal;
            AutoSize(txtGO);
        }
    }

    private void BuildDiagram(ContentBlock block)
    {
        var outer = NewBlock("Diagram");
        outer.AddComponent<Image>().color = C_DiagramBg;
        AddLE(outer, minH: 80f);
        AutoSize(outer);

        var vlg = outer.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 14, 14);
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = true;

        var code = NewChild("Code", outer.transform);
        var tmp  = code.AddComponent<TextMeshProUGUI>();
        ApplyFont(tmp);
        tmp.text               = block.diagram;
        tmp.fontSize           = 28f;
        tmp.color              = C_DiagramText;
        tmp.textWrappingMode   = TextWrappingModes.NoWrap;
        tmp.overflowMode       = TextOverflowModes.Overflow;
        tmp.characterSpacing   = 2f;
        AutoSize(code);
    }

    // ── helpers ───────────────────────────────────────────────────────────

    /// <summary>New block directly under contentRoot.</summary>
    private GameObject NewBlock(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(contentRoot, false);
        go.layer = 5;
        go.AddComponent<RectTransform>();
        return go;
    }

    /// <summary>New HorizontalLayoutGroup row under the given parent (contentRoot if null).</summary>
    private GameObject NewHRow(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ?? contentRoot, false);
        go.layer = 5;
        go.AddComponent<RectTransform>();
        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment         = TextAnchor.MiddleLeft;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        hlg.childControlWidth  = true;
        hlg.childControlHeight = true;
        hlg.spacing = 0f;
        return go;
    }

    private static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = 5;
        go.AddComponent<RectTransform>();
        return go;
    }

    private TextMeshProUGUI GetTMP(string path)
    {
        var tf = transform.Find(path);
        return tf != null ? tf.GetComponent<TextMeshProUGUI>() : null;
    }

    private void ApplyFont(TextMeshProUGUI tmp)
    {
        if (fontAsset != null) tmp.font = fontAsset;
    }

    private static void AutoSize(GameObject go)
    {
        var csf = go.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void AddLE(GameObject go,
        float minW = -1f, float minH = -1f,
        bool fixW = false, bool flexW = false)
    {
        var le = go.AddComponent<LayoutElement>();
        if (minW >= 0) le.minWidth  = minW;
        if (minH >= 0) le.minHeight = minH;
        le.flexibleWidth  = flexW ? 1f : (fixW ? 0f : -1f);
        le.flexibleHeight = -1f;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }
}
