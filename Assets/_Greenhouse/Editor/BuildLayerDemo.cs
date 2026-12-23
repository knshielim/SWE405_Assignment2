#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

// Chlorova > Assembly Room > Build Layer Demo   (select an AssemblyRoom_ first)
// Copies each part (the one in PartsArea whose Molecule id matches each slot) into a display between
// the slot table and the back wall. Copies are display-only (no colliders / grabbing).
//   Leaf room   -> a tower: every layer laid flat (widest side across, thinnest side up), all the same
//                  width, stacked top-to-bottom in slot order and spread a little apart, name beside each.
//                  When you finish, the layers close up into one leaf section.
//   Other rooms -> a neat two-row shelf: each part stood upright, same size, name under each.
// In Play everything starts see-through and turns solid when its part goes into the right slot.
public static class BuildLayerDemo
{
    const string MatFolder = "Assets/_Greenhouse/WingA_Photosynthesis/Materials/Assembly";
    const float LeafWidth = 0.9f, LeafGap = 0.06f, MaxHeight = 1.15f;
    const float ShelfItem = 0.28f, ShelfCell = 0.4f;

    [MenuItem("Chlorova/Assembly Room/Build Layer Demo")]
    static void Build()
    {
        var go = Selection.activeGameObject;
        while (go && !go.name.StartsWith("AssemblyRoom_")) go = go.transform.parent ? go.transform.parent.gameObject : null;
        if (!go) { EditorUtility.DisplayDialog("Layer demo", "Select an AssemblyRoom_ object (or anything inside one) first.", "OK"); return; }
        var room = go.transform;
        var checker = room.GetComponent<AssemblyChecker>();
        var area = room.Find("PartsArea");
        if (!checker || !area) { EditorUtility.DisplayDialog("Layer demo", "This room has no AssemblyChecker or PartsArea.", "OK"); return; }

        var old = room.Find("LayerDemo");
        if (old) Undo.DestroyObjectImmediate(old.gameObject);

        var root = new GameObject("LayerDemo").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Layer demo");
        root.SetParent(room, false);
        root.localPosition = new Vector3(0, 0.95f, 1.9f);   // y = top of the plinth
        root.localRotation = Quaternion.identity;

        bool leaf = room.name.Contains("Leaf");
        int n = checker.slots.Length;

        var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plinth.name = "Plinth";
        Object.DestroyImmediate(plinth.GetComponent<Collider>());
        plinth.transform.SetParent(root, false);
        float plinthW = leaf ? 1.2f : Mathf.CeilToInt(n / 2f) * ShelfCell + 0.2f;
        plinth.transform.localPosition = new Vector3(0, -0.475f, 0);
        plinth.transform.localScale = new Vector3(plinthW, 0.95f, 0.6f);
        plinth.GetComponent<Renderer>().sharedMaterial = Mat("Demo_Plinth", new Color(0.93f, 0.92f, 0.86f));

        var spinner = new GameObject("Spinner").transform;   // kept for LayerDemo's optional spin
        spinner.SetParent(root, false);
        var stack = new GameObject("Stack").transform;
        stack.SetParent(spinner, false);

        // 1. Copy, strip and orient every part
        var pieces = new Transform[n];
        for (int i = 0; i < n; i++)
        {
            string id = checker.slots[i].expectedId;
            Transform src = null;
            foreach (Transform c in area)
            {
                var m = c.GetComponentInChildren<Molecule>(true);
                if (m && m.moleculeId == id) { src = c; break; }
            }
            if (!src) { Debug.LogWarning($"[LayerDemo] No part in PartsArea has Molecule id '{id}', so it is missing from the demo."); continue; }

            var copy = Object.Instantiate(src.gameObject, stack).transform;
            copy.name = "Demo_" + id;
            Strip(copy.gameObject);
            copy.localPosition = Vector3.zero;
            copy.localRotation = Quaternion.identity;
            copy.localScale = src.lossyScale;
            Orient(copy, leaf);
            pieces[i] = copy;
        }

        var labels = new TMP_Text[n];
        var assembled = new Vector3[n];

        if (leaf)
        {
            // 2a. Same width, stacked top-down
            var heights = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (!pieces[i]) continue;
                var b = WB(pieces[i]);
                float wide = Mathf.Max(0.0001f, b.size.x);
                pieces[i].localScale *= LeafWidth / wide;
                heights[i] = WB(pieces[i]).size.y;
            }
            float total = 0; int cnt = 0;
            for (int i = 0; i < n; i++) if (pieces[i]) { total += heights[i]; cnt++; }
            float spreadH = total + LeafGap * Mathf.Max(0, cnt - 1);
            float yOpen = spreadH, yShut = total;
            for (int i = 0; i < n; i++)
            {
                if (!pieces[i]) continue;
                PlaceTop(pieces[i], stack, yOpen);
                var openPos = pieces[i].localPosition;
                PlaceTop(pieces[i], stack, yShut);
                assembled[i] = pieces[i].localPosition;
                pieces[i].localPosition = openPos;
                yOpen -= heights[i] + LeafGap;
                yShut -= heights[i];
            }
            float s = spreadH > MaxHeight ? MaxHeight / spreadH : 1f;
            stack.localScale = Vector3.one * s;
            stack.localPosition = new Vector3(0, 0.02f, 0);

            // labels beside each layer, nudged apart so thin layers don't overlap
            float lastY = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (!pieces[i]) continue;
                float y = WB(pieces[i]).center.y - root.position.y;
                if (y > lastY - 0.085f) y = lastY - 0.085f;
                lastY = y;
                labels[i] = Label(root, room, checker.slots[i].expectedId, new Vector3(LeafWidth * s * 0.5f + 0.12f, y, 0), TextAlignmentOptions.MidlineLeft, new Vector2(0, 0.5f));
            }
        }
        else
        {
            // 2b. Two-row shelf, each part the same size, label under it
            int cols = Mathf.CeilToInt(n / 2f);
            for (int i = 0; i < n; i++)
            {
                if (!pieces[i]) continue;
                var b = WB(pieces[i]);
                float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                pieces[i].localScale *= ShelfItem / Mathf.Max(0.0001f, big);
                int row = i / cols, col = i % cols;
                float x = (col - (cols - 1) * 0.5f) * ShelfCell;
                float yBottom = row == 0 ? 0.58f : 0.12f;             // top row first
                b = WB(pieces[i]);
                var target = root.position + room.right * x;
                pieces[i].position += new Vector3(target.x - b.center.x, root.position.y + yBottom - b.min.y, target.z - b.center.z);
                assembled[i] = pieces[i].localPosition;
                labels[i] = Label(root, room, checker.slots[i].expectedId, new Vector3(x, yBottom - 0.05f, -0.18f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            }
        }

        var demo = root.gameObject.AddComponent<LayerDemo>();
        demo.checker = checker;
        demo.pieces = pieces;
        demo.labels = labels;
        demo.assembledPositions = assembled;
        demo.alwaysGhost = new Renderer[0];
        demo.ghostMaterial = GhostMat();
        demo.spinSpeed = 0f;
        demo.sfx = root.gameObject.AddComponent<AudioSource>();
        demo.sfx.playOnAwake = false;

        Selection.activeGameObject = root.gameObject;
        int found = 0; foreach (var p in pieces) if (p) found++;
        Debug.Log($"[LayerDemo] {room.name}: {found}/{n} parts shown ({(leaf ? "stacked tower" : "two-row shelf")}).");
    }

    // Turn a part so its sides line up the same way as all the others:
    //   leaf : widest side -> across (X), thinnest -> up (Y)       (flat layers)
    //   other: widest side -> up (Y), thinnest -> depth (Z)        (stood up, face to the player)
    static void Orient(Transform t, bool leaf)
    {
        var size = WB(t).size;                       // rotation is identity here, so this is size along its own axes
        var local = new[] { Vector3.right, Vector3.up, Vector3.forward };
        var s = new[] { size.x, size.y, size.z };
        var idx = new List<int> { 0, 1, 2 };
        idx.Sort((a, b) => s[b].CompareTo(s[a]));    // biggest first
        var target = new Vector3[3];
        if (leaf) { target[idx[0]] = Vector3.right; target[idx[1]] = Vector3.forward; target[idx[2]] = Vector3.up; }
        else { target[idx[0]] = Vector3.up; target[idx[1]] = Vector3.right; target[idx[2]] = Vector3.forward; }
        var rot = Quaternion.LookRotation(target[2], target[1]);   // where the part's own Z and Y should point
        t.localRotation = rot;
    }

    static void PlaceTop(Transform p, Transform stack, float yTop)
    {
        p.localPosition = Vector3.zero;
        var b = WB(p);
        var c = stack.InverseTransformPoint(b.center);
        var top = stack.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z));
        p.localPosition = new Vector3(-c.x, yTop - top.y, -c.z);
    }

    static TMP_Text Label(Transform root, Transform room, string id, Vector3 localPos, TextAlignmentOptions align, Vector2 pivot)
    {
        var lgo = new GameObject("Label_" + id, typeof(RectTransform), typeof(TextMeshPro));
        lgo.transform.SetParent(root, false);
        var rt = (RectTransform)lgo.transform;
        rt.pivot = pivot;
        rt.sizeDelta = new Vector2(0.8f, 0.08f);
        rt.localPosition = localPos;
        var t = lgo.GetComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
        t.text = LabelText(room, id);
        t.fontSize = 0.4f;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static string LabelText(Transform room, string id)
    {
        var slot = room.Find("Slot_" + id);
        var t = slot ? slot.GetComponentInChildren<TMP_Text>(true) : null;
        if (t && !string.IsNullOrEmpty(t.text)) return t.text;
        var s = id.Replace('_', ' ');
        return char.ToUpper(s[0]) + s.Substring(1);
    }

    static void Strip(GameObject g)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
        {
            var mbs = t.GetComponents<MonoBehaviour>();
            for (int i = mbs.Length - 1; i >= 0; i--) if (mbs[i]) Object.DestroyImmediate(mbs[i]);   // newest first
        }
        foreach (var c in g.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(c);
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
    }

    static Bounds WB(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Material GhostMat()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) { Directory.CreateDirectory(MatFolder); AssetDatabase.Refresh(); }
        string path = MatFolder + "/Demo_Ghost.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", 0);
        m.SetFloat("_ZWrite", 0);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.85f, 1f, 0.85f, 0.22f));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material Mat(string name, Color c)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) { Directory.CreateDirectory(MatFolder); AssetDatabase.Refresh(); }
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
