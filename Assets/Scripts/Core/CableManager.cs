using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Handles cable dragging and connection between ports
/// Supports ST_Cable (blue) and CO_Cable (gray)
/// </summary>
public class CableManager : MonoBehaviour
{
    [SerializeField] private Material stCableMaterial; // Blue material for ST_Cable
    [SerializeField] private Material coCableMaterial; // Gray material for CO_Cable

    private Port dragStartPort; // Port where drag started
    private LineRenderer currentLineRenderer; // Active line being dragged
    private Camera mainCamera;
    private Plane dragPlane; // Plane for raycasting during drag

    private List<CableConnection> connections = new List<CableConnection>();
    
    private bool isDraggingEnabled = false; // Only allow dragging when enabled
    private bool isSTCableSelected = true; // Track which cable type is selected (true = ST, false = CO)
    
    // Reference to Level1Manager to determine cable type based on task
    private Level1Manager level1Manager;

    /// <summary>
    /// Enable cable dragging (called when ST_Cable button is clicked)
    /// </summary>
    public void EnableDragging()
    {
        isDraggingEnabled = true;
        Debug.Log("✅ Cable dragging ENABLED");
    }

    /// <summary>
    /// Set the current cable type being used
    /// </summary>
    public void SetCableType(bool isSTCable)
    {
        isSTCableSelected = isSTCable;
        string cableTypeName = isSTCable ? "ST_Cable (Blue)" : "CO_Cable (Gray)";
        Debug.Log($"🔌 Cable type set to: {cableTypeName}");
    }

    /// <summary>
    /// Disable cable dragging
    /// </summary>
    public void DisableDragging()
    {
        isDraggingEnabled = false;
        Debug.Log("❌ Cable dragging DISABLED");
    }

    public struct CableConnection
    {
        public Port fromPort;
        public Port toPort;
        public LineRenderer lineRenderer;
        public bool isSTCable; // true = ST_Cable (blue), false = CO_Cable (gray)
    }

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
            Debug.LogError("Main Camera not found!");

        // Create drag plane at world Y=0
        dragPlane = new Plane(Vector3.up, Vector3.zero);
        
        // Find Level1Manager to determine cable types based on task
        level1Manager = FindAnyObjectByType<Level1Manager>();
        if (level1Manager == null)
            Debug.LogWarning("Level1Manager not found - cable type determination may not work!");

        // Load cable materials from resources if not assigned in Inspector
        if (stCableMaterial == null)
            stCableMaterial = Resources.Load<Material>("materials/ST_Cable");
        if (coCableMaterial == null)
            coCableMaterial = Resources.Load<Material>("materials/CO_Cable");

