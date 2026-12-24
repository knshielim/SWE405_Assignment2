#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Chlorova > Assembly Room > Tidy Up Selected Room   (select AssemblyRoom_Leaf etc. first)
// Chlorova > Assembly Room > Tidy Up All Rooms
//
//  1. Slot labels become neat cream cards with a green border (text auto-fits, no cut-off words).
//  2. PartsArea gets a "PartsTable" to the LEFT of the slot table (an L shape).
//  3. Every part inside PartsArea is resized to about 28 cm, turned a random way and laid out
//     on that table, sitting on its surface. Each part gets a kinematic Rigidbody (won't fall),
//     a collider if it has none, and Instantaneous grabbing.
// Safe to run again: it re-lays everything.
public static class TidyAssemblyRooms
{
    const string MatFolder = "Assets/_Greenhouse/WingA_Photosynthesis/Materials/Assembly";
    const float PartSize = 0.28f;      // largest side of each part, metres
    const float TableHeight = 0.8f;

    [MenuItem("Chlorova/Assembly Room/Tidy Up Selected Room")]
    static void TidySelected()
    {
        var go = Selection.activeGameObject;
        while (go && !go.name.StartsWith("AssemblyRoom_")) go = go.transform.parent ? go.transform.parent.gameObject : null;
        if (!go) { EditorUtility.DisplayDialog("Tidy room", "Select an AssemblyRoom_ object (or anything inside one) first.", "OK"); return; }
        Tidy(go.transform);
    }

