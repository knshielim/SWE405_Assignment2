using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static BuildNurseryInteractions;
using static LowPoly;
using Object = UnityEngine.Object;

/// <summary>Step 9 of Level 3: part 2, in the back of the nursery. Adds the four extra tasks, the second quiz and a second task board,
/// and moves the soil table away from the tank. Only adds and moves things, so changes made by hand stay. Safe to run again.</summary>
public static class BuildNurseryPart2
{
    const string P = "Nursery Props/", G1 = P + "01 Growth and Specimen Displays/", G2 = P + "02 Seedling Staging/", G3 = P + "03 Seed Prep Workstation/", Name = "Part 2 Stations";
    static Transform wing, root, all; static NurseryLevel level; static NurseryMarker marker; static Material dropMat; static Mesh drop;
    static Color C(Col c) => NurseryKit.ColorOf(c);
    static Transform W(string path) { var t = wing.Find(path); if (!t) throw new Exception("[Wing C] missing " + path); return t; }

    static readonly (string id, string label, string old, Vector3 at, Vector3 stand)[] Tasks = {
        ("climate", "Make the air right", "", V(-5.5f, 1.72f, 6.92f), V(-4.25f, 0, 6.95f)), ("repot", "Give the seedlings space", "", V(-1.27f, 1.75f, 4.95f), V(-2.45f, 0, 4.95f)),
        ("doctor", "Help the sick plants", "", V(-4.55f, 1.8f, 4.76f), V(-3.1f, 0, 4.76f)), ("delivery", "Pack the orders", "", V(3.55f, 2.12f, 7.5f), V(3.5f, 0, 6.05f)), ("quiz2", "Pass the last quiz", "", V(3.2f, 2.3f, 1.6f), V(3.35f, 0, 3.0f)) };

    [MenuItem("Chlorova/Wing C/9 Build Part 2", true)] static bool Can() => !Application.isPlaying;
    [MenuItem("Chlorova/Wing C/9 Build Part 2")]
    static void Build()
    {
        wing = WingCPhotos.FindWing(); root = wing ? wing.Find(BuildNurseryObjects.RootName) : null; if (!root) { Debug.LogError("[Wing C] Open WingC_Level3 first."); return; }
        level = root.GetComponentInChildren<NurseryLevel>(true); marker = root.GetComponentInChildren<NurseryMarker>(true); level.marker = marker;
        var old = root.Find(Name); if (old) Object.DestroyImmediate(old.gameObject); all = NurseryKit.Group(root, Name); NurseryKit.StartBuild();
        drop = new LowPoly(2).Rock(.5f, Col.Water, .05f).Bake("P2 Drop"); dropMat = NurseryKit.Plain("M_Nursery_WaterDrop", Col.Water, .25f);

        SoilTable(); Furniture(); Climate(); Repot(); Doctor(); Delivery(); Signs(); TaskList(); LastQuiz(); Voice(); BuildNurserySage.Apply();
        foreach (var o in new Object[] { level, marker, level.tracker }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(NurseryKit.MeshFile)); BuildNurseryLayout.Done("Part 2 built");
        Debug.Log($"[Wing C] Quiz board 2 at {wing.InverseTransformPoint(level.quiz2.transform.position)}, sign at {wing.InverseTransformPoint(level.quizSign2.transform.position)}");
    }

