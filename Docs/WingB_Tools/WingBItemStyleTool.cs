using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WingBLook;
using static WingBLook.BloomShape;

// Menu: Bloom Lab > 1f, 1g and 1h. Makes the items of Wing B look like the items of Wing C: low poly shapes, the same colours,
// wood, frame, floor and light.
// Wing C is only READ: some of its materials are used, nothing in there is changed.
// The old items are switched off, not deleted, and every grab, socket and script stays where it was.
// Safe to run again: it first puts the old items back and then starts over.
// WingBHubStyleTool.cs is the other half of this class: the same look for the central hub (2a and 2b).
public static partial class WingBItemStyleTool
{
    const string WingC = "Assets/_Greenhouse/WingC_Nursery/Materials/";
    const string WingB = "Assets/_Greenhouse/WingB_Pollination/";
    const string MatDir = WingB + "Materials/WingCLook/";
    const string PicDir = WingB + "Textures/WingCLook/";
    const string MeshFile = WingB + "Models/WingB_LowPolyMeshes.asset";
    const string RootName = "WingB_LowPoly";
    const string Grass = "WingB_TestGrass";

    static Transform wing, root;
    static BloomOldLook old;
    static Material palette;
    static readonly HashSet<Renderer> hidden = new HashSet<Renderer>();
    static readonly List<GameObject> added = new List<GameObject>();
    static readonly List<Mesh> meshes = new List<Mesh>();
    static readonly List<BloomOldLook.Swap> swapped = new List<BloomOldLook.Swap>();
    static readonly List<string> notes = new List<string>();

