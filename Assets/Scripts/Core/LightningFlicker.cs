using UnityEngine;

/// <summary>
/// Animates a glowing sphere along a cable to simulate data transmission.
/// The sphere runs continuously from start to end with a smooth looping animation.
/// </summary>
public class LightningFlicker : MonoBehaviour
{
    [SerializeField] private Renderer[] bolts;  // Now contains the sphere renderer
    [SerializeField] private Transform  endAnchor;       // "CableAnchor_B" — found by name if empty
    [SerializeField] private Color      color            = new Color(0f, 1f, 0.2f, 1f); // Green
    [SerializeField] private float      minIntensity     = 2f;
    [SerializeField] private float      maxIntensity     = 4f;
            
    // ── Private state ─────────────────────────────────────────────────────────

    private Material[] mats;
    private Vector3    startPosition;
    private float      travelProgress = 0f;
    private bool       initialized = false;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Find all sphere renderers (now just one sphere typically)
        if (bolts == null || bolts.Length == 0)
        {
            var boltList = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                Debug.Log($"[LightningFlicker] Checking renderer: {n}");
                if (n.Contains("Bolt") || n.Contains("bolt") || n.Contains("Lightning"))
                {
                    boltList.Add(r);
                    Debug.Log($"  ✓ Added as bolt: {n}");
                }
            }
            bolts = boltList.ToArray();
            Debug.Log($"[LightningFlicker] Found {bolts.Length} bolt renderers total");
        }
        else
        {
            Debug.Log($"[LightningFlicker] Using pre-assigned bolts array: {bolts.Length} renderers");
        }

        // Find CableAnchor_B from root if not assigned in Inspector
        if (endAnchor == null)
            endAnchor = FindByName(transform.root, "CableAnchor_B");

        if (endAnchor == null)
            Debug.LogWarning("[LightningFlicker] No CableAnchor_B found!");

        // Create per-renderer material instances
        mats = new Material[bolts.Length];
        for (int i = 0; i < bolts.Length; i++)
        {
            mats[i]           = new Material(bolts[i].material);
            bolts[i].material = mats[i];
            ApplyLook(mats[i], maxIntensity);
            bolts[i].enabled  = true;  // Always visible
            Debug.Log($"[LightningFlicker] Bolt {i} ({bolts[i].gameObject.name}) material created and enabled");
        }
    }

    private void Start()
    {
        // Self-initialize if CableManager hasn't called Initialize() yet
        if (!initialized)
            InitializeInternal(
                transform.position,
                endAnchor != null ? endAnchor.position : transform.position);
    }

    private void Update()
    {
        if (!initialized || bolts.Length == 0) return;

        // Flicker effect: randomly show/hide different bolts
        travelProgress += Time.deltaTime;
        
        // Switch active bolt every 0.05 seconds for flicker effect
        if (travelProgress >= 0.05f)
        {
            travelProgress = 0f;
            
            // Randomly pick a bolt to show (or none)
            int boltToShow = Random.Range(-1, bolts.Length); // -1 means hide all for brief moment
            
            for (int i = 0; i < bolts.Length; i++)
            {
                bolts[i].enabled = (i == boltToShow);
            }
            
            // Pulse the emission intensity
            if (boltToShow >= 0 && boltToShow < mats.Length)
            {
                float pulse = Random.Range(minIntensity, maxIntensity);
                ApplyLook(mats[boltToShow], pulse);
            }
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Must be called by CableManager to set the start and end positions.
    /// Starts the continuous running light animation.
    /// </summary>
    public void Initialize(Vector3 startWorld, Vector3 endWorld)
    {
        InitializeInternal(startWorld, endWorld);
    }

    /// <summary>Legacy entry point — kept for backwards compatibility.</summary>
    public void SetAnchors(Vector3 startWorld, Vector3 endWorld)
    {
        Initialize(startWorld, endWorld);
    }

    /// <summary>Recolour the glowing sphere.</summary>
    public void SetColor(Color newColor)
    {
        color = newColor;
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            ApplyLook(mats[i], maxIntensity);
    }

    private void OnDestroy()
    {
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null) Destroy(mats[i]);
    }

    // ── Internal init ─────────────────────────────────────────────────────────

    private void InitializeInternal(Vector3 startWorld, Vector3 endWorld)
    {
        initialized = true;
        startPosition = startWorld;
        travelProgress = 0f;

        Debug.Log($"[LightningFlicker] InitializeInternal called - {bolts.Length} bolts, endAnchor={(endAnchor != null ? "found" : "NULL")}");
        Debug.Log($"[LightningFlicker] Start: {startWorld}, End: {endWorld}");
    }

    // ── Material helper ───────────────────────────────────────────────────────

    private void ApplyLook(Material m, float intensity)
    {
        // Bright base color
        Color bright = color * 1.5f;
        bright.a = 1f;

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", bright);
        if (m.HasProperty("_Color"))     m.SetColor("_Color",     bright);

        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor"))
            m.SetColor("_EmissionColor", color * intensity);

        m.renderQueue = 3001;
        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    private static Transform FindByName(Transform root, string targetName)
    {
        if (root.name == targetName) return root;
        foreach (Transform child in root)
        {
            Transform found = FindByName(child, targetName);
            if (found != null) return found;
        }
        return null;
    }
}
