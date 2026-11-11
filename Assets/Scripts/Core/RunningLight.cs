using UnityEngine;

/// <summary>
/// Animates a glowing sphere that runs continuously along a cable path.
/// Works alongside LightningFlicker to show data transmission.
/// The sphere smoothly travels from start to end and loops back.
/// </summary>
public class RunningLight : MonoBehaviour
{
    [SerializeField] private Transform sphereTransform;
    [SerializeField] private Transform endAnchor;
    [SerializeField] private float travelTime = 0.8f;
    [SerializeField] private float pulseSpeed = 5f;
    [SerializeField] private float minIntensity = 3f;
    [SerializeField] private float maxIntensity = 6f;

    private Vector3 startPosition;
    private Vector3 endPosition;
    private float travelProgress = 0f;
    private Material sphereMaterial;
    private Color baseColor = new Color(0f, 1f, 0.2f, 1f);
    private bool initialized = false;

    /// <summary>
    /// Initialize the running light animation
    /// </summary>
    public void Initialize(Transform sphere, Transform anchor, Vector3 start, Vector3 end)
    {
        sphereTransform = sphere;
        endAnchor = anchor;
        startPosition = start;
        endPosition = end;
        initialized = true;

        if (sphereTransform != null)
        {
            Renderer renderer = sphereTransform.GetComponent<Renderer>();
            if (renderer != null)
                sphereMaterial = renderer.material;
        }

        Debug.Log($"✓ RunningLight initialized: {startPosition} → {endPosition}");
    }

    /// <summary>
    /// Update the cable endpoints at runtime (e.g. when the connected device is rotated).
    /// </summary>
    public void UpdateEndpoints(Vector3 start, Vector3 end)
    {
        startPosition = start;
        endPosition   = end;
    }

    private void Update()
    {
        if (!initialized || sphereTransform == null) return;

        // Update travel progress
        travelProgress += Time.deltaTime / travelTime;
        
        // Loop back to start when reaching end
        if (travelProgress >= 1f)
            travelProgress = 0f;

        // Move sphere along the path
        Vector3 currentPos = Vector3.Lerp(startPosition, endPosition, travelProgress);
        sphereTransform.position = currentPos;

        // Pulse the emission intensity
        if (sphereMaterial != null)
        {
            float pulse = Mathf.Lerp(minIntensity, maxIntensity, 
                                    (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);
            
            if (sphereMaterial.HasProperty("_EmissionColor"))
                sphereMaterial.SetColor("_EmissionColor", baseColor * pulse);
        }
    }

    private void OnDestroy()
    {
        if (sphereMaterial != null)
            Destroy(sphereMaterial);
    }
}
