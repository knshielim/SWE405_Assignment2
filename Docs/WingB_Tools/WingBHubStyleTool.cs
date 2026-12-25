using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WingBLook;
using static WingBLook.BloomShape;

// Menu: Bloom Lab > 2a, 2b, 2c and 2d. Gives the central hub the same look as Wing B and Wing C: low poly fountain, plants, pots and baskets,
// the same floor tiles, frame, wood and warm light.
// 2c moves the three wing gates into the doorways. It is separate from the look, so 2a and 2b don't touch the gates.
// 2d makes the wing doors swing open in Play mode while their wing is open (see WingDoor).
// Works only in the Hub scene. The shared Hub prefab, the welcome sign and all scripts stay as they are.
// The old items are switched off, not deleted, so 2b can put them back. Safe to run again.
public static partial class WingBItemStyleTool
{
    const string HubMeshFile = WingB + "Models/Hub_LowPolyMeshes.asset";
    const float Ground = 0.1f;          // the top of the hub floor

    [MenuItem("Bloom Lab/2a. Match The Hub To Wing C (low poly)")]
    static void MatchHub()
    {
        if (!HubReady()) return;
        string missing = Needed().Concat(HubPictures.Values.Select(n => PicDir + n + ".png")).FirstOrDefault(p => !AssetDatabase.LoadMainAssetAtPath(p));
        if (missing != null) { Say("Missing file:\n" + missing + "\n\nNothing was changed."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This gives the central hub the low poly look of Wing B and Wing C.\n\nDid you save and commit in GitHub Desktop first?", "Yes, do it", "Cancel")) return;

        var before = Saved();
        if (before) PutBack(before);

        hidden.Clear(); added.Clear(); meshes.Clear(); swapped.Clear(); notes.Clear();
        AssetDatabase.DeleteAsset(HubMeshFile);
        Directory.CreateDirectory(MatDir); AssetDatabase.Refresh();
        palette = Load(WingC + "Level3/M_Nursery_Palette.mat");
        root = new GameObject("Hub_LowPoly").transform;
        old = root.gameObject.AddComponent<BloomOldLook>();

        RememberLight();
        try
        {
            Fountain();
            FlowerRing();
            HubPots();
            Baskets();
            Planter();
            Bolts();
            Floors();
            Swap(HubPlaces(), HubLooks(), Find(wing, "Welcome_Sign"));      // last: everything that is still switched on gets Wing C's materials. The welcome sign stays exactly as it is.
            Light(Vector3.zero);
            SaveMeshes(HubMeshFile);
        }
        catch (System.Exception e)
        {
            Remember(); PutBack(old); Debug.LogException(e);
            Say("Something went wrong, so the old hub was put back. Send me the red error in the Console.");
            return;
        }
        Remember();
        Touch(old);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        AssetDatabase.SaveAssets();
        long was = hidden.Sum(Triangles), now = added.Sum(g => g.GetComponentsInChildren<MeshRenderer>(true).Sum(Triangles));
        Say($"Done.\n\n{hidden.Count} old items switched off: {was:N0} triangles.\nNew low poly items: {now:N0} triangles.\n{old.swaps.Length} things got Wing C's materials."
            + (notes.Count > 0 ? "\n\nNot found, so skipped:\n" + string.Join("\n", notes) : "") + "\n\nLook around, press Play to test, then Ctrl+S.\nDon't like it? Bloom Lab > 2b puts the old hub back.");
    }

    [MenuItem("Bloom Lab/2b. Put My Old Hub Back")]
    static void HubBack()
    {
        if (!HubReady()) return;
        var o = Saved();
        if (!o) { Say("The hub was not changed, so there is nothing to put back."); return; }
        PutBack(o);
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene);
        Say("The old hub is back. Press Ctrl+S to keep it like this.");
    }

    // The gates stood 2 m inside the hub. This puts each one in the porch just behind its door, on the wing side, and makes the glass fit the porch.
    // The wing area follows the gate (see WingGate). Running "2. Set Up Hub" again puts the gates back at 4 m, so run this after it.
    [MenuItem("Bloom Lab/2c. Move The Gates To The Doors")]
    static void GatesToDoors()
    {
        if (!HubReady()) return;
        const float behindDoor = 0.35f, porchWidth = 1.8f, porchHeight = 2.5f;
        var plan = GatesAndDoors();
        if (plan == null) return;

        Undo.SetCurrentGroupName("Move gates to doors");
        foreach (var (gate, glassDoor) in plan)
        {
            var t = gate.transform; var glass = gate.blocker.transform;
            Undo.RecordObject(t, "Move gates to doors"); Undo.RecordObject(glass, "Move gates to doors");
            var p = glassDoor.bounds.center - t.forward * behindDoor;
            t.position = V(p.x, 1.4f, p.z);
            glass.localScale = V(porchWidth, porchHeight, .05f);
            glass.localPosition = V(0, Ground + porchHeight / 2 - 1.4f, 0);
        }
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene);
        Say($"Done. {plan.Count} gates moved to their doors.\n\nIn Play mode they only appear while a wing is locked. Press Ctrl+S to keep this, or Ctrl+Z to undo.");
    }