    [MenuItem("Chlorova/Assembly Room/Tidy Up All Rooms")]
    static void TidyAll()
    {
        int n = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith("AssemblyRoom_") && t.Find("PartsArea")) { Tidy(t); n++; }
        Debug.Log($"[Tidy] {n} room(s) tidied. Save the scene (Ctrl+S).");
    }

    static void Tidy(Transform room)
    {
        var cream = Mat("Label_Cream", new Color(0.97f, 0.95f, 0.88f));
        var green = Mat("Label_Green", new Color(0.23f, 0.43f, 0.07f));
        var wood = Mat("Assembly_Table", new Color(0.55f, 0.4f, 0.28f));

        // ---- 1. Labels
        float tableWidth = 2.4f;
        var table = room.Find("Table");
        if (table) tableWidth = table.localScale.x;

        foreach (Transform slot in room)
        {
            if (!slot.name.StartsWith("Slot_")) continue;
            string text = null;
            var oldLabel = slot.Find("Label");
            if (oldLabel) { var tmp = oldLabel.GetComponent<TMP_Text>(); if (tmp) text = tmp.text; Undo.DestroyObjectImmediate(oldLabel.gameObject); }
            var oldCard = slot.Find("LabelCard");
            if (oldCard) { var tmp = oldCard.GetComponentInChildren<TMP_Text>(); if (tmp && text == null) text = tmp.text; Undo.DestroyObjectImmediate(oldCard.gameObject); }
            if (text == null) text = Nice(slot.name.Substring(5));
            MakeCard(slot, text, cream, green);
        }

        // ---- 2. Parts table
        var area = room.Find("PartsArea");
        if (!area) { Debug.LogWarning(room.name + " has no PartsArea."); return; }
        Undo.RecordObject(area, "PartsArea");
        area.localPosition = new Vector3(-tableWidth / 2f - 0.85f, 0, 0.0f);
        area.localRotation = Quaternion.identity;
        area.localScale = Vector3.one;

        var pt = area.Find("PartsTable");
        if (!pt)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PartsTable";
            Undo.RegisterCreatedObjectUndo(go, "Parts table");
            pt = go.transform;
            pt.SetParent(area, false);
            go.GetComponent<Renderer>().sharedMaterial = wood;
        }
        pt.localPosition = new Vector3(0, TableHeight / 2f, 0);
        pt.localRotation = Quaternion.identity;
        pt.localScale = new Vector3(1.0f, TableHeight, 1.8f);

        // ---- 3. Parts
        var parts = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in area) if (c != pt && c.GetComponentInChildren<Renderer>(true)) parts.Add(c);
        if (parts.Count == 0) { Debug.LogWarning($"[Tidy] {room.name}: PartsArea has no parts inside it. Drag your Part_ objects into PartsArea and run again."); return; }

        int cols = 2, rows = Mathf.CeilToInt(parts.Count / (float)cols);
        var rng = new System.Random(room.name.GetHashCode());
        float top = area.position.y + TableHeight;

        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            Undo.RecordObject(p, "Scatter part");
            int col = i % cols, row = i / cols;
            float lx = (col - 0.5f) * 0.48f + (float)(rng.NextDouble() - 0.5) * 0.06f;
            float lz = (rows == 1 ? 0 : Mathf.Lerp(0.7f, -0.7f, row / (float)(rows - 1))) + (float)(rng.NextDouble() - 0.5) * 0.06f;

            p.rotation = area.rotation * Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0) * Quaternion.Euler(p.localEulerAngles.x, 0, p.localEulerAngles.z);

            var b = Bounds(p);
            float biggest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (biggest > 0.0001f) p.localScale *= PartSize / biggest;

            b = Bounds(p);
            Vector3 target = area.TransformPoint(new Vector3(lx, 0, lz)); target.y = top + 0.005f;
            p.position += new Vector3(target.x - b.center.x, target.y - b.min.y, target.z - b.center.z);

            // Physics + grab
            var rb = p.GetComponent<Rigidbody>();
            if (!rb) rb = Undo.AddComponent<Rigidbody>(p.gameObject);
            Undo.RecordObject(rb, "rb"); rb.isKinematic = true; rb.useGravity = false;
            if (!p.GetComponentInChildren<Collider>(true))
            {
                var box = Undo.AddComponent<BoxCollider>(p.gameObject);
                var lb = LocalBounds(p);
                box.center = lb.center; box.size = lb.size;
            }
            var grab = p.GetComponent<XRGrabInteractable>();
            if (grab) { Undo.RecordObject(grab, "grab"); grab.movementType = XRBaseInteractable.MovementType.Instantaneous; grab.throwOnDetach = false; }
            else Debug.LogWarning($"[Tidy] {p.name} has no XR Grab Interactable: add one so it can be picked up.");
            if (!p.GetComponent<Molecule>()) Debug.LogWarning($"[Tidy] {p.name} has no Molecule component: add one and set its id, or the slots won't accept it.");
        }
        Debug.Log($"[Tidy] {room.name}: {parts.Count} parts laid out on the parts table (to the left of the slot table).");
    }

    static void MakeCard(Transform slot, string text, Material cream, Material green)
    {
        var card = new GameObject("LabelCard").transform;
        Undo.RegisterCreatedObjectUndo(card.gameObject, "Label card");
        card.SetParent(slot, false);
        card.localPosition = new Vector3(0, 0.045f, -0.27f);
        card.localRotation = Quaternion.Euler(55, 0, 0);      // leans back, faces the player

        Plate(card, "Border", new Vector3(0, 0, 0.006f), new Vector3(0.4f, 0.12f, 0.006f), green);
        Plate(card, "Face", new Vector3(0, 0, 0.002f), new Vector3(0.385f, 0.105f, 0.004f), cream);

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshPro));
        tgo.transform.SetParent(card, false);
        tgo.transform.localPosition = new Vector3(0, 0, -0.001f);
        var rt = (RectTransform)tgo.transform; rt.sizeDelta = new Vector2(0.36f, 0.09f);
        var t = tgo.GetComponent<TextMeshPro>();
        t.text = text;
        t.enableAutoSizing = true; t.fontSizeMin = 0.15f; t.fontSizeMax = 0.42f;
        t.fontStyle = FontStyles.Bold;
        t.color = new Color(0.17f, 0.3f, 0.06f);
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
    }

    static void Plate(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Bounds Bounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Bounds LocalBounds(Transform t)
    {
        var wb = Bounds(t); bool first = true; Bounds lb = default;
        for (int i = 0; i < 8; i++)
        {
            var c = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var p = t.InverseTransformPoint(c);
            if (first) { lb = new Bounds(p, Vector3.zero); first = false; } else lb.Encapsulate(p);
        }
        return lb;
    }

    static string Nice(string id)
    {
        var s = id.Replace('_', ' ');
        return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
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
