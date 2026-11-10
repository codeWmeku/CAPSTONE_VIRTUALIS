using UnityEngine;

/// <summary>
/// Attach to any scene GameObject. In Play mode, press SPACE or tap the screen.
/// It spawns ethernetcable_v2 and logs EVERY transform, mesh bounds, and renderer
/// so we know exactly what Unity sees at runtime.
/// Check the Console for "[CableDebug]" lines.
/// Delete this file once the cable is working.
/// </summary>
public class CableDebugger : MonoBehaviour
{
    [Tooltip("Assign the ethernetcable_v2 prefab here")]
    [SerializeField] private GameObject prefab;

    private bool _done;

    private void Update()
    {
        if (_done) return;
        bool fire = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame) fire = true;
        if (UnityEngine.InputSystem.Touchscreen.current != null &&
            UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame) fire = true;
#endif
        if (!fire) return;
        _done = true;
        Run();
    }

    private void Run()
    {
        if (prefab == null) { Debug.LogError("[CableDebug] prefab not assigned!"); return; }

        GameObject go = Instantiate(prefab);
        go.name = "__CableDebug_Instance";

        Debug.Log("[CableDebug] ========== START ==========");
        Debug.Log(string.Format("[CableDebug] Root: pos={0}  euler={1}  scale={2}  active={3}",
            go.transform.position, go.transform.eulerAngles, go.transform.localScale, go.activeSelf));

        Dump(go.transform, 0);

        // Composite world bounds
        Bounds total = new Bounds(Vector3.zero, Vector3.zero);
        bool any = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { total = r.bounds; any = true; }
            else total.Encapsulate(r.bounds);
        }
        if (any)
            Debug.Log(string.Format("[CableDebug] TOTAL world bounds: center={0}  size={1}", total.center, total.size));
        else
            Debug.LogWarning("[CableDebug] NO renderers found at all!");

        Debug.Log("[CableDebug] ========== END ==========");
    }

    private static void Dump(Transform t, int depth)
    {
        string pad = new string('-', depth * 2);
        string line = string.Format("[CableDebug]{0} [{1}]  lPos={2}  lEuler={3}  lScale={4}  active={5}",
            pad, t.name, t.localPosition, t.localEulerAngles, t.localScale, t.gameObject.activeSelf);

        Renderer rend = t.GetComponent<Renderer>();
        if (rend != null)
            line += string.Format("  >> {0} enabled={1} worldBounds.size={2}", rend.GetType().Name, rend.enabled, rend.bounds.size);

        MeshFilter mf = t.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
            line += string.Format("  mesh={0} localBounds={1}", mf.sharedMesh.name, mf.sharedMesh.bounds.size);

        Debug.Log(line);
        foreach (Transform child in t) Dump(child, depth + 1);
    }
}
