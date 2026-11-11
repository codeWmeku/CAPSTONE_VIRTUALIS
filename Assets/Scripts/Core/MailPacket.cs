using UnityEngine;

/// <summary>
/// Cisco Packet Tracer-style data packet animation.
///
/// A small coloured square glides from port A to port B, disappears, pauses,
/// then repeats (optionally ping-ponging back). The square always faces the camera.
///
/// This script creates its own quad mesh — the FBX MailEnvelope mesh is hidden.
/// It detaches from the cable hierarchy on Start() so the cable root's non-uniform
/// scale never distorts it. Everything runs in world space.
///
/// CableManager calls SetEndpoints(from, to) and SetColor(c) after building the cable.
/// </summary>
[DisallowMultipleComponent]
public class MailPacket : MonoBehaviour
{
    [Header("Timing")]
    public float travelTime = 1.0f;    // seconds A→B
    public float pauseTime  = 0.3f;    // seconds pause at destination
    public bool  pingPong   = true;    // true = A→B→A→B…, false = always A→B

    [Header("Appearance")]
    public float packetSize = 0.02f;   // world-space size of the square icon (metres)
    public Color color      = new Color(1f, 0.85f, 0.1f);  // Packet Tracer yellow-orange

    // ── Private ───────────────────────────────────────────────────────────────

    private enum State { Travel, Pause }
    private State   state    = State.Pause;
    private float   timer    = 0f;
    private bool    reverse  = false;
    private bool    ready    = false;
    private bool    isAnimating = true; // false = hidden; controlled by CableManager toggle

    private Vector3 ptA, ptB;           // world-space endpoints set by CableManager
    private Camera  mainCam;

    private GameObject   icon;
    private MeshRenderer iconRenderer;
    private Material     iconMat;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Awake()
    {
        // Silence the FBX Animator if present
        Animator anim = GetComponentInParent<Animator>();
        if (anim != null) anim.enabled = false;

        // Hide all renderers that came from the FBX (MailEnvelope mesh etc.)
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.enabled = false;

        mainCam = Camera.main;
        CreateIcon();
    }

    private void Start()
    {
        // Detach so the cable root's non-uniform stretch scale never reaches us.
        transform.SetParent(null, true);

        if (ready && isAnimating) BeginTravel();
    }

    private void OnEnable()
    {
        isAnimating = true;
        if (icon != null && ready)
            BeginTravel();
    }

    private void OnDisable()
    {
        isAnimating = false;
        if (icon != null)
            icon.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!ready || icon == null || !isAnimating) return;

        timer += Time.deltaTime;

        switch (state)
        {
            case State.Travel:
            {
                float u = Mathf.Clamp01(timer / Mathf.Max(travelTime, 1e-4f));
                float t = Mathf.SmoothStep(0f, 1f, u);   // ease in/out always
                if (reverse) t = 1f - t;

                PlaceIcon(t);

                if (u >= 1f)
                {
                    icon.SetActive(false);
                    state = State.Pause;
                    timer = 0f;
                }
                break;
            }

            case State.Pause:
                if (timer >= pauseTime)
                {
                    if (pingPong) reverse = !reverse;
                    BeginTravel();
                }
                break;
        }
    }

    private void OnDestroy()
    {
        if (iconMat  != null) Destroy(iconMat);
        if (icon     != null) Destroy(icon);
    }

    // ── Called by CableManager ────────────────────────────────────────────────

    /// <summary>Set world-space cable endpoints and kick off the animation.</summary>
    public void SetEndpoints(Vector3 startWorld, Vector3 endWorld)
    {
        ptA = startWorld;
        ptB = endWorld;

        // Scale packet proportional to cable length — always readable but never huge
        float dist = Vector3.Distance(startWorld, endWorld);
        packetSize = Mathf.Clamp(dist * 0.06f, 0.012f, 0.08f);

        // Only start travel on first call; subsequent calls (per-frame cable updates)
        // just update ptA/ptB — LateUpdate uses them live.
        if (!ready)
        {
            ready = true;
            if (gameObject.activeInHierarchy && isAnimating)
                BeginTravel();
        }
    }

    /// <summary>Tint the icon to match the cable colour.</summary>
    public void SetColor(Color c)
    {
        color = c;
        ApplyColor(c);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void BeginTravel()
    {
        state = State.Travel;
        timer = 0f;
        icon.SetActive(true);
        PlaceIcon(reverse ? 1f : 0f);
    }

    /// <param name="t">0 = port A, 1 = port B</param>
    private void PlaceIcon(float t)
    {
        // World-space position along the cable
        Vector3 pos = Vector3.Lerp(ptA, ptB, t);

        // Slight offset perpendicular to cable so it floats above it
        Vector3 dir = (ptB - ptA).normalized;
        if (dir == Vector3.zero) dir = Vector3.forward;

        Vector3 up   = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(dir, up)) > 0.95f) up = Vector3.forward;
        Vector3 side = Vector3.Cross(up, dir).normalized;
        Vector3 lift = Vector3.Cross(dir, side).normalized; // perpendicular to cable, in the up direction

        icon.transform.position = pos + lift * (packetSize * 0.8f);
        icon.transform.localScale = Vector3.one * packetSize;

        // Always face the camera (billboard)
        if (mainCam != null)
            icon.transform.rotation = Quaternion.LookRotation(
                icon.transform.position - mainCam.transform.position);
    }

    private void CreateIcon()
    {
        icon      = new GameObject("PacketIcon");
        icon.transform.SetParent(transform, false);

        // Unit quad (1×1 m, scaled at runtime via localScale)
        Mesh mesh = new Mesh { name = "PacketIconMesh" };
        mesh.SetVertices(new System.Collections.Generic.List<Vector3> {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f)
        });
        mesh.SetUVs(0, new System.Collections.Generic.List<Vector2> {
            new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1)
        });
        mesh.SetTriangles(new int[]{ 0,1,2, 0,2,3 }, 0);
        mesh.RecalculateNormals();

        icon.AddComponent<MeshFilter>().mesh = mesh;
        iconRenderer = icon.AddComponent<MeshRenderer>();
        iconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        iconRenderer.receiveShadows     = false;

        // Unlit material — always fully visible regardless of lighting
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Unlit/Color")
                 ?? Shader.Find("Sprites/Default");
        iconMat = new Material(sh);
        ApplyColor(color);
        iconRenderer.sharedMaterial = iconMat;

        icon.SetActive(false);
    }

    private void ApplyColor(Color c)
    {
        if (iconMat == null) return;
        if (iconMat.HasProperty("_BaseColor")) iconMat.SetColor("_BaseColor", c);
        if (iconMat.HasProperty("_Color"))     iconMat.SetColor("_Color",     c);
    }
}
