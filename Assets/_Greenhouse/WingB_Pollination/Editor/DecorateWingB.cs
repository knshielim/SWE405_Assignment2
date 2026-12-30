using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Greenhouse > 4 decorates Wing B with copies of things that already stand in Wings A, B and C. It doesn't save.
// The originals are only read. Every copy is under "WingB_Decor": switch that off or delete it to undo everything.
// Run it again to build the decorations again.
public static class DecorateWingB
{
    const string MainScene = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";
    const string Shelving = "Nursery Props/05 Nursery Shelving/";

    static Transform wingA, wingB, wingC, propsA, itemsB, decor;
    static List<Bounds> taken;
    static List<Vector3> stand;
    static List<string> notes;
    static int triangles, placed;

    [MenuItem("Greenhouse/4. Decorate Wing B")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var main = SceneManager.GetActiveScene();
        if (main.path != MainScene || SceneManager.sceneCount != 1) { Say("Open only SWE405_Greenhouse first."); return; }
        Transform Root(string name) { var g = main.GetRootGameObjects().FirstOrDefault(x => x.name == name); return g ? g.transform : null; }
        wingA = Root("WingA"); wingB = Root("WingB"); wingC = Root("WingC"); propsA = Root("WingA_Props"); itemsB = Root("WingB_Root");
        if (!wingA || !wingB || !wingC || !propsA || !itemsB || !Root("HubArea")) { Say("Something is missing in the main scene. Run Greenhouse > 1 first.\n\nNothing was changed."); return; }

        var before = Root("WingB_Decor");
        if (before) Undo.DestroyObjectImmediate(before.gameObject);
        decor = new GameObject("WingB_Decor").transform;
        SceneManager.MoveGameObjectToScene(decor.gameObject, main);
        decor.SetPositionAndRotation(wingB.position, wingB.rotation);
        Undo.RegisterCreatedObjectUndo(decor.gameObject, "Decorate Wing B");
        notes = new List<string>(); triangles = placed = 0;

        // What already stands in Wing B, and where the player has to stand for a task
        taken = itemsB.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && !r.GetComponent<TMP_Text>()).Select(r => r.bounds).Where(b => b.size.magnitude > 0.05f).ToList();
        var stars = itemsB.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Star Places");
        stand = stars ? stars.Cast<Transform>().Select(t => t.childCount > 0 ? t.GetChild(0).position : t.position).ToList() : new List<Vector3>();

        try { Everything(); }
        catch (System.Exception e) { Debug.LogException(e); Say("Something went wrong: " + e.Message + "\n\nDelete WingB_Decor, or open the scene again and choose Don't Save."); return; }

