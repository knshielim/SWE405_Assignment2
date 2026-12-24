using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Step 1 of Level 3: moves the existing nursery furniture. Safe to run again, it always ends in the same place.</summary>
public static class BuildNurseryLayout
{
    const string P = "Nursery Props/";
    static Transform wing;

    [MenuItem("Chlorova/Wing C/1 Move Furniture")]
    static void Move()
    {
        wing = WingCPhotos.FindWing();
        string g1 = P + "01 Growth and Specimen Displays/", g5 = P + "05 Nursery Shelving/", soils = g5 + "Nursery Display Table/Plants and Soils Display";

        // Plants & Soils table: 1.3 m to the right, so the soil tank is the first thing you see from the door.
        var display = wing.Find(soils);
        if (Center(wing.Find(g5 + "Nursery Display Table/Plants and Soils Display/Soil Sample Display")).x < 1.2f)
        {
            Shift(g5 + "Nursery Display Table", new Vector3(1.3f, 0, 0)); Shift(g1 + "Display Storage Crate", new Vector3(1.3f, 0, 0));
            // turn the display around, so the soils face the tank and not the wall
            display.RotateAround(wing.TransformPoint(new Vector3(1.895f, 0, -3.63f)), Vector3.up, 180f);
        }

        // The two long specimen tables: 2.7 m to the back.
        if (Center(wing.Find(g1 + "Specimen Display Table 01")).z < 3f)
            foreach (var n in new[] { "Specimen Display Table 01", "Specimen Display Table 02", "Display Base", "Display Tray 01", "Display Tray 02" }) Shift(g1 + n, new Vector3(0, 0, 2.7f));

        // Blank wooden signs: start sign, quiz sign and a fact sign next to the tank.
        Place(g5 + "Nursery Sign", new Vector3(1.45f, 0, -7.15f), 1.35f, 30);
        Place(g1 + "Display Sign 02", new Vector3(-2.4f, 0, -6.3f), 1.35f, 201);
        Place(g1 + "Display Sign 01", new Vector3(3.2f, 0, 1.55f), 1.15f, 8);

        // Open two more cabinet drawers (one is already open), so three kinds of seed can be compared.
        foreach (var (n, x) in new[] { ("Cube (6)", 4.86f), ("Cube (4)", 4.59f), ("Cube (2)", 4.42f) }) { var d = wing.Find(P + "04 Potting and Seed Storage/Six-Drawer Seed Cabinet/" + n); d.position += wing.TransformVector(new Vector3(x - Box(d).min.x, 0, 0)); }

        // The five old display pots leave the growth bench (it becomes the ordering station) and fill the empty specimen tables.
        var spots = new[] { new Vector3(-1.3f, .99f, 3.75f), new Vector3(-1.3f, .99f, 5.4f), new Vector3(2.33f, .99f, 3.7f), new Vector3(2.33f, .99f, 5.1f), new Vector3(-1.3f, .99f, 6.25f) };
        for (int i = 0; i < 5; i++)
        {
            var t = wing.Find(g1 + "Growth Stage 0" + (i + 1)); var b = Box(t);
            t.position += wing.TransformVector(spots[i] - new Vector3(b.center.x, b.min.y, b.center.z));
        }
        Done("Furniture moved");
    }

    static void Place(string path, Vector3 to, float size, float yaw)
    {
        var t = wing.Find(path); if (!t) { Debug.LogError("[Wing C] missing " + path); return; }
        var k = t.GetComponent<NurserySignSize>(); if (k == null) { k = t.gameObject.AddComponent<NurserySignSize>(); k.original = t.localScale; }
        t.localScale = k.original * size; t.rotation = wing.rotation * Quaternion.Euler(0, yaw, 0);
        var b = Box(t); t.position += wing.TransformVector(new Vector3(to.x - b.center.x, 0.12f - b.min.y, to.z - b.center.z));
    }

    static void Shift(string path, Vector3 d) { var t = wing.Find(path); if (t) t.position += wing.TransformVector(d); else Debug.LogError("[Wing C] missing " + path); }
    static Vector3 Center(Transform t) => Box(t).center;
    /// <summary>Bounds in the local space of WingC (the wing is turned by exactly 180 degrees, so the box stays tight).</summary>
    public static Bounds Box(Transform t)
    {
        var w = WingCPhotos.FindWing(); var r = t.GetComponentsInChildren<Renderer>(); var b = new Bounds(w.InverseTransformPoint(r[0].bounds.center), Vector3.zero);
        foreach (var x in r) { b.Encapsulate(w.InverseTransformPoint(x.bounds.min)); b.Encapsulate(w.InverseTransformPoint(x.bounds.max)); }
        return b;
    }
    public static void Done(string what)
    {
        var s = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); AssetDatabase.SaveAssets();
        Debug.Log($"[Wing C] {what}, saved: {EditorSceneManager.SaveScene(s)}");
    }
}