    // ---------------------------------------------------------------- things that are already there
    static void Shift(Transform t, Vector3 d) { t.position += wing.TransformVector(d); EditorUtility.SetDirty(t); PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
    static void PutAt(Transform t, float x, float y, float z) { var b = BuildNurseryLayout.Box(t); Shift(t, V(x - b.center.x, y - b.min.y, z - b.center.z)); }

    // The soil table stood against the seed lift. 70 cm to the door leaves room to stand between them.
    static void SoilTable()
    {
        const string table = P + "05 Nursery Shelving/Nursery Display Table"; float far = BuildNurseryLayout.Box(W(table)).max.z; if (far < -2.2f) return;
        var d = V(0, 0, -.7f); Shift(W(table), d); Shift(W(G1 + "Display Storage Crate"), d); Shift(root.Find("Station 2 Plant"), d); Shift(root.Find("Signs/Sign 2 Plant"), d);
        Shift(marker.spots[2], d); marker.spots[3].GetChild(0).position = root.TransformPoint(V(1.2f, .125f, -1.8f));
    }

    static void Furniture()
    {
        void Hide(string path) { var g = W(path).gameObject; g.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(g); }
        wing.Find("Greenhouse Climate Gauge").gameObject.SetActive(false);              // the new board is the same thing, but large enough to read
        Hide(G3 + "Spray Bottle"); for (int i = 1; i <= 3; i++) Hide(G2 + "Potted Seedling 0" + i);
        PutAt(W(G1 + "Growth Stage 02"), 2.33f, .99f, 5.93f); PutAt(W(G1 + "Growth Stage 03"), 1.28f, 1.082f, 8.5f); PutAt(W(G1 + "Growth Stage 04"), -.72f, 1.082f, 8.73f);

        // the cart: out of the corner, turned to the player, a little larger, and with its wheels on the floor
        var cart = W(G3 + "Rolling Utility Cart"); var size = cart.GetComponent<NurserySignSize>(); if (!size) { size = cart.gameObject.AddComponent<NurserySignSize>(); size.original = cart.localScale; }
        cart.localScale = size.original; cart.rotation = wing.rotation; var b = BuildNurseryLayout.Box(cart).size; bool longZ = b.z > b.x;
        cart.localScale = Vector3.Scale(size.original, longZ ? V(1.15f, 1.15f, 1.55f) : V(1.55f, 1.15f, 1.15f)); if (longZ) cart.rotation = wing.rotation * Quaternion.Euler(0, 90, 0);
        PutAt(cart, 3.55f, .1f, 7.45f);
    }

    // ---------------------------------------------------------------- small helpers
    static T Tool<T>(GameObject g, string task, Vector3 tip, params Vector4[] solid) where T : NurseryTool
    {
        Box(g, .04f); Grab(g); g.AddComponent<ReturnHome>(); var t = g.AddComponent<T>(); t.level = level; t.task = task; t.solid = solid; t.tip = NurseryKit.Group(g.transform, "Tip", tip); return t;
    }
    static void Tag(Transform parent, string text, Vector3 p, float yaw, float w = .24f)
    {
        var g = NurseryKit.Part(parent, "Tag " + text, new LowPoly().Slab(w, .075f, .014f, Col.Dark, .005f), p, yaw); g.transform.localRotation = Quaternion.Euler(20, yaw, 0);
        NurseryKit.Text(g.transform, text, V(0, .0375f, -.0115f), w - .02f, .06f, C(Col.Ivory), .42f);
    }

    // ---------------------------------------------------------------- 5 air
    static void Climate()
    {
        var s = NurseryKit.Group(all, "Station 5 Air"); var c = s.gameObject.AddComponent<NurseryClimate>(); c.level = level; c.crankClip = Clip("Button");
        var board = NurseryKit.Part(s, "Climate Board", new LowPoly().Slab(1.36f, .86f, .05f, Col.Wood, .02f, V(0, -.43f, 0)).Slab(1.26f, .76f, .07f, Col.Dark, .012f, V(0, -.38f, 0)), V(-5.9f, 2.0f, 8.0f), -90, 1, NurseryKit.Sign).transform;
        NurseryKit.Title(board, "Greenhouse climate", V(0, .295f, -.044f), 1.1f, .12f, C(Col.Ivory), .8f);
        Transform Dial(string name, float x, float min, float max, float from, float to, Col low, Col high, out TMP_Text value)
        {
            var d = NurseryKit.Part(board, name, new LowPoly().Lathe(new[] { .25f, 0, .25f, .014f, .235f, .022f, 0, .022f }, Col.Ivory, 20, 0, default, V(-90, 0, 0)), V(x, -.03f, -.036f), 0, 1, NurseryKit.Sign).transform;
            var arc = new LowPoly(); void Arc(float a, float b, Col col) { a = NurseryClimate.Angle(a, min, max); b = NurseryClimate.Angle(b, min, max); int n = Mathf.Max(2, Mathf.CeilToInt((b - a) / 12f)); for (int i = 0; i < n; i++) { Vector3 D(float t) { float r = Mathf.Lerp(a, b, t) * Mathf.Deg2Rad; return V(Mathf.Sin(r), Mathf.Cos(r), 0); } Vector3 u = D(i / (float)n), v = D((i + 1f) / n); arc.Quad(u * .15f, v * .15f, v * .215f, u * .215f, Vector3.back, col); } }
            Arc(min, from, low); Arc(from, to, Col.Green); Arc(to, max, high); NurseryKit.Part(d, "Zones", arc, V(0, 0, -.03f), 0, 1, NurseryKit.Sign, false);
            var needle = NurseryKit.Part(d, "Needle", new LowPoly().Taper(.026f, .2f, .008f, .25f, Col.SeedDark).Lathe(new[] { .026f, 0, .02f, .014f, 0, .014f }, Col.SeedDark, 8, 0, V(0, 0, -.004f), V(-90, 0, 0)), V(0, 0, -.042f), 0, 1, null, false).transform;
            value = NurseryKit.Text(d, "", V(0, -.1f, -.032f), .2f, .07f, C(Col.Dark), .55f); value.name = "Value"; NurseryKit.Text(board, name, V(x, -.33f, -.044f), .5f, .07f, C(Col.Ivory), .5f); return needle;
        }
        c.tempNeedle = Dial("Temperature", -.31f, NurseryClimate.TempMin, NurseryClimate.TempMax, NurseryClimate.TempFrom, NurseryClimate.TempTo, Col.Water, Col.Red, out c.tempText);
        c.humidNeedle = Dial("Humidity", .31f, NurseryClimate.HumidMin, NurseryClimate.HumidMax, NurseryClimate.HumidFrom, NurseryClimate.HumidTo, Col.Brass, Col.Blue, out c.humidText);
        c.tempText.text = "35 C"; c.humidText.text = "28 %"; c.tempNeedle.localRotation = Quaternion.Euler(0, 0, -NurseryClimate.Angle(35, 10, 40)); c.humidNeedle.localRotation = Quaternion.Euler(0, 0, -NurseryClimate.Angle(28, 10, 100));

        // window crank on a post, with a rod that goes up to the window
        var post = NurseryKit.Group(s, "Window Crank", V(-5.5f, .1f, 6.92f), -90);
        NurseryKit.Part(post, "Crank Post", new LowPoly().Lathe(new[] { .17f, 0, .15f, .04f, .05f, .06f, 0, .06f }, Col.Dark, 8).Taper(.07f, 1.12f, .07f, .85f, Col.WoodDark, V(0, .04f, 0)).Slab(.14f, .14f, .1f, Col.Brass, .02f, V(0, 1.08f, 0)).Bar(V(0, 1.2f, .02f), V(0, 2.93f, .02f), .012f, .012f, Col.Dark, 5).Bar(V(0, 2.93f, .02f), V(-1.0f, 2.93f, .4f), .012f, .012f, Col.Dark, 5));
        var wheel = new LowPoly(); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; wheel.Bar(V(Mathf.Cos(a) * .17f, Mathf.Sin(a) * .17f, 0), V(Mathf.Cos(b) * .17f, Mathf.Sin(b) * .17f, 0), .016f, .016f, Col.Terra, 5); if (i % 4 == 0) wheel.Bar(Vector3.zero, V(Mathf.Cos(a) * .17f, Mathf.Sin(a) * .17f, 0), .011f, .011f, Col.Terra, 5); }
        wheel.Bar(V(0, 0, .06f), V(0, 0, -.02f), .02f, .02f, Col.Brass, 6).Bar(V(.17f, 0, 0), V(.17f, 0, -.09f), .016f, .02f, Col.WoodDark, 6);
        c.wheel = NurseryKit.Part(post, "Wheel", wheel, V(0, 1.15f, -.11f)).transform; var hit = post.gameObject.AddComponent<BoxCollider>(); hit.center = V(0, 1.15f, -.1f); hit.size = V(.42f, .42f, .22f); c.crank = Select(post.gameObject, c.wheel.GetComponent<Renderer>());
        Tag(post, "Window", V(0, .8f, -.055f), 0, .26f);

        var win = wing.Find("Windows").Cast<Transform>().First(t => { var b = BuildNurseryLayout.Box(t); return b.center.x < -5.9f && Mathf.Abs(b.center.z - 5) < .2f && b.center.y < 2.6f; });
        c.window = win; c.hinge = V(-6.06f, 2.95f, 5f); foreach (var t in win.GetComponentsInChildren<Transform>(true)) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject); }

        // spray bottle, on the workbench where the old one stood
        var bottle = NurseryKit.Part(s, "Spray Bottle", new LowPoly().Lathe(new[] { 0, 0, .075f, 0, .085f, .03f, .08f, .15f, .035f, .2f, .03f, .235f, 0, .235f }, Col.Glaze, 9).Slab(.05f, .055f, .12f, Col.Ivory, .012f, V(0, .23f, .02f)).Bar(V(0, .26f, .08f), V(0, .262f, .115f), .014f, .01f, Col.Brass, 6).Bar(V(0, .235f, .05f), V(0, .165f, .075f), .01f, .008f, Col.Terra, 4), V(-1.52f, 1.083f, 8.18f));
        var spray = Tool<NurserySpray>(bottle, "climate", V(0, .262f, .12f), new Vector4(0, .11f, 0, .09f)); c.spray = spray;
        spray.beds = new[] { new Bounds(V(-.95f, 1.65f, 5), V(1.5f, 1.4f, 3.7f)), new Bounds(V(1.95f, 1.65f, 5), V(1.5f, 1.4f, 3.7f)), new Bounds(V(-4.4f, 1.4f, 5.05f), V(1.0f, 1.4f, 2.6f)) };
        spray.mist = Particles(spray.tip, "Mist", default, drop, dropMat, 70, .75f, .7f, .25f, .014f, ParticleSystemShapeType.Cone, V(.015f, 0, 0)); var sh = spray.mist.shape; sh.angle = 24; sh.rotation = V(35, 0, 0);
        spray.hiss = Source(bottle.transform, "Hiss", Clip("Gas"), .25f, true); spray.hiss.spatialBlend = .8f; spray.hiss.maxDistance = 8;
        c.bottleSpot = Spot(s, "Bottle Spot", V(-1.52f, 1.75f, 8.18f), V(-1.45f, 0, 7.35f)); c.plantSpot = Spot(s, "Plant Spot", V(-1.27f, 1.7f, 4.44f), V(-2.35f, 0, 4.9f));
    }
    static Transform Spot(Transform parent, string name, Vector3 at, Vector3 stand) { var t = NurseryKit.Group(parent, name, at); NurseryKit.Group(t, "Stand Here", V(stand.x, .125f, stand.z) - at); return t; }

    // ---------------------------------------------------------------- 6 repot
    static void Repot()
    {
        var s = NurseryKit.Group(all, "Station 6 Repot"); const float y = .993f;
        var tray = new LowPoly(5).Tray(.42f, .1f, .62f, .025f, Col.WoodDark).Slab(.37f, .06f, .57f, Col.Soil, .008f, V(0, .02f, 0)); for (int i = 0; i < 16; i++) tray.Rock(.014f, i % 3 == 0 ? Col.Sub : Col.Soil, .2f, V(tray.Rnd(-.16f, .16f), .083f, tray.Rnd(-.26f, .26f)), .7f);
        var box = NurseryKit.Part(s, "Crowded Tray", tray, V(-1.27f, y, 4.44f)); var bc = box.AddComponent<BoxCollider>(); bc.center = V(0, .05f, 0); bc.size = V(.42f, .1f, .62f);
        var shape = new[] { Crowd(2, 1), Crowd(3, 2), Crowd(2, 3) }; Mesh Crowd(int stage, int seed) { var lp = new LowPoly(seed); lp.Rock(.022f, Col.Soil, .2f, V(0, -.008f, 0), .8f).Push(default, V(0, seed * 50, seed * 3 - 6), stage == 2 ? .95f : .5f); lp.Sunflower(stage); lp.Pop(); return lp.Bake("P2 Crowded Seedling"); }

        var spade = NurseryKit.Part(s, "Hand Trowel", new LowPoly().Bar(V(-.19f, .02f, 0), V(-.07f, .02f, 0), .017f, .015f, Col.Terra, 6).Bar(V(-.07f, .02f, 0), V(.0f, .016f, 0), .008f, .008f, Col.Metal, 5).Push(V(.07f, .006f, 0), V(0, 0, 0)).Slab(.13f, .008f, .075f, Col.Metal, .003f).Slab(.12f, .02f, .008f, Col.Metal, .003f, V(0, .004f, .036f)).Slab(.12f, .02f, .008f, Col.Metal, .003f, V(0, .004f, -.036f)).Pop().Taper(.07f, .006f, .07f, .3f, Col.Metal, V(.15f, .006f, 0)), V(-1.42f, y + .002f, 4.87f));
        var t = Tool<NurseryTrowel>(spade, "repot", V(.1f, .02f, 0), new Vector4(-.13f, .02f, 0, .03f));
        for (int i = 0; i < 12; i++) { var g = NurseryKit.Part(box.transform, "Seedling " + (i + 1), shape[i % 3], V(-.11f + i % 3 * .11f + (i / 3 % 2) * .02f - .01f, .084f, -.21f + i / 3 * .14f), i * 47); t.seedlings.Add(g.transform); }
        t.pots = Enumerable.Range(0, 3).Select(i => { const float k = .85f; var lp = new LowPoly(i + 3); lp.Push(default, default, k); lp.Pot(0, new[] { Col.Terra, Col.Glaze, Col.TerraDark }[i]); lp.Pop(); var g = NurseryKit.Part(s, "Empty Pot " + (i + 1), lp, V(-1.27f, y, 5.12f + i * .335f)); Box(g); return NurseryKit.Group(g.transform, "Soil Spot", V(0, PotTop[0] * k + .022f, 0)); }).ToArray();
    }

    // ---------------------------------------------------------------- 7 plant doctor
    static void Doctor()
    {
        var s = NurseryKit.Group(all, "Station 7 Plant Doctor"); var d = s.gameObject.AddComponent<NurseryDoctor>(); d.level = level; const float y = .684f, soil = .205f;
        var pots = new[] { (0, Col.Terra), (1, Col.Glaze), (0, Col.TerraDark) }; float[] z = { 4.17f, 4.76f, 5.35f };
        void Droop(LowPoly lp, Vector3 p, float yaw, float L, Col c, float tilt) => lp.LeafAt(p, yaw, tilt, L, L * .5f, c, .2f, .5f);
        d.patients = Enumerable.Range(0, 3).Select(i =>
        {
            var g = NurseryKit.Group(s, "Patient " + new[] { "Dry", "Dark", "Wet" }[i], V(-4.57f, y, z[i])); var col = g.gameObject.AddComponent<BoxCollider>(); col.center = V(0, .12f, 0); col.size = V(.3f, .24f, .3f);
            var pot = new LowPoly(i); pot.Pot(pots[i].Item1, pots[i].Item2, false); NurseryKit.Part(g, "Pot", pot); float top = PotTop[pots[i].Item1]; var sick = new LowPoly(i + 20); var plant = new LowPoly(i + 30);
            if (i == 0)
            {   // thirsty: pale, cracked soil and everything hangs down
                sick.Lathe(new[] { .112f, 0, .05f, .008f, 0, .01f }, Col.Pale, 7, .003f, V(0, top, 0)); foreach (float a in new[] { 10f, 85f, 150f, 230f, 300f }) { var r = Quaternion.Euler(0, a, 0); sick.Bar(V(0, top + .013f, 0), V(0, top + .012f, 0) + r * V(.095f, 0, 0), .004f, .003f, Col.SeedDark, 4); }
                var pts = new[] { V(0, top, 0), V(.01f, top + .2f, 0), V(.09f, top + .27f, .01f), V(.17f, top + .17f, .02f) }; sick.Tube(pts, .014f, .009f, Col.Ochre, 5, 9); for (int k = 0; k < 6; k++) Droop(sick, Curve(pts, .3f + k * .13f), k * 137, .15f, k % 2 == 0 ? Col.Brass : Col.Stem, -62);
            }
            if (i == 1)
            {   // no light: pale, tall and thin
                sick.Lathe(new[] { .112f, 0, .06f, .012f, 0, .02f }, Col.Soil, 7, .004f, V(0, top, 0));
                var pts = new[] { V(0, top, 0), V(-.02f, top + .2f, .01f), V(.05f, top + .42f, 0), V(.15f, top + .56f, -.02f) }; sick.Tube(pts, .008f, .006f, Col.Tomato, 5, 10); for (int k = 0; k < 6; k++) sick.LeafAt(Curve(pts, .35f + k * .13f), k * 137, 10, .085f, .04f, k % 2 == 0 ? Col.Tomato : Col.Pea, .2f, .3f);
            }
            if (i == 2)
            {   // too wet: water stands on the soil, yellow leaves
                sick.Lathe(new[] { .118f, 0, .118f, .02f, 0, .02f }, Col.Water, 8, 0, V(0, top, 0)); sick.Rock(.02f, Col.Soil, .2f, V(.05f, top + .02f, .03f), .6f); sick.Rock(.016f, Col.Soil, .2f, V(-.05f, top + .02f, -.04f), .6f);
                var pts = new[] { V(0, top, 0), V(.015f, top + .14f, 0), V(-.01f, top + .26f, .02f), V(.04f, top + .34f, .02f) }; sick.Tube(pts, .015f, .01f, Col.Sub, 5, 8); for (int k = 0; k < 7; k++) Droop(sick, Curve(pts, .3f + k * .11f), k * 137, .15f, k % 3 == 0 ? Col.Ochre : Col.Petal, -22);
            }
            var p = new NurseryDoctor.Patient { needs = new[] { "Water", "Light", "Soil" }[i], wrongLine = new[] { "Wrong_Wilted", "Wrong_Pale", "Wrong_Soggy" }[i], rightLine = new[] { "Right_Wilted", "Right_Pale", "Right_Soggy" }[i], top = NurseryKit.Group(g, "Hold Cure Here", V(0, top + .24f, 0)) };
            p.sick = NurseryKit.Part(g, "Sick Plant", sick);
            p.healthy = NurseryKit.Group(g, "Healthy Plant").gameObject; plant.Push(default, V(0, i * 70, 0), .6f); plant.Sunflower(4); plant.Pop(); var grown = NurseryKit.Part(p.healthy.transform, "Plant", plant, V(0, top + .01f, 0));
            NurseryKit.Part(p.healthy.transform, "Good Soil", new LowPoly(i).Lathe(new[] { .112f, 0, .06f, .012f, 0, .022f }, Col.Soil, 7, .004f), V(0, top, 0)); p.healthy.SetActive(false);
            if (i == 0) p.effect = Particles(p.top, "Water", V(0, .06f, 0), drop, dropMat, 60, .5f, .3f, 1, .02f, ParticleSystemShapeType.Sphere, V(.04f, .02f, .04f), false);
            if (i == 2) p.effect = Particles(p.top, "Soil", V(0, .04f, 0), new LowPoly(6).Rock(.5f, Col.Sub, .2f).Bake("P2 Soil Crumb"), NurseryKit.Main, 60, .5f, .3f, 1, .022f, ParticleSystemShapeType.Sphere, V(.05f, .02f, .05f), false);
            if (p.effect) { var m = p.effect.main; m.duration = .8f; }
            if (i == 1) { p.extra = NurseryKit.Group(g, "Plant Lamp", V(-.13f, 0, .2f)).gameObject; 
                // the healthy plant has to fit under the lamp, with its leaves clear of the pole
                var shape = grown.GetComponent<MeshFilter>().sharedMesh; var pole = p.extra.transform.localPosition; float best = 0; int turn = 0;
                for (int a = 0; a < 360; a += 10) { var q = Quaternion.Euler(0, a, 0); float near = shape.vertices.Min(v => { var w = q * v; return new Vector2(w.x - pole.x, w.z - pole.z).magnitude; }); if (near > best) { best = near; turn = a; } }
                grown.transform.localRotation = Quaternion.Euler(0, turn, 0); float high = top + .01f + shape.bounds.max.y + .14f; Lamp(p.extra.transform, high); p.extra.SetActive(false); Debug.Log($"[Wing C] plant lamp is {high:F2} m high, nearest leaf to its pole {best * 100:F0} cm");
            }
            return p;
        }).ToArray();

        // the three cures stand in front, in another order than the plants
        var made = new List<NurseryCure>(); void Cure(string kind, string name, GameObject g, Vector3 tip) { var c = Tool<NurseryCure>(g, "doctor", tip, new Vector4(0, .09f, 0, .07f)); c.kind = kind; c.doctor = d; made.Add(c); g.name = name; }
        var bowl = new LowPoly(9).Lathe(new[] { 0, 0, .06f, 0, .1f, .07f, .088f, .07f, .06f, .03f, 0, .03f }, Col.Pale, 9).Lathe(new[] { .088f, .055f, .05f, .09f, 0, .1f }, Col.Sub, 8, .004f); for (int i = 0; i < 8; i++) bowl.Rock(.012f, i % 2 == 0 ? Col.Sub : Col.Soil, .2f, V(bowl.Rnd(-.05f, .05f), .088f, bowl.Rnd(-.05f, .05f)));
        Cure("Soil", "Dry Soil Bowl", NurseryKit.Part(s, "Dry Soil Bowl", bowl, V(-4.15f, .67f, 4.17f)), V(0, .1f, 0));
        var can = new LowPoly(); can.Push(default, V(0, 180, 0), .42f); can.WateringCan(Col.Brass); can.Pop(); Cure("Water", "Small Watering Can", NurseryKit.Part(s, "Small Watering Can", can, V(-4.15f, .67f, 4.76f)), V(-.1f, .13f, 0));
        var lamp = NurseryKit.Group(s, "Small Lamp", V(-4.15f, .67f, 5.35f)).gameObject; lamp.AddComponent<MeshFilter>().sharedMesh = LampMesh(.24f, "P2 Small Lamp"); lamp.AddComponent<MeshRenderer>().sharedMaterial = NurseryKit.Main; Cure("Light", "Small Lamp", lamp, V(0, .2f, 0));
        d.cures = made.ToArray(); Tag(s, "Dry soil", V(-3.985f, .672f, 4.17f), -90); Tag(s, "Water", V(-3.985f, .672f, 4.76f), -90); Tag(s, "Light", V(-3.985f, .672f, 5.35f), -90);
    }
    static Mesh LampMesh(float h, string name) => new LowPoly().Lathe(new[] { .06f, 0, .055f, .015f, 0, .015f }, Col.Dark, 8).Bar(V(0, .01f, 0), V(0, h, 0), .009f, .009f, Col.Brass, 5).Lathe(new[] { .075f, 0, .03f, .06f, 0, .065f }, Col.Dark, 9, 0, V(0, h - .03f, 0)).Lathe(new[] { 0, -.004f, .06f, 0, 0, .004f }, Col.Petal, 9, 0, V(0, h - .028f, 0)).Bake(name);
    static void Lamp(Transform t, float h)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = new LowPoly().Lathe(new[] { .055f, 0, .05f, .015f, 0, .015f }, Col.Dark, 8).Tube(new[] { V(0, .01f, 0), V(0, h, 0), V(.06f, h + .07f, -.1f), V(.13f, h + .03f, -.19f) }, .009f, .009f, Col.Brass, 5, 10).Lathe(new[] { .1f, -.05f, .035f, .03f, 0, .035f }, Col.Dark, 10, 0, V(.13f, h, -.2f)).Bake("P2 Plant Lamp"); t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = NurseryKit.Main;
        NurseryKit.Part(t, "Bulb", new LowPoly().Lathe(new[] { 0, -.012f, .085f, 0, 0, .004f }, Col.Petal, 10), V(.13f, h - .047f, -.2f), 0, 1, NurseryKit.Plain("M_Nursery_LampGlow", Col.Petal, 1.6f), false);
    }

    // ---------------------------------------------------------------- 8 orders
    static void Delivery()
    {
        var s = NurseryKit.Group(all, "Station 8 Orders"); var o = s.gameObject.AddComponent<NurseryOrder>(); o.level = level; o.task = "delivery"; o.wrongLine = "Wrong_Delivery"; o.sfx = level.sfx; o.rightClip = Clip("Success"); o.wrongClip = Clip("Fail");
        var plants = new[] { ("Faded flower", 5, Col.Ochre, Col.Sub), ("Sprout for sale", 2, Col.Petal, Col.PetalDeep), ("Open flower", 5, Col.Petal, Col.PetalDeep), ("Leafy plant", 3, Col.Petal, Col.PetalDeep), ("Plant with bud", 4, Col.Petal, Col.PetalDeep) };
        for (int i = 0; i < plants.Length; i++)
        {
            var (n, st, a, b) = plants[i]; const float k = .72f; var lp = new LowPoly(i + 40); lp.Push(default, default, k); lp.Pot(i, new[] { Col.TerraDark, Col.Terra, Col.Glaze, Col.Terra, Col.TerraDark }[i]); lp.Pop();
            lp.Push(V(0, PotTop[i % 4] * k + .01f, 0), V(0, i * 60, 0), st == 2 ? .75f : .62f); lp.Sunflower(st, a, b); lp.Pop(); if (i == 0) for (int q = 0; q < 5; q++) lp.LeafAt(V(Mathf.Cos(q * 1.4f) * .07f, PotTop[0] * k + .03f, Mathf.Sin(q * 1.4f) * .07f), q * 80, 0, .06f, .03f, Col.Ochre, .1f, 0);
            var g = NurseryKit.Part(s, n, lp, V(2.36f, .993f, 3.45f + i * .5f)); var c = Box(g, 0, .7f); c.size = V(.24f, c.size.y, .24f); c.center = V(0, c.center.y, 0); Grab(g); g.AddComponent<ReturnHome>(); g.AddComponent<NameTag>().tagId = n;
        }

        var cart = W(G3 + "Rolling Utility Cart"); var tray = BuildNurseryLayout.Box(W(G3 + "Rolling Utility Cart/Utility Cart Tray 03")); float top = tray.min.y + .035f, cx = tray.center.x, cz = tray.center.z;
        foreach (var old in cart.GetComponents<BoxCollider>()) Object.DestroyImmediate(old);
        var solid = NurseryKit.Group(s, "Cart Collider", V(cx, 0, cz)).gameObject.AddComponent<BoxCollider>(); solid.center = V(0, top / 2 + .06f, 0); solid.size = V(tray.size.x, top - .12f, tray.size.z);
        var board = NurseryKit.Part(s, "Order Board", new LowPoly().Bar(V(-.6f, .1f, 0), V(-.6f, 1.95f, 0), .025f, .022f, Col.WoodDark, 5).Bar(V(.6f, .1f, 0), V(.6f, 1.95f, 0), .025f, .022f, Col.WoodDark, 5).Slab(1.34f, .52f, .03f, Col.Wood, .012f, V(0, 1.38f, -.035f)), V(cx, 0, cz + .47f)).transform;
        var cards = new[] { ("Open flower", "Bee garden", "A plant that bees\ncan visit today", Col.Ochre), ("Sprout for sale", "School class", "The youngest plant,\nwith its first leaves", Col.Leaf), ("Plant with bud", "Flower shop", "Not open yet, but\nready to flower soon", Col.Coral) };
        o.slots = cards.Select((x, i) =>
        {
            float dx = (i - 1) * .33f; var card = NurseryKit.Part(board, "Order Card " + (i + 1), new LowPoly().Slab(.38f, .4f, .012f, Col.Ivory, .004f, V(0, -.2f, 0)).Slab(.38f, .05f, .02f, x.Item4, .004f, V(0, .15f, 0)), V((i - 1) * .42f, 1.64f, -.062f), 0, 1, NurseryKit.Sign).transform;
            NurseryKit.Title(card, x.Item2, V(0, .08f, -.0105f), .36f, .08f, C(Col.Dark), .52f); var t = NurseryKit.Text(card, x.Item3, V(0, -.07f, -.0105f), .35f, .18f, C(Col.Dark), .38f); t.enableAutoSizing = false; t.fontSize = .36f; t.lineSpacing = 0;
            var ring = NurseryKit.Part(s, "Order Ring " + (i + 1), new LowPoly().Lathe(new[] { .125f, 0, .115f, .012f, 0, .012f }, x.Item4, 10), V(cx + dx, top, cz)); return new NurseryOrder.Slot { expectedId = x.Item1, indicator = ring.GetComponent<Renderer>(), socket = Socket(ring.transform, V(0, .014f, 0), .15f, NurserySocketFilter.Kind.PlantPot) };
        }).ToArray();
    }

    // ---------------------------------------------------------------- hanging signs, same as signs 1 to 4
    static void Signs()
    {
        var s = NurseryKit.Group(all, "Signs Part 2");
        void Hang(int number, string name, string what, float x, float z, float yaw, Col c)
        {
            float roof = 3f + (6f - Mathf.Abs(x)) / 2 - 2.55f; var lp = new LowPoly().Slab(1.34f, .5f, .05f, Col.Wood, .02f, V(0, -.25f, 0)).Slab(1.25f, .41f, .07f, Col.Ivory, .012f, V(0, -.205f, 0));
            foreach (int k in new[] { -1, 1 }) { lp.Bar(V(k * .5f, .23f, 0), V(k * .5f, roof, 0), .008f, .008f, Col.Dark, 4); lp.Lathe(new[] { .145f, 0, .145f, .012f, .13f, .022f, 0, .022f }, c, 12, 0, V(-.425f * -k, 0, k * .034f), V(k * 90, 0, 0)); }
            var g = NurseryKit.Part(s, "Sign " + number + " " + name, lp, V(x, 2.55f, z), yaw, 1, NurseryKit.Sign);
            foreach (int side in new[] { 0, 180 })
            {
                var face = NurseryKit.Group(g.transform, side == 0 ? "Front" : "Back", default, side); NurseryKit.Title(face, number.ToString(), V(-.425f, .003f, -.06f), .28f, .28f, C(Col.Ivory), 2.1f);
                var t = NurseryKit.Title(face, name, V(.175f, .05f, -.04f), .8f, .24f, C(Col.Dark), 2.1f); t.alignment = TextAlignmentOptions.Left;
                var u = NurseryKit.Text(face, what, V(.175f, -.105f, -.04f), .8f, .1f, Color.Lerp(C(c), C(Col.Dark), .5f), .78f); u.alignment = TextAlignmentOptions.Left; u.enableAutoSizing = false; u.fontSize = .78f; u.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
        Hang(5, "Air", "Not too hot or dry", -4.75f, 7.0f, -90, Col.Blue); Hang(6, "Repot", "Room for the roots", -1.1f, 4.95f, -90, Col.TerraDark); Hang(7, "Doctor", "Find what is wrong", -4.6f, 4.76f, -90, Col.LeafDark); Hang(8, "Orders", "Pack the right plant", 3.55f, 7.95f, 0, Col.Ochre);
    }

    // ---------------------------------------------------------------- task list, markers and boards
    static void TaskList()
    {
        var list = level.tracker.tasks; list.RemoveAll(t => Tasks.Any(x => x.id == t.id)); foreach (var x in Tasks) list.Add(new NurseryTracker.Task { id = x.id, label = x.label });
        foreach (Transform t in marker.transform.Cast<Transform>().ToArray()) if (Tasks.Any(x => t.name == "Spot " + x.id)) Object.DestroyImmediate(t.gameObject);
        marker.spots = marker.spots.Where(x => x).Concat(Tasks.Select(x => Spot(marker.transform, "Spot " + x.id, x.at, x.stand))).ToArray();

        var easel = root.Find("Signs/Task Board Easel"); var again = root.Find("Signs/Task Board Easel 2"); if (again) Object.DestroyImmediate(again.gameObject);
        var view = easel.GetComponentInChildren<NurseryTaskBoard>(true); foreach (var r in view.rows.Where(r => r.part == 1).ToArray()) { Object.DestroyImmediate(r.label.transform.parent.gameObject); view.rows.Remove(r); }
        var first = view.rows.Take(Tasks.Length).ToArray();
        for (int i = 0; i < Tasks.Length; i++)
        {
            var from = first[i].label.transform.parent; var g = Object.Instantiate(from.gameObject, from.parent); g.name = "Row " + Tasks[i].id; var label = g.transform.Find("Label").GetComponent<TMP_Text>(); label.text = Tasks[i].label;
            var hi = g.transform.Find("Highlight").GetComponent<Image>(); hi.enabled = false; view.rows.Add(new NurseryTaskBoard.Row { id = Tasks[i].id, part = 1, label = label, check = g.transform.Find("Box/Inner/Check").GetComponent<Image>(), highlight = hi }); g.SetActive(false);
        }
        view.progressText.text = "0 / " + list.Count; EditorUtility.SetDirty(view);
        var copy = Object.Instantiate(easel.gameObject, easel.parent); copy.name = "Task Board Easel 2"; copy.transform.localPosition = V(.5f, .1f, 2.15f); copy.transform.localRotation = Quaternion.Euler(0, 180, 0);
    }

    static void LastQuiz()
    {
        // the back of the fact sign behind the tank was empty
        var sign = W(G1 + "Display Sign 01"); foreach (var n in new[] { "Sign Back" }) { var o = sign.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var f = NurseryKit.Part(sign, "Sign Back", new LowPoly().Slab(.66f, .345f, .012f, Col.Ivory, .004f, V(0, -.1725f, 0)).Slab(.09f, .008f, .006f, Col.Ochre, .001f, V(0, .062f, -.007f)).Slab(.3f, .062f, .012f, Col.TerraDark, .005f, V(0, -.15f, -.008f)), V(0, 1.257f, .058f), 180, 1, NurseryKit.Sign);
        NurseryKit.Title(f.transform, "Last check", V(0, .115f, -.009f), .62f, .08f, C(Col.Dark), .56f); var b = NurseryKit.Text(f.transform, "Three questions about\nthe whole nursery", V(0, -.018f, -.009f), .58f, .13f, C(Col.Dark), .36f); b.enableAutoSizing = false; b.fontSize = .36f; b.lineSpacing = 0;
        NurseryKit.Title(f.transform, "Begin", V(0, -.119f, -.017f), .28f, .05f, C(Col.Ivory), .33f); f.AddComponent<BoxCollider>().size = V(.72f, .4f, .06f); level.quizSign2 = Select(f, f.GetComponent<Renderer>());

        var again = root.Find("Quiz Board 2"); if (again) Object.DestroyImmediate(again.gameObject);
        var q = Object.Instantiate(level.quiz.gameObject, root).GetComponent<NurseryQuiz>(); q.name = "Quiz Board 2"; q.transform.rotation = sign.rotation * Quaternion.Euler(0, 180, 0); ((RectTransform)q.transform).anchoredPosition3D = root.InverseTransformPoint(sign.TransformPoint(V(0, 1.257f, .12f)) + Vector3.up * .12f); level.quiz2 = q;
        q.endTitle = "Level 3 complete!"; q.endText = "Look around you. The whole nursery is blooming.";
        q.questions = new[] {
            new NurseryQuiz.Question { text = "Why do crowded seedlings stay small?", answers = new[] { "They keep each other too warm", "They share water, light and food", "They have too much soil" }, correctIndex = 1, hint = "Not quite. What did each seedling get when you gave it its own pot?" },
            new NurseryQuiz.Question { text = "A plant is pale, tall and thin. What does it need?", answers = new[] { "More light", "More water", "Colder air" }, correctIndex = 0, hint = "Not quite. Think of the sick plant that was stretching. What did you bring it?" },
            new NurseryQuiz.Question { text = "Why did you spray water into the hot, dry air?", answers = new[] { "To wash the leaves", "To make the flowers open", "So the leaves do not dry out" }, correctIndex = 2, hint = "Not quite. What happens to a leaf when the air is very dry?" } };
        level.quiz.endTitle = "Part 1 complete!"; level.quiz.endText = "Look at the tank. Your sunflower is blooming."; q.gameObject.SetActive(false); EditorUtility.SetDirty(level.quiz);
    }

    static void Voice()
    {
        var v = root.GetComponentInChildren<NurseryVoice>(true); var old = v.lines.ToDictionary(l => l.id, l => l.clip);
        v.lines = MakeLines(old); EditorUtility.SetDirty(v);
    }
}
