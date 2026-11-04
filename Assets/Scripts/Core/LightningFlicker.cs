using UnityEngine;

/// <summary>
/// Animates the lightning bolts exported in ethernetcable_v2.fbx.
///
/// SETUP
///   1. Drag ethernetcable_v2.fbx into the scene.
///   2. Add this component to the "Lightning" child (parent of Lightning_Bolt_1/2/3).
///   3. Optional: assign a material to the bolts (any shader with emission:
///      URP/Lit, Standard, or an Unlit shader). The script sets colour + emission.
///   4. Add a Bloom post-process effect to your camera volume for the glow.
///
/// Each bolt's pivot sits on CableAnchor_A, so scaling the bolt along the cable axis
/// makes the lightning shoot from the start plug to the end plug.
/// </summary>
[DisallowMultipleComponent]
public class LightningFlicker : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Bolt renderers. Leave empty to use every Renderer under this object.")]
    public Renderer[] bolts;

    [Tooltip("CableAnchor_B (far plug). Found automatically by name if left empty.")]
    public Transform endAnchor;

    [Header("Look")]
    public Color color = new Color(0.5f, 0.85f, 1f, 1f);  // brighter, more saturated blue-white
    public float minIntensity = 12f;   // was 3  — much stronger glow floor
    public float maxIntensity = 28f;   // was 8  — very bright peak so Bloom kicks in hard

    [Tooltip("Seconds between bolt shape changes (flicker speed).")]
    public float shapeSwitchInterval = 0.04f;  // slightly faster flicker

    [Header("Timing")]
    [Tooltip("If true the bolt shoots from the start plug to the end plug.")]
    public bool travel = true;
    public float travelTime  = 0.15f;  // was 0.2  — snappier travel
    public float holdTime    = 0.6f;   // was 0.4  — bolt stays visible longer
    public float pauseTime   = 0.1f;   // was 0.25 — shorter dark gap between strikes

    enum Phase { Travel, Hold, Pause }

    Material[] mats;
    Vector3[]  baseScales;
    Phase      phase;
    float      phaseTimer;
    float      shapeTimer;
    int        current = -1;
    int        axis;       // local axis that runs along the cable
    bool       canTravel;

    void Awake()
    {
        if (bolts == null || bolts.Length == 0)
            bolts = GetComponentsInChildren<Renderer>(true);

        if (endAnchor == null)
            endAnchor = FindByName(transform.root, "CableAnchor_B");

        mats       = new Material[bolts.Length];
        baseScales = new Vector3[bolts.Length];

        for (int i = 0; i < bolts.Length; i++)
        {
            mats[i]       = bolts[i].material;   // per-renderer instance
            baseScales[i] = bolts[i].transform.localScale;
            ApplyLook(mats[i], maxIntensity);
            bolts[i].enabled = false;
        }
    }

    void Start()
    {
        canTravel = travel && endAnchor != null && bolts.Length > 0;

        if (canTravel)
        {
            // Work out which local axis of the bolt points from anchor A to anchor B.
            Vector3 l = bolts[0].transform.InverseTransformPoint(endAnchor.position);
            Vector3 a = new Vector3(Mathf.Abs(l.x), Mathf.Abs(l.y), Mathf.Abs(l.z));
            axis = (a.x >= a.y && a.x >= a.z) ? 0 : (a.y >= a.z ? 1 : 2);
        }

        BeginPhase(canTravel ? Phase.Travel : Phase.Hold);
    }

    void Update()
    {
        if (bolts.Length == 0) return;

        phaseTimer += Time.deltaTime;

        switch (phase)
        {
            case Phase.Travel:
                SetProgress(Mathf.Clamp01(phaseTimer / Mathf.Max(travelTime, 0.0001f)));
                if (phaseTimer >= travelTime) BeginPhase(Phase.Hold);
                break;

            case Phase.Hold:
                if (phaseTimer >= holdTime) BeginPhase(Phase.Pause);
                break;

            case Phase.Pause:
                if (phaseTimer >= pauseTime)
                    BeginPhase(canTravel ? Phase.Travel : Phase.Hold);
                break;
        }

        if (phase != Phase.Pause)
        {
            shapeTimer -= Time.deltaTime;
            if (shapeTimer <= 0f)
            {
                shapeTimer = shapeSwitchInterval;
                NextBolt();
            }
        }
    }

    // ── Called by CableManager to move anchors after the cable is placed ────
    /// <summary>
    /// Reposition CableAnchor_A (this transform's root start) and CableAnchor_B
    /// to match the actual port world positions, then recalculate the travel axis.
    /// Call this immediately after the cable prefab is instantiated and scaled.
    /// </summary>
    public void SetAnchors(Vector3 startWorld, Vector3 endWorld)
    {
        // Move anchor A (the root of the Lightning object) to startWorld
        Transform anchorA = FindByName(transform.root, "CableAnchor_A");
        if (anchorA != null) anchorA.position = startWorld;

        // Move anchor B to endWorld
        if (endAnchor != null) endAnchor.position = endWorld;

        // Recalculate axis now that anchors are in their final positions
        if (canTravel && bolts.Length > 0)
        {
            Vector3 l = bolts[0].transform.InverseTransformPoint(endWorld);
            Vector3 a = new Vector3(Mathf.Abs(l.x), Mathf.Abs(l.y), Mathf.Abs(l.z));
            axis = (a.x >= a.y && a.x >= a.z) ? 0 : (a.y >= a.z ? 1 : 2);
        }
    }

    void BeginPhase(Phase p)
    {
        phase      = p;
        phaseTimer = 0f;

        if (p == Phase.Pause)
        {
            ShowOnly(-1);
            return;
        }

        SetProgress(p == Phase.Travel ? 0f : 1f);
        shapeTimer = shapeSwitchInterval;
        NextBolt();
    }

    void NextBolt()
    {
        int next = 0;
        if (bolts.Length > 1)
        {
            next = current;
            while (next == current) next = Random.Range(0, bolts.Length);
        }

        current = next;
        ShowOnly(current);
        ApplyLook(mats[current], Random.Range(minIntensity, maxIntensity));
    }

    void ShowOnly(int index)
    {
        for (int i = 0; i < bolts.Length; i++)
            bolts[i].enabled = (i == index);
    }

    // 0 = bolt collapsed onto the start plug, 1 = bolt reaches the end plug.
    void SetProgress(float p)
    {
        if (!canTravel) p = 1f;
        p = Mathf.Max(p, 0.001f);

        for (int i = 0; i < bolts.Length; i++)
        {
            Vector3 s    = baseScales[i];
            s[axis]      = baseScales[i][axis] * p;
            bolts[i].transform.localScale = s;
        }
    }

    /// <summary>
    /// Change the lightning bolt colour at runtime (e.g. green on ping success, red on failure).
    /// Takes effect immediately on the next bolt flash.
    /// </summary>
    public void SetColor(Color newColor)
    {
        color = newColor;

        // Refresh any currently-visible bolt material right away
        if (mats != null)
        {
            for (int i = 0; i < mats.Length; i++)
                ApplyLook(mats[i], Random.Range(minIntensity, maxIntensity));
        }

        Debug.Log($"⚡ LightningFlicker color set to {newColor}");
    }

    void ApplyLook(Material m, float intensity)
    {
        if (m == null) return;

        // Use a fully-bright HDR tint so the bolt is white-hot at the core
        Color brightColor = color * 2f;   // HDR over-drive for Bloom
        brightColor.a = 1f;

        if (m.HasProperty("_BaseColor"))    m.SetColor("_BaseColor", brightColor);
        if (m.HasProperty("_Color"))        m.SetColor("_Color", brightColor);

        // Force emission on and set to HDR intensity
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);

        // Make bolts render on top of everything (Transparent+1 queue) so the
        // cable mesh doesn't occlude them
        m.renderQueue = 3001;

        // If the material supports it, disable depth write so it always shows
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
    }

    static Transform FindByName(Transform t, string name)
    {
        if (t.name == name) return t;

        foreach (Transform c in t)
        {
            Transform r = FindByName(c, name);
            if (r != null) return r;
        }

        return null;
    }

    void OnDestroy()
    {
        if (mats == null) return;

        foreach (Material m in mats)
            if (m != null) Destroy(m);
    }
}
