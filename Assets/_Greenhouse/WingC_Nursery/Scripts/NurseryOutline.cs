using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Draws a glowing outline around the things the player can use right now (NurserySteps says which).
// Nothing is added to the things themselves: the outline is drawn on top, every frame, and it follows whatever moves.
// ini garis menyala di benda yang harus dipake
public class NurseryOutline : MonoBehaviour
{
    public NurserySteps steps;
    public NurseryHud hud;
    public Material[] looks;                 // the mask first, then the line, then the soft glow
    public Material signMask;                // the block of a sign lies behind its picture, so its mask has to go through that

    static readonly Dictionary<Mesh, Mesh> smooth = new Dictionary<Mesh, Mesh>();
    static Mesh box;
    public int Drawn { get; private set; }

    // buat gambar garisnya tiap frame, datanya dari NurserySteps
    void LateUpdate()
    {
        Drawn = 0;
        if (!hud.Here) return;
        foreach (var r in steps.Targets)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
            var mesh = f.sharedMesh.isReadable && !r.isPartOfStaticBatch ? Smooth(f.sharedMesh) : null;
            var at = mesh ? r.localToWorldMatrix : r.localToWorldMatrix * Matrix4x4.TRS(r.localBounds.center, Quaternion.identity, r.localBounds.size);
            if (!mesh) mesh = Box();
            bool sign = r.name == "Edge";
            foreach (var m in looks) Graphics.RenderMesh(new RenderParams(sign && m == looks[0] ? signMask : m) { worldBounds = r.bounds, layer = r.gameObject.layer }, mesh, 0, at);
            Drawn++;
        }
    }

    // The low-poly models have hard edges. For the outline all corners at one place share one direction, or the line would break open there.
    // buat ngalusin sudut model, biar garisnya ga putus
    static Mesh Smooth(Mesh from)
    {
        if (smooth.TryGetValue(from, out var done) && done) return done;
        var v = from.vertices; var n = from.normals; var index = new int[v.Length];
        var spot = new Dictionary<Vector3Int, int>(); var points = new List<Vector3>(); var sum = new List<Vector3>(); var used = new List<HashSet<Vector3Int>>();
        for (int i = 0; i < v.Length; i++)
        {
            var key = Vector3Int.RoundToInt(v[i] * 5000f);
            if (!spot.TryGetValue(key, out int k)) { k = points.Count; spot[key] = k; points.Add(v[i]); sum.Add(Vector3.zero); used.Add(new HashSet<Vector3Int>()); }
            index[i] = k;
            if (n.Length == v.Length && used[k].Add(Vector3Int.RoundToInt(n[i] * 20f))) sum[k] += n[i];
        }
        for (int i = 0; i < sum.Count; i++) sum[i] = sum[i].sqrMagnitude > 0.0001f ? sum[i].normalized : (points[i] - from.bounds.center).normalized;
        var t = from.triangles; for (int i = 0; i < t.Length; i++) t[i] = index[t[i]];
        var m = new Mesh { name = from.name + " Outline", hideFlags = HideFlags.DontSave }; if (points.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(points); m.SetNormals(sum); m.SetTriangles(t, 0); m.RecalculateBounds();
        return smooth[from] = m;
    }
    // kalo modelnya ga bisa dibaca, garisnya pake kotak
    static Mesh Box()
    {
        if (box) return box;
        var v = new Vector3[8]; for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
        box = new Mesh { name = "Box Outline", hideFlags = HideFlags.DontSave, vertices = v, normals = System.Array.ConvertAll(v, p => p.normalized), triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 } };
        return box;
    }
    // buat bersihin mesh garisnya
    void OnDestroy() { foreach (var m in smooth.Values) if (m) Destroy(m); smooth.Clear(); }

    // Everything of a thing that can be seen, without its texts and flat pictures. A sign is its block: the picture on it is a rectangle with see-through corners.
    // buat ngambil bagian benda yang mau digarisin
    public static void Parts(Transform t, List<Renderer> list)
    {
        if (t) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) if (!r.GetComponent<TMP_Text>() && !IsFlat(r)) list.Add(r);
    }
    // benda tipis kayak gambar ga usah digarisin
    static bool IsFlat(Renderer r)
    {
        var s = r.localBounds.size; return Mathf.Min(s.x, s.y, s.z) < 0.002f;
    }
}
