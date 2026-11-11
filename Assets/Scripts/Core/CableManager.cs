using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Handles cable dragging and connection between ports.
/// Supports ST_Cable (blue, straight-through) and CO_Cable (gray, crossover).
///
/// During drag  : a LineRenderer preview is drawn from the start port to the finger/mouse.
/// On connection: the ethernetcable_v2 prefab is spawned, scaled to span port→port,
///                with Connector_Start / Connector_End positioned at the ports.
///                A glowing green sphere (RunningLight) travels along the cable.
///                LightningFlicker on the prefab's Lightning child animates the bolts.
///                A MailPacket icon rides above the cable.
///
/// Drag fix     : depth is updated every frame using a weighted blend of the start-port
///                depth and the current AR-plane / physics depth so the drag endpoint
///                follows the finger reliably across the full screen.
/// </summary>
public class CableManager : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────

    [SerializeField] private Material stCableMaterial;   // Blue  – ST_Cable
    [SerializeField] private Material coCableMaterial;   // Gray  – CO_Cable

    [Header("Ethernet Cable Prefab")]
    [Tooltip("Assign the ethernetcable_v2 prefab (has CableBody, Connector_Start, Connector_End, Lightning children)")]
    [SerializeField] private GameObject ethernetCablePrefab;

    [Tooltip("World-space cable diameter in metres. 0.018 m looks good on AR mobile.")]
    [SerializeField] private float cableScale = 0.018f;

    // ── Private state ─────────────────────────────────────────────────────────

    private Port         dragStartPort;
    private LineRenderer previewLine;         // visible only during drag
    private float        _dragPortDepth;      // initial depth; updated each frame

    private Camera                mainCamera;
    private List<CableConnection> connections = new List<CableConnection>();
    private bool isDraggingEnabled = false;
    private bool isSTCableSelected = true;

    // ── Connection record ─────────────────────────────────────────────────────

    public struct CableConnection
    {
        public Port             fromPort;
        public Port             toPort;
        public LineRenderer     lineRenderer;   // hidden after connection (kept for ping colour API)
        public GameObject       prefabCableRoot;
        public LightningFlicker lightningFlicker;
        public GameObject       mailPacketRoot;
        public bool             isSTCable;
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
            Debug.LogError("[CableManager] Main Camera not found!");

        if (stCableMaterial == null)
            stCableMaterial = Resources.Load<Material>("materials/ST_Cable");
        if (coCableMaterial == null)
            coCableMaterial = Resources.Load<Material>("materials/CO_Cable");
    }

    private void Update()
    {
        HandleMouseDrag();
        HandleTouchDrag();
        UpdateCablePositions();
    }

    /// <summary>
    /// Every frame, push the current world-space port positions into every connected
    /// cable's LineRenderer, connector caps, lightning anchors, RunningLight, and
    /// MailPacket.  This ensures cables follow their ports when a device is rotated.
    /// </summary>
    private void UpdateCablePositions()
    {
        for (int i = 0; i < connections.Count; i++)
        {
            CableConnection conn = connections[i];
            if (conn.lineRenderer == null || conn.fromPort == null || conn.toPort == null)
                continue;

            Vector3 from = conn.fromPort.transform.position;
            Vector3 to   = conn.toPort.transform.position;

            // ── LineRenderer endpoints ─────────────────────────────────────
            conn.lineRenderer.SetPosition(0, from);
            conn.lineRenderer.SetPosition(1, to);

            // ── Connector caps — reposition and reorient ───────────────────
            Transform cableRoot = conn.lineRenderer.transform;

            Transform capStart = cableRoot.Find("ConnectorCap_Start");
            if (capStart != null)
            {
                capStart.position = from;
                Vector3 dirStart = (from - to).normalized;
                if (dirStart != Vector3.zero)
                    capStart.rotation = Quaternion.FromToRotation(Vector3.up, dirStart);
            }

            Transform capEnd = cableRoot.Find("ConnectorCap_End");
            if (capEnd != null)
            {
                capEnd.position = to;
                Vector3 dirEnd = (to - from).normalized;
                if (dirEnd != Vector3.zero)
                    capEnd.rotation = Quaternion.FromToRotation(Vector3.up, dirEnd);
            }

            // ── Lightning anchors ──────────────────────────────────────────
            if (conn.prefabCableRoot != null)
            {
                Transform anchorA = FindChildByName(conn.prefabCableRoot.transform, "CableAnchor_A");
                Transform anchorB = FindChildByName(conn.prefabCableRoot.transform, "CableAnchor_B");
                if (anchorA != null) anchorA.position = from;
                if (anchorB != null) anchorB.position = to;
            }

            // ── RunningLight endpoints ─────────────────────────────────────
            RunningLight[] runners = conn.lineRenderer.GetComponentsInChildren<RunningLight>(true);
            foreach (var r in runners)
                r.UpdateEndpoints(from, to);

            // ── MailPacket endpoints ───────────────────────────────────────
            if (conn.mailPacketRoot != null)
            {
                MailPacket packet = conn.mailPacketRoot.GetComponent<MailPacket>();
                if (packet != null)
                    packet.SetEndpoints(from, to);
            }
        }
    }

    /// <summary>Recursive child search by name (used for lightning anchors).</summary>
    private static Transform FindChildByName(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindChildByName(child, name);
            if (found != null) return found;
        }
        return null;
    }

    // ── Public control ────────────────────────────────────────────────────────

    public void EnableDragging()  { isDraggingEnabled = true;  Debug.Log("[CableManager] Dragging ENABLED"); }
    public void DisableDragging() { isDraggingEnabled = false; Debug.Log("[CableManager] Dragging DISABLED"); }

    /// <param name="isSTCable">true = ST_Cable (blue), false = CO_Cable (gray)</param>
    public void SetCableType(bool isSTCable)
    {
        isSTCableSelected = isSTCable;
        Debug.Log($"[CableManager] Cable type → {(isSTCable ? "ST_Cable (blue)" : "CO_Cable (gray)")}");
    }

    public List<CableConnection> GetConnections() => connections;

    /// <summary>
    /// Enable or disable the running light and lightning flicker animations
    /// on every cable. Called by the animation toggle button after level completion.
    /// </summary>
    public void SetCableAnimationsActive(bool active)
    {
        int count = 0;
        foreach (var conn in connections)
        {
            // LightningFlicker — stored directly on the connection
            if (conn.lightningFlicker != null)
            {
                conn.lightningFlicker.enabled = active;
                count++;
            }

            // RunningLights — child of cableRoot (the LineRenderer's GameObject)
            if (conn.lineRenderer != null)
            {
                RunningLight[] runners = conn.lineRenderer.GetComponentsInChildren<RunningLight>(true);
                foreach (var r in runners)
                    r.gameObject.SetActive(active);

                if (runners.Length > 0) count++;
            }

            // MailPacket — the data packet icon that glides along the cable
            if (conn.mailPacketRoot != null)
            {
                MailPacket packet = conn.mailPacketRoot.GetComponent<MailPacket>();
                if (packet != null)
                {
                    packet.enabled = active;
                    count++;
                }
            }
        }
        Debug.Log($"[CableManager] Cable animations {(active ? "ENABLED" : "DISABLED")} on {count} cables (total: {connections.Count})");
    }

    // ── Input handling ────────────────────────────────────────────────────────

    private void HandleMouseDrag()
    {
        if (Mouse.current == null || !isDraggingEnabled) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryStartDrag(Mouse.current.position.ReadValue());

        if (Mouse.current.leftButton.isPressed && dragStartPort != null)
            UpdateDragLine(Mouse.current.position.ReadValue());

        if (Mouse.current.leftButton.wasReleasedThisFrame && dragStartPort != null)
            TryEndDrag(Mouse.current.position.ReadValue());
    }

    private void HandleTouchDrag()
    {
        if (Touchscreen.current == null || !isDraggingEnabled) return;

        var touch = Touchscreen.current.primaryTouch;

        if (touch.press.wasPressedThisFrame)
            TryStartDrag(touch.position.ReadValue());

        if (touch.press.isPressed && dragStartPort != null)
            UpdateDragLine(touch.position.ReadValue());

        if (touch.press.wasReleasedThisFrame && dragStartPort != null)
            TryEndDrag(touch.position.ReadValue());
    }

    // ── Drag operations ───────────────────────────────────────────────────────

    private void TryStartDrag(Vector2 screenPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPos);
        // Use RaycastAll so we can find Port triggers even if the device mesh
        // collider is hit first. Pick the closest hit that has a Port component.
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f,
                                               Physics.DefaultRaycastLayers,
                                               QueryTriggerInteraction.Collide);

        Port    port       = null;
        float   portDist   = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            Port p = hit.collider.GetComponent<Port>();
            if (p != null && hit.distance < portDist)
            {
                port     = p;
                portDist = hit.distance;
            }
        }

        if (port == null) return;

        dragStartPort  = port;
        _dragPortDepth  = portDist;

        // ── Build preview LineRenderer ─────────────────────────────────────
        Color cableColor = isSTCableSelected
            ? new Color(0.1f, 0.35f, 0.85f, 1f)
            : new Color(0.55f, 0.55f, 0.55f, 1f);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        Material dragMat = new Material(urpLit);
        if (dragMat.HasProperty("_BaseColor")) dragMat.SetColor("_BaseColor", cableColor);
        if (dragMat.HasProperty("_Color"))     dragMat.SetColor("_Color",     cableColor);
        dragMat.EnableKeyword("_EMISSION");
        if (dragMat.HasProperty("_EmissionColor"))
            dragMat.SetColor("_EmissionColor", cableColor * 0.5f);

        GameObject lineObj = new GameObject("DragPreview");
        previewLine = lineObj.AddComponent<LineRenderer>();
        previewLine.material            = dragMat;
        previewLine.positionCount       = 2;
        previewLine.useWorldSpace       = true;
        previewLine.alignment           = LineAlignment.View;
        previewLine.numCapVertices      = 8;
        previewLine.numCornerVertices   = 8;
        previewLine.shadowCastingMode   = UnityEngine.Rendering.ShadowCastingMode.Off;
        // Preview slightly thicker than final cable so it is easy to see while dragging
        float previewW = cableScale * 1.4f;
        previewLine.startWidth = previewW;
        previewLine.endWidth   = previewW;
        previewLine.SetPosition(0, port.transform.position);
        previewLine.SetPosition(1, port.transform.position);

        Debug.Log($"[CableManager] Drag started from '{port.GetPortName()}' depth={_dragPortDepth:F2}m");
    }

    private void UpdateDragLine(Vector2 screenPos)
    {
        if (previewLine == null || dragStartPort == null) return;

        // ── Adaptive depth: blend port depth with live physics hit depth ──
        // This ensures the drag tip follows the finger all the way across the
        // screen even when the AR scene is flat or the camera tilts slightly.
        Ray ray = mainCamera.ScreenPointToRay(screenPos);

        float liveDepth = _dragPortDepth; // fallback
        // Check if a physics surface exists at the current pointer; if so, use it
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f,
                            Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore))
        {
            // Blend: mostly the new depth (0.7) + port depth (0.3) for stability
            liveDepth = Mathf.Lerp(_dragPortDepth, hit.distance, 0.7f);
        }

        // Always use at least port depth so the line doesn't snap behind camera
        liveDepth = Mathf.Max(liveDepth, _dragPortDepth * 0.5f);

        Vector3 tip = ray.GetPoint(liveDepth);

        previewLine.SetPosition(0, dragStartPort.transform.position);
        previewLine.SetPosition(1, tip);
    }

    private void TryEndDrag(Vector2 screenPos)
    {
        if (dragStartPort == null) return;

        // Destroy preview line regardless of outcome
        if (previewLine != null)
        {
            Destroy(previewLine.gameObject);
            previewLine = null;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f,
                                               Physics.DefaultRaycastLayers,
                                               QueryTriggerInteraction.Collide);

        Port endPort = null;
        foreach (RaycastHit hit in hits)
        {
            Port p = hit.collider.GetComponent<Port>();
            if (p != null && p != dragStartPort)
            {
                endPort = p;
                break;
            }
        }

        if (endPort != null)
        {
            if (!TryCreateConnection(dragStartPort, endPort))
            {
                string msg = GetConnectionErrorMessage(dragStartPort, endPort);
                ShowLevelError(msg);
            }
        }
        else
        {
            Debug.Log("[CableManager] No valid end port — drag cancelled");
        }

        dragStartPort = null;
    }

    // ── Connection creation ───────────────────────────────────────────────────

    /// <summary>
    /// Creates the visible cable between two ports.
    ///
    /// Visual strategy (FBX-proof):
    ///   • The cable BODY is a LineRenderer with a tubular texture — always visible,
    ///     zero dependency on FBX internal structure.
    ///   • Two small connector caps are built from primitive capsules at each end
    ///     (RJ45 head shape), tinted to match the cable colour.
    ///   • If the ethernetcable_v2 prefab is assigned AND its Lightning child spawns
    ///     correctly, LightningFlicker bolts are shown along the cable.
    ///   • The running green sphere (RunningLight) travels along the cable.
    ///   • A MailPacket icon glides above the cable.
    ///
    /// The LineRenderer is also the ping colour target
    /// (PCConfigurationLevel5.AnimateAllCablesGreen tints cable.lineRenderer.material).
    /// </summary>
    private void CreateCable(Port fromPort, Port toPort, bool isSTCable)
    {
        Vector3 from = fromPort.transform.position;
        Vector3 to   = toPort.transform.position;

        // ── Cable colour ──────────────────────────────────────────────────
        Color cableColor;
        Material srcMat = isSTCable ? stCableMaterial : coCableMaterial;
        if (srcMat != null)
        {
            cableColor = srcMat.HasProperty("_BaseColor") ? srcMat.GetColor("_BaseColor")
                       : srcMat.HasProperty("_Color")     ? srcMat.GetColor("_Color")
                       : (isSTCable ? new Color(0.1f, 0.35f, 0.85f, 1f)
                                    : new Color(0.55f, 0.55f, 0.55f, 1f));
        }
        else
        {
            cableColor = isSTCable ? new Color(0.1f, 0.35f, 0.85f, 1f)
                                   : new Color(0.55f, 0.55f, 0.55f, 1f);
        }

        // ── Root container ────────────────────────────────────────────────
        string     cableName = $"Cable_{fromPort.GetPortName()}_to_{toPort.GetPortName()}";
        GameObject cableRoot = new GameObject(cableName);
        cableRoot.transform.position   = Vector3.zero;
        cableRoot.transform.rotation   = Quaternion.identity;
        cableRoot.transform.localScale = Vector3.one;

        // ── LineRenderer — the visible cable tube ─────────────────────────
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        Material lineMat = new Material(urpLit);
        if (lineMat.HasProperty("_BaseColor"))  lineMat.SetColor("_BaseColor",  cableColor);
        if (lineMat.HasProperty("_Color"))      lineMat.SetColor("_Color",      cableColor);
        if (lineMat.HasProperty("_Metallic"))   lineMat.SetFloat("_Metallic",   0.05f);
        if (lineMat.HasProperty("_Smoothness")) lineMat.SetFloat("_Smoothness", 0.6f);
        lineMat.EnableKeyword("_EMISSION");
        if (lineMat.HasProperty("_EmissionColor"))
            lineMat.SetColor("_EmissionColor", cableColor * 0.25f);

        LineRenderer lr = cableRoot.AddComponent<LineRenderer>();
        lr.material          = lineMat;
        lr.positionCount     = 2;
        lr.useWorldSpace     = true;
        lr.alignment         = LineAlignment.View;
        lr.numCapVertices    = 8;
        lr.numCornerVertices = 8;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.startWidth        = cableScale;
        lr.endWidth          = cableScale;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.enabled           = true;

        // ── RJ45 connector caps at each port ──────────────────────────────
        BuildConnectorCap(from, to,  cableColor, cableRoot.transform, "ConnectorCap_Start");
        BuildConnectorCap(to,  from, cableColor, cableRoot.transform, "ConnectorCap_End");

        // ── Lightning effect from prefab (best-effort) ────────────────────
        GameObject       prefabRoot = null;
        LightningFlicker flicker    = null;

        if (ethernetCablePrefab != null)
        {
            prefabRoot = TrySpawnLightningEffect(from, to, cableRoot.transform);
            if (prefabRoot != null)
                flicker = prefabRoot.GetComponentInChildren<LightningFlicker>(true);
        }

        // ── Running green sphere ──────────────────────────────────────────
        AddRunningSphere(cableRoot, from, to);

        // ── Mail packet icon ──────────────────────────────────────────────
        GameObject mailContainer = new GameObject("MailEnvelope");
        mailContainer.transform.SetParent(cableRoot.transform, false);
        mailContainer.transform.position = from;
        MailPacket packet = mailContainer.AddComponent<MailPacket>();
        packet.SetColor(cableColor);
        packet.SetEndpoints(from, to);
        packet.enabled = false;   // hidden until user enables via toggle button

        connections.Add(new CableConnection
        {
            fromPort         = fromPort,
            toPort           = toPort,
            lineRenderer     = lr,
            prefabCableRoot  = prefabRoot,
            lightningFlicker = flicker,
            mailPacketRoot   = mailContainer,
            isSTCable        = isSTCable
        });

        fromPort.SetConnected(true);
        toPort.SetConnected(true);

        Debug.Log($"[CableManager] ✓ Cable: {fromPort.GetPortName()} → {toPort.GetPortName()} ({(isSTCable ? "ST" : "CO")})");
    }

    // ── Connector cap builder ─────────────────────────────────────────────────

    /// <summary>
    /// Builds a small capsule-shaped RJ45 connector head at 'tipPos',
    /// oriented pointing away from 'bodyPos'.
    /// </summary>
    private void BuildConnectorCap(Vector3 tipPos, Vector3 bodyPos,
                                   Color color, Transform parent, string name)
    {
        // A capsule standing along its Y axis — we'll rotate it to face the cable
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cap.name = name;
        cap.transform.SetParent(parent, false);
        Destroy(cap.GetComponent<Collider>());

        // Capsule is 1m tall × 0.5m wide by default; scale to connector size
        float len = cableScale * 3.5f;   // length along cable
        float rad = cableScale * 1.2f;   // width (slightly wider than cable)
        cap.transform.localScale = new Vector3(rad, len * 0.5f, rad);

        // Position at the port
        cap.transform.position = tipPos;

        // Rotate: capsule Y-axis → cable direction (away from body)
        Vector3 dir = (tipPos - bodyPos).normalized;
        if (dir == Vector3.zero) dir = Vector3.forward;
        cap.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);

        // Material
        Shader sh = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard")
                 ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        // Connectors are slightly darker / more plastic than the cable
        Color capColor = color * 0.8f;
        capColor.a = 1f;
        if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor",  capColor);
        if (mat.HasProperty("_Color"))      mat.SetColor("_Color",      capColor);
        if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic",   0.0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        cap.GetComponent<Renderer>().material = mat;
    }

    // ── Lightning-only prefab spawner ─────────────────────────────────────────

    /// <summary>
    /// Attempts to find and activate only the Lightning child of the prefab,
    /// positioned along the cable. The body/connectors of the FBX are hidden
    /// because their FBX-space transforms can't be reliably normalised at runtime.
    /// LightningFlicker is wired up if found.
    /// Returns the instantiated root GO, or null on failure.
    /// </summary>
    private GameObject TrySpawnLightningEffect(Vector3 from, Vector3 to, Transform parent)
    {
        GameObject instance = null;
        try
        {
            instance = Instantiate(ethernetCablePrefab);
            instance.name = "LightningEffect";
            instance.SetActive(true);

            // Hide every renderer except those under "Lightning"
            Transform lightningT = FindByName(instance.transform, "Lightning");

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                bool isLightning = lightningT != null && r.transform.IsChildOf(lightningT);
                r.enabled = isLightning;
            }

            // Position the lightning effect's anchor points if they exist
            Transform anchorA = FindByName(instance.transform, "CableAnchor_A");
            Transform anchorB = FindByName(instance.transform, "CableAnchor_B");
            if (anchorA != null) anchorA.position = from;
            if (anchorB != null) anchorB.position = to;

            // Wire up LightningFlicker
            LightningFlicker flicker = instance.GetComponentInChildren<LightningFlicker>(true);
            if (lightningT != null)
            {
                if (flicker == null)
                    flicker = lightningT.gameObject.AddComponent<LightningFlicker>();
                flicker.Initialize(from, to);
                flicker.enabled = false;   // disabled until user unlocks via toggle button
                Debug.Log("[CableManager] ✓ LightningFlicker initialised (disabled until unlock)");
            }
            else
            {
                Debug.LogWarning("[CableManager] No 'Lightning' child in prefab — lightning effect skipped");
            }

            // Re-parent under cableRoot
            instance.transform.SetParent(parent, true);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[CableManager] Lightning prefab spawn failed: {e.Message}");
            if (instance != null) Destroy(instance);
            return null;
        }

        return instance;
    }

    // ── Running sphere animation ──────────────────────────────────────────────

    /// <summary>
    /// Adds a glowing green sphere that continuously travels along the cable
    /// to simulate live data transmission. Runs alongside the lightning effect.
    /// </summary>
    private void AddRunningSphere(GameObject cableRoot, Vector3 startPos, Vector3 endPos)
    {
        GameObject container = new GameObject("RunningLights");
        container.transform.SetParent(cableRoot.transform, false);
        container.transform.position = startPos;

        // End anchor (world-space target for the sphere)
        GameObject endAnchor = new GameObject("RunningLight_Anchor");
        endAnchor.transform.SetParent(container.transform, false);
        endAnchor.transform.position = endPos;

        // Glowing green sphere — diameter slightly larger than cable for visibility
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "RunningLight_Sphere";
        sphere.transform.SetParent(container.transform, false);
        sphere.transform.position   = startPos;
        // Size: 2× cable diameter feels good; clamp so it's never tiny on mobile
        float sphereSize = Mathf.Clamp(cableScale * 2.2f, 0.016f, 0.05f);
        sphere.transform.localScale = Vector3.one * sphereSize;
        Destroy(sphere.GetComponent<Collider>());

        // Emissive green material
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        Material sphereMat = new Material(shader);
        Color greenGlow = new Color(0f, 1f, 0.2f, 1f);
        if (sphereMat.HasProperty("_BaseColor")) sphereMat.SetColor("_BaseColor", greenGlow);
        if (sphereMat.HasProperty("_Color"))     sphereMat.SetColor("_Color",     greenGlow);
        sphereMat.EnableKeyword("_EMISSION");
        if (sphereMat.HasProperty("_EmissionColor"))
            sphereMat.SetColor("_EmissionColor", greenGlow * 6f);
        sphere.GetComponent<Renderer>().material = sphereMat;

        RunningLight runningLight = container.AddComponent<RunningLight>();
        runningLight.Initialize(sphere.transform, endAnchor.transform, startPos, endPos);
        container.SetActive(false);   // disabled until user unlocks via toggle button

        Debug.Log("[CableManager] ✓ Running sphere added to cable (disabled until unlock)");
    }

    // ── Level-specific connection validation ──────────────────────────────────

    private bool TryCreateConnection(Port fromPort, Port toPort)
    {
        string fromName = fromPort.name.Trim();
        string toName   = toPort.name.Trim();

        bool isSTRequired = IsStraightThroughRequired(fromName, toName);
        if (isSTRequired && !isSTCableSelected)
        {
            ShowLevelError("❌ WRONG CABLE TYPE\nThis connection requires ST_Cable\nSwitch to ST and try again");
            return false;
        }

        bool isCORequired = IsCrossoverRequired(fromName, toName);
        if (isCORequired && isSTCableSelected)
        {
            ShowLevelError("❌ WRONG CABLE TYPE\nThis connection requires CO_Cable\nSwitch to CO and try again");
            return false;
        }

        // Level 1 – WiFi AP → Router
        if (Match(fromName, toName, "WiFi_Port_Out", "Router_Port_In"))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 1 – Router → PC
        if (fromName == "Router_Port_Out" &&
            (toName == "PC_Port_In1" || toName == "PC_Port_In2"))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 2 – Router ↔ PC1 / PC2
        if (Match(fromName, toName, "Router_Port_Out", "PC_Port_In1"))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }
        if (Match(fromName, toName, "Router_Port_In",  "PC_Port_In2"))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 3 – Router → Switch (any LanPort)
        if (fromName == "Router_Port_Out" && IsLanPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }
        if (IsLanPort(fromName) && toName == "Router_Port_Out")
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 3 – Switch → PC
        if (IsLanPort(fromName) && IsPCPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }
        if (IsPCPort(fromName) && IsLanPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 4 – PC ↔ Router (ST)
        if (IsPCPort(fromName) && IsRouterPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }
        if (IsRouterPort(fromName) && IsPCPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 4 – Router ↔ Router (CO)
        // Ports G0/1 and G0/2 are on different physical devices, so we allow
        // same-named ports across different devices. The device-level check
        // (fromPort.transform.root != toPort.transform.root) prevents self-connections.
        if (IsRouterPort(fromName) && IsRouterPort(toName) &&
            fromPort.transform.root != toPort.transform.root)
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        // Level 5 – Switch ↔ Switch (CO, tree topology)
        if (IsLanPort(fromName) && IsLanPort(toName))
        { CreateCable(fromPort, toPort, isSTCableSelected); return true; }

        Debug.LogWarning($"[CableManager] Invalid connection: {fromName} → {toName}");
        return false;
    }

    // ── Port-type predicates ──────────────────────────────────────────────────

    private static bool IsLanPort(string n) =>
        n == "LanPort1" || n == "LanPort2" || n == "LanPort3" || n == "LanPort4";

    private static bool IsPCPort(string n) =>
        n == "PC_Port_In1" || n == "PC_Port_In2" || n.Contains("FastEthernet");

    private static bool IsRouterPort(string n) =>
        n == "Router_Port_Out" || n == "Router_Port_In" ||
        n.Contains("G0/") || n.Contains("GigabitEthernet");

    private static bool Match(string from, string to, string a, string b) =>
        (from == a && to == b) || (from == b && to == a);

    private static bool IsStraightThroughRequired(string a, string b) =>
        (IsPCPort(a) && IsRouterPort(b)) || (IsRouterPort(a) && IsPCPort(b)) ||
        (IsPCPort(a) && IsLanPort(b))    || (IsLanPort(a) && IsPCPort(b))    ||
        (IsLanPort(a) && IsRouterPort(b)) || (IsRouterPort(a) && IsLanPort(b)) ||
        Match(a, b, "WiFi_Port_Out", "Router_Port_In");

    private static bool IsCrossoverRequired(string a, string b) =>
        (IsRouterPort(a) && IsRouterPort(b)) ||
        (IsLanPort(a) && IsLanPort(b));

    // ── Error feedback ────────────────────────────────────────────────────────

    public string GetConnectionErrorMessage(Port fromPort, Port toPort)
    {
        if (fromPort == null || toPort == null) return "INVALID CONNECTION — null port";
        if (fromPort == toPort)                 return "INVALID CONNECTION — cannot connect port to itself";
        return $"INVALID CONNECTION — {fromPort.name.Trim()} cannot connect to {toPort.name.Trim()}";
    }

    private void ShowLevelError(string msg)
    {
        Level5Manager l5 = FindAnyObjectByType<Level5Manager>();
        if (l5 != null) { l5.ShowValidationError(msg); return; }

        Level4Manager l4 = FindAnyObjectByType<Level4Manager>();
        if (l4 != null) { l4.ShowValidationError(msg); return; }

        Level3Manager l3 = FindAnyObjectByType<Level3Manager>();
        if (l3 != null) { l3.ShowValidationError(msg); return; }

        Level2Manager l2 = FindAnyObjectByType<Level2Manager>();
        if (l2 != null) { l2.ShowValidationError(msg); return; }

        Level1Manager l1 = FindAnyObjectByType<Level1Manager>();
        if (l1 != null) { l1.ShowConnectionError(msg); }
    }

    // ── Connection queries ────────────────────────────────────────────────────

    public bool IsWiFiToRouterConnected()
    {
        foreach (var c in connections)
            if (c.fromPort.name.Trim() == "WiFi_Port_Out" &&
                c.toPort.name.Trim()   == "Router_Port_In") return true;
        return false;
    }

    public bool IsRouterToPCConnected()
    {
        foreach (var c in connections)
        {
            string f = c.fromPort.name.Trim(), t = c.toPort.name.Trim();
            if (f == "Router_Port_Out" && (t == "PC_Port_In1" || t == "PC_Port_In2"))
                return true;
        }
        return false;
    }

    public bool IsPC1ToRouterConnected()
    {
        foreach (var c in connections)
        {
            string f = c.fromPort.name.Trim(), t = c.toPort.name.Trim();
            if (Match(f, t, "Router_Port_Out", "PC_Port_In1")) return true;
        }
        return false;
    }

    public bool IsPC2ToRouterConnected()
    {
        foreach (var c in connections)
        {
            string f = c.fromPort.name.Trim(), t = c.toPort.name.Trim();
            if (Match(f, t, "Router_Port_In",  "PC_Port_In2")) return true;
            if (Match(f, t, "Router_Port_Out", "PC_Port_In2")) return true;
        }
        return false;
    }

    public bool IsRouterToSwitchConnected()
    {
        foreach (var c in connections)
        {
            string f = c.fromPort.name.Trim(), t = c.toPort.name.Trim();
            if ((f == "Router_Port_Out" && IsLanPort(t)) ||
                (IsLanPort(f) && t == "Router_Port_Out"))
                return true;
        }
        return false;
    }

    public bool IsSwitchToPCConnected(GameObject pcDevice)
    {
        if (pcDevice == null) return false;
        foreach (var c in connections)
        {
            string f = c.fromPort.name.Trim(), t = c.toPort.name.Trim();
            bool swToPC = IsLanPort(f) && IsPCPort(t);
            bool pcToSw = IsPCPort(f) && IsLanPort(t);
            if (swToPC && c.toPort.transform.root.gameObject   == pcDevice) return true;
            if (pcToSw && c.fromPort.transform.root.gameObject == pcDevice) return true;
        }
        return false;
    }

    public bool IsSwitchToPC1Connected()
    {
        var lm = FindAnyObjectByType<Level3Manager>();
        return lm != null && IsSwitchToPCConnected(lm.GetPC1Device());
    }
    public bool IsSwitchToPC2Connected()
    {
        var lm = FindAnyObjectByType<Level3Manager>();
        return lm != null && IsSwitchToPCConnected(lm.GetPC2Device());
    }
    public bool IsSwitchToPC3Connected()
    {
        var lm = FindAnyObjectByType<Level3Manager>();
        return lm != null && IsSwitchToPCConnected(lm.GetPC3Device());
    }
    public bool IsSwitchToPC4Connected()
    {
        var lm = FindAnyObjectByType<Level3Manager>();
        return lm != null && IsSwitchToPCConnected(lm.GetPC4Device());
    }

    public bool IsPCToRouterConnected(GameObject pcDevice, GameObject routerDevice)
    {
        if (pcDevice == null || routerDevice == null) return false;
        foreach (var c in connections)
        {
            if (!c.isSTCable || c.fromPort == null || c.toPort == null) continue;
            GameObject fd = c.fromPort.transform.root.gameObject;
            GameObject td = c.toPort.transform.root.gameObject;
            string fn = c.fromPort.name.Trim(), tn = c.toPort.name.Trim();
            bool pcToRouter  = IsPCPort(fn) && IsRouterPort(tn);
            bool routerToPC  = IsRouterPort(fn) && IsPCPort(tn);
            if ((pcToRouter || routerToPC) &&
                ((fd == pcDevice && td == routerDevice) || (fd == routerDevice && td == pcDevice)))
                return true;
        }
        return false;
    }

    public bool IsPC1ToRouter1Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsPCToRouterConnected(lm.GetPC1Device(), lm.GetRouter1Device());
    }
    public bool IsPC2ToRouter2Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsPCToRouterConnected(lm.GetPC2Device(), lm.GetRouter2Device());
    }
    public bool IsPC3ToRouter3Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsPCToRouterConnected(lm.GetPC3Device(), lm.GetRouter3Device());
    }

    public bool IsRouterToRouterConnected(GameObject router1, GameObject router2)
    {
        if (router1 == null || router2 == null) return false;
        foreach (var c in connections)
        {
            if (c.isSTCable || c.fromPort == null || c.toPort == null) continue;
            GameObject fd = c.fromPort.transform.root.gameObject;
            GameObject td = c.toPort.transform.root.gameObject;
            string fn = c.fromPort.name.Trim(), tn = c.toPort.name.Trim();
            if (IsRouterPort(fn) && IsRouterPort(tn) &&
                ((fd == router1 && td == router2) || (fd == router2 && td == router1)))
                return true;
        }
        return false;
    }

    public bool IsRouter1ToRouter2Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsRouterToRouterConnected(lm.GetRouter1Device(), lm.GetRouter2Device());
    }
    public bool IsRouter1ToRouter3Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsRouterToRouterConnected(lm.GetRouter1Device(), lm.GetRouter3Device());
    }
    public bool IsRouter2ToRouter3Connected()
    {
        var lm = FindAnyObjectByType<Level4Manager>();
        return lm != null && IsRouterToRouterConnected(lm.GetRouter2Device(), lm.GetRouter3Device());
    }

    public bool IsSwitchToSwitchConnected(GameObject switch1, GameObject switch2)
    {
        if (switch1 == null || switch2 == null) return false;
        foreach (var c in connections)
        {
            if (c.fromPort == null || c.toPort == null) continue;
            GameObject fd = c.fromPort.transform.root.gameObject;
            GameObject td = c.toPort.transform.root.gameObject;
            string fn = c.fromPort.name.Trim(), tn = c.toPort.name.Trim();
            if (IsLanPort(fn) && IsLanPort(tn) &&
                ((fd == switch1 && td == switch2) || (fd == switch2 && td == switch1)))
                return true;
        }
        return false;
    }

    public bool IsPCToSwitchConnected(GameObject pcDevice, GameObject switchDevice)
    {
        if (pcDevice == null || switchDevice == null) return false;
        foreach (var c in connections)
        {
            if (c.fromPort == null || c.toPort == null) continue;
            GameObject fd = c.fromPort.transform.root.gameObject;
            GameObject td = c.toPort.transform.root.gameObject;
            string fn = c.fromPort.name.Trim(), tn = c.toPort.name.Trim();
            bool pcSw = IsPCPort(fn) && IsLanPort(tn);
            bool swPc = IsLanPort(fn) && IsPCPort(tn);
            if (pcSw && fd == pcDevice   && td == switchDevice) return true;
            if (swPc && fd == switchDevice && td == pcDevice)   return true;
        }
        return false;
    }

    // ── Connection management ─────────────────────────────────────────────────

    public void ClearAllConnections()
    {
        foreach (var c in connections)
        {
            // lineRenderer lives on cableRoot — destroying it also destroys the prefab child
            if (c.lineRenderer    != null) Destroy(c.lineRenderer.gameObject);
            if (c.mailPacketRoot  != null) Destroy(c.mailPacketRoot);
            // prefabCableRoot is a child of cableRoot so it's gone with the parent,
            // but guard in case it was detached
            if (c.prefabCableRoot != null && c.prefabCableRoot.transform.parent == null)
                Destroy(c.prefabCableRoot);
        }
        connections.Clear();
        Debug.Log("[CableManager] All cables cleared");
    }

    public void RemoveConnectionsBetween(GameObject device1, GameObject device2)
    {
        if (device1 == null || device2 == null) return;
        for (int i = connections.Count - 1; i >= 0; i--)
        {
            var c = connections[i];
            if (c.fromPort == null || c.toPort == null) continue;
            GameObject fd = c.fromPort.transform.root.gameObject;
            GameObject td = c.toPort.transform.root.gameObject;
            if ((fd == device1 && td == device2) || (fd == device2 && td == device1))
            {
                if (c.lineRenderer    != null) Destroy(c.lineRenderer.gameObject);
                if (c.mailPacketRoot  != null) Destroy(c.mailPacketRoot);
                if (c.prefabCableRoot != null && c.prefabCableRoot.transform.parent == null)
                    Destroy(c.prefabCableRoot);
                connections.RemoveAt(i);
                Debug.Log($"[CableManager] Removed cable between {device1.name} and {device2.name}");
            }
        }
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    private static Transform FindByName(Transform root, string targetName)
    {
        if (root == null) return null;
        if (root.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase)) return root;
        foreach (Transform child in root)
        {
            Transform found = FindByName(child, targetName);
            if (found != null) return found;
        }
        return null;
    }
}
