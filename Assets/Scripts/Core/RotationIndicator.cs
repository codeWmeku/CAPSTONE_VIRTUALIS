using UnityEngine;

/// <summary>
/// Enhanced visual indicator for object rotation
/// Features:
/// - Glow/highlight around selected objects during rotation
/// - Optional rotation guide (arrows showing rotation direction)
/// - Customizable highlight colors and intensity
/// Can be attached to any device that needs rotation feedback
/// </summary>
public class RotationIndicator : MonoBehaviour
{
    [SerializeField] private Color selectedColor = new Color(0.2f, 0.8f, 1f, 1f); // Cyan highlight
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private float glowIntensity = 1.5f;
    
    [Header("Rotation Guide")]
    [SerializeField] private bool showRotationGuide = false; // Show arrows indicating rotation
    [SerializeField] private float guideScale = 0.2f; // Scale of rotation guide arrows
    [SerializeField] private Color guideColor = new Color(0.2f, 0.8f, 1f, 0.7f); // Cyan with transparency

    private Renderer[] renderers;
    private Material[] originalMaterials;
    private Material[] highlightMaterials;
    private bool isHighlighted = false;
    
    private GameObject rotationGuide;
    private LineRenderer guideLineLeft;
    private LineRenderer guideLineRight;

    private void Awake()
    {
        Debug.Log($"[RotationIndicator] Awake for '{gameObject.name}'");

        // Ensure there is at least one non-trigger collider on this device so that
        // Physics.Raycast can hit it (required by RotationSliderController).
        // If neither this object nor any child has a non-trigger collider, add a
        // BoxCollider sized to the renderer bounds.
        EnsureCollider();

        // Cache all renderers in this object and children
        renderers = GetComponentsInChildren<Renderer>();
        originalMaterials = new Material[renderers.Length];
        highlightMaterials = new Material[renderers.Length];

        // Store original materials and create highlight versions
        for (int i = 0; i < renderers.Length; i++)
        {
            originalMaterials[i] = renderers[i].material;
            highlightMaterials[i] = new Material(renderers[i].material);
            
            // Apply highlight shader properties
            if (highlightMaterials[i].HasProperty("_Color"))
                highlightMaterials[i].SetColor("_Color", selectedColor);
            if (highlightMaterials[i].HasProperty("_EmissionColor"))
                highlightMaterials[i].SetColor("_EmissionColor", selectedColor * glowIntensity);
            if (highlightMaterials[i].HasProperty("_EmissionIntensity"))
                highlightMaterials[i].SetFloat("_EmissionIntensity", glowIntensity);
        }
    }

    /// <summary>
    /// Highlight the object (show it's selected for rotation)
    /// </summary>
    public void Highlight()
    {
        if (isHighlighted)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material = highlightMaterials[i];
        }

        isHighlighted = true;
        
        // Show rotation guide if enabled
        if (showRotationGuide)
        {
            CreateRotationGuide();
        }