    // ------------------------------------------------------------------ menus
    [MenuItem("Bloom Lab/1f. Match Items To Wing C (low poly)")]
    static void Match()
    {
        if (!Ready()) return;
        string missing = Needed().FirstOrDefault(p => !AssetDatabase.LoadMainAssetAtPath(p));
        if (missing != null) { Say("Missing file:\n" + missing + "\n\nNothing was changed."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This gives the items in Wing B the low poly look of Wing C.\n\nDid you save and commit in GitHub Desktop first?", "Yes, do it", "Cancel")) return;

        var before = Saved();
        if (before) PutBack(before);

        hidden.Clear(); added.Clear(); meshes.Clear(); swapped.Clear(); notes.Clear();
        AssetDatabase.DeleteAsset(MeshFile);
        Directory.CreateDirectory(MatDir); AssetDatabase.Refresh();
        palette = Load(WingC + "Level3/M_Nursery_Palette.mat");
        root = new GameObject(RootName).transform; root.SetParent(wing, false);
        old = root.gameObject.AddComponent<BloomOldLook>();

        RememberLight();
        try
        {
            GiantFlower();
            DonorFlower();
            Bees();
            Beds();
            PotsAndPlants();
            ButterflyStation();
            Stones();
            SeedStands();
            LabelHolders();
            HideStrays();
            Swaps();            // last: everything that is still switched on gets Wing C's materials
            Light();
            SaveMeshes(MeshFile);
        }
        catch (System.Exception e)
        {
            Remember(); PutBack(old); Debug.LogException(e);
            Say("Something went wrong, so the old items were put back. Send me the red error in the Console.");
            return;
        }
        Remember();
        Touch(old);
        WingBSeedGameTool.Link(wing);   // the seed task uses the robin, the seedling and the flying seeds, which are new now
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        AssetDatabase.SaveAssets();
        long was = hidden.Sum(Triangles), now = added.Sum(g => g.GetComponentsInChildren<MeshRenderer>(true).Sum(Triangles));
        Say($"Done.\n\n{hidden.Count} old items switched off: {was:N0} triangles.\nNew low poly items: {now:N0} triangles.\n{old.swaps.Length} things got Wing C's materials."
            + (notes.Count > 0 ? "\n\nNot found, so skipped:\n" + string.Join("\n", notes) : "") + "\n\nLook around, press Play to test, then Ctrl+S.\nDon't like it? Bloom Lab > 1g puts the old items back.");
    }

    [MenuItem("Bloom Lab/1g. Put My Old Items Back")]
    static void Back()
    {
        if (!Ready()) return;
        var o = Saved();
        if (!o) { Say("The items were not changed, so there is nothing to put back."); return; }
        PutBack(o);
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene);
        Say("The old items are back. Press Ctrl+S to keep it like this.");
    }

    [MenuItem("Bloom Lab/1h. Delete The Hidden Heavy Models (only when you are happy)")]
    static void DeleteHeavy()
    {
        if (!Ready()) return;
        var o = Saved();
        if (!o) { Say("Run 1f first."); return; }
        var heavy = o.hidden.Where(r => r && Imported(r) && Triangles(r) > 4000).ToArray();
        if (heavy.Length == 0) { Say("There are no hidden heavy models left."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", $"This removes {heavy.Length} hidden downloaded models ({heavy.Sum(Triangles):N0} triangles) from this scene, so Unity needs less memory.\n\n1g can't bring these back afterwards. The model files stay in the project.", "Remove them", "Cancel")) return;
        foreach (var r in heavy) { var f = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r); if (f) Object.DestroyImmediate(f); }
        o.hidden = o.hidden.Where(r => r).ToArray();
        Touch(o);
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene);
        Say("Removed. Press Ctrl+S, then close and open Unity once to free the memory.");
    }

    static bool Ready()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return false; }
        var g = EditorSceneManager.GetActiveScene().name == "WingB_Pollination" ? GameObject.Find("WingB_Root") : null;
        if (!g) { Say("Open the WingB_Pollination scene first."); return false; }
        wing = g.transform; return true;
    }

    // Only looks in the scene that is being changed, so Wing B and the hub never mix up their old items
    static BloomOldLook Saved() => wing.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BloomOldLook>(true)).FirstOrDefault();
    static void Remember() { old.hidden = hidden.ToArray(); old.added = added.ToArray(); old.swaps = swapped.ToArray(); }
    static void PutBack(BloomOldLook o)
    {
        foreach (var s in o.swaps) if (s.renderer) { s.renderer.sharedMaterials = s.materials; Touch(s.renderer); }
        foreach (var r in o.hidden) if (r) { r.enabled = true; Touch(r); }
        if (o.labels) { for (int i = 0; i < o.labels.slots.Length && i < o.indicators.Length; i++) o.labels.slots[i].indicator = o.indicators[i]; o.labels.emptyColor = o.emptyColor; Touch(o.labels); }
        if (o.bee) { o.bee.glowRenderers = o.beeGlow; Touch(o.bee); }
        if (o.sun) { o.sun.color = o.sunColor; o.sun.intensity = o.sunIntensity; o.sun.shadowStrength = o.sunShadow; o.sun.transform.rotation = o.sunTurn; Touch(o.sun); }
        RenderSettings.skybox = o.sky; RenderSettings.ambientMode = o.ambientMode; RenderSettings.ambientIntensity = o.ambientIntensity;
        RenderSettings.ambientSkyColor = o.ambientSky; RenderSettings.ambientEquatorColor = o.ambientEquator; RenderSettings.ambientGroundColor = o.ambientGround;
        RenderSettings.fog = o.fog; RenderSettings.fogMode = o.fogMode; RenderSettings.fogDensity = o.fogDensity; RenderSettings.fogColor = o.fogColor;
        foreach (var g in o.added) if (g) Object.DestroyImmediate(g);
        Object.DestroyImmediate(o.gameObject);
    }

    // ------------------------------------------------------------------ the giant flower. Every new part hangs under the old part, so it is grabbed and falls the same way.
    static void GiantFlower()
    {
        var flower = Find(wing, "Flower_Root"); if (!flower) { notes.Add("Flower_Root"); return; }
        var parts = flower.GetComponentsInChildren<Transform>(true);
        var ovary = parts.FirstOrDefault(t => t.name == "Part_Ovary"); if (!ovary) { notes.Add("Part_Ovary"); return; }
        var ob = Box(Shown(ovary, "Flower_Ovary")); Vector3 axis = ob.center;

        bool inner = false;
        foreach (var ring in new[] { "Flower_Petals", "Flower_Petals (1)" })
        {
            var holder = flower.Find(ring);
            if (holder) foreach (var t in holder.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Part_Petal"))
                Fitted(t, "Petal", axis, inner ? BloomCol.Lavender : BloomCol.Pink, inner ? BloomCol.Pink : BloomCol.Coral, 0.13f, 0.06f, 1f);
            inner = true;
        }
        foreach (var t in parts.Where(x => x.name.StartsWith("LeafPivot"))) Fitted(t, "Sepal", axis, BloomCol.LeafDark, BloomCol.Leaf, 0.1f, 0.08f, 0f);
        foreach (var t in parts.Where(x => x.name.StartsWith("Leaf Small") && x.parent.name == "Flower Leaf")) Fitted(t, "Leaf", axis, BloomCol.Leaf, BloomCol.LeafDark, 0.14f, 0.16f, 0f);

        var stem = parts.FirstOrDefault(t => t.name == "Flower Stem" && t.parent == flower);
        if (stem)
        {
            var rs = Shown(stem); var b = Box(rs); float r = 0.05f, h = ob.min.y - b.min.y + 0.03f;
            var lp = new BloomShape().Tube(new[] { Vector3.zero, V(0.02f, h * 0.35f, -0.012f), V(-0.012f, h * 0.7f, 0.01f), V(0, h, 0) }, r, r * 0.8f, BloomCol.Stem, 7, 6);
            lp.Lathe(new[] { 0, 0, r, 0.01f, r * 1.9f, 0.07f, r * 1.2f, 0.09f, 0, 0.09f }, BloomCol.LeafDark, 8, V(0, h - 0.09f, 0));
            Replace(stem, "Stem", lp, new Vector3(axis.x, b.min.y, axis.z), rs);
        }
        foreach (var t in parts.Where(x => x.name == "Part_Anther")) { var rs = Shown(t); var b = Box(rs); Replace(t, "Anther", new BloomShape(3).Rock(V(b.extents.x * 1.05f, b.extents.y * 1.25f, b.extents.z * 1.05f), BloomCol.Petal, 0.05f), b.center, rs); }
        foreach (var t in parts.Where(x => x.name == "Part_Filament"))
        {
            var rs = Shown(t); var v = Points(rs); if (v.Count == 0) continue; float lo = v.Min(p => p.y), hi = v.Max(p => p.y), cut = (hi - lo) * 0.12f;
            Vector3 a = Middle(v.Where(p => p.y < lo + cut)), b = Middle(v.Where(p => p.y > hi - cut));
            Replace(t, "Filament", new BloomShape().Bar(Vector3.zero, b - a, 0.014f, 0.01f, BloomCol.Pink, 6), a, rs);
        }
        // the ovary keeps its own ball: it already has flat faces, and the fertilisation scene makes exactly that object grow and turn red
        var style = parts.FirstOrDefault(t => t.name == "Part_Style"); var stigma = parts.FirstOrDefault(t => t.name == "Part_Stigma");
        if (style) { var rs = Shown(style); var b = Box(rs); Replace(style, "Style", new BloomShape().Bar(Vector3.zero, Vector3.up * b.size.y, b.extents.x * 1.3f, b.extents.x, BloomCol.Pea, 6), b.center - Vector3.up * b.extents.y, rs); }
        if (stigma)
        {
            var rs = Shown(stigma); var b = Box(rs); float r = b.extents.x * 1.5f;
            var lp = new BloomShape().Lathe(new[] { 0, 0, r * .4f, 0, r, r * .55f, r * .8f, r * .9f, 0, r * .7f }, i => i >= 2 ? BloomCol.Pea : BloomCol.Leaf, 7);
            Replace(stigma, "Stigma", lp, b.center - Vector3.up * b.extents.y, rs);
        }
        // a loose old piece that stands inside the style
        foreach (Transform t in wing) if (t.name == "Cylinder" && t.TryGetComponent<Renderer>(out var r) && Flat(r.bounds.center - axis).magnitude < 0.3f) Hide(r);
    }

    // A petal or leaf in the place of the old one: from the end next to the flower's middle to the far end
    static void Fitted(Transform part, string name, Vector3 axis, BloomCol col, BloomCol inner, float cup, float arch, float blunt)
    {
        var rs = Shown(part); var v = Points(rs); if (v.Count < 3) return;
        float Far(Vector3 p) => Flat(p - axis).magnitude;
        float near = v.Min(Far), far = v.Max(Far), cut = (far - near) * 0.15f;
        Vector3 a = Middle(v.Where(p => Far(p) < near + cut)), b = Middle(v.Where(p => Far(p) > far - cut)), dir = Flat(b - a).normalized, side = V(-dir.z, 0, dir.x);
        float wide = v.Max(p => Vector3.Dot(p, side)) - v.Min(p => Vector3.Dot(p, side));
        Replace(part, name, new BloomShape().Blade(Vector3.zero, b - a + dir * cut * 0.4f, wide, col, inner, cup, arch, blunt), a, rs);
    }

    static void DonorFlower()
    {
        var d = Find(wing, "DonorFlower"); if (!d) { notes.Add("DonorFlower"); return; }
        var rs = Shown(d); var petals = d.Find("Donor_Petals"); if (rs.Count == 0 || !petals) return;
        float top = petals.position.y - d.position.y, r = 0.21f;
        var lp = new BloomShape(5).Tube(new[] { Vector3.zero, V(0.03f, top * 0.4f, 0), V(-0.015f, top * 0.75f, 0.01f), V(0, top, 0) }, 0.022f, 0.016f, BloomCol.Stem, 6, 6);
        lp.LeafAt(V(0.02f, top * 0.3f, 0), 20, 28, 0.34f, 0.15f, BloomCol.Leaf, BloomCol.LeafDark).LeafAt(V(0.01f, top * 0.48f, 0), 190, 30, 0.3f, 0.14f, BloomCol.LeafDark, BloomCol.Leaf).LeafAt(V(0, top * 0.6f, 0), 100, 32, 0.22f, 0.1f, BloomCol.Leaf, BloomCol.LeafDark);
        lp.Lathe(new[] { 0, -.04f, .05f, -.02f, .06f, .01f, .03f, .035f, 0, .04f }, BloomCol.PetalDeep, 8, V(0, top, 0));
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var q = V(Mathf.Cos(a), 0, Mathf.Sin(a)); lp.Blade(V(0, top, 0) + q * 0.03f, V(0, top + 0.05f, 0) + q * r, 0.19f, BloomCol.Pink, BloomCol.Coral, 0.12f, 0.05f, 1f); }
        foreach (Transform t in d) if (t.name.StartsWith("Donor_Anther")) { var p = t.position - d.position; lp.Bar(V(p.x * 0.4f, top + 0.02f, p.z * 0.4f), p, 0.006f, 0.005f, BloomCol.Pink, 4).Rock(V(.022f, .03f, .022f), BloomCol.Petal, 0.05f, p); }
        Replace(d, "Second Flower", lp, d.position, rs);
    }

    // ------------------------------------------------------------------ bees: every old one has a black "Cone" as its sting
    static void Bees()
    {
        var mesh = Keep(new BloomShape().Bee(1f).Bake("Bee"));
        var carrier = Object.FindFirstObjectByType<PollenCarrier>(FindObjectsInactive.Include);
        if (carrier) { old.bee = carrier; old.beeGlow = carrier.glowRenderers; }
        var groups = wing.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Bee_Flying_") || t.name == "Bee" && t.Find("Cone")).ToArray();
        foreach (var g in groups)
        {
            var rs = Shown(g); bool flying = g.name.StartsWith("Bee_Flying_"); var made = new List<Renderer>();
            foreach (var sting in rs.Where(r => r.name.StartsWith("Cone")))
            {
                var body = rs.Where(r => r.name.StartsWith("Sphere")).OrderByDescending(r => r.bounds.size.magnitude - (r.bounds.center - sting.bounds.center).magnitude * 1.5f).First();
                Vector3 ahead = body.bounds.center - sting.bounds.center; float size = Points(new List<Renderer> { body }).Select(p => (p - body.bounds.center).magnitude).DefaultIfEmpty(0.05f).Max() * 2.4f;
                if (flying) size = 0.13f;       // the old flying bees were only 2 cm long, too small to see
                var n = Add(g, "Bee Low Poly", mesh, body.bounds.center, Quaternion.LookRotation(flying ? Flat(ahead) : ahead, Vector3.up), size); made.Add(n);
                if (flying) break;
            }
            foreach (var r in rs) Hide(r);
            if (carrier && g.IsChildOf(carrier.transform)) { carrier.glowRenderers = made.ToArray(); Touch(carrier); }
        }
        // the downloaded bee at the hive
        foreach (Transform t in wing) if (t.name == "bee") { var rs = Shown(t); var b = rs.Count > 0 ? Box(rs) : new Bounds(t.position, Vector3.zero); foreach (var r in rs) Hide(r); Add(root, "Hive Bee", mesh, b.center, Quaternion.Euler(-8, 150, 0), 0.16f); }
    }

    // ------------------------------------------------------------------ flower beds
    static void Beds()
    {
        int n = 0;
        foreach (Transform bed in wing) if (bed.name.StartsWith("Flower Bed"))
        {
            var plants = bed.Find("tulip_1_1"); if (plants) foreach (var r in Shown(plants)) Hide(r);
            var soil = Shown(bed).FirstOrDefault(r => Key(r.sharedMaterial).Contains("Dirt")); if (!soil) { notes.Add("soil of " + bed.name); continue; }
            var b = soil.bounds; var lp = new BloomShape(20 + n); bool alongZ = b.size.z > b.size.x; float half = (alongZ ? b.extents.z : b.extents.x) - 0.2f, across = (alongZ ? b.extents.x : b.extents.z) - 0.12f;
            Vector3 At(float t, float s) => alongZ ? V(s, 0, t) : V(t, 0, s);
            const int count = 15;
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Lerp(-half, half, i / (count - 1f)) + lp.Rnd(-0.05f, 0.05f), s = (i % 2 == 0 ? -1 : 1) * across * lp.Rnd(0.35f, 0.9f);
                lp.Push(At(t, s), lp.Rnd(0, 360));
                switch ((i + n * 2) % 5)
                {
                    case 0: lp.Tulip(lp.Rnd(0.38f, 0.5f), n % 2 == 0 ? BloomCol.Lavender : BloomCol.Pink, BloomCol.Coral); break;
                    case 1: lp.Daisy(lp.Rnd(0.34f, 0.44f), 0.09f, BloomCol.Tomato, BloomCol.Ivory, BloomCol.Petal); break;
                    case 2: lp.Sunflower(lp.Rnd(0.55f, 0.7f)); break;
                    case 3: lp.Daisy(lp.Rnd(0.32f, 0.46f), 0.1f, n % 2 == 0 ? BloomCol.Coral : BloomCol.Lavender, BloomCol.Pink, BloomCol.Disc, 7); break;
                    default: lp.Tulip(lp.Rnd(0.34f, 0.46f), BloomCol.Petal, BloomCol.PetalDeep); break;
                }
                lp.Pop();
                if (i % 3 == 1) { lp.Push(At(t + 0.14f, -s * 0.8f)); lp.Tuft(0.16f); lp.Pop(); }
                lp.Rock(V(.035f, .02f, .03f) * lp.Rnd(0.7f, 1.3f), i % 2 == 0 ? BloomCol.Soil : BloomCol.Sub, 0.15f, At(t + 0.09f, s * -0.4f));
            }
            lp.Push(At(half * 0.52f, across * 0.1f) + Vector3.up * 0.09f, Quaternion.Euler(14, 30, 0)).Trowel(0.3f).Pop();
            Add(root, bed.name + " Flowers", Keep(lp.Bake("Bed Flowers " + n)), new Vector3(b.center.x, b.max.y - 0.004f, b.center.z), Quaternion.identity, 1f); n++;
        }
    }

    // ------------------------------------------------------------------ clay pots: Wing C's four shapes and colours, with a plant where nothing is stacked on top
    static void PotsAndPlants()
    {
        var bodies = new[] { BloomCol.Terra, BloomCol.Ivory, BloomCol.Glaze, BloomCol.TerraDark, BloomCol.Terra, BloomCol.Ochre, BloomCol.Sage, BloomCol.Terra }; var rims = new[] { BloomCol.Terra, BloomCol.Terra, BloomCol.Teal, BloomCol.TerraDark, BloomCol.Ivory, BloomCol.Terra, BloomCol.Ivory, BloomCol.Terra };
        var clay = wing.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.name.StartsWith("Pot_Clay")).OrderBy(r => r.bounds.min.y).ToList(); var boxes = clay.Select(r => r.bounds).ToList(); int n = 0;
        foreach (var r in clay)
        {
            var b = r.bounds; bool under = boxes.Any(o => o.min.y > b.min.y + 0.02f && Flat(o.center - b.center).magnitude < 0.12f), stacked = under || boxes.Any(o => o.min.y < b.min.y - 0.02f && Flat(o.center - b.center).magnitude < 0.12f);
            foreach (var s in Shown(r.transform.parent, "Pot_Soil")) Hide(s);
            Hide(r); PotAt("Pot " + n, b, stacked ? 0 : n % 4, stacked ? BloomCol.Terra : bodies[n % 8], stacked ? BloomCol.TerraDark : rims[n % 8], stacked ? 0 : 1 + n % 3, n); n++;
        }
        var big = Find(wing, "Flower_Pot");
        if (big) { var rs = Shown(big); var b = Box(rs); foreach (var r in rs) Hide(r); PotAt("Big Pot", b, 0, BloomCol.Terra, BloomCol.TerraDark, 4, 40); } else notes.Add("Flower_Pot");
    }
    static void PotAt(string name, Bounds b, int shape, BloomCol body, BloomCol rim, int plant, int seed)
    {
        float wide = b.size.x / PotWidth[shape], tall = b.size.y / PotHeight[shape];
        var lp = new BloomShape(seed + 60).Pot(shape, body, rim);
        var g = Add(root, name, Keep(lp.Bake(name)), new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.Euler(0, seed * 47, 0), 1f); g.transform.localScale = new Vector3(wide, tall, wide);
        if (plant == 0) return;
        var p = new BloomShape(seed + 90);
        if (plant == 1) p.Daisy(0.34f, 0.1f, BloomCol.Pink, BloomCol.Coral, BloomCol.Petal); else if (plant == 2) p.Tuft(0.3f, 10); else if (plant == 3) p.Tulip(0.36f, BloomCol.Coral, BloomCol.Petal);
        else { p.Sunflower(0.75f); p.Tuft(0.2f, 6); }
        Add(root, name + " Plant", Keep(p.Bake(name + " Plant")), new Vector3(b.center.x, b.min.y + (PotSoil[shape] + 0.02f) * tall, b.center.z), Quaternion.Euler(0, 180 + seed * 23, 0), 1f);
    }

    // ------------------------------------------------------------------ butterfly station
    static void ButterflyStation()
    {
        var s = Find(wing, "ButterflyStation_Root"); if (!s) { notes.Add("ButterflyStation_Root"); return; }
        Renderer Get(string n) => Shown(s, n).FirstOrDefault(); var rBase = Get("ButterflyStation_Base"); var post = Get("ButterflyStation_Post"); var dish = Get("ButterflyStation_Dish"); if (!rBase || !post || !dish) { notes.Add("parts of the butterfly station"); return; }
        Bounds bb = rBase.bounds, pb = post.bounds, db = dish.bounds; float r = bb.extents.x, h = bb.size.y, floor = bb.min.y, d = db.extents.x, y0 = db.min.y - floor, dh = db.size.y;
        foreach (var x in Shown(s)) Hide(x);
        var lp = new BloomShape(4).Lathe(new[] { 0, 0, r, 0, r, h * .7f, r * .92f, h, r * .8f, h, r * .76f, h * .8f, 0, h * .8f }, i => i >= 5 ? BloomCol.Soil : i == 4 || i == 3 ? BloomCol.Ivory : BloomCol.Frame, 10);
        lp.Tube(new[] { V(0, h * .7f, 0), V(0, y0 + 0.01f, 0) }, pb.extents.x * 1.1f, pb.extents.x * 0.9f, BloomCol.Wood, 6, 1);
        lp.Lathe(new[] { 0, 0, d * .35f, 0, d, dh * .7f, d, dh, d * .88f, dh, d * .8f, dh * .6f, 0, dh * .6f }, i => i == 2 || i == 3 ? BloomCol.TerraDark : BloomCol.Terra, 9, V(0, y0, 0));
        lp.Lathe(new[] { d * .82f, 0, 0, 0.002f }, BloomCol.Water, 9, V(0, y0 + dh * .72f, 0));
        for (int i = 0; i < 3; i++) { float a = i * 2.1f + .4f; lp.Push(V(Mathf.Cos(a) * d * .45f, y0 + dh * .76f, Mathf.Sin(a) * d * .45f)).Lathe(new[] { .05f, 0, .05f, .014f, 0, .014f }, BloomCol.Coral, 8).Lathe(new[] { .04f, .0145f, 0, .018f }, BloomCol.Petal, 8).Pop(); }       // orange slices
        for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2 / 7; lp.Push(V(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * .56f + Vector3.up * h * .8f, i * 60); if (i % 2 == 0) lp.Daisy(lp.Rnd(.32f, .45f), .085f, i % 4 == 0 ? BloomCol.Lavender : BloomCol.Pink, BloomCol.Pink, BloomCol.Petal, 8); else lp.Tulip(lp.Rnd(.3f, .4f), BloomCol.Coral, BloomCol.Petal); lp.Pop(); }
        Vector3 at = new Vector3(bb.center.x, floor, bb.center.z);
        Add(root, "Butterfly Station", Keep(lp.Bake("Butterfly Station")), at, Quaternion.identity, 1f);

        // the downloaded butterflies: one sits on the dish, one flies beside it, one rests on a flower
        foreach (var t in wing.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Butterfly")) foreach (var x in Shown(t)) Hide(x);
        void Fly(string n, Vector3 p, Quaternion q, float size, BloomCol a, BloomCol b, float open) => Add(root, n, Keep(new BloomShape().Butterfly(1f, a, b, open).Bake(n)), at + p, q, size);
        Fly("Butterfly Dish", V(d * .55f, y0 + dh + .035f, d * -.35f), Quaternion.Euler(0, 250, 0), .2f, BloomCol.Coral, BloomCol.Petal, 38);
        Fly("Butterfly Flying", V(.42f, y0 + .3f, -.1f), Quaternion.Euler(-18, 215, 14), .24f, BloomCol.Petal, BloomCol.Coral, 22);
        Fly("Butterfly Small", V(-.12f, y0 + .42f, .3f), Quaternion.Euler(-12, 130, -10), .18f, BloomCol.Lavender, BloomCol.Ivory, 48);
    }

    // ------------------------------------------------------------------ rock beds: all stones of one bed become one mesh
    static void Stones()
    {
        var beds = wing.Cast<Transform>().Where(t => t.name == "RockBed" || t.name == "Rock bed").ToList(); int n = 0;
        foreach (var bed in beds) StoneMesh("Stones " + n++, Shown(bed).Where(r => r.name.StartsWith("Pebble") || r.name.StartsWith("Curb")).ToList());
        StoneMesh("Stones " + n, wing.Cast<Transform>().Where(t => t.name.StartsWith("Sphere")).Select(t => t.GetComponent<Renderer>()).Where(r => r && r.enabled).ToList());
    }
    static void StoneMesh(string name, List<Renderer> rs)
    {
        if (rs.Count == 0) return; var c = Box(rs).center; var lp = new BloomShape(rs.Count); int i = 0;
        var tones = new[] { BloomCol.GravelLight, BloomCol.Gravel, BloomCol.GravelDark, BloomCol.Ivory, BloomCol.Gravel };
        foreach (var r in rs)
        {
            var t = r.transform; var s = t.lossyScale; i++;
            if (r.name.StartsWith("Curb"))
            {
                bool soil = Key(r.sharedMaterial).Contains("Dirt");         // one of the curb blocks is really the soil between them
                lp.Push(t.position - c, t.rotation).Slab(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z), soil ? BloomCol.Soil : i % 3 == 0 ? BloomCol.GravelLight : i % 3 == 1 ? BloomCol.Ivory : BloomCol.Gravel, soil ? 0f : 0.015f, V(0, -Mathf.Abs(s.y) / 2, 0)).Pop();
            }
            else
            {
                string k = Key(r.sharedMaterial); var b = r.bounds; var e = b.extents * 1.08f;
                lp.Push(b.center - c).Rock(e, k.Contains("Brown") ? (i % 3 == 0 ? BloomCol.Clay : BloomCol.Sub) : k.Contains("Beige") ? (i % 3 == 0 ? BloomCol.Ivory : BloomCol.Pale) : tones[i % 5], 0.1f).Pop();
            }
            Hide(r);
        }
        Add(root, name, Keep(lp.Bake(name)), c, Quaternion.identity, 1f);
    }

    // ------------------------------------------------------------------ the three seed stands
    static void SeedStands()
    {
        // wind: dandelion with flying seeds
        var dand = Find(wing, "dandelion");
        if (dand)
        {
            var top = StandTop(dand.position); var seeds = Shown(dand).Where(r => r.name.StartsWith("Seed_Wind_Floating")).ToList();
            foreach (var r in seeds) { Add(root, "Flying Seed", Keep(new BloomShape().Parachute(Vector3.zero, Vector3.up, 1f).Bake("Flying Seed")), r.bounds.center, Quaternion.Euler(0, 0, -24), 0.12f); }
            foreach (var r in Shown(dand)) Hide(r);
            Add(root, "Dandelion", Keep(new BloomShape(8).Dandelion(0.62f).Bake("Dandelion")), new Vector3(dand.position.x - 0.12f, top, dand.position.z), Quaternion.identity, 1f);
        }
        else notes.Add("dandelion");

        // animals: a robin with berries, an ant, and a seedling with its seeds
        var bird = Find(wing, "Bird");
        if (bird)
        {
            float top = StandTop(bird.position); foreach (var r in Shown(bird)) Hide(r);
            var berries = Find(wing, "SeedStand_Animal_Props"); if (berries) foreach (var r in Shown(berries)) Hide(r);
            Add(root, "Robin", Keep(new BloomShape(6).Robin(1f).Bake("Robin")), new Vector3(bird.position.x, top, bird.position.z), Quaternion.Euler(0, 155, 0), 0.5f);
            var ant = Find(wing, "ant");
            if (ant) { foreach (var r in Shown(ant)) Hide(r); Add(root, "Ant", Keep(new BloomShape().Ant(1f).Bake("Ant")), new Vector3(bird.position.x + 0.3f, top, bird.position.z - 0.22f), Quaternion.Euler(0, 100, 0), 0.12f); }
        }
        else notes.Add("Bird");
        var pile = Find(wing, "seeds"); int n = 0;
        if (pile) foreach (var r in Shown(pile).OrderBy(x => x.bounds.center.x))
        {
            var b = r.bounds; var lp = new BloomShape(30 + n);
            for (int i = 0; i < 16; i++) { float a = i * 2.4f, q = Mathf.Sqrt(i / 16f) * 0.9f; lp.SunSeed(0.026f, V(Mathf.Cos(a) * q * b.extents.x, 0.01f + (i < 5 ? 0.014f : 0), Mathf.Sin(a) * q * b.extents.z), Quaternion.Euler(90, i * 57, 0), n == 0 ? BloomCol.SeedDark : BloomCol.Pale, n == 0 ? BloomCol.Sub : BloomCol.Ivory); }
            Hide(r); Add(root, "Seeds " + n, Keep(lp.Bake("Seeds " + n)), new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.identity, 1f); n++;
        }
        var w = Find(wing, "w");
        if (w)
        {
            var rs = Shown(w); if (rs.Count > 0)
            {
                var b = Box(rs); foreach (var r in rs) Hide(r); var lp = new BloomShape(12);
                foreach (var p in new[] { V(0, 0, 0), V(.05f, 0, -.06f), V(-.04f, 0, .06f) }) { float h = p.x == 0 ? .24f : .15f; lp.Bar(p, p + Vector3.up * h, .008f, .006f, BloomCol.Stem).LeafAt(p + Vector3.up * h, 20, 24, h * .55f, h * .3f, BloomCol.Leaf, BloomCol.LeafDark).LeafAt(p + Vector3.up * h, 200, 24, h * .55f, h * .3f, BloomCol.LeafDark, BloomCol.Leaf); }
                Add(root, "Seedling", Keep(lp.Bake("Seedling")), new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.identity, 1f);
            }
        }

        // water: a coconut that floats
        var coco = Find(wing, "Seed_Water_Coconut");
        if (coco && coco.TryGetComponent<Renderer>(out var cr))
        {
            float r = 0.13f; var lp = new BloomShape(9).Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)).Lathe(new[] { 0, -r * 1.12f, r * .5f, -r, r * .9f, -r * .5f, r, 0, r * .86f, r * .55f, r * .42f, r, 0, r * 1.16f }, i => i % 2 == 0 ? BloomCol.WoodDark : BloomCol.Sub, 9).Pop();
            for (int i = 0; i < 3; i++) { float a = i * 2.094f; lp.Rock(.016f, BloomCol.SeedDark, 0f, V(Mathf.Cos(a) * .034f, Mathf.Sin(a) * .034f, -r * 1.06f)); }
            var b = cr.bounds; Hide(cr); Add(root, "Coconut", Keep(lp.Bake("Coconut")), new Vector3(b.center.x, b.min.y + r * 0.62f, b.center.z), Quaternion.Euler(-10, 24, 8), 1f);
        }
        else notes.Add("Seed_Water_Coconut");
    }
    // The top of the shelf at this place
    static float StandTop(Vector3 p)
    {
        var top = wing.Cast<Transform>().Where(t => t.name.StartsWith("Board")).Select(t => t.GetComponent<Renderer>()).Where(r => r && r.bounds.size.y < 0.1f && r.bounds.size.x > 1f && Mathf.Abs(r.bounds.center.x - p.x) < 0.9f && Mathf.Abs(r.bounds.center.z - p.z) < 0.6f).ToList();
        return top.Count > 0 ? top.Max(r => r.bounds.max.y) : p.y;
    }

    // ------------------------------------------------------------------ labelling game: the grey discs become little cream tag holders with a sage edge
    static void LabelHolders()
    {
        var labels = Object.FindFirstObjectByType<LabelSocketChecker>(FindObjectsInactive.Include); if (!labels) { notes.Add("label game"); return; }
        old.labels = labels; old.emptyColor = labels.emptyColor; old.indicators = labels.slots.Select(s => s.indicator).ToArray();
        const float w = .19f, h = .088f, e = .014f, z = .014f;
        var edge = new BloomShape(); foreach (int s in new[] { -1, 1 }) edge.Slab(w, e, .018f, BloomCol.White, .004f, V(0, s * (h - e) / 2 - e / 2, z)).Slab(e, h - e * 2, .018f, BloomCol.White, .004f, V(s * (w - e) / 2, -h / 2 + e, z));
        var edgeMesh = Keep(edge.Bake("Tag Holder Edge")); var back = Keep(new BloomShape().Slab(w - e, h - e, .008f, BloomCol.Ivory, .002f, V(0, -(h - e) / 2, z + .004f)).Bake("Tag Holder"));
        foreach (var slot in labels.slots)
        {
            if (!slot.socket) continue; var t = slot.socket.transform; if (slot.indicator) Hide(slot.indicator);
            slot.indicator = Add(t, "Tag Holder Edge", edgeMesh, t.position, t.rotation, 1f, Plain("White", Color.white));      // this one turns green or red
            Add(t, "Tag Holder", back, t.position, t.rotation, 1f);
        }
        ColorUtility.TryParseHtmlString("#93B5A6", out labels.emptyColor); Touch(labels);
        WingBTagGameTool.Dress(labels, wing);           // the "?" on empty holders, see 1i
    }

    static void HideStrays()
    {
        foreach (Transform t in wing) if (t.name.StartsWith("Person Reference") && t.TryGetComponent<Renderer>(out var r)) Hide(r);     // the grey measuring block
    }

    // ------------------------------------------------------------------ materials. Left: the old one (folder/name). Right: the new one.
    static Dictionary<string, Material> Looks()
    {
        Material C(string n) => Load(WingC + n + ".mat"); Material P(BloomCol c) => Plain(c.ToString(), Hex[c]);
        Material frame = C("Level3/M_Nursery_Frame"), sage = C("Level3/M_Nursery_Frame_SageTrim"), wood = C("Level3/M_Nursery_Wood"), dark = C("Level3/M_Nursery_Wood1"), hive = C("Level3/M_Nursery_HivePaintedWood1"), soil = C("M_Soil"), lawn = C("Level3/M_Nursery_Lawn");
        var m = new Dictionary<string, Material>
        {
            { "_Shared/Frame", frame }, { "_Shared/Frame Secondary", sage }, { "_Shared/Glass", C("M_Glass") }, { "_Shared/Floor", P(BloomCol.Ivory) }, { "Floor/New Material", Floor() },
            { "WingA_Photosynthesis/Board", wood }, { "WoodFlloor/New Material", wood }, { "WoodFlloor/WoodFloor007_1K-PNG_Color", wood }, { "Plank/New Material", wood }, { "Bench Wood/Wood096_1K-JPG_Color", wood }, { "Dirt/Ground048_1K-PNG_Color", soil },
            { "WingB/M_EaselWood", dark }, { "WingB/M_BeeSignWood", dark }, { "WingB/M_PanelStandMetal", dark }, { "WingB/M_PanelFrameWood", sage }, { "Interactive/M_Int_Wood", dark }, { "Interactive/M_Int_HudWood", dark },
            { "Bench Wood/M_HivePaintedWood", hive }, { "Bench Wood/M_HivePaintedWood 1", dark }, { "Metal/Metal", P(BloomCol.Frame) },
            { "Dirt/New Material", soil }, { "Grass/New Material", lawn }, { "Sand/Sand", P(BloomCol.Sand) }, { "Water/Water", P(BloomCol.Water) }, { "Stone/New Material", P(BloomCol.Gravel) }, { "WingB/Flower_Bed", wood },
            { "WingB/New Material", P(BloomCol.Ivory) }, { "WingB/M_ButterflyBody", P(BloomCol.Dark) }, { "Interactive/M_Int_Reset", P(BloomCol.Terra) }, { "Interactive/M_Int_Line", P(BloomCol.WoodDark) },
            { "Interactive/M_Int_Ovule", P(BloomCol.Tomato) }, { "Interactive/M_Int_Seed", P(BloomCol.SeedDark) },
        };
        foreach (var n in new[] { "Panel_FlowerParts", "Panel_FlowerToSeed", "Panel_Pollination", "Panel_Pollinators", "Poster_SeedAnimal", "Poster_SeedWater", "Poster_SeedWind" }) m["WingB/M_" + n] = Picture(n);
        return m;
    }

    static void Swaps()
    {
        var looks = Looks(); var places = new List<Transform> { wing };
        var frame = Top("Frame"); if (frame) places.Add(frame.transform); else notes.Add("Frame"); var porch = GameObject.Find("TestPorch");
        Swap(places, looks);
        if (porch && porch.TryGetComponent<Renderer>(out var pr)) { swapped.Add(new BloomOldLook.Swap { renderer = pr, materials = pr.sharedMaterials }); pr.sharedMaterials = new[] { looks["_Shared/Floor"] }; }
    }
    static void Swap(List<Transform> places, Dictionary<string, Material> looks, Transform leave = null)
    {
        foreach (var r in places.SelectMany(p => p.GetComponentsInChildren<Renderer>(true)))
        {
            if (hidden.Contains(r) || r.transform.IsChildOf(root) || r.GetComponent<TMP_Text>() || leave && r.transform.IsChildOf(leave)) continue;
            var was = r.sharedMaterials; var now = was.ToArray(); bool changed = false;
            for (int i = 0; i < now.Length; i++) if (now[i] && looks.TryGetValue(Key(now[i]), out var m) && m) { now[i] = m; changed = true; }
            if (changed) { swapped.Add(new BloomOldLook.Swap { renderer = r, materials = was }); r.sharedMaterials = now; Touch(r); }
        }
    }

    // "Floor/New Material": the folder tells the many "New Material" files apart
    static string Key(Material m)
    {
        if (!m) return ""; string path = AssetDatabase.GetAssetPath(m); if (string.IsNullOrEmpty(path)) return m.name;
        var bits = path.Split('/'); string dir = bits.Length > 1 ? bits[bits.Length - 2] : "";
        if (dir == "Materials" && bits.Length > 2) dir = bits[bits.Length - 3] == "WingB_Pollination" ? "WingB" : bits[bits.Length - 3];
        return dir + "/" + Path.GetFileNameWithoutExtension(path);
    }

    static readonly Dictionary<BloomCol, string> Hex = new Dictionary<BloomCol, string>
    {
        { BloomCol.Ivory, "#F3EEDD" }, { BloomCol.Frame, "#A9BFB4" }, { BloomCol.WoodDark, "#7C5034" }, { BloomCol.Terra, "#C4633C" }, { BloomCol.Gravel, "#A8A08F" }, { BloomCol.Sand, "#E0C489" }, { BloomCol.Water, "#49A9CF" },
        { BloomCol.Dark, "#2C3F3A" }, { BloomCol.SeedDark, "#2B2624" }, { BloomCol.Tomato, "#F0DDAA" }
    };
    static Material Plain(string name, string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return Plain(name, c); }
    static Material Plain(string name, Color c) => Mat("M_B_" + name, () => new Material(Shader.Find("Universal Render Pipeline/Simple Lit")), m =>
    {
        m.SetColor("_BaseColor", c); m.SetColor("_SpecColor", Color.black);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.001f, .001f, .001f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;     // so it can glow when pointed at
    });
    // Wing B's floor pattern is counted per metre, Wing C's per floor, so the same tiles need another size here
    static Material Floor() => Mat("M_B_Floor", () => new Material(Load(WingC + "M_Floor.mat")), m => { foreach (var n in new[] { "_BaseMap", "_BumpMap" }) m.SetTextureScale(n, new Vector2(0.25f, 0.2f)); });
    static Material Picture(string name)
    {
        var from = Load(WingB + "Materials/M_" + name + ".mat"); var pic = AssetDatabase.LoadAssetAtPath<Texture2D>(PicDir + name + ".png");
        return from && pic ? Mat("M_B_" + name, () => new Material(from), m => m.SetTexture("_BaseMap", pic)) : null;
    }
    static Material Mat(string name, System.Func<Material> make, System.Action<Material> setup)
    {
        string path = MatDir + name + ".mat"; var m = Load(path);
        if (!m) { m = make(); AssetDatabase.CreateAsset(m, path); }
        setup(m); EditorUtility.SetDirty(m); return m;
    }

    // ------------------------------------------------------------------ Wing C's warm light, for this scene only
    static void RememberLight()
    {
        old.sky = RenderSettings.skybox; old.ambientMode = RenderSettings.ambientMode; old.ambientIntensity = RenderSettings.ambientIntensity; old.ambientSky = RenderSettings.ambientSkyColor; old.ambientEquator = RenderSettings.ambientEquatorColor; old.ambientGround = RenderSettings.ambientGroundColor;
        old.fog = RenderSettings.fog; old.fogMode = RenderSettings.fogMode; old.fogDensity = RenderSettings.fogDensity; old.fogColor = RenderSettings.fogColor;
        var sun = Sun(); if (sun) { old.sun = sun; old.sunColor = sun.color; old.sunIntensity = sun.intensity; old.sunShadow = sun.shadowStrength; old.sunTurn = sun.transform.rotation; }
    }
    static Light Sun() => Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional && l.gameObject.scene == wing.gameObject.scene);
    static void Light() { var frame = Top("Frame"); Light(frame ? frame.transform.position : wing.position); }
    static void Light(Vector3 c)
    {
        var sun = Sun();
        if (sun)
        {
            sun.color = new Color(1f, .86f, .66f); sun.intensity = 1.35f; sun.shadowStrength = .75f; sun.transform.rotation = Quaternion.Euler(38, 222, 0); Touch(sun); Touch(sun.transform);
        }
        RenderSettings.skybox = Load(WingC + "Level3/M_Nursery_Evening_Sky.mat"); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientIntensity = 1f;
        RenderSettings.ambientSkyColor = new Color(.66f, .67f, .66f); RenderSettings.ambientEquatorColor = new Color(.60f, .55f, .47f); RenderSettings.ambientGroundColor = new Color(.42f, .36f, .28f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .012f; RenderSettings.fogColor = new Color(.93f, .84f, .70f);
        DynamicGI.UpdateEnvironment();

        // grass outside the glass. It stands next to WingB_Root, not in it, so it does not go along when the wings are merged.
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane); g.name = Grass; Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.position = new Vector3(c.x, 0.07f, c.z); g.transform.localScale = new Vector3(14, 1, 14); g.GetComponent<Renderer>().sharedMaterial = Load(WingC + "Level3/M_Nursery_Lawn.mat"); added.Add(g);
    }

    // ------------------------------------------------------------------ helpers
    static IEnumerable<string> Needed()
    {
        foreach (var n in new[] { "Palette", "Frame", "Frame_SageTrim", "Wood", "Wood1", "HivePaintedWood1", "Lawn", "Evening_Sky" }) yield return WingC + "Level3/M_Nursery_" + n + ".mat";
        yield return WingC + "M_Floor.mat"; yield return WingC + "M_Glass.mat"; yield return WingC + "M_Soil.mat"; yield return PicDir + "Panel_FlowerParts.png";
    }
    static GameObject Top(string name) => wing.gameObject.scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);       // only the big one, not a small part with the same name
    static void Say(string text) => EditorUtility.DisplayDialog("Bloom Lab", text, "OK");
    static Material Load(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);
    static Transform Find(Transform t, string name) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    static Vector3 Middle(IEnumerable<Vector3> v) { Vector3 s = Vector3.zero; int n = 0; foreach (var p in v) { s += p; n++; } return n > 0 ? s / n : s; }

    // Everything of an old item that can be seen now (no texts, no particles), or only the pieces whose name starts like this
    static List<Renderer> Shown(Transform t, string start = "") => t.GetComponentsInChildren<Renderer>(true)
        .Where(r => r && r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && !hidden.Contains(r) && r.name.StartsWith(start) && !r.GetComponent<TMP_Text>() && !added.Contains(r.gameObject)).ToList();
    static Bounds Box(List<Renderer> rs) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
    static List<Vector3> Points(List<Renderer> rs)
    {
        var l = new List<Vector3>();
        foreach (var r in rs) { var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh && f.sharedMesh.isReadable) l.AddRange(f.sharedMesh.vertices.Select(v => r.transform.TransformPoint(v))); }
        return l;
    }
    static long Triangles(Renderer r)
    {
        var f = r.GetComponent<MeshFilter>(); var m = r is SkinnedMeshRenderer s ? s.sharedMesh : f ? f.sharedMesh : null; long n = 0;
        if (m) for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; return n;
    }
    static bool Imported(Renderer r)
    {
        var f = r.GetComponent<MeshFilter>(); var m = r is SkinnedMeshRenderer s ? s.sharedMesh : f ? f.sharedMesh : null; string p = m ? AssetDatabase.GetAssetPath(m).ToLowerInvariant() : "";
        return p.EndsWith(".glb") || p.EndsWith(".fbx");
    }
    // Tells Unity that this was changed, also when it is part of a prefab or an imported model
    static void Touch(Object o) { EditorUtility.SetDirty(o); if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o); }
    static void Hide(Renderer r) { if (!r || !hidden.Add(r)) return; r.enabled = false; Touch(r); }
    static Mesh Keep(Mesh m) { meshes.Add(m); return m; }
    static void Replace(Transform parent, string name, BloomShape lp, Vector3 at, List<Renderer> instead) { foreach (var r in instead) Hide(r); Add(parent, name + " Low Poly", Keep(lp.Bake(name)), at, Quaternion.identity, 1f); }
    static MeshRenderer Add(Transform parent, string name, Mesh mesh, Vector3 at, Quaternion turn, float size, Material mat = null)
    {
        var g = new GameObject(name); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = Vector3.one * size;
        g.transform.SetParent(parent, true); g.layer = parent.gameObject.layer; added.Add(g);
        g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat ? mat : palette; return r;
    }
    static void SaveMeshes(string file)
    {
        var used = new HashSet<string>(); Mesh first = null;
        foreach (var m in meshes)
        {
            string name = m.name; for (int i = 2; !used.Add(m.name); i++) m.name = name + " " + i;
            if (!first) { first = m; AssetDatabase.CreateAsset(m, file); } else AssetDatabase.AddObjectToAsset(m, file);
        }
    }
}
