using UnityEngine;

/// <summary>
/// Represents a connectable port on a device model.
/// Attach to empty GameObjects at each socket location on a device.
/// </summary>
public class Port : MonoBehaviour
{
    [SerializeField] private string portName;
    [SerializeField] private float portSize = 0.05f;
    [SerializeField] private Color portColor = Color.red;
    [SerializeField] private Color connectedColor = Color.green;
    [SerializeField] private bool createVisualIndicator = true;  // Set to false for ports on models that have their own design

    private bool isConnected = false;
    private GameObject visualSphere;
    private SphereCollider sphereCollider;
    private Renderer sphereRenderer;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(portName))
            portName = gameObject.name;
        portName = portName.Trim();

        SetupPortVisuals();
    }

    private void SetupPortVisuals()
    {
        // Add SphereCollider (trigger) if none exists
        sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider == null)
            sphereCollider = gameObject.AddComponent<SphereCollider>();
        sphereCollider.isTrigger = true;
        sphereCollider.radius = portSize;

        // Only create a visual sphere if:
        // 1. createVisualIndicator is true (default for simple ports)
        // 2. There is no Renderer on this GameObject or its children (meaning no model exists)
        Renderer existing = GetComponentInChildren<Renderer>();
        if (createVisualIndicator && existing == null)
            CreatePortVisualSphere();
        else if (existing != null)
        {
            sphereRenderer = existing;
            // Ports start hidden — level managers call SetPortVisible(true) for relevant tasks
            sphereRenderer.enabled = false;
        }
    }

    private void CreatePortVisualSphere()
    {
        visualSphere = new GameObject("PortVisual");
        visualSphere.transform.SetParent(transform);
        visualSphere.transform.localPosition = Vector3.zero;
        visualSphere.transform.localRotation = Quaternion.identity;
        visualSphere.transform.localScale    = Vector3.one * 0.04f;

        MeshFilter mf = visualSphere.AddComponent<MeshFilter>();
        mf.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        MeshRenderer mr = visualSphere.AddComponent<MeshRenderer>();
        // Use URP Lit in URP projects; fall back to Standard otherwise.
        // Avoid using Standard in URP — it renders magenta.
        Shader sh = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard")
                 ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", portColor);
        if (mat.HasProperty("_Color"))     mat.SetColor("_Color",     portColor);
        mr.material = mat;

        sphereRenderer = mr;

        // Ports are hidden by default — level managers call SetPortVisible(true)
        // only for the ports relevant to the current task.
        visualSphere.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void SetConnected(bool connected)
    {
        isConnected = connected;
        if (sphereRenderer != null)
            sphereRenderer.material.color = isConnected ? connectedColor : portColor;
    }

    public void SetPortVisible(bool visible)
    {
        if (visualSphere != null)
            visualSphere.SetActive(visible);
        else if (sphereRenderer != null)
            sphereRenderer.enabled = visible;

        if (sphereCollider != null) sphereCollider.enabled = visible;
    }

    public void SetPortEmphasized(bool emphasized)
    {
        // Get whichever renderer is active
        Renderer r = sphereRenderer;
        if (r == null && visualSphere != null)
            r = visualSphere.GetComponent<Renderer>();

        if (emphasized)
        {
            if (visualSphere != null) visualSphere.transform.localScale = Vector3.one * 0.06f;
            if (r != null) r.material.color = Color.yellow;
        }
        else
        {
            if (visualSphere != null) visualSphere.transform.localScale = Vector3.one * 0.04f;
            if (r != null) r.material.color = portColor;
        }
    }

    /// <summary>
    /// Override the visual sphere scale directly (called after SetPortEmphasized
    /// when a specific size is needed, e.g. larger switch ports in Level 3).
    /// </summary>
    public void SetPortScale(float scale)
    {
        if (visualSphere != null)
            visualSphere.transform.localScale = Vector3.one * scale;
    }

    public bool IsConnected() => isConnected;
    public string GetPortName() => portName;

    /// <summary>
    /// Called when a Port is added at runtime (e.g. by Level5Manager) so that the
    /// port name and visuals are set up before Awake's default path runs — or as a
    /// post-Awake override when the name needs to be injected programmatically.
    /// </summary>
    public void InitializeRuntimePort(string name)
    {
        portName = string.IsNullOrWhiteSpace(name) ? gameObject.name : name.Trim();

        // Rebuild visuals in case Awake already ran with the wrong name,
        // or hasn't run yet (AddComponent → Awake fires immediately in Edit mode
        // but we call this right after AddComponent in Play mode too).
        SetupPortVisuals();
    }
}