        EditorSceneManager.MarkSceneDirty(main);
        Selection.activeGameObject = decor.gameObject;
        foreach (var n in notes) Debug.LogWarning("[Greenhouse] " + n);
        Say($"Wing B has {placed} decorations ({triangles / 1000}k triangles). Not saved yet.\n\n" + (notes.Count > 0 ? "Left out:\n" + string.Join("\n", notes) + "\n\n" : "")
            + "Right: click Greenhouse > 2 to save.\nWrong: delete WingB_Decor.");
    }

    // Places are measured in Wing B's own directions: the door is at z = -10.5, the seed stands at z = 8, and x runs from wall to wall (-6 to 6).
    static void Everything()
    {
        // Hanging plants, on the same sides as in Wing A. The beams are 4 m apart: two plants move one beam back, and
        // "HangingBasket (3)" is left out, so that no plant hangs right next to a sign.
        var basket = propsA.Find("Plants/HangingBasket");
        foreach (var name in new[] { "HangingBasket", "HangingBasket (1)", "HangingBasket (2)", "HangingBasket (4)" })
        {
            var t = propsA.Find("Plants/" + name);
            if (!t) { notes.Add(name + " (not found in Wing A)"); continue; }
            var c = Middle(Shown(t), wingA);
            Copy("Hanging Plant", wingA, c.x, c.z + (name == "HangingBasket" || name == "HangingBasket (4)" ? 4f : 0f), 0, false, false, new[] { t });
        }

        // Hanging signs like Wing C's, in the order of Wing B's tasks
        Sign("1 Parts", -2.5f, -1.8f);
        Sign("2 Pollen", 2.5f, -5.1f);
        Sign("3 Seeds", 2.5f, 6.2f);

        // Behind the big flower: Wing C's shelf on one side, and its table with plants on the other
        Copy("Plant Shelf", wingC, -3.75f, 4.3f, 0, true, true, new[] { C(Shelving + "Three-Tier Display Shelf"), C(Shelving + "Potted Cactus 01"), C(Shelving + "Potted Cactus 02") });
        Copy("Plant Table", wingC, 3.2f, 3.7f, 180, true, true, new[] { C(Shelving + "Nursery Display Table") }, "Soil Sample Display", "Table Name Board");

        // The front half: an entrance mat, and pots and a crate along the flower beds, so the middle stays free
        Copy("Entrance Mat", wingC, 0f, -8.85f, 0, false, false, new[] { C("Nursery Props/10 Foliage and Entry Details/Entrance Mat") });
        Copy("Crate", wingC, -4.45f, -3.1f, 20, true, true, new[] { C("Nursery Props/01 Growth and Specimen Displays/Display Storage Crate") });
        Pot("Big Pot", -4.65f, -2.05f, 40);
        Pot("Pot 0", -4.7f, -4.1f, 120);
        Pot("Big Pot", 4.6f, -2.4f, 200);
        Pot("Pot 3", 4.75f, -3.1f, 80);

        // The gap between the two flower beds on the left, and the far corner
        Pot("Big Pot", -5.4f, 0.95f, 100);
        Pot("Pot 2", -5.45f, 1.55f, 10);
        Pot("Big Pot", -5.35f, 9.3f, 260);

        // The second flower stood on the bare floor. Its pot is only a copy around the stem.
        var donor = itemsB.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "DonorFlower");
        var pot = B("Pot 0");
        if (donor && pot) { var p = wingB.InverseTransformPoint(donor.position); Copy("Pot of the second flower", wingB, p.x, p.z, 0, false, false, new[] { pot }); }
    }

    static Transform C(string path) => wingC.Find(path);
    static Transform B(string name) => itemsB.Find("WingB_LowPoly/" + name);
    static void Pot(string name, float x, float z, float turn) => Copy("Potted Plant", wingB, x, z, turn, true, true, new[] { B(name), B(name + " Plant") });

    static void Sign(string text, float x, float z)
    {
        var source = wingC.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Sign 2 Plant");
        if (!source) { notes.Add("Sign " + text + " (not found in Wing C)"); return; }
        var g = Object.Instantiate(source.gameObject, decor);
        g.name = "Sign " + text;
        // Turned to the aisle and a bit to the door
        g.transform.localPosition = new Vector3(x, wingC.InverseTransformPoint(source.position).y, z);
        g.transform.localRotation = Quaternion.Euler(0, x > 0 ? 65 : -65, 0);

        // The cords are part of the sign's shape and too long for this roof. This sign gets its own shape, with cords that end at the glass.
        var shape = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh);
        shape.name = g.name;
        var points = shape.vertices;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i].y < 1f) continue; // only the upper ends of the cords are this high
            var p = decor.InverseTransformPoint(g.transform.TransformPoint(points[i]));
            p.y = RoofHeight(p.x);
            points[i] = g.transform.InverseTransformPoint(decor.TransformPoint(p));
        }
        shape.vertices = points;
        shape.RecalculateBounds();
        g.GetComponent<MeshFilter>().sharedMesh = shape;

        foreach (var t in g.GetComponentsInChildren<TMP_Text>(true)) t.text = text;
        foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true)) if (c && !(c is TMP_Text)) Object.DestroyImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        placed++;
    }

    // The underside of the roof glass in Wing B, measured in the building model. The left side is steeper than the right side.
    static float RoofHeight(float x) => x < 0 ? 5.9577f + 0.4878f * x : 4.5522f - 0.268f * x;

    // Copies the look of some objects as one new object with one part per material, without their scripts. That is light for the Quest.
    // Heights stay the same as in the wing that they come from.
    static void Copy(string name, Transform from, float x, float z, float turn, bool check, bool solid, Transform[] sources, params string[] skip)
    {
        if (sources.Any(s => !s)) { notes.Add(name + " (the original was not found)"); return; }
        var shown = sources.SelectMany(s => Shown(s, skip)).Distinct().ToList();
        if (shown.Count == 0) { notes.Add(name + " (the original is hidden)"); return; }
        var middle = Middle(shown, from);
        var g = new GameObject(name);
        g.transform.SetParent(decor, false);
        g.transform.localPosition = new Vector3(x, 0, z);
        g.transform.localRotation = Quaternion.Euler(0, turn, 0);
        var toCopy = Matrix4x4.Translate(new Vector3(-middle.x, 0, -middle.z)) * from.worldToLocalMatrix;

        var parts = new Dictionary<Material, List<CombineInstance>>();
        foreach (var r in shown)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            var place = toCopy * r.transform.localToWorldMatrix;
            triangles += Enumerable.Range(0, mesh.subMeshCount).Sum(i => (int)mesh.GetIndexCount(i) / 3);
            if (!mesh.isReadable || place.determinant < 0)
            {
                // Its shape can't be merged, so this part stays an object of its own
                var part = new GameObject(r.name);
                part.transform.SetParent(g.transform, false);
                part.transform.localPosition = place.GetColumn(3);
                part.transform.localRotation = Quaternion.Inverse(from.rotation) * r.transform.rotation;
                part.transform.localScale = r.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                continue;
            }
            var mats = r.sharedMaterials;
            for (int i = 0; i < mesh.subMeshCount && i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                if (!parts.TryGetValue(mats[i], out var list)) parts[mats[i]] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = place });
            }
        }
        if (parts.Count > 0)
        {
            var perMaterial = parts.Values.Select(list => { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(list.ToArray(), true, true); return m; }).ToArray();
            var all = new Mesh { name = name, indexFormat = perMaterial.Sum(m => m.vertexCount) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            all.CombineMeshes(perMaterial.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), false, false);
            all.RecalculateBounds();
            foreach (var m in perMaterial) Object.DestroyImmediate(m);
            g.AddComponent<MeshFilter>().sharedMesh = all;
            g.AddComponent<MeshRenderer>().sharedMaterials = parts.Keys.ToArray();
        }

        var box = Total(g.GetComponentsInChildren<MeshRenderer>());
        if (check)
        {
            // Never into something that already stands there, and never on a spot where the player has to stand
            var small = box; small.Expand(-0.04f);
            var wide = box; wide.Expand(new Vector3(0.7f, 10f, 0.7f));
            if (taken.Any(small.Intersects) || stand.Any(wide.Contains))
            {
                var p = g.transform.position;
                notes.Add($"{name} at {p.x:F1}, {p.z:F1} (no free space)");
                Object.DestroyImmediate(g);
                return;
            }
            taken.Add(box);
        }
        if (solid)
        {
            // So that players can't walk or teleport into it
            var c = g.AddComponent<BoxCollider>();
            var turnBack = g.transform.rotation; g.transform.rotation = Quaternion.identity;
            var own = Total(g.GetComponentsInChildren<MeshRenderer>());
            c.center = own.center - g.transform.position; c.size = own.size;
            g.transform.rotation = turnBack;
        }
        placed++;
    }

    // Everything you can see of an object: no texts, and only the best version where it has several for different distances
    static List<MeshRenderer> Shown(Transform t, params string[] skip)
    {
        var lower = new HashSet<Renderer>(t.GetComponentsInChildren<LODGroup>().SelectMany(l => l.GetLODs().Skip(1)).SelectMany(l => l.renderers));
        bool Skipped(Transform x) { for (; x && x != t; x = x.parent) if (skip.Contains(x.name)) return true; return false; }
        return t.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && !lower.Contains(r) && !r.GetComponent<TMP_Text>() && !Skipped(r.transform)
            && r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh).ToList();
    }

    static Bounds Total(IEnumerable<MeshRenderer> shown)
    {
        var b = shown.First().bounds;
        foreach (var r in shown) b.Encapsulate(r.bounds);
        return b;
    }

    static Vector3 Middle(IEnumerable<MeshRenderer> shown, Transform wing) => wing.InverseTransformPoint(Total(shown).center);
    static void Say(string text) { Debug.Log("[Greenhouse] " + text); EditorUtility.DisplayDialog("Greenhouse", text, "OK"); }
}
