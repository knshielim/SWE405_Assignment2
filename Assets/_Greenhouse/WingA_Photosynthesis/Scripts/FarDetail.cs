using System.Collections.Generic;
using UnityEngine;

// Skips drawing small objects in the hub and the other wings while they are too far away to be noticed.
// The bigger an object is, the further away it stays visible. A few objects are checked every frame,
// so the check itself costs almost nothing.
public class FarDetail : MonoBehaviour
{
    public string[] roots = { "WingB", "WingB_Root", "WingC", "WingC_Props", "Hub" };
    [Tooltip("An object is drawn up to its own size times this number (0.5 m x 30 = 15 m).")]
    public float sizeTimes = 30f;
    [Tooltip("The same for very detailed models (more than 20,000 triangles).")]
    public float detailedSizeTimes = 20f;
    public float alwaysWithin = 9f;
    public int checksPerFrame = 400;

    readonly List<Renderer> list = new List<Renderer>();
    readonly List<float> reach = new List<float>();
    int next;

    void Start()
    {
        foreach (var name in roots)
        {
            var root = GameObject.Find(name);
            if (!root) continue;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponentInParent<RoomVisibility>(true)) continue;
                var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (!mesh) continue;
                long corners = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) corners += mesh.GetIndexCount(i);
                list.Add(r);
                reach.Add(corners > 60000 ? detailedSizeTimes : sizeTimes);
            }
        }
    }

    void Update()
    {
        if (list.Count == 0 || !Camera.main) return;
        Vector3 eye = Camera.main.transform.position;
        for (int n = Mathf.Min(checksPerFrame, list.Count); n > 0; n--)
        {
            next = (next + 1) % list.Count;
            var r = list[next];
            if (!r) continue;
            var b = r.bounds;
            float far = Mathf.Max(alwaysWithin, b.size.magnitude * reach[next]);
            bool hide = b.SqrDistance(eye) > far * far;
            if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
        }
    }

    void OnDisable() { foreach (var r in list) if (r) r.forceRenderingOff = false; }
}
