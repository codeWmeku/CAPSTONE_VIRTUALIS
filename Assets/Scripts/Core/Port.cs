using UnityEngine;

/// <summary>
/// Represents a connection port on a device
/// Can be dragged to create cable connections
/// Automatically creates visible spheres and colliders for interaction
/// </summary>
public class Port : MonoBehaviour
{
    [SerializeField] private string portName; // Display name
    [SerializeField] private float portSize = 0.05f; // Size of the port sphere
    [SerializeField] private Color portColor = Color.red; // Default port color - RED instead of yellow
    [SerializeField] private Color connectedColor = Color.green; // Color when connected
    
    private bool isConnected = false;
    private Renderer portRenderer;
    private Material portMaterial;
    private GameObject visualSphere; // Reference to the visual sphere for toggling visibility

    private void OnValidate()
    {
        // Auto-fill portName from object name if empty
        if (string.IsNullOrEmpty(portName))
        {
            portName = gameObject.name.Trim();
        }
    }

    private void Awake()
    {
        // Handle null portName - use gameObject name as fallback
        if (string.IsNullOrEmpty(portName))
        {
            portName = gameObject.name;
        }
        
        // Trim portName to remove any whitespace
        portName = portName.Trim();
        SetupPortVisuals();
    }

    public void SetupPortVisuals()
    {
        // Ensure this GameObject has a SphereCollider for raycasting
        Collider collider = GetComponent<Collider>();
        if (collider == null)
        {
            SphereCollider sphereCollider = gameObject.AddComponent<SphereCollider>();
            sphereCollider.radius = portSize;
            sphereCollider.isTrigger = true; // Set as trigger so it doesn't affect physics
            Debug.Log($"Added SphereCollider to port: {portName}");
        }
        else if (!(collider is SphereCollider))
        {
            Debug.LogWarning($"Port {portName} has a {collider.GetType().Name} collider instead of SphereCollider");
        }

        // Check if this GameObject already has a renderer
        portRenderer = GetComponent<Renderer>();
        if (portRenderer != null)
        {
            portMaterial = portRenderer.material;
            if (portMaterial != null)
            {
                portMaterial.color = portColor;
            }
            Debug.Log($"Port visual found for: {portName}");
        }
        else
        {
            // Create a visual sphere to represent the port
            CreatePortVisualSphere();
        }
    }

    /// <summary>
    /// Public initialization method for runtime-created ports
    /// Sets up the port name and creates all visuals immediately
    /// </summary>
    public void InitializeRuntimePort(string name)
    {
        portName = name.Trim();
        SetupPortVisuals();
        Debug.Log($"✅ Runtime port initialized: {portName}");
    }

    private void CreatePortVisualSphere()
    {
        // Create a child sphere to represent the port visually
        visualSphere = new GameObject($"{portName}_Visual");
        visualSphere.transform.SetParent(transform);
        visualSphere.transform.localPosition = Vector3.zero;
        visualSphere.transform.localScale = Vector3.one * 0.04f; // Match Router_Port_Out size

        // Add MeshFilter with sphere mesh
        MeshFilter meshFilter = visualSphere.AddComponent<MeshFilter>();
        meshFilter.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        // Add MeshRenderer with colored material
        portRenderer = visualSphere.AddComponent<MeshRenderer>();
        portMaterial = new Material(Shader.Find("Standard"));
        portMaterial.color = portColor;
        portRenderer.material = portMaterial;

        Debug.Log($"Created visual sphere for port: {portName} - Size: 0.04 units (small red dot)");
    }

    public void SetConnected(bool connected)
    {
        isConnected = connected;
        
        if (portRenderer != null && portMaterial != null)
        {
            portMaterial.color = isConnected ? connectedColor : portColor;
        }
        
        if (isConnected)
        {
            Debug.Log($"Port connected: {portName}");
        }
        else
        {
            Debug.Log($"Port disconnected: {portName}");
        }
    }

    /// <summary>
    /// Show or hide the port visual circle AND its collider
    /// </summary>
    public void SetPortVisible(bool visible)
    {
        // Hide/show the visual sphere
        if (visualSphere != null)
        {
            visualSphere.SetActive(visible);
        }

        // Hide/show the port's collider so raycasts don't hit invisible ports
        Collider collider = GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = visible;
        }

        Debug.Log($"Port {portName} visibility: {visible} (collider: {visible})");
    }

    /// <summary>
    /// Emphasize a port to highlight it as active for current task
    /// </summary>
    public void SetPortEmphasized(bool emphasized)
    {
        if (visualSphere != null && portMaterial != null)
        {
            if (emphasized)
            {
                // Make it yellow and bigger when emphasized
                visualSphere.transform.localScale = Vector3.one * 0.06f; // 50% larger
                portMaterial.color = Color.yellow;
                Debug.Log($"Port {portName} EMPHASIZED (yellow, larger)");
            }
            else
            {
                // Back to normal red and smaller
                visualSphere.transform.localScale = Vector3.one * 0.04f;
                portMaterial.color = portColor;
                Debug.Log($"Port {portName} normal (red, smaller)");
            }
        }
    }

    public bool IsConnected() => isConnected;
    public string GetPortName() => portName;
}