    // Each wing door gets a WingDoor on its gate. The door swings into the hub, away from a player inside the wing.
    [MenuItem("Bloom Lab/2d. Make The Wing Doors Swing Open")]
    static void DoorsSwing()
    {
        if (!HubReady()) return;
        var plan = GatesAndDoors();
        if (plan == null) return;
        foreach (var (gate, glassDoor) in plan)
            if (!glassDoor.transform.parent || !glassDoor.transform.parent.parent) { Say($"The door for {gate.name} has different parts than I expected.\n\nNothing was changed."); return; }

        Undo.SetCurrentGroupName("Make doors swing");
        foreach (var (gate, glassDoor) in plan)
        {
            Transform leaf = glassDoor.transform.parent, porch = leaf.parent;
            // The green panel at the bottom of the doorway is a separate object beside the door, so it has to swing too
            var opening = glassDoor.bounds;
            var parts = new List<Transform> { leaf };
            parts.AddRange(porch.GetComponentsInChildren<Renderer>(true).Where(r => r.transform.parent == porch && (Flat(r.bounds.center - opening.center)).magnitude < .1f && r.bounds.max.y < opening.max.y).Select(r => r.transform));

            Vector3 toHub = gate.transform.forward, side = gate.transform.right;
            var all = parts.SelectMany(p => p.GetComponentsInChildren<Renderer>(true)).Select(r => r.bounds).ToList();
            float hubFace = all.Max(b => Reach(b, toHub)), edge = Reach(opening, side);
            var pivot = toHub * hubFace + side * edge;      // the corner of the door on the hub side, so it opens clear of the frame

            var door = gate.GetComponent<WingDoor>();
            if (!door) door = Undo.AddComponent<WingDoor>(gate.gameObject);
            Undo.RecordObject(door, "Make doors swing"); Undo.RecordObject(gate, "Make doors swing");
            door.parts = parts.ToArray();
            door.porch = porch;
            door.hinge = porch.InverseTransformPoint(V(pivot.x, Ground, pivot.z));
            door.openAngle = 90f * Mathf.Sign(Vector3.Dot(Vector3.Cross(-side, toHub), Vector3.up));
            gate.door = door;
            EditorUtility.SetDirty(door); EditorUtility.SetDirty(gate);
        }
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene);
        Say($"Done. {plan.Count} doors will swing open in Play mode.\n\nThey look shut here. Press Play to see them open, then stop Play and press Ctrl+S.");
    }

    // How far a box reaches in a direction along the floor
    static float Reach(Bounds b, Vector3 d) => Vector3.Dot(b.center, d) + Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;

    // Every gate with the glass of its own door. Null (after saying why) if one can't be matched.
    static List<(WingGate gate, Renderer glassDoor)> GatesAndDoors()
    {
        var roots = wing.gameObject.scene.GetRootGameObjects();
        var doors = roots.Where(g => g.name.StartsWith("Frame")).SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).Where(r => r.name == "Glass Door").ToList();
        var plan = new List<(WingGate, Renderer)>();
        foreach (var gate in roots.SelectMany(g => g.GetComponentsInChildren<WingGate>(true)))
        {
            // gate +Z looks at the hub, so its door is the one straight behind it
            var near = doors.Where(d => Vector3.Angle(-gate.transform.forward, Flat(d.bounds.center)) < 30f).ToList();
            if (near.Count != 1 || !gate.blocker) { Say($"I could not find the door for {gate.name}.\n\nNothing was changed."); return null; }
            plan.Add((gate, near[0]));
        }
        if (plan.Count == 0) { Say("There are no gates in this scene. Run Bloom Lab > 2. Set Up Hub first."); return null; }
        return plan;
    }

    static bool HubReady()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return false; }
        var scene = EditorSceneManager.GetActiveScene();
        var g = scene.name == "Hub" ? scene.GetRootGameObjects().FirstOrDefault(x => x.name == "Hub" && Find(x.transform, "Fountain")) : null;
        if (!g) { Say("Open the Hub scene first (Assets/_Greenhouse/WingB_Pollination/Scenes)."); return false; }
        wing = g.transform; return true;
    }

    // The hub and the wing fronts around it. Not the gates, the pop-up or the VR player.
    static List<Transform> HubPlaces() => wing.gameObject.scene.GetRootGameObjects().Where(g => g.transform == wing || g.name.StartsWith("Frame") || g.name == "Entrance_Sign").Select(g => g.transform).ToList();

    static Vector3 Around(float degrees, float r, float y = 0f) => V(Mathf.Cos(degrees * Mathf.Deg2Rad) * r, y, Mathf.Sin(degrees * Mathf.Deg2Rad) * r);
    // The direct child with exactly this name: the plants inside have parts with similar names
    static Renderer Piece(Transform t, string name) { var c = t.Find(name); return c ? c.GetComponent<Renderer>() : null; }
    static void HideAll(Transform t) { foreach (var r in Shown(t)) Hide(r); }

    // ------------------------------------------------------------------ fountain: three bowls with the sizes of the old one
    static void Fountain()
    {
        var f = Find(wing, "Fountain"); HideAll(f);
        var lp = new BloomShape(11);
        // big basin
        lp.Lathe(new[] { 0, 0, 1.22f, 0, 1.22f, .08f, 1.14f, .12f, 1.16f, .3f, 1.3f, .36f, 1.3f, .47f, 1.24f, .51f, 1.1f, .51f, 1.06f, .45f, 1.06f, .3f, 0, .3f },
            i => i <= 2 ? BloomCol.GravelDark : i <= 4 ? BloomCol.GravelLight : i <= 8 ? BloomCol.Ivory : BloomCol.Gravel, 10);
        lp.Lathe(new[] { 1.08f, .4f, 0, .405f }, BloomCol.Water, 10);
        // middle bowl on its column
        lp.Lathe(new[] { .44f, .3f, .44f, .5f, .32f, .58f, .27f, .95f, .36f, 1.04f, .36f, 1.1f }, i => i == 1 || i == 4 ? BloomCol.Ivory : BloomCol.GravelLight, 8);
        lp.Lathe(new[] { 0, 1.08f, .3f, 1.08f, .52f, 1.26f, .62f, 1.4f, .62f, 1.5f, .57f, 1.53f, .5f, 1.53f, .46f, 1.42f, 0, 1.42f }, i => i >= 3 && i <= 5 ? BloomCol.Ivory : BloomCol.GravelLight, 10);
        lp.Lathe(new[] { .485f, 1.47f, 0, 1.475f }, BloomCol.Water, 10);
        // small bowl and the top
        lp.Lathe(new[] { .2f, 1.42f, .2f, 1.54f, .13f, 1.6f, .12f, 1.9f, .18f, 1.98f }, i => i == 1 ? BloomCol.Ivory : BloomCol.GravelLight, 8);
        lp.Lathe(new[] { 0, 1.97f, .16f, 1.97f, .27f, 2.07f, .32f, 2.15f, .32f, 2.21f, .29f, 2.23f, .25f, 2.23f, .23f, 2.16f, 0, 2.16f }, i => i >= 3 && i <= 5 ? BloomCol.Ivory : BloomCol.GravelLight, 8);
        lp.Lathe(new[] { .24f, 2.19f, 0, 2.195f }, BloomCol.Water, 8);
        lp.Lathe(new[] { .09f, 2.16f, .06f, 2.32f, .12f, 2.38f, .13f, 2.45f, .05f, 2.52f, 0, 2.6f }, i => i == 0 ? BloomCol.GravelLight : BloomCol.Ivory, 8);
        // water that falls from bowl to bowl
        for (int i = 0; i < 4; i++)
        {
            float a = 45 + i * 90;
            lp.Tube(new[] { Around(a, .5f, 1.5f), Around(a, .67f, 1.53f), Around(a, .78f, 1.2f), Around(a, .84f, .41f) }, .026f, .045f, BloomCol.Water, 5, 7);
            lp.Tube(new[] { Around(a + 45, .24f, 2.2f), Around(a + 45, .345f, 2.23f), Around(a + 45, .39f, 1.95f), Around(a + 45, .41f, 1.48f) }, .016f, .027f, BloomCol.Water, 5, 6);
            lp.Lathe(new[] { .15f, .403f, .1f, .425f, 0, .43f }, BloomCol.Ivory, 7, Around(a, .84f));                       // foam
        }
        // water lilies
        foreach (var (a, r, s) in new[] { (12f, .84f, .11f), (28f, .96f, .07f), (118f, .82f, .1f), (205f, .9f, .11f), (222f, .77f, .07f), (300f, .86f, .1f) })
        {
            lp.Lathe(new[] { s, .408f, s * .9f, .42f, 0, .416f }, s > .08f ? BloomCol.Leaf : BloomCol.LeafDark, 7, Around(a, r));
            if (s > .105f) for (int k = 0; k < 6; k++) { var p = Around(a, r, .42f); lp.Blade(p, p + Around(k * 60, .05f, .05f), .04f, BloomCol.Pink, BloomCol.Coral, .1f, .05f); }
        }
        Add(root, "Fountain Low Poly", Keep(lp.Bake("Fountain")), new Vector3(f.position.x, Ground, f.position.z), Quaternion.identity, 1f);
    }

    // ------------------------------------------------------------------ flower ring, its stone edge and the path around it
    static void FlowerRing()
    {
        var garden = Find(wing, "HubGarden_Root"); if (!garden) { notes.Add("HubGarden_Root"); return; }
        foreach (var n in new[] { "Hub_FlowerRing_Edge", "Hub_FlowerRing_Soil", "Hub_StonePath_Ring" }) foreach (var r in Shown(garden, n)) Hide(r);
        var plants = garden.Find("Hub_FlowerRing_Plants"); var pots = plants ? plants.Cast<Transform>().Where(t => t.name.StartsWith("RingPot_")).ToList() : new List<Transform>();
        if (plants)
        {
            int k = 0;
            foreach (var p in pots) { PottedPlant("Ring " + p.name, p, k, k % 3 == 0 ? 3 : k % 3); k++; }
            HideAll(plants);
        }

        Vector3 c = new Vector3(garden.position.x, Ground, garden.position.z);
        var stone = new BloomShape(31);
        stone.Lathe(new[] { 2.76f, 0, 2.76f, .008f, 2.3f, .008f }, BloomCol.GravelDark, 40);
        stone.Lathe(new[] { 2.28f, .08f, 2.1f, .13f, 1.5f, .13f, 1.2f, .07f }, BloomCol.Soil, 28);
        var tones = new[] { BloomCol.GravelLight, BloomCol.Ivory, BloomCol.Gravel, BloomCol.GravelLight, BloomCol.Pale };
        for (int i = 0; i < 32; i++) stone.Push(Around(i * 11.25f, 2.3f), -(i * 11.25f + 90)).Slab(.435f, stone.Rnd(.17f, .2f), .13f, tones[i % 5], .015f).Pop();
        for (int i = 0; i < 24; i++) stone.Push(Around(i * 15f + 4, 2.56f), -(i * 15f + 94)).Slab(.63f, .022f, .34f, tones[(i * 3 + 1) % 5], .008f).Pop();
        Add(root, "Flower Ring Stones", Keep(stone.Bake("Flower Ring Stones")), c, Quaternion.identity, 1f);

        var lp = new BloomShape(32); const int count = 60;
        for (int i = 0; i < count; i++)
        {
            float a = i * 360f / count + lp.Rnd(-2, 2), r = i % 2 == 0 ? lp.Rnd(1.98f, 2.1f) : lp.Rnd(1.5f, 1.68f); var at = Around(a, r, .12f);
            if (pots.Any(p => Flat(p.position - c - at).magnitude < .24f)) continue;
            lp.Push(at, lp.Rnd(0, 360)); Bloom(lp, i, i % 2 == 0 ? .85f : 1.1f); lp.Pop();
            lp.Push(Around(a + 3, i % 2 == 0 ? 1.58f : 2.04f, .12f)); if (i % 10 == 5) Bush(lp, .34f); else lp.Tuft(lp.Rnd(.2f, .28f), 6); lp.Pop();
            if (i % 4 == 1) lp.Rock(V(.05f, .03f, .04f) * lp.Rnd(.8f, 1.4f), i % 8 == 1 ? BloomCol.GravelLight : BloomCol.Sub, .14f, Around(a - 4, 1.84f, .135f));
        }
        Add(root, "Flower Ring Flowers", Keep(lp.Bake("Flower Ring Flowers")), c, Quaternion.identity, 1f);
    }

    // The same flowers as in Wing B's beds
    static void Bloom(BloomShape lp, int i, float size)
    {
        switch (i % 6)
        {
            case 0: lp.Tulip(lp.Rnd(.32f, .4f) * size, BloomCol.Pink, BloomCol.Coral); break;
            case 1: lp.Daisy(lp.Rnd(.3f, .38f) * size, .085f, BloomCol.Lavender, BloomCol.Pink, BloomCol.Petal); break;
            case 2: lp.Tulip(lp.Rnd(.3f, .38f) * size, BloomCol.Petal, BloomCol.PetalDeep); break;
            case 3: lp.Sunflower(lp.Rnd(.44f, .54f) * size); break;
            case 4: lp.Daisy(lp.Rnd(.28f, .36f) * size, .09f, BloomCol.Coral, BloomCol.Pink, BloomCol.Disc, 7); break;
            default: lp.Daisy(lp.Rnd(.3f, .36f) * size, .08f, BloomCol.Tomato, BloomCol.Ivory, BloomCol.Petal); break;
        }
    }

    // ------------------------------------------------------------------ pots in the corners, next to the benches and in the ring
    static void HubPots()
    {
        var holder = Find(wing, "Hub_PottedPlants"); if (!holder) { notes.Add("Hub_PottedPlants"); return; }
        int n = 0;
        foreach (Transform p in holder) { PottedPlant(p.name, p, n, n % 4); n++; }
        HideAll(holder);
    }
    static void PottedPlant(string name, Transform holder, int n, int plant)
    {
        var pot = Piece(holder, "Pot"); if (!pot) return;
        var bodies = new[] { BloomCol.Terra, BloomCol.Ivory, BloomCol.Glaze, BloomCol.TerraDark, BloomCol.Sage, BloomCol.Ochre }; var rims = new[] { BloomCol.TerraDark, BloomCol.Terra, BloomCol.Teal, BloomCol.Terra, BloomCol.Ivory, BloomCol.Terra };
        var b = pot.bounds; b.size = b.size * 1.15f; b.center += Vector3.up * (pot.bounds.min.y - b.min.y); int shape = n % 4;
        PotAt(name, b, shape, bodies[n % 6], rims[n % 6], 0, n);
        float h = b.size.y; var lp = new BloomShape(n + 70);
        if (plant == 0) Bush(lp, h * 2f);
        else if (plant == 1) for (int i = 0; i < 5; i++) { lp.Push(Around(i * 72, b.size.x * .2f), i * 72); lp.Daisy(h * lp.Rnd(1f, 1.4f), h * .3f, n % 2 == 0 ? BloomCol.Pink : BloomCol.Lavender, BloomCol.Coral, BloomCol.Petal, 8); lp.Pop(); }
        else if (plant == 2) for (int i = 0; i < 4; i++) { lp.Push(Around(i * 90, b.size.x * .18f), i * 90); lp.Tulip(h * lp.Rnd(1.1f, 1.5f), n % 2 == 0 ? BloomCol.Coral : BloomCol.Petal, BloomCol.PetalDeep); lp.Pop(); }
        else { lp.Sunflower(h * 2.2f); lp.Tuft(h * .7f, 7); }
        Add(root, name + " Plant", Keep(lp.Bake(name + " Plant")), new Vector3(b.center.x, b.min.y + (PotSoil[shape] + .01f) * h / PotHeight[shape], b.center.z), Quaternion.Euler(0, FaceMiddle(b.center), 0), 1f);
    }
    // Flowers look along -Z: turn them so that they look at the fountain
    static float FaceMiddle(Vector3 p) => Quaternion.LookRotation(Flat(p).sqrMagnitude < .01f ? Vector3.forward : Flat(p), Vector3.up).eulerAngles.y;
    // Big leaves on stems, instead of the realistic house plants
    static void Bush(BloomShape lp, float h)
    {
        for (int i = 0; i < 9; i++)
        {
            float a = i * 137.5f, up = Mathf.Lerp(.85f, .3f, i / 8f) * h; var top = Around(a, h * Mathf.Lerp(.1f, .3f, i / 8f), up);
            lp.Bar(Vector3.zero, top, h * .014f, h * .01f, BloomCol.Stem, 4); lp.LeafAt(top, -a, i < 3 ? 35 : 12, h * .42f, h * .24f, i % 3 == 0 ? BloomCol.LeafDark : BloomCol.Leaf, i % 3 == 0 ? BloomCol.Leaf : BloomCol.LeafDark);
        }
    }

    // ------------------------------------------------------------------ hanging baskets
    static void Baskets()
    {
        var holder = Find(wing, "Hub_HangingBaskets"); if (!holder) { notes.Add("Hub_HangingBaskets"); return; }
        int n = 0;
        foreach (Transform t in holder)
        {
            var bowl = Piece(t, "Basket"); var ropes = Shown(t, "Rope_"); if (!bowl || ropes.Count == 0) continue;
            var b = bowl.bounds; var at = new Vector3(b.center.x, b.min.y, b.center.z); float top = ropes.Max(r => r.bounds.max.y) - at.y;
            var lp = new BloomShape(80 + n);
            lp.Lathe(new[] { 0, 0, .1f, 0, .19f, .07f, .235f, .17f, .25f, .17f, .25f, .205f, .215f, .205f, .2f, .17f }, i => i >= 3 && i <= 5 ? BloomCol.WoodDark : BloomCol.Wood, 9).Lathe(new[] { .21f, .175f, 0, .2f }, BloomCol.Soil, 8);
            for (int k = 0; k < 3; k++) lp.Bar(Around(k * 120, .235f, .19f), V(0, top, 0), .006f, .006f, BloomCol.WoodDark, 4);
            for (int k = 0; k < 6; k++) { lp.Push(Around(k * 60 + 20, .1f, .18f), k * 60); if (k % 2 == 0) lp.Daisy(.17f, .075f, new[] { BloomCol.Pink, BloomCol.Lavender, BloomCol.Coral }[n % 3], BloomCol.Ivory, BloomCol.Petal, 8); else lp.Tuft(.17f, 5); lp.Pop(); }
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60 + n * 17, drop = lp.Rnd(.2f, .42f); var pts = new[] { Around(a, .18f, .2f), Around(a, .27f, .2f), Around(a, .29f, .2f - drop) };
                lp.Tube(pts, .007f, .005f, BloomCol.Stem, 4, 5);
                for (int j = 0; j < 4; j++) lp.LeafAt(Vector3.Lerp(pts[1], pts[2], j / 3f), -a + (j % 2 == 0 ? 50 : -50), -25, .09f, .055f, j % 2 == 0 ? BloomCol.Leaf : BloomCol.LeafDark, BloomCol.LeafDark);
            }
            HideAll(t); Add(root, "Hanging Basket " + n, Keep(lp.Bake("Hanging Basket " + n)), at, Quaternion.identity, 1f); n++;
        }
    }

    // ------------------------------------------------------------------ the wooden planter near the entrance: the box stays, the flowers are new
    static void Planter()
    {
        var p = Find(wing, "Hub_WelcomePlanter"); if (!p) { notes.Add("Hub_WelcomePlanter"); return; }
        foreach (var r in Shown(p).Where(r => !r.name.StartsWith("Planter_"))) Hide(r);
        var soil = Shown(p, "Planter_Soil").FirstOrDefault(); if (!soil) return;
        float half = soil.transform.lossyScale.x / 2 - .1f; var lp = new BloomShape(90);
        for (int i = 0; i < 9; i++) { lp.Push(V(Mathf.Lerp(-half, half, i / 8f), 0, (i % 2 == 0 ? -1 : 1) * .07f), lp.Rnd(0, 360)); Bloom(lp, i, .95f); lp.Pop(); if (i % 2 == 1) { lp.Push(V(Mathf.Lerp(-half, half, i / 8f), 0, -.08f)); lp.Tuft(.16f); lp.Pop(); } }
        Add(root, "Planter Flowers", Keep(lp.Bake("Planter Flowers")), new Vector3(soil.bounds.center.x, soil.bounds.max.y - .004f, soil.bounds.center.z), p.rotation, 1f);
    }

    // The round bolts of the benches had 1,280 triangles each
    static void Bolts()
    {
        var bolts = wing.Cast<Transform>().Where(t => t.name.StartsWith("Bench")).SelectMany(t => Shown(t, "Sphere")).ToList(); if (bolts.Count == 0) return;
        var c = Box(bolts).center; var lp = new BloomShape(95);
        foreach (var r in bolts) { lp.Rock(r.bounds.extents.x * 1.1f, BloomCol.Brass, 0f, r.bounds.center - c); Hide(r); }
        Add(root, "Bench Bolts", Keep(lp.Bake("Bench Bolts")), c, Quaternion.identity, 1f);
    }

    // ------------------------------------------------------------------ floors: a new top with the tiles measured in metres, so the pattern runs on from the hub into the wings
    static void Floors()
    {
        var mat = Floor(); int n = 0;
        foreach (var r in HubPlaces().SelectMany(p => Shown(p, "Floor")).ToList())
        {
            var b = r.bounds; Hide(r);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); Vector3 lo = b.min, hi = b.max;
            void Side(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
            {
                int k = v.Count;
                foreach (var p in new[] { p0, p1, p2, p3 }) { v.Add(p - b.center); uv.Add(new Vector2(p.x + (hi.y - p.y), p.z + (hi.y - p.y))); }
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            Vector3 a0 = V(lo.x, hi.y, lo.z), a1 = V(lo.x, hi.y, hi.z), a2 = V(hi.x, hi.y, hi.z), a3 = V(hi.x, hi.y, lo.z), down = Vector3.down * b.size.y;
            Side(a0, a1, a2, a3); Side(a1, a0, a0 + down, a1 + down); Side(a2, a1, a1 + down, a2 + down); Side(a3, a2, a2 + down, a3 + down); Side(a0, a3, a3 + down, a0 + down);
            var m = new Mesh { name = "Floor " + n }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t.ToArray(), 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            Add(root, "Floor " + n++, Keep(m), b.center, Quaternion.identity, 1f, mat);
        }
    }

    // ------------------------------------------------------------------ materials
    static readonly Dictionary<string, string> HubPictures = new Dictionary<string, string> { { "M_HubMap", "Hub_Map" }, { "M_HubMapHeader", "Hub_MapHeader" }, { "M_EntranceSign", "Entrance_Sign" } };
    static Dictionary<string, Material> HubLooks()
    {
        var m = Looks(); Material wood = m["WingB/Flower_Bed"], dark = m["WingB/M_EaselWood"];
        m["WingB/M_HubPlanterWood"] = wood; m["Bench Wood/New Material"] = wood; m["Plank/Planks037A_1K-PNG_Color"] = dark; m["WingB/Glass"] = m["_Shared/Glass"];
        m["_Shared/M_MapBacking"] = Plain("Moss", "#3F6148"); m["_Shared/M_MapPost"] = dark;
        foreach (var p in HubPictures)
        {
            var from = Load("Assets/_Greenhouse/_Shared/Materials/" + p.Key + ".mat"); var pic = AssetDatabase.LoadAssetAtPath<Texture2D>(PicDir + p.Value + ".png");
            if (from && pic) m["_Shared/" + p.Key] = Mat("M_B_" + p.Value, () => new Material(from), x => x.SetTexture("_BaseMap", pic)); else notes.Add(p.Key);
        }
        // pieces that still have ProBuilder's grey default material
        foreach (var x in HubPlaces().SelectMany(p => p.GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials)) if (x && x.name == "ProBuilderDefault") m[Key(x)] = m["_Shared/Frame"];
        return m;
    }
}
