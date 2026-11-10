using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Attach this to the ModulesView GameObject in the Main Menu scene.
////// What this script does:
///   1. Wires the Close button (Header/Close) to hide ModulesView.
///   2. Reads StreamingAssets/modules.json.
///   3. Uses your designed Row1 as a template — clones it once per module,
///      fills in Title and Desc text, then destroys the original templates.
///   4. Updates the Count label (Header/Count) with the real module count.
///   5. Updates the Content height so the GridLayoutGroup shows all rows.
///
/// No rows need to be pre-placed in the scene — Row1 is only used as a
/// clone template and is deleted after all rows are spawned.
/// </summary>
public class ModulesPanel : MonoBehaviour
{
    // ── data model ────────────────────────────────────────────────────────
    [Serializable] private class ModuleData
    {
        public int    id;
        public string title;
        public string description;
        public string category;
        public string duration;
        public string type; // "Lab" or "Lesson"
    }
    [Serializable] private class ModulesWrapper { public List<ModuleData> modules; }

    // ─────────────────────────────────────────────────────────────────────
    private void Start()
    {
        // Wire Close button
        var closeTF = transform.Find("Header/Close");
        if (closeTF != null)
        {
            var btn = closeTF.GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(() => gameObject.SetActive(false));
        }
        else
        {
            Debug.LogWarning("[ModulesPanel] 'Header/Close' not found.");
        }

        StartCoroutine(LoadAndPopulate());
    }

    private IEnumerator LoadAndPopulate()
    {
        string json = null;
        string path = Path.Combine(Application.streamingAssetsPath, "modules.json");

#if UNITY_ANDROID && !UNITY_EDITOR
        using var req = UnityWebRequest.Get(path);
        yield return req.SendWebRequest();
        if (req.result == UnityWebRequest.Result.Success)
            json = req.downloadHandler.text;
        else
            Debug.LogWarning("[ModulesPanel] Could not load modules.json: " + req.error);
#else
        if (File.Exists(path))
            json = File.ReadAllText(path);
        else
            Debug.LogWarning("[ModulesPanel] modules.json not found at: " + path);
        yield return null;
#endif

        if (string.IsNullOrEmpty(json)) yield break;

        var wrapper = JsonUtility.FromJson<ModulesWrapper>(json);
        if (wrapper?.modules == null || wrapper.modules.Count == 0) yield break;

        var modules = wrapper.modules;

        // ── update count label ────────────────────────────────────────────
        var countTF = transform.Find("Header/Count");
        if (countTF != null)
        {
            var tmp = countTF.GetComponent<TextMeshProUGUI>();
            if (tmp != null) tmp.text = modules.Count + " Modules Available";
        }

        // Also update the Subheader on the Modules button card
        var modulesBtn = transform.parent?.Find("Modules");
        if (modulesBtn != null)
        {
            var subTF = modulesBtn.Find("Subheader");
            if (subTF != null)
            {
                var tmp = subTF.GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.text = modules.Count + " available";
            }
        }

        // ── find Content and the row template ─────────────────────────────
        var contentTF = transform.Find("Scroll View/Viewport/Content");
        if (contentTF == null)
        {
            Debug.LogWarning("[ModulesPanel] 'Scroll View/Viewport/Content' not found.");
            yield break;
        }

        // Row1 is the template you designed — we clone it per module
        var templateTF = contentTF.Find("Row1");
        if (templateTF == null)
        {
            Debug.LogWarning("[ModulesPanel] Template 'Row1' not found inside Content.");
            yield break;
        }

        // Deactivate template while we work so it doesn't flash
        templateTF.gameObject.SetActive(false);

        // ── spawn one row per module ──────────────────────────────────────
        foreach (var mod in modules)
        {
            var row = Instantiate(templateTF.gameObject, contentTF);
            row.name = "Row_" + mod.id;
            row.SetActive(true);

            // Title
            var titleTF = row.transform.Find("Title");
            if (titleTF != null)
            {
                var tmp = titleTF.GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.text = mod.title;
            }

            // Desc
            var descTF = row.transform.Find("Desc");
            if (descTF != null)
            {
                var tmp = descTF.GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.text = mod.description;
            }

            // Tap to open the viewer — add or reuse Button on the row root
            var btn = row.GetComponent<Button>();
            if (btn == null) btn = row.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();

            int capturedId    = mod.id;
            string capturedTitle = mod.title;
            btn.onClick.AddListener(() =>
            {
                // Hide the modules list panel while viewing
                gameObject.SetActive(false);
                ModuleViewer.Open(capturedId, capturedTitle);
            });
        }

        // Destroy all original placeholder rows (Row1, Row2, etc.)
        // — anything that isn't a "Row_N" spawned row
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < contentTF.childCount; i++)
        {
            var child = contentTF.GetChild(i);
            if (!child.name.StartsWith("Row_"))
                toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
            Destroy(go);

        // ── resize Content so all rows and headers are visible ────────────
        var grid = contentTF.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            float cellH    = grid.cellSize.y;
            float spacingH = grid.spacing.y;
            // GridLayoutGroup treats ALL children (rows + section headers) as
            // equal cells — it ignores LayoutElement.minHeight on headers,
            // so every child gets cellSize.y height.
            int totalChildren = modules.Count + 2; // 2 section header rows
            float totalH = totalChildren * cellH
                         + Mathf.Max(0, totalChildren - 1) * spacingH
                         + grid.padding.top + grid.padding.bottom;

            var contentRT = contentTF.GetComponent<RectTransform>();
            contentRT.sizeDelta = new Vector2(contentRT.sizeDelta.x, totalH);
        }
    }
}
