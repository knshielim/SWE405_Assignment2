// Wing B - put a realistic leaf texture on plants (Editor only).
// Select one or more plants (or a whole group like HubGarden_Root), then:
// Tools > Wing B > Apply Realistic Leaf Texture (selected plants). Ctrl+Z undoes it.
// Only GREEN materials are changed (pots, stems and flowers keep theirs).
// Cartoon models often have no proper texture layout (UVs), so for those a copy of the mesh
// gets a new layout first, otherwise the leaves would just show one flat colour.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class WingBLeafTexture
{
    const string Root = "Assets/_Greenhouse/WingB_Pollination/";
    const string Tex = Root + "Textures/Flower/";

    static Material LeafMat()
    {
        string path = Root + "Materials/M_LeafRealistic.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var nrm = Tex + "LeafRealistic_Normal.png";
        var imp = AssetImporter.GetAtPath(nrm) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_LeafRealistic" };
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "LeafRealistic.png"));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nrm)); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_BumpScale", 0.7f);
        m.SetFloat("_Smoothness", 0.4f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Cull", 0f);   // leaves visible from both sides
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static bool IsLeaf(Material m)
    {
        if (m == null || m.name.StartsWith("M_LeafRealistic")) return false;
        if (m.IsKeywordEnabled("_ALPHATEST_ON") || m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) return false;   // cut-out leaves already have a real texture
        string n = m.name.ToLower();
        if (n.Contains("leaf") || n.Contains("leaves") || n.Contains("foliage")) return true;
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.gray);
        Color.RGBToHSV(c, out float h, out float s, out float v);
        h *= 360f;
        return s > 0.15f && h >= 60f && h <= 190f;   // green to teal
    }

    // New texture layout: each point takes the two axes its surface faces (simple box projection).
    static Mesh WithUVs(Mesh src, Dictionary<Mesh, Mesh> cache)
    {
        if (cache.TryGetValue(src, out var done)) return done;
        var uv = src.uv;
        Vector2 mn = Vector2.positiveInfinity, mx = Vector2.negativeInfinity;
        foreach (var u in uv) { mn = Vector2.Min(mn, u); mx = Vector2.Max(mx, u); }
        if (uv.Length > 0 && (mx.x - mn.x > 0.25f || mx.y - mn.y > 0.25f)) { cache[src] = src; return src; }   // already has a real layout

        var m = Object.Instantiate(src); m.name = src.name + "_LeafUV";
        var v = m.vertices; var nrm = m.normals; var b = m.bounds;
        float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * 0.5f;
        if (size < 1e-5f) size = 1f;
        var nu = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 n = nrm.Length == v.Length ? nrm[i] : Vector3.up, a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            Vector3 p = v[i] / size;
            nu[i] = a.y >= a.x && a.y >= a.z ? new Vector2(p.x, p.z) : (a.x >= a.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
        }
        m.uv = nu; m.RecalculateTangents();
        if (!AssetDatabase.IsValidFolder(Root + "Models/Generated")) AssetDatabase.CreateFolder(Root + "Models", "Generated");
        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(Root + "Models/Generated/" + m.name + ".asset"));
        cache[src] = m;
        return m;
    }

    // ---- Plants that use ONE colour-chart texture for everything (like the Gogo pack) ----
    static readonly Dictionary<string, Texture2D> readable = new Dictionary<string, Texture2D>();
    static Texture2D ReadableCopy(Texture tex)
    {
        string path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        if (readable.TryGetValue(path, out var t)) return t;
        t = new Texture2D(2, 2);
        if (!t.LoadImage(File.ReadAllBytes(path))) t = null;
        readable[path] = t;
        return t;
    }

    static bool GreenPixel(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        h *= 360f;
        return s > 0.15f && v > 0.08f && h >= 60f && h <= 190f;
    }

    // Splits the green triangles into their own part with the leaf material and a new texture layout.
    static bool SplitLeaves(MeshRenderer r, MeshFilter mf, Material leaf, Dictionary<Mesh, Mesh> cache)
    {
        var src = mf.sharedMesh; var mats = r.sharedMaterials;
        if (src == null) return false;
        if (cache.TryGetValue(src, out var done))
        {
            if (done == null) return false;
            var nm2 = new List<Material>(mats); while (nm2.Count < src.subMeshCount) nm2.Add(mats[mats.Length - 1]); nm2.Add(leaf);
            Undo.RecordObject(mf, "Realistic leaves"); Undo.RecordObject(r, "Realistic leaves");
            mf.sharedMesh = done; r.sharedMaterials = nm2.ToArray(); return true;
        }
        var v = src.vertices; var n = src.normals; var uv = src.uv;
        if (uv.Length != v.Length) { cache[src] = null; return false; }
        var vs = new List<Vector3>(v); var ns = new List<Vector3>(n.Length == v.Length ? n : new Vector3[v.Length]); var uvs = new List<Vector2>(uv);
        var subs = new List<List<int>>(); var leafTris = new List<int>();
        var b = src.bounds; float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * 0.5f; if (size < 1e-5f) size = 1f;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var keep = new List<int>(); var tri = src.GetTriangles(s);
            var mat = mats[Mathf.Min(s, mats.Length - 1)];
            Texture2D tex = null; Vector2 sc = Vector2.one, of = Vector2.zero;
            if (mat != null && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) { tex = ReadableCopy(mat.GetTexture("_BaseMap")); sc = mat.GetTextureScale("_BaseMap"); of = mat.GetTextureOffset("_BaseMap"); }
            else if (mat != null && mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null) { tex = ReadableCopy(mat.GetTexture("_MainTex")); sc = mat.mainTextureScale; of = mat.mainTextureOffset; }
            for (int i = 0; i < tri.Length; i += 3)
            {
                bool green = false;
                if (tex != null)
                {
                    Vector2 u = (uv[tri[i]] + uv[tri[i + 1]] + uv[tri[i + 2]]) / 3f;
                    u = Vector2.Scale(u, sc) + of;
                    green = GreenPixel(tex.GetPixelBilinear(u.x, u.y));
                }
                if (!green) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); continue; }
                for (int k = 0; k < 3; k++)   // own copy of the corner, with the new layout
                {
                    int o = tri[i + k]; Vector3 nn = ns[o], a = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z)), pp = v[o] / size;
                    vs.Add(v[o]); ns.Add(nn);
                    uvs.Add(a.y >= a.x && a.y >= a.z ? new Vector2(pp.x, pp.z) : (a.x >= a.z ? new Vector2(pp.z, pp.y) : new Vector2(pp.x, pp.y)));
                    leafTris.Add(vs.Count - 1);
                }
            }
            subs.Add(keep);
        }
        if (leafTris.Count == 0) { cache[src] = null; return false; }
        var m = new Mesh { name = src.name + "_Leaves" };
        if (vs.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uvs);
        m.subMeshCount = subs.Count + 1;
        for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s);
        m.SetTriangles(leafTris, subs.Count);
        m.RecalculateBounds(); m.RecalculateTangents();
        if (!AssetDatabase.IsValidFolder(Root + "Models/Generated")) AssetDatabase.CreateFolder(Root + "Models", "Generated");
        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(Root + "Models/Generated/" + m.name + ".asset"));
        cache[src] = m;
        var nm = new List<Material>(mats); while (nm.Count < src.subMeshCount) nm.Add(mats[mats.Length - 1]); nm.Add(leaf);
        Undo.RecordObject(mf, "Realistic leaves"); Undo.RecordObject(r, "Realistic leaves");
        mf.sharedMesh = m; r.sharedMaterials = nm.ToArray();
        return true;
    }

    [MenuItem("Tools/Wing B/Apply Realistic Leaf Texture (selected plants)")]
    static void Apply()
    {
        if (Selection.transforms.Length == 0) { EditorUtility.DisplayDialog("Wing B", "Select the plants first (or a group like HubGarden_Root).", "OK"); return; }
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "LeafRealistic.png") == null) { EditorUtility.DisplayDialog("Wing B", "Missing " + Tex + "LeafRealistic.png", "OK"); return; }
        var leaf = LeafMat();
        var cache = new Dictionary<Mesh, Mesh>();
        var splitCache = new Dictionary<Mesh, Mesh>();
        readable.Clear();
        var seen = new HashSet<Renderer>();
        int changed = 0, uvFixed = 0;
        Undo.SetCurrentGroupName("Realistic leaves"); int g = Undo.GetCurrentGroup();
        foreach (var sel in Selection.transforms)
            foreach (var r in sel.GetComponentsInChildren<MeshRenderer>())
            {
                if (!seen.Add(r)) continue;
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++) if (IsLeaf(mats[i])) { mats[i] = leaf; any = true; }
                if (!any)
                {
                    // one texture for the whole plant: split out the green parts
                    var mf2 = r.GetComponent<MeshFilter>();
                    bool already = false; foreach (var mm in mats) if (mm == leaf) already = true;
                    if (!already && mf2 != null && SplitLeaves(r, mf2, leaf, splitCache)) { changed++; uvFixed++; }
                    continue;
                }
                Undo.RecordObject(r, "Realistic leaves"); r.sharedMaterials = mats; changed++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var nm = WithUVs(mf.sharedMesh, cache);
                    if (nm != mf.sharedMesh) { Undo.RecordObject(mf, "Realistic leaves"); mf.sharedMesh = nm; uvFixed++; }
                }
            }
        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(Selection.transforms[0].gameObject.scene);
        EditorUtility.DisplayDialog("Wing B", "Leaf texture put on " + changed + " plant parts (" + uvFixed + " needed a new texture layout).\n\n" +
            "To change the look for ALL of them at once, edit M_LeafRealistic in WingB_Pollination/Materials:\n- Tiling 2-4 = smaller veins\n- Base colour = tint (e.g. darker green)\n\nCtrl+Z undoes it.", "OK");
    }

    // After the leaf texture: turn the rest of each Gogo plant (the coloured pot) into Wing B clay.
    [MenuItem("Tools/Wing B/Make Plant Pots Clay (selected plants)")]
    static void ClayPots()
    {
        var clay = AssetDatabase.LoadAssetAtPath<Material>(Root + "Textures/Clay/New Material.mat");
        var leaf = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/M_LeafRealistic.mat");
        if (clay == null || leaf == null) { EditorUtility.DisplayDialog("Wing B", "Run 'Apply Realistic Leaf Texture' first (and check Textures/Clay/New Material.mat exists).", "OK"); return; }
        var fixedMeshes = new HashSet<Mesh>(); var seen = new HashSet<Renderer>();
        int n = 0;
        Undo.SetCurrentGroupName("Clay pots"); int g = Undo.GetCurrentGroup();
        foreach (var sel in Selection.transforms)
            foreach (var r in sel.GetComponentsInChildren<MeshRenderer>())
            {
                if (!seen.Add(r)) continue;
                var mf = r.GetComponent<MeshFilter>(); var mats = r.sharedMaterials;
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.EndsWith("_Leaves")) continue;
                if (mats.Length < 2 || mats[mats.Length - 1] != leaf) continue;
                var m = mf.sharedMesh;
                if (fixedMeshes.Add(m))
                {
                    // new texture layout for the pot part (the leaf part already has its own)
                    var v = m.vertices; var nr = m.normals; var uv = m.uv; var b = m.bounds;
                    float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * 0.5f; if (size < 1e-5f) size = 1f;
                    var used = new HashSet<int>();
                    for (int s = 0; s < m.subMeshCount - 1; s++) foreach (var i in m.GetTriangles(s)) used.Add(i);
                    foreach (var i in used)
                    {
                        Vector3 nn = nr[i], a = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z)), p = v[i] / size;
                        uv[i] = a.y >= a.x && a.y >= a.z ? new Vector2(p.x, p.z) : (a.x >= a.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                    }
                    Undo.RecordObject(m, "Clay pots");
                    m.uv = uv; m.RecalculateTangents(); EditorUtility.SetDirty(m);
                }
                for (int i = 0; i < mats.Length - 1; i++) mats[i] = clay;
                Undo.RecordObject(r, "Clay pots"); r.sharedMaterials = mats; n++;
            }
        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        if (Selection.transforms.Length > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(Selection.transforms[0].gameObject.scene);
        EditorUtility.DisplayDialog("Wing B", "Made " + n + " plant pots clay (same clay as the Wing B pots). Ctrl+Z undoes it.", "OK");
    }
}
