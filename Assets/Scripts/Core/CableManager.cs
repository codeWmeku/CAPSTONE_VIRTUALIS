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

    [Header("Ethernet Cable Prefab")]
    [Tooltip("Assign your imported FBX with the straight cable body and two RJ45 connectors.")]
    [SerializeField] private GameObject ethernetCablePrefab;

    [Tooltip("Name of the child object that is the cable BODY (not the connectors). Used to stretch only the body.")]
    [SerializeField] private string cableBodyChildName = "CableBody";

    [Tooltip("Name of the child object for the RJ45 connector at the START end.")]
    [SerializeField] private string connectorStartChildName = "Connector_Start";

    [Tooltip("Name of the child object for the RJ45 connector at the END end.")]
    [SerializeField] private string connectorEndChildName = "Connector_End";

    [Tooltip("Target cable thickness in world-space meters. 0.12 = 12cm (similar to a LineRenderer default). Increase if too thin.")]
    [SerializeField] private float cableScale = 0.12f;

    private Port dragStartPort; // Port where drag started
    private LineRenderer currentLineRenderer; // Active line being dragged
    private GameObject dragPreviewCable; // 3D cable preview shown while dragging
    private float _dragPortDepth; // Straight-line distance from camera to start port (fallback)
    private float _dragPortY;     // World Y of the start port (horizontal plane for drag tracking)
    private Camera mainCamera;
    private Plane dragPlane; // Plane for raycasting during drag (legacy, kept for compatibility)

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
        Debug.Log($"Cable type set to: {cableTypeName}");
    }

    /// <summary>
    /// Disable cable dragging
    /// </summary>
    public void DisableDragging()
    {
        isDraggingEnabled = false;
        Debug.Log("Cable dragging disabled");
    }

    public struct CableConnection
    {
        public Port fromPort;
        public Port toPort;
        public LineRenderer lineRenderer;
        public GameObject prefabCableRoot; // Root GameObject holding all prefab segments
        public LightningFlicker lightningFlicker; // Lightning effect on the prefab cable (may be null)
        public bool isSTCable; // true = ST_Cable (blue), false = CO_Cable (gray)
    }

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
            Debug.LogError("Main Camera not found!");

        // dragPlane is set per-drag at the start port's depth (see TryStartDrag)
        dragPlane = new Plane(Vector3.up, Vector3.zero); // placeholder, overwritten on drag start
        
        // Find Level1Manager to determine cable types based on task
        level1Manager = FindAnyObjectByType<Level1Manager>();
        if (level1Manager == null)
            Debug.LogWarning("Level1Manager not found - cable type determination may not work!");

        // Load cable materials from resources if not assigned in Inspector
        if (stCableMaterial == null)
            stCableMaterial = Resources.Load<Material>("materials/ST_Cable");
        if (coCableMaterial == null)
            coCableMaterial = Resources.Load<Material>("materials/CO_Cable");

        Debug.Log($"Cable materials loaded - ST: {stCableMaterial != null}, CO: {coCableMaterial != null}");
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

        if (Physics.Raycast(ray, out hit, 1000f))
        {
            Port port = hit.collider.GetComponent<Port>();
            if (port != null)
            {
                dragStartPort  = port;
                _dragPortDepth = hit.distance; // real distance to port collider
                _dragPortY     = port.transform.position.y;

                Debug.Log($"Drag started from port: {port.GetPortName()} (GameObject: {port.gameObject.name})");

                // Always use a visible LineRenderer for drag feedback — no FBX during drag.
                // Match the color and width of the placed FBX cable exactly.

                // Build a material with the same blue used by the placed cable
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Standard")
                             ?? Shader.Find("Sprites/Default");
                Material dragMat = new Material(urpLit);
                Color cableColor = isSTCableSelected
                    ? new Color(0.1f, 0.35f, 0.85f, 1f)   // same blue as placed ST cable
                    : new Color(0.55f, 0.55f, 0.55f, 1f); // same gray as placed CO cable
                if (dragMat.HasProperty("_BaseColor"))    dragMat.SetColor("_BaseColor", cableColor);
                if (dragMat.HasProperty("_Color"))        dragMat.SetColor("_Color", cableColor);
                if (dragMat.HasProperty("_Metallic"))     dragMat.SetFloat("_Metallic", 0f);
                if (dragMat.HasProperty("_Smoothness"))   dragMat.SetFloat("_Smoothness", 0.5f);
                dragMat.EnableKeyword("_EMISSION");
                if (dragMat.HasProperty("_EmissionColor"))
                    dragMat.SetColor("_EmissionColor", cableColor * 0.4f);

                GameObject lineObj = new GameObject("DragLine");
                currentLineRenderer = lineObj.AddComponent<LineRenderer>();
                currentLineRenderer.material          = dragMat;
                currentLineRenderer.positionCount     = 2;
                currentLineRenderer.useWorldSpace     = true;
                // Width matches cableScale (world-space diameter of the placed cable)
                // Use a safe minimum so it's always visible even if cableScale is 0
                float lineWidth = cableScale > 0.001f ? cableScale : 0.02f;
                currentLineRenderer.startWidth        = lineWidth;
                currentLineRenderer.endWidth          = lineWidth;
                currentLineRenderer.alignment         = LineAlignment.View;
                currentLineRenderer.numCapVertices    = 8;
                currentLineRenderer.numCornerVertices = 8;
                currentLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                currentLineRenderer.enabled           = true;
                currentLineRenderer.SetPosition(0, port.transform.position);
                currentLineRenderer.SetPosition(1, port.transform.position);

                // No FBX during drag — dragPreviewCable stays null
                dragPreviewCable = null;

                Debug.Log($"📊 Drag started — depth={_dragPortDepth:F2}m");
            }
            else
            {
                Debug.Log($"Hit object '{hit.collider.gameObject.name}' but it's not a Port");
            }
        }
        else
        {
            Debug.Log($"No collider hit at screen position {screenPosition}");
        }
    }

    // Projects a screen position to world space at the same camera distance as the start port.
    // This works in any camera orientation (overhead, AR, perspective) without plane math.
    private Vector3 ScreenToWorldOnPlane(Vector2 screenPos, float worldY)
    {
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0));
        // Use the stored port depth — project this screen point to the same distance
        return ray.GetPoint(_dragPortDepth);
    }
    private void UpdateDragLine(Vector2 screenPosition)
    {
        if (currentLineRenderer == null || dragStartPort == null) return;

        // Project the current screen position to the same depth as the start port.
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(screenPosition.x, screenPosition.y, 0));
        Vector3 tipWorld = ray.GetPoint(_dragPortDepth);

        currentLineRenderer.SetPosition(0, dragStartPort.transform.position);
        currentLineRenderer.SetPosition(1, tipWorld);
    }

    private void TryEndDrag(Vector2 screenPosition)
    {
        if (dragStartPort == null)
            return;

        // Destroy the drag preview cable — the final cable will replace it
        if (dragPreviewCable != null)
        {
            Destroy(dragPreviewCable);
            dragPreviewCable = null;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit[] hits;
        Port endPort = null;

        Debug.Log($"TryEndDrag at {screenPosition} - Start port: {dragStartPort.GetPortName()}");

        // Get all hits along the ray, sorted by distance
        hits = Physics.RaycastAll(ray, 1000f);

        if (hits.Length > 0)
        {
            Debug.Log($"Found {hits.Length} hit(s)");
            
            // Find the first port that is NOT the start port
            foreach (RaycastHit hit in hits)
            {
                Port potentialPort = hit.collider.GetComponent<Port>();
                if (potentialPort != null)
                {
                    Debug.Log($"Hit port: {potentialPort.GetPortName()} (name: {potentialPort.gameObject.name}), is start port: {potentialPort == dragStartPort}");
                    
                    if (potentialPort != dragStartPort)
                    {
                        endPort = potentialPort;
                        Debug.Log($"Found valid end port: {endPort.GetPortName()}");
                        break;
                    }
                }
            }
        }
        else
        {
            Debug.Log($"No hits detected");
        }

        if (endPort != null && endPort != dragStartPort)
        {
            Debug.Log($"Valid end port found: {endPort.GetPortName()}");
            Debug.Log($"   Start: {dragStartPort.GetPortName()} / End: {endPort.GetPortName()}");
            // Validate connection and create cable
            if (TryCreateConnection(dragStartPort, endPort))
            {
                Debug.Log($"Cable connected: {dragStartPort.GetPortName()} → {endPort.GetPortName()}");
                // Keep the line
                currentLineRenderer.name = $"Cable_{dragStartPort.GetPortName()}_to_{endPort.GetPortName()}";
            }
            else
            {
                Debug.Log($"Invalid connection: {dragStartPort.GetPortName()} to {endPort.GetPortName()}");
                string errorMsg = GetConnectionErrorMessage(dragStartPort, endPort);
                
                // Try to find Level5Manager first (for Level 5)
                Level5Manager level5Mgr = FindAnyObjectByType<Level5Manager>();
                if (level5Mgr != null)
                {
                    level5Mgr.ShowValidationError(errorMsg);
                    Destroy(currentLineRenderer.gameObject);
                }
                // Try to find Level4Manager (for Level 4)
                else
                {
                    Level4Manager level4Mgr = FindAnyObjectByType<Level4Manager>();
                    if (level4Mgr != null)
                    {
                        level4Mgr.ShowValidationError(errorMsg);
                    }
                    Destroy(currentLineRenderer.gameObject);
                }
            }
        }
        else
        {
            // Invalid end or no target - destroy line
            Debug.Log($"No valid end port - destroying line");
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

        // Check if this is a Level 4 PC-to-Router connection (requires ST_Cable)
        bool isLevel4PCToRouter = ((fromName.Contains("FastEthernet") || fromName == "PC_Port_In1" || fromName == "PC_Port_In2") &&
                                   (toName.Contains("G0/") || toName.Contains("GigabitEthernet") || toName == "Router_Port_Out" || toName == "Router_Port_In")) ||
                                  ((fromName.Contains("G0/") || fromName.Contains("GigabitEthernet") || fromName == "Router_Port_Out" || fromName == "Router_Port_In") &&
                                   (toName.Contains("FastEthernet") || toName == "PC_Port_In1" || toName == "PC_Port_In2"));

        // Check if this is a Level 4 Router-to-Router connection (requires CO_Cable)
        bool isLevel4RouterToRouter = ((fromName.Contains("G0/") || fromName.Contains("GigabitEthernet") || fromName == "Router_Port_Out" || fromName == "Router_Port_In") &&
                                       (toName.Contains("G0/") || toName.Contains("GigabitEthernet") || toName == "Router_Port_Out" || toName == "Router_Port_In")) &&
                                      !(fromName == toName); // Not same port

        // ST_Cable tasks: reject CO_Cable
        bool isSTTaskRequiringST = isLevel1Task4or5 || isLevel2Task4or5 || isLevel3Task5or6or7 || isLevel4PCToRouter;

        if (isSTTaskRequiringST && !isSTCableSelected)
        {
            Debug.Log("❌ WRONG CABLE TYPE: Connection requires ST_Cable (Straight-Through), not CO_Cable");
            
            // Try to find Level5Manager first (for Level 5)
            Level5Manager level5Mgr = FindAnyObjectByType<Level5Manager>();
            if (level5Mgr != null)
            {
                level5Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse ST_Cable for connections\nSwitch to ST and try again");
                return false;
            }
            
            // Try to find Level4Manager (for Level 4)
            Level4Manager level4Mgr = FindAnyObjectByType<Level4Manager>();
            if (level4Mgr != null)
            {
                level4Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse ST_Cable for PC connections\nSwitch to ST and try again");
                return false;
            }
            
            // Try to find Level3Manager (for Level 3)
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

        // CO_Cable tasks: reject ST_Cable
        if (isLevel4RouterToRouter && isSTCableSelected)
        {
            Debug.Log("❌ WRONG CABLE TYPE: Router-to-Router connections require CO_Cable (Cross-Over), not ST_Cable");
            
            // Try to find Level5Manager first (for Level 5)
            Level5Manager level5Mgr = FindAnyObjectByType<Level5Manager>();
            if (level5Mgr != null)
            {
                level5Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse CO_Cable for router connections\nSwitch to CO and try again");
                return false;
            }
            
            Level4Manager level4Mgr = FindAnyObjectByType<Level4Manager>();
            if (level4Mgr != null)
            {
                level4Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nUse CO_Cable for Router connections\nSwitch to CO and try again");
                return false;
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

        // LEVEL 4 TASK 7-9: PC (FastEthernet) → Router (G0/0, Router_Port_Out, etc.) with ST_Cable
        if ((fromName.Contains("FastEthernet") || fromName == "PC_Port_In1" || fromName == "PC_Port_In2") &&
            (toName.Contains("G0/") || toName.Contains("GigabitEthernet") || toName == "Router_Port_Out" || toName == "Router_Port_In"))
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 4 - PC to Router with ST_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // LEVEL 4 TASK 7-9: Router (G0/0, Router_Port_Out, etc.) → PC (FastEthernet) with ST_Cable (reverse direction)
        if ((fromName.Contains("G0/") || fromName.Contains("GigabitEthernet") || fromName == "Router_Port_Out" || fromName == "Router_Port_In") &&
            (toName.Contains("FastEthernet") || toName == "PC_Port_In1" || toName == "PC_Port_In2"))
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 4 - Router to PC with ST_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // LEVEL 4 TASK 10-12: Router (G0/x, Router_Port_Out, Router_Port_In) → Router (same) with CO_Cable (mesh network)
        if ((fromName.Contains("G0/") || fromName.Contains("GigabitEthernet") || fromName == "Router_Port_Out" || fromName == "Router_Port_In") &&
            (toName.Contains("G0/") || toName.Contains("GigabitEthernet") || toName == "Router_Port_Out" || toName == "Router_Port_In"))
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 4 - Router to Router with CO_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // LEVEL 4 FALLBACK: Router_Port_Out/In → Router_Port_Out/In for router-to-router mesh (if using old port names)
        bool fromIsRouterPort = (fromName == "Router_Port_Out" || fromName == "Router_Port_In");
        bool toIsRouterPort = (toName == "Router_Port_Out" || toName == "Router_Port_In");
        
        if (fromIsRouterPort && toIsRouterPort && !isSTCableSelected)
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 4 - Router to Router mesh with CO_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // LEVEL 4 PC-to-Router fallback: Accept PC_Port_In + Router_Port combinations for old port names
        bool isOldPCPort = (fromName == "PC_Port_In1" || fromName == "PC_Port_In2" || fromName == "FastEthernet0");
        bool isOldRouterPort = (toName == "Router_Port_Out" || toName == "Router_Port_In");
        
        if ((isOldPCPort && isOldRouterPort) || (isOldRouterPort && isOldPCPort) && isSTCableSelected)
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 4 - PC to Router with ST_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════════════════
        // LEVEL 5 TREE TOPOLOGY: Switch-to-Switch and PC-to-Switch connections
        // ═════════════════════════════════════════════════════════════════════════════════

        // LEVEL 5 TASK 11-13: Switch (LanPort1/2/3) → Switch (LanPort1/2/3) with CO_Cable (tree hierarchy - same device type)
        // Switch-to-Switch REQUIRES Crossover Cable (same device types)
        if ((fromName == "LanPort1" || fromName == "LanPort2" || fromName == "LanPort3" || fromName == "LanPort4") &&
            (toName == "LanPort1" || toName == "LanPort2" || toName == "LanPort3" || toName == "LanPort4") &&
            !isSTCableSelected) // CO_Cable required (crossover)
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 5 - Switch to Switch with CO_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }
        
        // Reject wrong cable type for Switch-to-Switch
        if ((fromName == "LanPort1" || fromName == "LanPort2" || fromName == "LanPort3" || fromName == "LanPort4") &&
            (toName == "LanPort1" || toName == "LanPort2" || toName == "LanPort3" || toName == "LanPort4") &&
            isSTCableSelected) // Wrong cable - must be CO_Cable
        {
            Debug.Log("❌ WRONG CABLE TYPE: Switch-to-Switch connections require CO_Cable (Crossover), not ST_Cable");
            
            Level5Manager level5Mgr = FindAnyObjectByType<Level5Manager>();
            if (level5Mgr != null)
            {
                level5Mgr.ShowValidationError("❌ WRONG CABLE TYPE\nSwitch-to-Switch requires CO_Cable\nSwitch to CO and try again");
                return false;
            }
        }

        // LEVEL 5 TASK 14-19: PC (PC_Port_In1) → Switch (LanPort1/2/3/4) with ST_Cable
        if ((fromName == "PC_Port_In1" || fromName == "PC_Port_In2") &&
            (toName == "LanPort1" || toName == "LanPort2" || toName == "LanPort3" || toName == "LanPort4") &&
            isSTCableSelected)
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 5 - PC to Switch with ST_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // LEVEL 5 REVERSE: Switch (LanPort) → PC (PC_Port_In1) with ST_Cable (reverse direction)
        if ((fromName == "LanPort1" || fromName == "LanPort2" || fromName == "LanPort3" || fromName == "LanPort4") &&
            (toName == "PC_Port_In1" || toName == "PC_Port_In2") &&
            isSTCableSelected)
        {
            Debug.Log($"✅ Valid connection: {fromName} → {toName} (Level 5 - Switch to PC with ST_Cable)");
            CreateCable(fromPort, toPort, isSTCableSelected);
            return true;
        }

        // Invalid connection
        Debug.LogWarning($"Invalid connection attempted: {fromName} → {toName}");
        return false;
    }

    /// <summary>
    /// Get validation error message for invalid connection attempt
    /// </summary>
    public string GetConnectionErrorMessage(Port fromPort, Port toPort)
    {
        if (fromPort == null || toPort == null)
            return "INVALID CONNECTION - Cannot connect invalid ports";

        string fromName = fromPort.name.Trim();
        string toName = toPort.name.Trim();

        // Check if trying to connect same port to itself
        if (fromPort == toPort)
            return "INVALID CONNECTION - Cannot connect port to itself";

        // Check for output to output or input to input
        if ((fromName.Contains("_Out") && toName.Contains("_Out")) || 
            (fromName.Contains("_In") && toName.Contains("_In")))
            return "INVALID CONNECTION - Connect output port to input port";

        // Wrong direction (trying to connect input to output)
        if (fromName.Contains("_In") && toName.Contains("_Out"))
            return "INVALID CONNECTION - Connect FROM output TO input port";

        // Generic invalid connection
        return $"INVALID CONNECTION - {fromName} cannot connect to {toName}";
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

        GameObject prefabRoot = null;
        LightningFlicker flicker = null;
        if (ethernetCablePrefab != null)
        {
            // Hide the LineRenderer — the prefab cable is the visual now
            currentLineRenderer.enabled = false;
            prefabRoot = BuildPrefabCable(
                fromPort.transform.position,
                toPort.transform.position,
                lineMat
            );
            if (prefabRoot != null)
                flicker = prefabRoot.GetComponentInChildren<LightningFlicker>(true);
            Debug.Log($"🔌 PrefabCable built: {(prefabRoot != null ? "SUCCESS" : "FAILED - returned null")}");
        }
        else
        {
            Debug.LogWarning("⚠️ ethernetCablePrefab is NOT assigned on CableManager — showing LineRenderer fallback");
        }

        // Store connection — struct must be fully initialized before adding to list
        CableConnection connection = new CableConnection
        {
            fromPort = fromPort,
            toPort = toPort,
            lineRenderer = currentLineRenderer,
            prefabCableRoot = prefabRoot,
            lightningFlicker = flicker,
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

    // ───────────────────────────────────────────────────────────────────────────
    // ETHERNET CABLE PREFAB BUILDER
    // ───────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Instantiates the ethernet cable prefab between two world points.
    /// - Rotates the whole prefab so it faces from → to.
    /// - Applies cableScale uniformly for thickness/size.
    /// - Stretches the cable body child (if found by name) along the length axis.
    ///   Falls back to stretching the whole prefab if the child name doesn't match.
    /// - Moves connector children to sit at the port positions (if found by name).
    /// </summary>
    private GameObject BuildPrefabCable(Vector3 from, Vector3 to, Material mat)
    {
        if (ethernetCablePrefab == null)
        {
            Debug.LogError("❌ ethernetCablePrefab is not assigned on CableManager!");
            return null;
        }

        Vector3 direction = to - from;
        float distance    = direction.magnitude;
        if (distance < 0.005f) return null;

        // ── Step 1: Spawn at origin with identity so bounds are in rest pose ──
        GameObject cable = Instantiate(ethernetCablePrefab, Vector3.zero, Quaternion.identity);
        cable.name = "PrefabCable";

        // ── Step 2: Measure the whole prefab bounds in rest pose ──────────────
        Renderer[] allRenderers = cable.GetComponentsInChildren<Renderer>(true);
        // Exclude lightning bolt renderers from measurement
        Transform lightningRoot = FindTransformByName(cable.transform, "Lightning");
        Bounds total = new Bounds(Vector3.zero, Vector3.zero);
        bool boundsInitialized = false;
        foreach (Renderer r in allRenderers)
        {
            if (lightningRoot != null && r.transform.IsChildOf(lightningRoot)) continue;
            if (!boundsInitialized) { total = r.bounds; boundsInitialized = true; }
            else total.Encapsulate(r.bounds);
        }

        if (!boundsInitialized || total.size == Vector3.zero)
        {
            Debug.LogError("❌ No usable renderers found on prefab.");
            Destroy(cable);
            return null;
        }

        Vector3 size = total.size;
        float nativeLen = Mathf.Max(size.x, size.y, size.z);

        if (nativeLen < 0.0001f)
        {
            Debug.LogError("❌ Prefab bounds near-zero. Check FBX Scale Factor = 1.");
            Destroy(cable);
            return null;
        }

        // Which axis is the cable's length in rest pose?
        int lenAxis; // 0=X 1=Y 2=Z
        if (size.x >= size.y && size.x >= size.z)       lenAxis = 0;
        else if (size.y >= size.x && size.y >= size.z)  lenAxis = 1;
        else                                              lenAxis = 2;

        // Cross-section (average of short axes) — used to compute thickness scale
        float crossA, crossB;
        if (lenAxis == 0)      { crossA = size.y; crossB = size.z; }
        else if (lenAxis == 1) { crossA = size.x; crossB = size.z; }
        else                   { crossA = size.x; crossB = size.y; }
        float nativeCross = Mathf.Max((crossA + crossB) * 0.5f, 0.002f); // at least 2mm

        Debug.Log($"📐 PrefabBounds={size}  nativeLen={nativeLen:F4}m  axis={lenAxis}  nativeCross={nativeCross:F4}m");

        // ── Step 3: Compute scale ──────────────────────────────────────────────
        // Stretch axis   → fills port-to-port distance
        // Thickness axes → cableScale metres wide (like a LineRenderer width)
        // If cableScale is 0 or not set, auto-size to natural cable proportions
        float effectiveCableScale = cableScale > 0.001f ? cableScale : nativeCross * (distance / nativeLen);
        // Also clamp: cable should not be thicker than 30% of the distance
        effectiveCableScale = Mathf.Clamp(effectiveCableScale, 0.001f, distance * 0.3f);

        float stretchLS = distance / nativeLen;
        float thickLS   = effectiveCableScale / nativeCross;

        // Clamp thickLS so it never exceeds stretchLS (avoids giant blob when cable is short)
        thickLS = Mathf.Min(thickLS, stretchLS);

        Vector3 newScale;
        if (lenAxis == 0)      newScale = new Vector3(stretchLS, thickLS, thickLS);
        else if (lenAxis == 1) newScale = new Vector3(thickLS, stretchLS, thickLS);
        else                   newScale = new Vector3(thickLS, thickLS, stretchLS);

        cable.transform.localScale = newScale;

        Debug.Log($"✅ Scale: effectiveThickness={effectiveCableScale:F4}m  stretch={stretchLS:F2}x  thick={thickLS:F2}x  finalScale={newScale}");

        // ── Step 4: Position at the LineRenderer start (from port), rotate so the
        //            length axis points toward the end port (to port).
        //            Because the pivot is now at the start, the stretched cable body
        //            will run exactly from the start port to the end port.
        cable.transform.position = from;
        // The longest axis of the prefab (in rest pose) must align with the direction
        Vector3 nativeAxisWorld = lenAxis == 0 ? Vector3.right
                                : lenAxis == 1 ? Vector3.up
                                :                Vector3.forward;
        cable.transform.rotation = Quaternion.FromToRotation(nativeAxisWorld, direction.normalized);

        // ── Step 5: Apply material to all non-lightning renderers ─────────────
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        Material cableMat = new Material(urpLit);

        Color cableColor = new Color(0.1f, 0.35f, 0.85f, 1f);
        if (mat != null)
        {
            if (mat.HasProperty("_BaseColor"))     cableColor = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color"))    cableColor = mat.GetColor("_Color");
        }
        if (cableMat.HasProperty("_BaseColor"))    cableMat.SetColor("_BaseColor", cableColor);
        if (cableMat.HasProperty("_Color"))        cableMat.SetColor("_Color", cableColor);
        if (cableMat.HasProperty("_Metallic"))     cableMat.SetFloat("_Metallic", 0f);
        if (cableMat.HasProperty("_Smoothness"))   cableMat.SetFloat("_Smoothness", 0.5f);
        cableMat.EnableKeyword("_EMISSION");
        if (cableMat.HasProperty("_EmissionColor"))
            cableMat.SetColor("_EmissionColor", cableColor * 0.4f);

        // Refresh lightningRoot after scale/rotate (transform is the same object)
        foreach (Renderer r in cable.GetComponentsInChildren<Renderer>(true))
        {
            if (lightningRoot != null && r.transform.IsChildOf(lightningRoot)) continue;
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = cableMat;
            r.materials = mats;
        }

        // ── Step 6: Notify LightningFlicker ───────────────────────────────────
        LightningFlicker flicker = cable.GetComponentInChildren<LightningFlicker>(true);
        if (flicker != null)
        {
            flicker.SetAnchors(from, to);
            Debug.Log("⚡ LightningFlicker anchors set.");
        }

        return cable;
    }

    /// <summary>Recursively find a child transform by name.</summary>
    private static Transform FindTransformByName(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindTransformByName(child, name);
            if (found != null) return found;
        }
        return null;
    }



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
                Debug.Log($"WiFi to Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"WiFi to Router connection NOT FOUND (checked {connections.Count} connections)");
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
                Debug.Log($"Router to PC connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"Router to PC connection NOT FOUND (checked {connections.Count} connections)");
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
                Debug.Log($"PC1 to Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"PC1 to Router connection NOT FOUND (checked {connections.Count} connections)");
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
                Debug.Log($"PC2 to Router connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"PC2 to Router connection NOT FOUND (checked {connections.Count} connections)");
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
                Debug.Log($"Router to Switch connection FOUND: {fromName} → {toName}");
                return true;
            }
        }
        Debug.Log($"Router to Switch connection NOT FOUND (checked {connections.Count} connections)");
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
                Debug.Log($"Switch to PC connection FOUND: {fromName} → {toName}");
                return true;
            }

            // Check: Target PC → Switch (reverse direction)
            if (isPCPortIn && isSwitchPort && fromDeviceParent == pcDevice)
            {
                Debug.Log($"PC to Switch connection FOUND: {fromName} → {toName}");
                return true;
            }
        }

        Debug.Log($"Switch to PC connection NOT FOUND for PC (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Switch→PC1 is connected (Level 3 - Task 6)
    /// </summary>
    public bool IsSwitchToPC1Connected()
    {
        var level3Manager = FindAnyObjectByType<Level3Manager>();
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
        var level3Manager = FindAnyObjectByType<Level3Manager>();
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
        var level3Manager = FindAnyObjectByType<Level3Manager>();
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
        var level3Manager = FindAnyObjectByType<Level3Manager>();
        if (level3Manager != null)
        {
            return IsSwitchToPCConnected(level3Manager.GetPC4Device());
        }
        return false;
    }

    /// <summary>
    /// Check if PC1→Router1 is connected (Level 4 - Task 7)
    /// </summary>
    public bool IsPC1ToRouter1Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsPCToRouterConnected(level4Manager.GetPC1Device(), level4Manager.GetRouter1Device());
        }
        return false;
    }

    /// <summary>
    /// Check if PC2→Router2 is connected (Level 4 - Task 8)
    /// </summary>
    public bool IsPC2ToRouter2Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsPCToRouterConnected(level4Manager.GetPC2Device(), level4Manager.GetRouter2Device());
        }
        return false;
    }

    /// <summary>
    /// Check if PC3→Router3 is connected (Level 4 - Task 9)
    /// </summary>
    public bool IsPC3ToRouter3Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsPCToRouterConnected(level4Manager.GetPC3Device(), level4Manager.GetRouter3Device());
        }
        return false;
    }

    /// <summary>
    /// Generic check: PC device connected to Router device (Level 4)
    /// </summary>
    public bool IsPCToRouterConnected(GameObject pcDevice, GameObject routerDevice)
    {
        if (pcDevice == null || routerDevice == null)
        {
            Debug.LogWarning($"IsPCToRouterConnected: pcDevice={pcDevice}, routerDevice={routerDevice}");
            return false;
        }

        Debug.Log($"Checking PC to Router connection: {pcDevice.name} to {routerDevice.name}");
        Debug.Log($"   Total connections stored: {connections.Count}");

        foreach (var conn in connections)
        {
            if (conn.fromPort == null || conn.toPort == null)
                continue;

            GameObject fromDeviceParent = conn.fromPort.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort.transform.root.gameObject;

            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();

            Debug.Log($"   Checking connection: {fromName} ({fromDeviceParent.name}) → {toName} ({toDeviceParent.name})");

            // Check if cable is ST_Cable (required for PC-to-Router connections)
            if (!conn.isSTCable)
            {
                Debug.Log($"   Cable type is CO (Cross-Over), need ST (Straight-Through)");
                continue;
            }

            // PC port types
            bool isPCPort = (fromName.Contains("FastEthernet") || fromName == "PC_Port_In1" || fromName == "PC_Port_In2");
            // Router_Port_Out is specifically for PC-to-Router connections
            bool isRouterPortForPC = (toName == "Router_Port_Out" || toName.Contains("G0/") || toName.Contains("GigabitEthernet"));

            if (isPCPort && isRouterPortForPC)
            {
                if ((fromDeviceParent == pcDevice && toDeviceParent == routerDevice) ||
                    (fromDeviceParent == routerDevice && toDeviceParent == pcDevice))
                {
                    Debug.Log($"PC to Router connection FOUND: {fromName} → {toName}");
                    return true;
                }
            }

            // Also check reverse connections (Router port first)
            bool fromIsRouterPortForPC = (fromName == "Router_Port_Out" || fromName.Contains("G0/") || fromName.Contains("GigabitEthernet"));
            bool toIsPCPort = (toName.Contains("FastEthernet") || toName == "PC_Port_In1" || toName == "PC_Port_In2");

            if (fromIsRouterPortForPC && toIsPCPort)
            {
                if ((fromDeviceParent == routerDevice && toDeviceParent == pcDevice) ||
                    (fromDeviceParent == pcDevice && toDeviceParent == routerDevice))
                {
                    Debug.Log($"Router to PC connection FOUND: {fromName} → {toName}");
                    return true;
                }
            }
        }

        Debug.Log($"PC to Router connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Check if Router1→Router2 is connected (Level 4 - Task 10)
    /// Routers must be connected with Cross-Over cable
    /// </summary>
    public bool IsRouter1ToRouter2Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsRouterToRouterConnected(level4Manager.GetRouter1Device(), level4Manager.GetRouter2Device());
        }
        return false;
    }

    /// <summary>
    /// Check if Router1→Router3 is connected (Level 4 - Task 11)
    /// </summary>
    public bool IsRouter1ToRouter3Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsRouterToRouterConnected(level4Manager.GetRouter1Device(), level4Manager.GetRouter3Device());
        }
        return false;
    }

    /// <summary>
    /// Check if Router2→Router3 is connected (Level 4 - Task 12)
    /// </summary>
    public bool IsRouter2ToRouter3Connected()
    {
        var level4Manager = FindAnyObjectByType<Level4Manager>();
        if (level4Manager != null)
        {
            return IsRouterToRouterConnected(level4Manager.GetRouter2Device(), level4Manager.GetRouter3Device());
        }
        return false;
    }

    /// <summary>
    /// Generic check: Two routers connected with Cross-Over cable (Level 4 mesh network)
    /// </summary>
    public bool IsRouterToRouterConnected(GameObject router1Device, GameObject router2Device)
    {
        if (router1Device == null || router2Device == null) return false;

        Debug.Log($"Checking Router to Router connection: {router1Device.name} to {router2Device.name}");
        Debug.Log($"Total connections stored: {connections.Count}");

        foreach (var conn in connections)
        {
            if (conn.fromPort == null || conn.toPort == null)
                continue;

            GameObject fromDeviceParent = conn.fromPort.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort.transform.root.gameObject;

            string fromName = conn.fromPort.name.Trim();
            string toName = conn.toPort.name.Trim();

            Debug.Log($"Checking: {fromName} ({fromDeviceParent.name}) to {toName} ({toDeviceParent.name})");

            // Check if cable is CO_Cable (required for Router-to-Router connections)
            if (conn.isSTCable)
            {
                Debug.Log($"Cable type is ST, need CO");
                continue; // Skip ST cables - only CO allowed for router-to-router
            }

            // Check for Router_Port_Out → Router_Port_In pattern (one router's output to another's input)
            bool isOutToInPattern = (fromName == "Router_Port_Out" && toName == "Router_Port_In") ||
                                   (fromName == "Router_Port_In" && toName == "Router_Port_Out");
            
            // Also accept G0/x patterns for compatibility
            bool fromIsRouterPort = (fromName.Contains("G0/") || fromName.Contains("GigabitEthernet") || 
                                    fromName == "Router_Port_Out" || fromName == "Router_Port_In");
            bool toIsRouterPort = (toName.Contains("G0/") || toName.Contains("GigabitEthernet") || 
                                  toName == "Router_Port_Out" || toName == "Router_Port_In");

            if ((isOutToInPattern || (fromIsRouterPort && toIsRouterPort)))
            {
                // Check if one end connects to router1 and other to router2
                if ((fromDeviceParent == router1Device && toDeviceParent == router2Device) ||
                    (fromDeviceParent == router2Device && toDeviceParent == router1Device))
                {
                    Debug.Log($"Router to Router connection FOUND: {fromName} to {toName}");
                    return true;
                }
            }
        }

        Debug.Log($"✗ Router↔Router connection NOT FOUND (checked {connections.Count} connections)");
        return false;
    }

    /// <summary>
    /// Clear all connections (for reset)
    /// </summary>
    public void ClearAllConnections()
    {
        foreach (var conn in connections)
        {
            if (conn.lineRenderer != null)
                Destroy(conn.lineRenderer.gameObject);
            if (conn.prefabCableRoot != null)
                Destroy(conn.prefabCableRoot);
        }
        connections.Clear();
        Debug.Log("🔧 All cables cleared");
    }

    /// <summary>
    /// Remove cable connection between two specific devices
    /// </summary>
    public void RemoveConnectionsBetween(GameObject device1, GameObject device2)
    {
        if (device1 == null || device2 == null)
        {
            Debug.LogWarning($"RemoveConnectionsBetween: One or both devices are null - device1: {device1?.name}, device2: {device2?.name}");
            return;
        }

        int device1ID = device1.GetHashCode();
        int device2ID = device2.GetHashCode();

        // Find all connections between these two devices and remove them
        for (int i = connections.Count - 1; i >= 0; i--)
        {
            var conn = connections[i];
            if (conn.fromPort == null || conn.toPort == null)
                continue;

            GameObject fromDeviceParent = conn.fromPort.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort.transform.root.gameObject;

            if (fromDeviceParent == null || toDeviceParent == null)
                continue;

            int fromDeviceID = fromDeviceParent.GetHashCode();
            int toDeviceID = toDeviceParent.GetHashCode();

            // Check if this connection is between the two devices (bidirectional)
            if ((fromDeviceID == device1ID && toDeviceID == device2ID) ||
                (fromDeviceID == device2ID && toDeviceID == device1ID))
            {
                // Destroy the visual representations
                if (conn.lineRenderer != null)
                    Destroy(conn.lineRenderer.gameObject);
                if (conn.prefabCableRoot != null)
                    Destroy(conn.prefabCableRoot);

                // Remove from list
                connections.RemoveAt(i);
                Debug.Log($"✓ Cable connection removed between {device1.name} and {device2.name}");
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    // LEVEL 5: TREE TOPOLOGY - Switch to Switch and PC to Switch Connections
    // ═══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Generic check: Two switches connected (Level 5 tree topology)
    /// </summary>
    public bool IsSwitchToSwitchConnected(GameObject switch1Device, GameObject switch2Device)
    {
        if (switch1Device == null || switch2Device == null) 
        {
            Debug.Log($"IsSwitchToSwitchConnected: One or both switches are null - switch1: {switch1Device?.name}, switch2: {switch2Device?.name}");
            return false;
        }

        int switch1ID = switch1Device.GetHashCode();
        int switch2ID = switch2Device.GetHashCode();
        
        Debug.Log($"🔍 Checking Switch-to-Switch: {switch1Device.name} (ID: {switch1ID}) ↔ {switch2Device.name} (ID: {switch2ID})");
        Debug.Log($"   Total connections: {connections.Count}");

        foreach (var conn in connections)
        {
            if (conn.lineRenderer == null)
            {
                Debug.Log($"   - Skipping connection with null lineRenderer");
                continue;
            }

            GameObject fromDeviceParent = conn.fromPort?.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort?.transform.root.gameObject;

            if (fromDeviceParent == null || toDeviceParent == null)
            {
                Debug.Log($"   - Skipping connection with null device parent");
                continue;
            }

            int fromDeviceID = fromDeviceParent.GetHashCode();
            int toDeviceID = toDeviceParent.GetHashCode();
            
            Debug.Log($"   - Connection: {fromDeviceParent.name} ({fromDeviceID}) → {toDeviceParent.name} ({toDeviceID})");
            Debug.Log($"       Ports: {conn.fromPort?.GetPortName()} → {conn.toPort?.GetPortName()}");

            // Check if one switch connects to the other (bidirectional)
            if ((fromDeviceID == switch1ID && toDeviceID == switch2ID) ||
                (fromDeviceID == switch2ID && toDeviceID == switch1ID))
            {
                Debug.Log($"✅ Switch to Switch connection FOUND: {switch1Device.name} ↔ {switch2Device.name}");
                return true;
            }
        }

        Debug.Log($"❌ Switch to Switch connection NOT FOUND");
        return false;
    }

    /// <summary>
    /// Generic check: PC connected to Switch (Level 5 tree topology)
    /// </summary>
    public bool IsPCToSwitchConnected(GameObject pcDevice, GameObject switchDevice)
    {
        if (pcDevice == null || switchDevice == null)
        {
            Debug.Log($"IsPCToSwitchConnected: One or both devices are null - PC: {pcDevice?.name}, Switch: {switchDevice?.name}");
            return false;
        }

        int pcID = pcDevice.GetHashCode();
        int switchID = switchDevice.GetHashCode();
        
        Debug.Log($"🔍 Checking PC-to-Switch: {pcDevice.name} (ID: {pcID}) ↔ {switchDevice.name} (ID: {switchID})");
        Debug.Log($"   Total connections: {connections.Count}");

        foreach (var conn in connections)
        {
            if (conn.lineRenderer == null)
            {
                Debug.Log($"   - Skipping connection with null lineRenderer");
                continue;
            }

            GameObject fromDeviceParent = conn.fromPort?.transform.root.gameObject;
            GameObject toDeviceParent = conn.toPort?.transform.root.gameObject;

            if (fromDeviceParent == null || toDeviceParent == null)
            {
                Debug.Log($"   - Skipping connection with null device parent");
                continue;
            }

            int fromDeviceID = fromDeviceParent.GetHashCode();
            int toDeviceID = toDeviceParent.GetHashCode();
            
            Debug.Log($"   - Connection: {fromDeviceParent.name} ({fromDeviceID}) → {toDeviceParent.name} ({toDeviceID})");
            Debug.Log($"       Ports: {conn.fromPort?.GetPortName()} → {conn.toPort?.GetPortName()}");

            // Check if PC connects to Switch (bidirectional)
            if ((fromDeviceID == pcID && toDeviceID == switchID) ||
                (fromDeviceID == switchID && toDeviceID == pcID))
            {
                Debug.Log($"✅ PC to Switch connection FOUND: {pcDevice.name} ↔ {switchDevice.name}");
                return true;
            }
        }

        Debug.Log($"❌ PC to Switch connection NOT FOUND");
        return false;
    }
}

