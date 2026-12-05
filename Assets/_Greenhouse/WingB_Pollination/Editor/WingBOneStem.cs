// Wing B - replace the stacked stem pieces of the big flower with ONE smooth, gently curved stem (Editor only).
// Select the stem pieces (Ctrl+click each "Flower Stem" object), OR select the flower's top object
// (then every child named "Flower Stem..." is used). Then: Tools > Wing B > Join Stem Pieces Into One.
// The old pieces are only switched off (not deleted). Ctrl+Z undoes it.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class WingBOneStem
{
    const string Root = "Assets/_Greenhouse/WingB_Pollination/";

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static bool IsGreen(Transform t)
    {
        var m = t.GetComponent<Renderer>().sharedMaterial;
        if (m == null) return false;
        if (m.name.StartsWith("MR_Stem")) return true;
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
        Color.RGBToHSV(c, out float h, out float sat, out float val);
        return sat > 0.2f && h * 360f >= 75f && h * 360f < 170f;
    }

    [MenuItem("Tools/Wing B/Join Stem Pieces Into One")]
    static void Join()
    {
        var pieces = new List<Transform>();
        foreach (var t in Selection.transforms)
        {
            if (t.name.ToLower().Replace("_", " ").StartsWith("flower stem") && t.GetComponent<Renderer>() != null) pieces.Add(t);
            else foreach (var c in t.GetComponentsInChildren<Transform>())
                if (c.name.ToLower().Replace("_", " ").StartsWith("flower stem") && c.GetComponent<Renderer>() != null && c.gameObject.activeInHierarchy) pieces.Add(c);
        }
        pieces = pieces.Distinct().Where(IsGreen).ToList();   // only the green stem, never the pink filaments
        if (pieces.Count == 0)
        {
            EditorUtility.DisplayDialog("Wing B", "Select the stem pieces (or the flower's top object) first.\nThis looks for objects named \"Flower Stem...\".", "OK");
            return;
        }

        // Path through the middle of each piece, bottom to top.
        var bs = pieces.Select(p => p.GetComponent<Renderer>().bounds).OrderBy(b => b.center.y).ToList();
        var pts = new List<Vector3>();
        pts.Add(new Vector3(bs[0].center.x, bs[0].min.y, bs[0].center.z));
        foreach (var b in bs) pts.Add(b.center);
        var top = bs[bs.Count - 1];
        pts.Add(new Vector3(top.center.x, top.max.y, top.center.z));
        // radius: average of the pieces' thinner side
        float radius = bs.Average(b => Mathf.Min(b.extents.x, b.extents.z));
        radius = Mathf.Clamp(radius, 0.01f, 0.2f);

        // Smooth curve
        var path = new List<Vector3>();
        int perSeg = 10;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Count - 1)];
            for (int k = 0; k < perSeg; k++) path.Add(CatmullRom(p0, p1, p2, p3, k / (float)perSeg));
        }
        path.Add(pts[pts.Count - 1]);

        var parent = pieces[0].parent;
        var go = new GameObject("Flower_Stem", typeof(MeshFilter), typeof(MeshRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Join stem");
        go.transform.SetParent(parent, false);
        go.transform.position = path[0];
        go.transform.rotation = Quaternion.identity;

        // Tube mesh (local to the new object); slightly thicker at the bottom like a real stem
        int sides = 16;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float len = 0; Vector3 prevN = Vector3.forward;
        var inv = go.transform.worldToLocalMatrix;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 dir = (i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
            Vector3 n = Vector3.Cross(dir, Vector3.Cross(prevN, dir)).normalized;   // keeps the rings from twisting
            if (n.sqrMagnitude < 0.01f) n = Vector3.Cross(dir, Vector3.right).normalized;
            prevN = n; Vector3 bn = Vector3.Cross(dir, n);
            if (i > 0) len += Vector3.Distance(path[i], path[i - 1]);
            float r = radius * Mathf.Lerp(1.15f, 0.9f, i / (float)(path.Count - 1));
            for (int s = 0; s <= sides; s++)
            {
                float a = 2 * Mathf.PI * s / sides;
                Vector3 w = path[i] + (n * Mathf.Cos(a) + bn * Mathf.Sin(a)) * r;
                v.Add(inv.MultiplyPoint3x4(w));
                uv.Add(new Vector2(s / (float)sides, len / 0.4f));
            }
        }
        for (int i = 0; i < path.Count - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * (sides + 1) + s, b = a + sides + 1;
                tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        var mesh = new Mesh { name = "Flower_Stem" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        // If the faces point inward the stem would look see-through; check one and flip if needed.
        if (Vector3.Dot(mesh.normals[0], v[0] - inv.MultiplyPoint3x4(path[0])) < 0)
        {
            for (int i = 0; i < tri.Count; i += 3) { int t = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = t; }
            mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents();
        }
        if (!AssetDatabase.IsValidFolder(Root + "Models/Generated")) AssetDatabase.CreateFolder(Root + "Models", "Generated");
        AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(Root + "Models/Generated/Flower_Stem.asset"));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = pieces[0].GetComponent<Renderer>().sharedMaterial;

        foreach (var p in pieces) { Undo.RecordObject(p.gameObject, "Join stem"); p.gameObject.SetActive(false); }
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = go;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        EditorUtility.DisplayDialog("Wing B", "Joined " + pieces.Count + " stem pieces into one smooth stem (Flower_Stem).\nThe old pieces are switched off, not deleted.\nCtrl+Z undoes it.", "OK");
    }
}
