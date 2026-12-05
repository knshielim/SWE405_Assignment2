// Wing B - "The Importance of Bees" hexagon sign on two wooden posts (Editor only).
// In the Scene view, centre the view on the floor spot where you want it (press F on the floor
// or click the spot and scroll), then: Tools > Wing B > Bee Sign (Importance of Bees).
// The sign is placed at the middle of the Scene view and faces your Scene camera. Ctrl+Z undoes it.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class WingBBeeSign
{
    const string Root = "Assets/_Greenhouse/WingB_Pollination/";
    const string Tex = Root + "Textures/Bee/BeeSign.png";
    const string FontPath = "Assets/_Greenhouse/_Shared/UI/Fonts/Nunito-Bold SDF.asset";   // only read, never changed
    const float PX = 1.5f / 2000f;   // metres per pixel of the 2000 px wide sign picture

    // ---------- Unity text (TextMeshPro, Nunito Bold) ----------
    static TextMeshPro Txt(Transform parent, string name, string text, float px, float py, float w, float h, Color col, Material mat, TMP_FontAsset font, float maxSize)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshPro>();
        t.rectTransform.sizeDelta = new Vector2(w * PX, h * PX);
        go.transform.localPosition = new Vector3((px - 1000f) * PX, (866f - py) * PX, 0);
        t.font = font; if (mat != null) t.fontSharedMaterial = mat;
        t.text = text; t.color = col;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMin = 0.01f; t.fontSizeMax = maxSize;
        t.ForceMeshUpdate();
        return t;
    }

    static void AddText(Transform board, float T)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) { EditorUtility.DisplayDialog("Wing B", "Could not find " + FontPath, "OK"); return; }

        // Copy of the font material with a dark brown outline, saved in Wing B (the shared font is not touched).
        string mp = Root + "Materials/M_BeeSign_NunitoOutline.mat";
        var outline = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (outline == null)
        {
            outline = new Material(font.material) { name = "M_BeeSign_NunitoOutline" };
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetFloat("_OutlineWidth", 0.18f);
            outline.SetColor("_OutlineColor", new Color(0.29f, 0.16f, 0.06f));
            AssetDatabase.CreateAsset(outline, mp);
        }

        var old = board.Find("BeeSign_Text");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var holder = new GameObject("BeeSign_Text");
        Undo.RegisterCreatedObjectUndo(holder, "Bee sign text");
        holder.transform.SetParent(board, false);
        holder.transform.localPosition = new Vector3(0, 0, T * 0.5f + 0.003f);
        holder.transform.localRotation = Quaternion.Euler(0, 180, 0);   // text reads from the picture side
        var h = holder.transform;

        Color cream = new Color(1f, 0.957f, 0.878f), green = new Color(0.18f, 0.36f, 0.16f);
        Txt(h, "Text_Title", "THE IMPORTANCE\nOF BEES", 1000, 275, 1300, 250, cream, outline, font, 3f);
        Txt(h, "Text_HoneyBees", "HONEY\nBEES", 1000, 872, 330, 150, green, null, font, 1f);

        string[] heads = { "POLLINATION", "BEES AND\nOUR FOOD", "HOW YOU\nCAN HELP", "DID YOU\nKNOW?" };
        string[] bodies = {
            "While drinking nectar,\nbees carry pollen from\nflower to flower. This\nlets plants make\nfruits and seeds.",
            "Over 75% of the world's\nmain food crops need\nanimals like bees to\npollinate them.",
            "Plant bee-friendly flowers\nAvoid pesticides\nLeave some wild plants\nBuy from local beekeepers",
            "A honey bee can visit\n50 to 100 flowers\nin one trip out of\nthe hive." };
        Vector2[] centres = { new Vector2(505, 650), new Vector2(505, 1100), new Vector2(1495, 650), new Vector2(1495, 1100) };
        var panels = new List<TextMeshPro>();
        for (int i = 0; i < 4; i++)
            panels.Add(Txt(h, "Text_Panel_" + (i + 1), "<size=125%>" + heads[i] + "</size>\n<size=40%> </size>\n" + bodies[i],
                centres[i].x, centres[i].y, 360, 370, cream, outline, font, 1f));
        // same text size on all four panels
        float size = float.MaxValue;
        foreach (var t in panels) size = Mathf.Min(size, t.fontSize);
        foreach (var t in panels) { t.enableAutoSizing = false; t.fontSize = size; }

        Txt(h, "Text_HiveFamily", "THE HIVE FAMILY", 1000, 1098, 470, 60, cream, outline, font, 1f);
        var w = Txt(h, "Text_Worker", "<size=135%>WORKER</size>\nFemale. Collects\nnectar and pollen.", 690, 1505, 290, 115, cream, outline, font, 1f);
        var q = Txt(h, "Text_Queen", "<size=135%>QUEEN</size>\nLives inside. Lays up\nto 2,000 eggs a day.", 1000, 1505, 290, 115, cream, outline, font, 1f);
        var d = Txt(h, "Text_Drone", "<size=135%>DRONE</size>\nMale. Mates with\na queen.", 1310, 1505, 290, 115, cream, outline, font, 1f);
        float fs = Mathf.Min(w.fontSize, Mathf.Min(q.fontSize, d.fontSize));
        foreach (var t in new[] { w, q, d }) { t.enableAutoSizing = false; t.fontSize = fs; }
        Txt(h, "Text_Footer", "Flower & Pollination Wing  |  Botanical Learning Greenhouse", 1000, 1645, 1000, 38, cream, null, font, 1f);
    }

    [MenuItem("Tools/Wing B/Bee Sign: Add Unity Text (select the sign)")]
    static void AddTextMenu()
    {
        var sel = Selection.activeTransform;
        Transform board = null;
        if (sel != null)
        {
            if (sel.name.StartsWith("BeeSign_Board")) board = sel;
            else foreach (var t in sel.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("BeeSign_Board")) { board = t; break; }
            if (board == null && sel.parent != null) board = sel.parent.Find("BeeSign_Board");
        }
        if (board == null) { EditorUtility.DisplayDialog("Wing B", "Select the bee sign (BeeSign_ImportanceOfBees) first.", "OK"); return; }
        Undo.SetCurrentGroupName("Bee sign text"); int g = Undo.GetCurrentGroup();
        AddText(board, 0.06f);
        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
        EditorUtility.DisplayDialog("Wing B", "Nunito text added to the sign (in BeeSign_Text). You can edit any line in the TextMeshPro box in the Inspector.", "OK");
    }

    static Material Mat(string name, Color col, float smooth, string tex = null, string nrm = null)
    {
        string path = Root + "Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (tex != null)
        {
            var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
            if (tx != null) m.SetTexture("_BaseMap", tx);
        }
        if (nrm != null)
        {
            var imp = AssetImporter.GetAtPath(nrm) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(nrm);
            if (nt != null) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); }
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Flat-top hexagon board. Front (+Z) shows the picture (submesh 0); back and edges are wood (submesh 1).
    static Mesh HexBoard(float R, float T)
    {
        float hz = T * 0.5f, hh = R * Mathf.Sqrt(3f) * 0.5f;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var front = new List<int>(); var wood = new List<int>();
        var p = new Vector3[6];
        for (int i = 0; i < 6; i++) { float a = Mathf.Deg2Rad * 60f * i; p[i] = new Vector3(R * Mathf.Cos(a), R * Mathf.Sin(a), 0); }

        // front face, picture: the viewer's right is -X, so u runs from +X to -X
        int c = v.Count; v.Add(new Vector3(0, 0, hz)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < 6; i++) { v.Add(p[i] + Vector3.forward * hz); uv.Add(new Vector2(0.5f - p[i].x / (2 * R), 0.5f + p[i].y / (2 * hh))); }
        for (int i = 0; i < 6; i++) front.AddRange(new[] { c, c + 1 + i, c + 1 + (i + 1) % 6 });

        // back face
        c = v.Count; v.Add(new Vector3(0, 0, -hz)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < 6; i++) { v.Add(p[i] - Vector3.forward * hz); uv.Add(new Vector2(0.5f + p[i].x / (2 * R), 0.5f + p[i].y / (2 * R))); }
        for (int i = 0; i < 6; i++) wood.AddRange(new[] { c, c + 1 + (i + 1) % 6, c + 1 + i });

        // edges
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = p[i], b = p[(i + 1) % 6]; int s = v.Count;
            v.Add(a + Vector3.forward * hz); v.Add(a - Vector3.forward * hz); v.Add(b + Vector3.forward * hz); v.Add(b - Vector3.forward * hz);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 0.1f)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 0.1f));
            wood.AddRange(new[] { s, s + 1, s + 2, s + 2, s + 1, s + 3 });
        }
        var m = new Mesh { name = "BeeSign_Board", subMeshCount = 2 };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(front, 0); m.SetTriangles(wood, 1);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
        if (!AssetDatabase.IsValidFolder(Root + "Models/Generated")) AssetDatabase.CreateFolder(Root + "Models", "Generated");
        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(Root + "Models/Generated/BeeSign_Board.asset"));
        return m;
    }

    [MenuItem("Tools/Wing B/Bee Sign (Importance of Bees)")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(Tex) == null)
        {
            EditorUtility.DisplayDialog("Wing B", "Missing " + Tex, "OK");
            return;
        }
        // Make the picture sharp: allow the full 2000 px.
        var imp = AssetImporter.GetAtPath(Tex) as TextureImporter;
        if (imp != null && (imp.maxTextureSize < 2048 || imp.mipmapEnabled == false))
        { imp.maxTextureSize = 2048; imp.mipmapEnabled = true; imp.SaveAndReimport(); }

        var sv = SceneView.lastActiveSceneView;
        Vector3 pos = sv != null ? sv.pivot : Vector3.zero;
        if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out var hit, 20f)) pos = hit.point; else pos.y = 0f;
        Vector3 toCam = sv != null ? sv.camera.transform.position - pos : Vector3.back;
        toCam.y = 0; if (toCam.sqrMagnitude < 0.001f) toCam = Vector3.back; toCam.Normalize();

        var face = Mat("M_BeeSign", Color.white, 0.2f, Tex);
        var wood = Mat("M_BeeSignWood", new Color(0.62f, 0.42f, 0.25f), 0.2f,
            Root + "Textures/Bench Wood/Wood096_1K-JPG_Color.jpg", Root + "Textures/Bench Wood/Wood096_1K-JPG_NormalGL.jpg");

        Undo.SetCurrentGroupName("Bee sign"); int g = Undo.GetCurrentGroup();
        var root = new GameObject("BeeSign_ImportanceOfBees");
        Undo.RegisterCreatedObjectUndo(root, "Create bee sign");
        var wingRoot = GameObject.Find("WingB_Root");
        if (wingRoot != null) root.transform.SetParent(wingRoot.transform, true);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.LookRotation(toCam);   // +Z (the picture) faces you

        // Sign: 1.5 m wide, 1.3 m tall, bottom edge 0.65 m above the floor.
        float R = 0.75f, T = 0.06f, centreY = 0.65f + R * Mathf.Sqrt(3f) * 0.5f;
        var board = new GameObject("BeeSign_Board", typeof(MeshFilter), typeof(MeshRenderer));
        board.transform.SetParent(root.transform, false);
        board.transform.localPosition = new Vector3(0, centreY, 0);
        board.GetComponent<MeshFilter>().sharedMesh = HexBoard(R, T);
        board.GetComponent<MeshRenderer>().sharedMaterials = new[] { face, wood };
        AddText(board.transform, T);

        // Two posts behind the board.
        for (int side = -1; side <= 1; side += 2)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(post.GetComponent<Collider>());
            post.name = side < 0 ? "BeeSign_Post_L" : "BeeSign_Post_R";
            post.transform.SetParent(root.transform, false);
            float h = centreY + 0.35f;
            post.transform.localPosition = new Vector3(side * 0.42f, h * 0.5f, -T * 0.5f - 0.04f);
            post.transform.localScale = new Vector3(0.08f, h, 0.08f);
            post.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        EditorUtility.DisplayDialog("Wing B",
            "Bee sign built (1.5 m wide, top at about 1.95 m), facing your Scene camera.\n\n" +
            "Move it with W, turn it with E. If you see the wooden back instead, add 180 to its Y rotation.\nCtrl+Z undoes it. Ctrl+S to save.", "OK");
    }

    [MenuItem("Tools/Wing B/Bee Sign: Fix Missing Picture (select the sign)")]
    static void FixPicture()
    {
        var sel = Selection.activeTransform;
        Transform board = null;
        if (sel != null)
        {
            var search = sel.name.StartsWith("BeeSign_ImportanceOfBees") || sel.parent == null ? sel : sel.parent;
            foreach (var t in search.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("BeeSign_Board")) { board = t; break; }
        }
        if (board == null) { EditorUtility.DisplayDialog("Wing B", "Select the bee sign (BeeSign_ImportanceOfBees) first.", "OK"); return; }
        var face = Mat("M_BeeSign", Color.white, 0.2f, Tex);
        var wood = Mat("M_BeeSignWood", new Color(0.62f, 0.42f, 0.25f), 0.2f,
            Root + "Textures/Bench Wood/Wood096_1K-JPG_Color.jpg", Root + "Textures/Bench Wood/Wood096_1K-JPG_NormalGL.jpg");
        var r = board.GetComponent<MeshRenderer>();
        Undo.RecordObject(r, "Fix bee sign");
        r.sharedMaterials = new[] { face, wood };
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
        EditorUtility.DisplayDialog("Wing B", "Sign picture material (M_BeeSign) re-made and put back.", "OK");
    }
}