        Debug.Log($"✨ Highlighted: {gameObject.name}");
    }

    /// <summary>
    /// Remove highlight (deselect object)
    /// </summary>
    public void RemoveHighlight()
    {
        if (!isHighlighted)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material = originalMaterials[i];
        }

        isHighlighted = false;
        
        // Hide rotation guide
        if (rotationGuide != null)
        {
            Destroy(rotationGuide);
            rotationGuide = null;
        }

        Debug.Log($"✨ Removed highlight: {gameObject.name}");
    }

    /// <summary>
    /// Create visual rotation guide (curved arrows)
    /// </summary>
    private void CreateRotationGuide()
    {
        if (rotationGuide != null)
            return;

        rotationGuide = new GameObject("RotationGuide");
        rotationGuide.transform.SetParent(transform);
        rotationGuide.transform.localPosition = Vector3.zero;

        // Get bounds to position guide above object
        Bounds bounds = GetBounds();
        float guideHeight = bounds.center.y + bounds.extents.y + 0.15f;

        // Create left arrow (counter-clockwise)
        guideLineLeft = CreateArrow("ArrowLeft", new Vector3(-0.15f, guideHeight, 0), true);
        guideLineLeft.transform.SetParent(rotationGuide.transform);

        // Create right arrow (clockwise)
        guideLineRight = CreateArrow("ArrowRight", new Vector3(0.15f, guideHeight, 0), false);
        guideLineRight.transform.SetParent(rotationGuide.transform);

        Debug.Log("✨ Created rotation guide");
    }

    /// <summary>
    /// Create a single arrow line for rotation guide
    /// </summary>
    private LineRenderer CreateArrow(string name, Vector3 position, bool isCounterClockwise)
    {
        GameObject arrowObj = new GameObject(name);
        arrowObj.transform.localPosition = position;

        LineRenderer lineRenderer = arrowObj.AddComponent<LineRenderer>();
        lineRenderer.material = new Material(Shader.Find("Standard"));
        lineRenderer.material.SetColor("_Color", guideColor);
        lineRenderer.startWidth = 0.02f;
        lineRenderer.endWidth = 0.02f;
        lineRenderer.positionCount = 7;

        // Create curved arrow points (circular arc)
        float radius = guideScale;
        float startAngle = isCounterClockwise ? 45f : 315f;
        float endAngle = isCounterClockwise ? 315f : 45f;
        float step = (endAngle - startAngle) / 6f;

        for (int i = 0; i < 7; i++)
        {
            float angle = startAngle + (step * i);
            float radian = angle * Mathf.Deg2Rad;
            Vector3 point = new Vector3(
                Mathf.Cos(radian) * radius,
                0,
                Mathf.Sin(radian) * radius
            );
            lineRenderer.SetPosition(i, point);
        }

        // Add arrowhead
        if (isCounterClockwise)
        {
            lineRenderer.SetPosition(6, new Vector3(radius * 0.7f, 0, -radius * 0.7f));
        }
        else
        {
            lineRenderer.SetPosition(6, new Vector3(radius * 0.7f, 0, radius * 0.7f));
        }

        return lineRenderer;
    }

    /// <summary>
    /// Get the bounds of all child renderers
    /// </summary>
    private Bounds GetBounds()
    {
        if (renderers.Length == 0)
            return new Bounds(transform.position, Vector3.one * 0.2f);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    /// <summary>
    /// Check if this object is currently highlighted
    /// </summary>
    public bool IsHighlighted()
    {
        return isHighlighted;
    }

    /// <summary>
    /// Set whether to show rotation guide
    /// </summary>
    public void SetRotationGuideVisible(bool visible)
    {
        showRotationGuide = visible;
        if (!visible && rotationGuide != null)
        {
            Destroy(rotationGuide);
            rotationGuide = null;
        }
    }

    private void OnDestroy()
    {
        // Clean up materials
        for (int i = 0; i < highlightMaterials.Length; i++)
        {
            if (highlightMaterials[i] != null)
                Destroy(highlightMaterials[i]);
        }
        
        // Clean up guide
        if (rotationGuide != null)
            Destroy(rotationGuide);
    }

    /// <summary>
    /// Ensures this device has a collider large enough for Physics.Raycast to
    /// detect taps.  The collider is placed on a dedicated child as a TRIGGER so
    /// that CollisionChecker.GetDeviceBounds (which skips triggers) and
    /// CanPlaceDevice (which checks the "Device" tag/layer) both ignore it.
    /// </summary>
    private void EnsureCollider()
    {
        // Check existing non-trigger colliders — if one is large enough, done.
        Collider[] existing = GetComponentsInChildren<Collider>();
        foreach (Collider col in existing)
        {
            if (!col.isTrigger && col.bounds.size.magnitude > 0.05f)
            {
                Debug.Log($"[RotationIndicator] '{gameObject.name}' already has collider: {col.GetType().Name} (bounds {col.bounds.size})");
                return;
            }
        }

        // No suitable collider — compute renderer bounds (include inactive children).
        Renderer[] rends = GetComponentsInChildren<Renderer>(true);

        Vector3 worldSize;
        Vector3 worldCenter;

        if (rends.Length == 0)
        {
            worldSize  = new Vector3(0.1f, 0.1f, 0.1f);
            worldCenter = transform.position;
        }
        else
        {
            Bounds bounds = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                bounds.Encapsulate(rends[i].bounds);
            worldSize   = bounds.size.magnitude > 0.05f ? bounds.size : new Vector3(0.1f, 0.1f, 0.1f);
            worldCenter = bounds.center;
        }

        // Create a child GameObject for the tap collider.
        // It has NO "Device" tag and is a trigger, so CollisionChecker ignores it,
        // but Physics.Raycast still hits it for tap-to-select.
        GameObject tapObj = new GameObject("TapCollider");
        tapObj.transform.SetParent(transform, false);
        tapObj.transform.localPosition = Vector3.zero;
        tapObj.transform.localRotation = Quaternion.identity;
        tapObj.transform.localScale    = Vector3.one;

        BoxCollider box = tapObj.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center    = transform.InverseTransformPoint(worldCenter);

        Vector3 scale = transform.lossyScale;
        box.size = new Vector3(
            Mathf.Abs(scale.x) > 0.0001f ? worldSize.x / Mathf.Abs(scale.x) : worldSize.x,
            Mathf.Abs(scale.y) > 0.0001f ? worldSize.y / Mathf.Abs(scale.y) : worldSize.y,
            Mathf.Abs(scale.z) > 0.0001f ? worldSize.z / Mathf.Abs(scale.z) : worldSize.z);

        Debug.Log($"[RotationIndicator] Added tap collider child to '{gameObject.name}' (trigger, local size {box.size})");
    }
}