        Debug.Log($"🔌 Cable materials loaded - ST: {stCableMaterial != null}, CO: {coCableMaterial != null}");
    }

    private void Update()
    {
        HandleMouseDrag();
        HandleTouchDrag();
    }

    private void HandleMouseDrag()
    {
        if (Mouse.current == null || !isDraggingEnabled)
            return;

        // Mouse button pressed - start drag
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            TryStartDrag(screenPos);
        }

        // Mouse dragging - update line
        if (Mouse.current.leftButton.isPressed && dragStartPort != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            UpdateDragLine(screenPos);
        }

        // Mouse released - try end drag
        if (Mouse.current.leftButton.wasReleasedThisFrame && dragStartPort != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            TryEndDrag(screenPos);
        }
    }

    private void HandleTouchDrag()
    {
        if (Touchscreen.current == null || !isDraggingEnabled)
            return;

        var touch = Touchscreen.current.primaryTouch;

        // Touch started
        if (touch.press.wasPressedThisFrame)
        {
            Vector2 screenPos = touch.position.ReadValue();
            TryStartDrag(screenPos);
        }

        // Touch dragging
        if (touch.press.isPressed && dragStartPort != null)
        {
            Vector2 screenPos = touch.position.ReadValue();
            UpdateDragLine(screenPos);
        }

        // Touch ended
        if (touch.press.wasReleasedThisFrame && dragStartPort != null)
        {
            Vector2 screenPos = touch.position.ReadValue();
            TryEndDrag(screenPos);
        }
    }

    private void TryStartDrag(Vector2 screenPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        // Check if we hit a port collider
        if (Physics.Raycast(ray, out hit, 1000f))
        {
            Port port = hit.collider.GetComponent<Port>();
            if (port != null)
            {
                dragStartPort = port;
                Debug.Log($"🔌 Drag started from port: {port.GetPortName()} (GameObject: {port.gameObject.name})");
                Debug.Log($"   Port position: {port.transform.position}");
                Debug.Log($"   Parent device: {port.transform.parent?.name ?? "None"}");

                // Create LineRenderer for visualization
                GameObject lineObj = new GameObject("DragLine");
                currentLineRenderer = lineObj.AddComponent<LineRenderer>();
                
                // Use the assigned material (with fallback to creating one if not assigned)
                Material lineMat;
                
                if (isSTCableSelected && stCableMaterial != null)
                {
                    lineMat = new Material(stCableMaterial); // Use ST_Cable material
                    Debug.Log("🔵 Drag line using ST_Cable Material");
                }
                else if (!isSTCableSelected && coCableMaterial != null)
                {
                    lineMat = new Material(coCableMaterial); // Use CO_Cable material
                    Debug.Log("⚫ Drag line using CO_Cable Material");
                }
                else
                {
                    // Fallback: Create a fresh material with URP Lit shader for realism
                    Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
                    lineMat = new Material(litShader != null ? litShader : Shader.Find("Sprites/Default"));
                    
                    // Set color based on currently selected cable type
                    if (isSTCableSelected)
                    {
                        lineMat.SetColor("_BaseColor", new Color(0.1f, 0.3f, 0.8f, 1f));
                        Debug.Log("🔵 Drag line color: BLUE (ST_Cable) - fallback");
                    }
                    else
                    {
                        lineMat.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.7f, 1f));
                        Debug.Log("⚫ Drag line color: GRAY (CO_Cable) - fallback");
                    }

                    // Set realistic properties
                    lineMat.SetFloat("_Smoothness", 0.8f);
                    lineMat.SetFloat("_Metallic", 0.05f);
                }
                
                currentLineRenderer.material = lineMat;
                currentLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                
                // Visible ethernet cable - thin balanced width for visibility
                currentLineRenderer.startWidth = 0.03f; // Thinner but still visible
                currentLineRenderer.endWidth = 0.03f;   // MUST be same for uniform appearance
                currentLineRenderer.alignment = LineAlignment.View;  // Always face camera
                currentLineRenderer.numCapVertices = 5;
                currentLineRenderer.numCornerVertices = 5;
                currentLineRenderer.positionCount = 2;
                currentLineRenderer.useWorldSpace = true;
                currentLineRenderer.SetPosition(0, dragStartPort.transform.position);
                currentLineRenderer.SetPosition(1, dragStartPort.transform.position);
                
                Debug.Log($"📊 LineRenderer created with assigned material");
            }
            else
            {
                Debug.Log($"⚠️ Hit object '{hit.collider.gameObject.name}' but it's not a Port");
            }
        }
        else
        {
            Debug.Log($"⚠️ No collider hit at screen position {screenPosition}");
        }
    }

    private void UpdateDragLine(Vector2 screenPosition)
    {
        if (currentLineRenderer == null || dragStartPort == null)
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        float distance;

        // Raycast on drag plane to get world position
        if (dragPlane.Raycast(ray, out distance))
        {
            Vector3 worldPos = ray.origin + ray.direction * distance;
            currentLineRenderer.SetPosition(1, worldPos);
        }
    }

    private void TryEndDrag(Vector2 screenPosition)
    {
        if (dragStartPort == null)
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit[] hits;
        Port endPort = null;

        Debug.Log($"🔍 TryEndDrag at {screenPosition} - looking for target port...");

        // Get all hits along the ray, sorted by distance
        hits = Physics.RaycastAll(ray, 1000f);

        if (hits.Length > 0)
        {
            Debug.Log($"🔍 Found {hits.Length} hit(s)");
            
            // Find the first port that is NOT the start port
            foreach (RaycastHit hit in hits)
            {
                Port potentialPort = hit.collider.GetComponent<Port>();
                if (potentialPort != null)
                {
                    Debug.Log($"🔍 Hit port: {potentialPort.name}, is start port: {potentialPort == dragStartPort}");
                    
                    if (potentialPort != dragStartPort)
                    {
                        endPort = potentialPort;
                        Debug.Log($"✓ Found valid end port: {endPort.name}");
                        break;
                    }
                }
            }
        }
        else
        {
            Debug.Log($"🔍 No hits detected");
        }

        if (endPort != null && endPort != dragStartPort)
        {
            Debug.Log($"✓ Valid end port found: {endPort.name}");
            // Validate connection and create cable
            if (TryCreateConnection(dragStartPort, endPort))
            {
                Debug.Log($"✓ Cable connected: {dragStartPort.name} → {endPort.name}");
                // Keep the line
                currentLineRenderer.name = $"Cable_{dragStartPort.name}_to_{endPort.name}";
            }
            else
            {
                Debug.Log($"❌ Invalid connection: {dragStartPort.name} → {endPort.name}");
                // Notify Level1Manager of the error
                Level1Manager level1Mgr = FindAnyObjectByType<Level1Manager>();
                if (level1Mgr != null)
                {
                    string errorMsg = GetConnectionErrorMessage(dragStartPort, endPort);
                    level1Mgr.ShowConnectionError(errorMsg);
                }
                Destroy(currentLineRenderer.gameObject);
            }
        }
        else
        {
            // Invalid end or no target - destroy line
            Debug.Log($"❌ No valid end port - destroying line");
            Destroy(currentLineRenderer.gameObject);
        }

        dragStartPort = null;
        currentLineRenderer = null;
    }

    private bool TryCreateConnection(Port fromPort, Port toPort)
    {
        // Normalize port names by trimming whitespace
        string fromName = fromPort.name.Trim();
        string toName = toPort.name.Trim();

        // Check if this is a Level 1 connection task that requires ST_Cable
        bool isLevel1Task4or5 = (fromName == "WiFi_Port_Out" && toName == "Router_Port_In") ||
                               (fromName == "Router_Port_Out" && (toName == "PC_Port_In1" || toName == "PC_Port_In2"));

        // Check if this is a Level 2 connection task that requires ST_Cable
        bool isLevel2Task4or5 = (fromName == "Router_Port_Out" && toName == "PC_Port_In1") ||
                               (fromName == "Router_Port_In" && toName == "PC_Port_In2");

        // Check if this is a Level 3 connection task that requires ST_Cable
        bool isLevel3Task5or6or7 = (fromName == "Router_Port_Out" && (toName == "LanPort1" || toName == "LanPort2" || 
                                                                       toName == "LanPort3" || toName == "LanPort4")) ||
                                  ((fromName == "LanPort1" || fromName == "LanPort2" || 
                                    fromName == "LanPort3" || fromName == "LanPort4") && 
                                   (toName == "PC_Port_In1" || toName == "PC_Port_In2"));

        // All levels require ST_Cable - reject CO_Cable
        bool isConnectionTaskRequiringST = isLevel1Task4or5 || isLevel2Task4or5 || isLevel3Task5or6or7;

        if (isConnectionTaskRequiringST && !isSTCableSelected)
        {
            Debug.Log("❌ WRONG CABLE TYPE: Connection tasks require ST_Cable (Straight-Through), not CO_Cable");
            
            // Try to find Level3Manager first (for Level 3)
            Level3Manager level3Mgr = FindAnyObjectByType<Level3Manager>();
            if (level3Mgr != null)
            {
                level3Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse ST_Cable only\nSwitch to ST and try again");
                return false;
            }
            
            // Try to find Level2Manager (for Level 2)
            Level2Manager level2Mgr = FindAnyObjectByType<Level2Manager>();
            if (level2Mgr != null)
            {
                level2Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse ST_Cable only\nSwitch to ST and try again");
                return false;
            }
            
            // Fall back to Level1Manager (for Level 1)
            Level1Manager level1Mgr = FindAnyObjectByType<Level1Manager>();
            if (level1Mgr != null)
            {
                level1Mgr.ShowConnectionError("❌ WRONG CABLE TYPE\nTasks 4 & 5 require ST_Cable\nSwitch to ST and try again");
            }
            return false;
        }

        // TASK 4: WiFi_Port_Out → Router_Port_In ONLY (ST_Cable - blue)
        if (fromName == "WiFi_Port_Out" && toName == "Router_Port_In")
        {
            Debug.Log("✅ Valid connection: WiFi_Port_Out → Router_Port_In");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // TASK 5: Router_Port_Out → PC_Port_In1 or PC_Port_In2 (ST_Cable - blue)
        if (fromName == "Router_Port_Out" && (toName == "PC_Port_In1" || toName == "PC_Port_In2"))
        {
            Debug.Log($"✅ Valid connection: Router_Port_Out → {toName}");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // LEVEL 2 TASK 4: Router_Port_Out → PC_Port_In1 (PC1 connection)
        if (fromName == "Router_Port_Out" && toName == "PC_Port_In1")
        {
            Debug.Log("✅ Valid connection: Router_Port_Out → PC_Port_In1 (Level 2 - PC1)");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // LEVEL 2 TASK 5: Router_Port_In → PC_Port_In2 (PC2 connection)
        if (fromName == "Router_Port_In" && toName == "PC_Port_In2")
        {
            Debug.Log("✅ Valid connection: Router_Port_In → PC_Port_In2 (Level 2 - PC2)");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // LEVEL 3 TASK 5: Router_Port_Out → LanPort1/2/3/4 (Router to Switch - any port)
        if (fromName == "Router_Port_Out" && (toName == "LanPort1" || toName == "LanPort2" || 
                                               toName == "LanPort3" || toName == "LanPort4"))
        {
            Debug.Log($"✅ Valid connection: Router_Port_Out → {toName} (Level 3 - Router to Switch)");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // LEVEL 3 TASK 6-9: LanPort1/2/3/4 → PC_Port_In1 (Switch to any PC)
        if ((fromName == "LanPort1" || fromName == "LanPort2" || 
             fromName == "LanPort3" || fromName == "LanPort4") && 
            (toName == "PC_Port_In1" || toName == "PC_Port_In2"))
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 3 - Switch to PC)");
            CreateCable(fromPort, toPort, isSTCableSelected); // Use selected cable type
            return true;
        }

        // Invalid connection
        Debug.LogWarning($"⚠️ Invalid connection attempted: {fromName} → {toName}");
        return false;
    }

    /// <summary>
    /// Get validation error message for invalid connection attempt
    /// </summary>
    public string GetConnectionErrorMessage(Port fromPort, Port toPort)
    {
        if (fromPort == null || toPort == null)
            return "❌ INVALID CONNECTION\nCannot connect - invalid ports";

        string fromName = fromPort.name.Trim();
        string toName = toPort.name.Trim();

        // Check if trying to connect same port to itself
        if (fromPort == toPort)
            return "❌ INVALID CONNECTION\nCannot connect port to itself";

        // Check for output to output or input to input
        if ((fromName.Contains("_Out") && toName.Contains("_Out")) || 
            (fromName.Contains("_In") && toName.Contains("_In")))
            return "❌ INVALID CONNECTION\nConnect output port to input port";

        // Wrong direction (trying to connect input to output)
        if (fromName.Contains("_In") && toName.Contains("_Out"))
            return "❌ INVALID CONNECTION\nConnect FROM output TO input port";

        // Generic invalid connection
        return $"❌ INVALID CONNECTION\n{fromName} cannot connect to {toName}";
    }

    private bool DetermineCableType(Port fromPort, Port toPort)
    {
        // Not used - cable type is determined directly in TryCreateConnection
        return true;
    }

    private void CreateCable(Port fromPort, Port toPort, bool isSTCable)
    {
        // Use realistic materials
        string cableType = isSTCable ? "ST_Cable" : "CO_Cable";
        
        // Use the assigned material (with fallback to creating one if not assigned)
        Material lineMat;
        
        if (isSTCable && stCableMaterial != null)
        {
            lineMat = new Material(stCableMaterial); // Use ST_Cable material
            Debug.Log($"🔌 Creating {cableType} - Using ST_Cable Material");
        }
        else if (!isSTCable && coCableMaterial != null)
        {
            lineMat = new Material(coCableMaterial); // Use CO_Cable material
            Debug.Log($"🔌 Creating {cableType} - Using CO_Cable Material");
        }
        else
        {
            // Fallback: Create a fresh material with URP Lit shader
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            lineMat = new Material(litShader != null ? litShader : Shader.Find("Sprites/Default"));
            
            // Set color based on cable type
            if (isSTCable)
            {
                lineMat.SetColor("_BaseColor", new Color(0.1f, 0.3f, 0.8f, 1f));
                Debug.Log($"🔌 Creating {cableType} - BLUE ETHERNET CABLE (fallback)");
            }
            else
            {
                lineMat.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.7f, 1f));
                Debug.Log($"🔌 Creating {cableType} - GRAY ETHERNET CABLE (fallback)");
            }

            // Set realistic properties
            lineMat.SetFloat("_Smoothness", 0.8f);
            lineMat.SetFloat("_Metallic", 0.05f);
        }
        
        currentLineRenderer.material = lineMat;
        currentLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        
        // Visible ethernet cable - thin balanced width for visibility
        currentLineRenderer.startWidth = 0.03f; // Thinner but still visible
        currentLineRenderer.endWidth = 0.03f;   // MUST be same for uniform appearance
        currentLineRenderer.alignment = LineAlignment.View;  // Always face camera
        currentLineRenderer.numCapVertices = 5;
        currentLineRenderer.numCornerVertices = 5;
        currentLineRenderer.useWorldSpace = true;
        
        // Set line positions to connect the two ports
        currentLineRenderer.SetPosition(0, fromPort.transform.position);
        currentLineRenderer.SetPosition(1, toPort.transform.position);

        // Store connection
        CableConnection connection = new CableConnection
        {
            fromPort = fromPort,
            toPort = toPort,
            lineRenderer = currentLineRenderer,
            isSTCable = isSTCable
        };
        connections.Add(connection);

        // Mark ports as connected
        fromPort.SetConnected(true);
        toPort.SetConnected(true);
    }

    /// <summary>
    /// Get all active connections
    /// </summary>
    public List<CableConnection> GetConnections() => connections;

    /// <summary>
    /// Check if WiFi→Router is connected
    /// </summary>
    public bool IsWiFiToRouterConnected()
    {
        foreach (var conn in connections)
        {
            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();
            if (fromName == "WiFi_Port_Out" && toName == "Router_Port_In")
            {
                Debug.Log($"✓ WiFi→Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"✗ WiFi→Router connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Router→PC is connected
    /// </summary>
    public bool IsRouterToPCConnected()
    {
        foreach (var conn in connections)
        {
            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();
            if (fromName == "Router_Port_Out" && (toName == "PC_Port_In1" || toName == "PC_Port_In2"))
            {
                Debug.Log($"✓ Router→PC connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"✗ Router→PC connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if PC1→Router is connected (Level 2)
    /// </summary>
    public bool IsPC1ToRouterConnected()
    {
        foreach (var conn in connections)
        {
            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();
            // Check: Router_Port_Out → PC_Port_In1
            if ((fromName == "Router_Port_Out" && toName == "PC_Port_In1") ||
                (fromName == "PC_Port_In1" && toName == "Router_Port_Out"))
            {
                Debug.Log($"✓ PC1→Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"✗ PC1→Router connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if PC2→Router is connected (Level 2)
    /// </summary>
    public bool IsPC2ToRouterConnected()
    {
        foreach (var conn in connections)
        {
            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();
            // Check: Router_Port_In → PC_Port_In2 (or reversed)
            if ((fromName == "Router_Port_In" && toName == "PC_Port_In2") ||
                (fromName == "PC_Port_In2" && toName == "Router_Port_In") ||
                (fromName == "Router_Port_Out" && toName == "PC_Port_In2") ||
                (fromName == "PC_Port_In2" && toName == "Router_Port_Out"))
            {
                Debug.Log($"✓ PC2→Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"✗ PC2→Router connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Router→Switch is connected (Level 3 - Task 5)
    /// </summary>
    public bool IsRouterToSwitchConnected()
    {
        foreach (var conn in connections)
        {
            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();
            // Check: Router_Port_Out → LanPort1/2/3/4 (any switch port)
            if ((fromName == "Router_Port_Out" && (toName == "LanPort1" || toName == "LanPort2" || 
                                                    toName == "LanPort3" || toName == "LanPort4")) ||
                ((fromName == "LanPort1" || fromName == "LanPort2" || 
                  fromName == "LanPort3" || fromName == "LanPort4") && toName == "Router_Port_Out"))
            {
                Debug.Log($"✓ Router→Switch connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"✗ Router→Switch connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Switch→PC1 is connected (Level 3 - Task 6)
    /// </summary>
    /// <summary>
    /// Check if Switch→PC is connected by verifying both PC references and port names
    /// </summary>
    public bool IsSwitchToPCConnected(GameObject pcDevice)
    {
        if (pcDevice == null) return false;

        foreach (var conn in connections)
        {
            // Get ports' parent GameObjects to identify which device they belong to
            GameObject fromDeviceParent = conn.fromPort.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort.transform.root.gameObject;

            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();

            bool isSwitchPort = (fromName == "LanPort1" || fromName == "LanPort2" ||
                                fromName == "LanPort3" || fromName == "LanPort4");
            bool isPCPortIn = (toName == "PC_Port_In1" || toName == "PC_Port_In2");

            // Check: Switch → Target PC
            if (isSwitchPort && isPCPortIn && toDeviceParent == pcDevice)
            {
                Debug.Log($"✓ Switch→PC connection FOUND: {fromName} → {toName}");
                return true;
            }

            // Check: Target PC → Switch (reverse direction)
            if (isPCPortIn && isSwitchPort && fromDeviceParent == pcDevice)
            {
                Debug.Log($"✓ PC→Switch connection FOUND: {fromName} → {toName}");
                return true;
            }
        }

        Debug.Log($"✗ Switch→PC connection NOT FOUND for PC (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Switch→PC1 is connected (Level 3 - Task 6)
    /// </summary>
    public bool IsSwitchToPC1Connected()
    {
        var level3Manager = FindObjectOfType<Level3Manager>();
        if (level3Manager != null)
        {
            return IsSwitchToPCConnected(level3Manager.GetPC1Device());
        }
        return false;
    }

    /// <summary>
    /// Check if Switch→PC2 is connected (Level 3 - Task 7)
    /// </summary>
    public bool IsSwitchToPC2Connected()
    {
        var level3Manager = FindObjectOfType<Level3Manager>();
        if (level3Manager != null)
        {
            return IsSwitchToPCConnected(level3Manager.GetPC2Device());
        }
        return false;
    }

    /// <summary>
    /// Check if Switch→PC3 is connected (Level 3 - Task 8)
    /// </summary>
    public bool IsSwitchToPC3Connected()
    {
        var level3Manager = FindObjectOfType<Level3Manager>();
        if (level3Manager != null)
        {
            return IsSwitchToPCConnected(level3Manager.GetPC3Device());
        }
        return false;
    }

    /// <summary>
    /// Check if Switch→PC4 is connected (Level 3 - Task 9)
    /// </summary>
    public bool IsSwitchToPC4Connected()
    {
        var level3Manager = FindObjectOfType<Level3Manager>();
        if (level3Manager != null)
        {
            return IsSwitchToPCConnected(level3Manager.GetPC4Device());
        }
        return false;
    }

    /// <summary>
    /// Clear all connections (for reset)
    /// </summary>
    public void ClearAllConnections()
    {
        foreach (var conn in connections)
        {
            Destroy(conn.lineRenderer.gameObject);
        }
        connections.Clear();
        Debug.Log("🔧 All cables cleared");
    }
}
