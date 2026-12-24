using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using static LowPoly;

/// <summary>Step 2 of Level 3: builds every new object (tank, roots, sunflower stages, seeds, gauge, lever, plinths, signs).
/// Everything goes under "WingC/Level 3", which is rebuilt from scratch each time.</summary>
public static class BuildNurseryObjects
{
    public const string RootName = "Level 3";
    public const float TankZ = 0.3f, TankW = 3.8f, TankD = 1.5f;
    static Transform wing, root;

    [MenuItem("Chlorova/Wing C/2 Build New Objects")]
    public static void Build()
    {
        wing = WingCPhotos.FindWing(); NurseryKit.StartBuild();
        var old = wing.Find(RootName); if (old) Object.DestroyImmediate(old.gameObject);
        root = NurseryKit.Group(wing, RootName);
        Tank(); Choose(); Plant(); Care(); Order(); Signs(); Blooms();
        BuildNurseryLayout.Done("New objects built: " + root.GetComponentsInChildren<Renderer>(true).Length + " renderers, " + root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Sum(f => f.sharedMesh.vertexCount / 3) + " triangles");
    }

    // ---------------------------------------------------------------- the giant soil tank
    // The subsoil stays 8 mm behind the topsoil and the gravel, otherwise they flicker where they overlap.
    public static LowPoly Soil()
    {
        var soil = new LowPoly(5); soil.Layer(TankW - .1f, TankD - .1f, .4f, .74f, .05f, Col.Gravel); soil.Layer(TankW - .116f, TankD - .116f, .7f, 1.62f, .05f, Col.Sub);
        for (int i = 0; i < 60; i++) { bool low = i < 36; soil.Rock(soil.Rnd(.03f, .085f), low ? new[] { Col.GravelLight, Col.GravelDark, Col.Gravel }[i % 3] : Col.Soil, .14f, V(soil.Rnd(-1.75f, 1.75f), low ? soil.Rnd(.46f, .68f) : soil.Rnd(.85f, 1.45f), (i % 2 * 2 - 1) * (TankD / 2 - .055f)), .8f); }
        return soil;
    }

    static void Tank()
    {
        var t = NurseryKit.Group(root, "Soil Tank", V(0, 0.1f, TankZ)); float z = TankD / 2;
        var b = new LowPoly(3);
        b.Slab(TankW + .7f, .2f, TankD + .7f, Col.Ivory, .07f).Slab(TankW + .3f, .22f, TankD + .3f, Col.Frame, .05f, V(0, .18f, 0));
        foreach (int x in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) b.Taper(.1f, 2.12f, .1f, .8f, Col.Frame, V(x * TankW / 2, .38f, s * z));
        foreach (int s in new[] { -1, 1 })
        {
            b.Bar(V(-TankW / 2, 2.48f, s * z), V(TankW / 2, 2.48f, s * z), .05f, .05f, Col.Frame, 4); b.Bar(V(s * TankW / 2, 2.48f, -z), V(s * TankW / 2, 2.48f, z), .05f, .05f, Col.Frame, 4);
            // sprinklers that rain into the tank
            b.Tube(new[] { V(s * 1.9f, 2.4f, .35f), V(s * 1.92f, 2.8f, .35f), V(s * 1.7f, 2.98f, .2f), V(s * 1.35f, 2.95f, 0) }, .025f, .025f, Col.Brass, 6, 10);
            b.Lathe(new[] { 0, 0, .11f, 0, .1f, .03f, .03f, .08f, 0, .08f }, Col.Brass, 8, 0, V(s * 1.35f, 2.89f, 0));
        }
        NurseryKit.Part(t, "Tank Frame", b);

        NurseryKit.Part(t, "Subsoil and Gravel", Soil());
        var top = new LowPoly(6); top.Layer(TankW - .1f, TankD - .1f, 0, .56f, .03f, Col.Soil);
        for (int i = 0; i < 16; i++) top.Rock(top.Rnd(.03f, .07f), Col.Soil, .2f, V(top.Rnd(-1.7f, 1.7f), .56f, top.Rnd(-.6f, .6f)), .6f);
        NurseryKit.Part(t, "Topsoil", top, V(0, 1.52f, 0));

        Roots(t, z);
        for (int s = -1; s <= 1; s += 2) NurseryKit.Part(t, s < 0 ? "Seed in Soil Front" : "Seed in Soil Back", new LowPoly().SunSeed(.13f), V(0, 1.86f, s * (z - .05f))).transform.localRotation = Quaternion.Euler(0, 0, 200);
        for (int i = 2; i <= 5; i++) NurseryKit.Part(t, "Giant Stage " + i, new LowPoly().Sunflower(i), V(0, 2.05f, 0), 0, 2.9f);

        var water = NurseryKit.Part(t, "Soil Water", new LowPoly().Slab(TankW - .03f, 1, TankD - .03f, Col.White, .001f), V(0, 1.5f, 0), 0, 1, NurseryKit.Clear("M_Nursery_SoilWater", new Color(.16f, .42f, .62f, .38f), true), false); water.transform.localScale = V(1, .1f, 1);
        NurseryKit.Part(t, "Tank Glass", new LowPoly().Slab(TankW, 2.05f, TankD, Col.White, .001f, V(0, .4f, 0)), default, 0, 1, NurseryKit.Clear("M_Nursery_Glass", new Color(.88f, .97f, .95f, .08f), true), false);

        // seed lift: put the seed in the brass cup, it rides up the rail and tips into the soil
        var rail = new LowPoly(); rail.Bar(V(-.09f, 0, 0), V(-.09f, 2.6f, 0), .018f, .018f, Col.Dark, 6).Bar(V(.09f, 0, 0), V(.09f, 2.6f, 0), .018f, .018f, Col.Dark, 6);
        for (int i = 0; i < 7; i++) rail.Bar(V(-.09f, .2f + i * .38f, 0), V(.09f, .2f + i * .38f, 0), .01f, .01f, Col.Dark, 4); rail.Slab(.34f, .06f, .24f, Col.WoodDark, .015f, V(0, -.02f, 0)).Slab(.3f, .06f, .14f, Col.Brass, .015f, V(0, 2.58f, 0));
        var lift = NurseryKit.Group(t, "Seed Lift", V(1.35f, .3f, -z - .16f)); NurseryKit.Part(lift, "Rail", rail);
        NurseryKit.Part(lift, "Cup", new LowPoly().Lathe(new[] { 0, 0, .06f, 0, .13f, .09f, .115f, .1f, .05f, .025f, 0, .025f }, Col.Brass, 9).Slab(.24f, .07f, .04f, Col.Brass, .01f, V(0, .01f, .1f)), V(0, .78f, -.13f));
        var plate = NurseryKit.Part(t, "Tank Label", new LowPoly().Slab(2.3f, .3f, .03f, Col.Dark, .01f, V(0, -.15f, 0)), V(0, .3f, -z - .37f)); plate.transform.localRotation = Quaternion.Euler(14, 0, 0);
        NurseryKit.Title(plate.transform, "What happens underground?", V(0, 0, -.018f), 2.15f, .24f, NurseryKit.ColorOf(Col.Ivory), 1.35f);
        var col = t.gameObject.AddComponent<BoxCollider>(); col.center = V(0, 1.24f, 0); col.size = V(TankW + .6f, 2.48f, TankD + .6f);
    }

    static void Roots(Transform tank, float z)
    {
        var pieces = new List<(float t, Vector3 a, Vector3 b, float r0, float r1)>(); System.Random rng = null; float R() => (float)rng.NextDouble();
        void Grow(Vector3 pt, float a, float L, float r, float t, int depth)
        {
            int n = depth > 0 ? 4 : 9;
            for (int i = 0; i < n; i++)
            {
                a += (R() - .5f) * .45f - a * .06f; var q = pt + V(Mathf.Sin(a) * L, -Mathf.Cos(a) * L, 0); q.x = Mathf.Clamp(q.x, -1.78f, 1.78f); q.y = Mathf.Max(q.y, .5f);
                float r1 = r * .84f, dt = depth > 0 ? .05f : .075f;
                for (int k = 0; k < 4; k++) pieces.Add((t + dt * k / 4, Vector3.Lerp(pt, q, k / 4f), Vector3.Lerp(pt, q, (k + 1) / 4f), Mathf.Lerp(r, r1, k / 4f), Mathf.Lerp(r, r1, (k + 1) / 4f)));
                t += dt; if (depth < 2) foreach (int s in depth > 0 ? new[] { i % 2 == 0 ? -1 : 1 } : new[] { -1, 1 }) Grow(q, a + s * (.95f + R() * .35f), L * .92f, r1 * .6f, t + .05f, depth + 1);
                pt = q; r = r1;
            }
        }
        foreach (int s in new[] { -1, 1 }) { rng = new System.Random(91); Grow(V(0, 1.78f, s * (z - .035f)), 0, .14f, .034f, 0, 0); }
        float max = pieces.Max(p => p.t); pieces = pieces.OrderBy(p => p.t).ToList(); var lp = new LowPoly();
        foreach (var p in pieces) // open 4-sided pieces: 8 triangles each
        {
            Vector3 d = (p.b - p.a).normalized, u = Vector3.forward, v = Vector3.Cross(d, u).normalized; var ea = new Vector3[4]; var eb = new Vector3[4];
            for (int k = 0; k < 4; k++) { float g = k * Mathf.PI / 2; var o = u * Mathf.Cos(g) + v * Mathf.Sin(g); ea[k] = p.a + o * p.r0; eb[k] = p.b + o * p.r1; }
            for (int k = 0; k < 4; k++) { int j = (k + 1) % 4; var o = (ea[k] + ea[j]) / 2 - p.a; lp.Tri(ea[k], ea[j], eb[j], o, Col.Root); lp.Tri(ea[k], eb[j], eb[k], o, Col.Root); }
        }
        var g2 = NurseryKit.Part(tank, "Roots", lp, default, 0, 1, NurseryKit.Plain("M_Nursery_Root", Col.Root, .25f), false);
        var roots = g2.AddComponent<NurseryRoots>(); roots.times = pieces.Select(p => p.t / max).ToArray(); roots.indicesPerPiece = 24;
    }

    // ---------------------------------------------------------------- station 1: choose
    public static readonly (string kind, string drawer)[] Drawers = { ("Pea", "Cube (4)"), ("Sunflower", "Cube (5)"), ("Tomato", "Cube (2)") };
    static LowPoly SeedShape(LowPoly lp, string kind, float r, Vector3 at, Vector3 rot) => kind == "Sunflower" ? lp.SunSeed(r, at, rot) : kind == "Pea" ? lp.Rock(r * .62f, Col.Pea, .04f, at) : lp.Rock(r * .7f, Col.Tomato, .1f, at, .35f);
    static void Choose()
    {
        var s = NurseryKit.Group(root, "Station 1 Choose");
        foreach (var (kind, drawer) in Drawers)
        {
            var box = BuildNurseryLayout.Box(wing.Find("Nursery Props/04 Potting and Seed Storage/Six-Drawer Seed Cabinet/" + drawer)); var lp = new LowPoly(kind.Length); float top = box.max.y - .07f;
            for (int i = 0; i < 26; i++) SeedShape(lp, kind, .05f, V(lp.Rnd(-.1f, .1f), lp.Rnd(-.015f, .02f), lp.Rnd(-.19f, .19f)), V(80 + lp.Rnd(-15, 15), lp.Rnd(0, 360), lp.Rnd(0, 60)));
            lp.Slab(.27f, .05f, .44f, Col.Sub, .005f, V(0, -.06f, 0)); var p = V(box.min.x + .16f, top, box.center.z);
            NurseryKit.Part(s, kind + " Seeds", lp, p);
            NurseryKit.Part(s, kind + " Seed", SeedShape(new LowPoly(), kind, .075f, default, default), p + V(-.02f, .055f, 0)).transform.localRotation = Quaternion.Euler(75, 90, 0);
            NurseryKit.Text(s, kind == "Sunflower" ? "Drawer B" : kind == "Pea" ? "Drawer A" : "Drawer C", V(box.min.x - .012f, box.min.y + .1f, box.center.z), .3f, .09f, NurseryKit.ColorOf(Col.Ivory), .7f, 90);
        }
        var card = NurseryKit.Part(s, "Seed Wanted Card", new LowPoly().Slab(.66f, .44f, .03f, Col.Brass, .012f).Slab(.6f, .38f, .02f, Col.Ivory, .008f, V(0, .03f, -.015f)).SunSeed(.1f, V(.21f, .16f, -.045f), V(0, 0, 200)), V(5.02f, 1.655f, -6.9f), 90, 1, NurseryKit.Sign);
        card.transform.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(10, 0, 0);
        var head = NurseryKit.Title(card.transform, NurserySurfaces.CardTitle, V(-.06f, .325f, -.028f), .42f, .1f, NurseryKit.ColorOf(Col.Dark), .6f); head.alignment = TextAlignmentOptions.Left;
        var hint = NurseryKit.Text(card.transform, NurserySurfaces.CardHint, V(-.06f, .175f, -.028f), .42f, .16f, NurseryKit.ColorOf(Col.Dark), .5f); hint.alignment = TextAlignmentOptions.Left; hint.enableAutoSizing = false; card.transform.localScale = Vector3.one * NurserySurfaces.CardSize; hint.fontSize = .5f; hint.lineSpacing = 0;
    }

    // ---------------------------------------------------------------- station 2: plant
    public static readonly (string kind, string sample, Col col)[] Soils = { ("Sand", "LIGHT SOIL Sample", Col.Sand), ("Potting mix", "POTTING MIX Sample", Col.Soil), ("Clay", "DARK SOIL Sample", Col.Clay) };
    static void Plant()
    {
        var s = NurseryKit.Group(root, "Station 2 Plant"); var display = wing.Find("Nursery Props/05 Nursery Shelving/Nursery Display Table/Plants and Soils Display/Soil Sample Display");
        foreach (var (kind, sample, col) in Soils)
        {
            var box = display.Find(sample); var surface = box.Find("Soil Surface"); surface.GetComponent<Renderer>().sharedMaterial = NurseryKit.Plain("M_Nursery_" + kind.Replace(" ", ""), col);
            var b = BuildNurseryLayout.Box(surface); var lp = new LowPoly(kind.Length + 2);
            if (kind == "Clay") for (int i = 0; i < 11; i++) lp.Rock(lp.Rnd(.035f, .06f), i % 3 == 0 ? Col.TerraDark : col, .22f, V(lp.Rnd(-.1f, .1f), lp.Rnd(0, .05f), lp.Rnd(-.12f, .12f)), .7f);
            else { lp.Lathe(new[] { .155f, 0, .13f, .035f, .06f, .085f, 0, .1f }, col, 9, .008f); if (kind != "Sand") for (int i = 0; i < 14; i++) lp.Rock(.012f, i % 3 == 0 ? Col.Ivory : Col.Sub, .2f, V(Mathf.Cos(i * 2.4f) * .009f * i, .1f - i * .0055f, Mathf.Sin(i * 2.4f) * .009f * i)); }
            NurseryKit.Part(s, kind + " Heap", lp, V(b.center.x, b.max.y - .01f, b.center.z));
            foreach (var tx in box.GetComponentsInChildren<TextMeshPro>()) { tx.text = kind.ToUpper(); tx.font = NurseryKit.Font; }
        }
        NurseryKit.Part(s, "Seed Dish", new LowPoly().Lathe(new[] { 0, 0, .09f, 0, .16f, .04f, .145f, .045f, .08f, .018f, 0, .018f }, Col.Brass, 9), V(1.5f, .815f, -4.66f));
    }

    // ---------------------------------------------------------------- station 3: care
    static void Care()
    {
        var s = NurseryKit.Group(root, "Station 3 Care"); var g = NurseryKit.Group(s, "Water Gauge", V(5.12f, .1f, 4.97f), 90);
        var b = new LowPoly(); b.Taper(.3f, .75f, .24f, .7f, Col.Ivory).Slab(.34f, 1.05f, .09f, Col.Dark, .03f, V(0, .72f, 0)).Slab(.12f, .86f, .02f, Col.Ivory, .006f, V(-.06f, .8f, -.05f));
        b.Slab(.15f, .215f, .012f, Col.Leaf, .003f, V(-.06f, .8f + .5f * .86f, -.064f)); // green zone: 0.5 to 0.75
        b.Tube(new[] { V(0, 1.7f, .02f), V(0, 2.2f, .05f), V(0, 2.62f, .2f), V(0, 2.68f, .55f) }, .025f, .025f, Col.Brass, 6, 9); // joins the wall pipe
        b.Tube(new[] { V(0, .84f, -.4f), V(0, .7f, -.38f), V(0, .62f, -.25f), V(0, .6f, -.1f) }, .028f, .028f, Col.Brass, 6, 8).Lathe(new[] { 0, 0, .035f, 0, .16f, .15f, .145f, .155f, .03f, .03f, 0, .03f }, Col.Brass, 10, 0, V(0, .83f, -.4f));
        NurseryKit.Part(g, "Gauge Body", b);
        NurseryKit.Part(g, "Gauge Fill", new LowPoly().Slab(.07f, .86f, .02f, Col.Water, .002f), V(-.06f, .8f, -.075f), 0, 1, NurseryKit.Plain("M_Nursery_WaterFill", Col.Water, .45f), false);
        var valve = new LowPoly(); var ring = Enumerable.Range(0, 9).Select(i => V(Mathf.Cos(i * Mathf.PI / 4) * .09f, Mathf.Sin(i * Mathf.PI / 4) * .09f, 0)).ToArray();
        valve.Tube(ring, .018f, .018f, Col.Red, 5, 16); for (int i = 0; i < 3; i++) { float a = i * 2.094f; valve.Bar(Vector3.zero, V(Mathf.Cos(a) * .09f, Mathf.Sin(a) * .09f, 0), .013f, .013f, Col.Red, 4); } valve.Bar(V(0, 0, 0), V(0, 0, .1f), .02f, .02f, Col.Dark, 6);
        NurseryKit.Part(g, "Drain Valve", valve, V(0, .4f, -.21f));
        NurseryKit.Text(g, "Good", V(.105f, .8f + .625f * .86f, -.05f), .1f, .12f, NurseryKit.ColorOf(Col.Ivory), .3f); NurseryKit.Text(g, "Too\nwet", V(.105f, .8f + .87f * .86f, -.05f), .13f, .1f, NurseryKit.ColorOf(Col.Ivory), .3f); NurseryKit.Text(g, "Dry", V(.105f, .8f + .22f * .86f, -.05f), .13f, .1f, NurseryKit.ColorOf(Col.Ivory), .3f);
        NurseryKit.Text(g, "Drain", V(0, .17f, -.145f), .22f, .09f, NurseryKit.ColorOf(Col.Dark), .5f);
        NurseryKit.Part(s, "Watering Can", new LowPoly().WateringCan(Col.Brass), V(5.2f, .945f, 4.52f), 100);
        NurseryKit.Part(s, "Sink Tap", new LowPoly().Tube(new[] { V(0, 0, .16f), V(0, .34f, .16f), V(0, .42f, .04f), V(0, .3f, -.08f) }, .025f, .025f, Col.Brass, 6, 10).Lathe(new[] { 0, 0, .05f, 0, .05f, .03f, 0, .03f }, Col.Brass, 6, 0, V(0, .2f, .16f)), V(5.55f, .95f, 5.8f), 90);
    }

    // ---------------------------------------------------------------- station 4: order
    static void Order()
    {
        var s = NurseryKit.Group(root, "Station 4 Order", V(-4.4f, .675f, -1.6f), -90); var ring = new[] { Col.Sand, Col.Pea, Col.Leaf, Col.LeafDark, Col.Pink };
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * .74f, h = .05f + i * .06f; var p = NurseryKit.Group(s, "Plinth " + (i + 1), V(x, 0, .27f));
            NurseryKit.Part(p, "Step", new LowPoly().Lathe(new[] { .24f, 0, .22f, h, 0, h }, Col.Ivory, 8, 0, default, V(0, 22.5f, 0)));
            NurseryKit.Part(p, "Light Ring", new LowPoly().Lathe(new[] { .19f, 0, .17f, .015f, 0, .015f }, ring[i], 8, 0, default, V(0, 22.5f, 0)), V(0, h, 0));
            var tag = NurseryKit.Part(p, "Number", new LowPoly().Slab(.16f, .16f, .02f, Col.Dark, .008f), V(0, 0, -.25f)); tag.transform.localRotation = Quaternion.Euler(18, 0, 0); NurseryKit.Text(tag.transform, (i + 1).ToString(), V(0, .08f, -.012f), .15f, .15f, NurseryKit.ColorOf(Col.Ivory), 1.1f);
        }
        int n = 0; foreach (int st in new[] { 3, 5, 1, 4, 2 })
        {
            float k = new[] { 0, .72f, .8f, .85f, .95f, 1.05f }[st]; var lp = new LowPoly(st);
            lp.Push(default, default, k); lp.Pot(st, n % 2 == 0 ? Col.Terra : Col.TerraDark); lp.Pop(); lp.Push(V(0, PotTop[st % 4] * k + .01f, 0), default, .66f); lp.Sunflower(st); lp.Pop();
            NurseryKit.Part(s, "Pot " + StageNames[st], lp, V(-1.48f + n * .74f, .005f, -.27f)); n++;
        }
        var lever = NurseryKit.Group(s, "Lamp Lever", V(2.4f, 0, -.2f)); NurseryKit.Part(lever, "Box", new LowPoly().Taper(.07f, .32f, .07f, .8f, Col.WoodDark).Slab(.22f, .3f, .1f, Col.Ivory, .02f, V(0, .3f, 0)).Slab(.05f, .2f, .02f, Col.Dark, .004f, V(0, .35f, -.05f)));
        NurseryKit.Part(lever, "Arm", new LowPoly().Bar(Vector3.zero, V(0, 0, -.18f), .02f, .015f, Col.Dark, 6).Rock(.045f, Col.Terra, .04f, V(0, 0, -.19f)), V(0, .45f, -.05f)).transform.localRotation = Quaternion.Euler(-35, 0, 0);
        NurseryKit.Text(lever, "Grow lamp", V(0, .57f, -.055f), .2f, .07f, NurseryKit.ColorOf(Col.Dark), .55f);
    }

    // ---------------------------------------------------------------- signs
    static void Signs()
    {
        var s = NurseryKit.Group(root, "Signs");
        // hanging signs: wooden frame, ivory board, coloured number, name, and what to do there; the same on both sides
        void Hang(int number, string name, string what, float x, float z, float yaw, Col c)
        {
            float roof = 3f + (6f - Mathf.Abs(x)) / 2 - 2.55f; var lp = new LowPoly().Slab(1.34f, .5f, .05f, Col.Wood, .02f, V(0, -.25f, 0)).Slab(1.25f, .41f, .07f, Col.Ivory, .012f, V(0, -.205f, 0));
            foreach (int k in new[] { -1, 1 }) { lp.Bar(V(k * .5f, .23f, 0), V(k * .5f, roof, 0), .008f, .008f, Col.Dark, 4); lp.Lathe(new[] { .145f, 0, .145f, .012f, .13f, .022f, 0, .022f }, c, 12, 0, V(-.425f * -k, 0, k * .034f), V(k * 90, 0, 0)); }
            var g = NurseryKit.Part(s, "Sign " + number + " " + name, lp, V(x, 2.55f, z), yaw, 1, NurseryKit.Sign);
            foreach (int side in new[] { 0, 180 })
            {
                var face = NurseryKit.Group(g.transform, side == 0 ? "Front" : "Back", default, side); NurseryKit.Title(face, number.ToString(), V(-.425f, .003f, -.06f), .28f, .28f, NurseryKit.ColorOf(Col.Ivory), 2.1f);
                var t = NurseryKit.Title(face, name, V(.175f, .05f, -.04f), .8f, .24f, NurseryKit.ColorOf(Col.Dark), 2.1f); t.alignment = TextAlignmentOptions.Left;
                var u = NurseryKit.Text(face, what, V(.175f, -.105f, -.04f), .8f, .1f, Color.Lerp(NurseryKit.ColorOf(c), NurseryKit.ColorOf(Col.Dark), .5f), .78f); u.alignment = TextAlignmentOptions.Left; u.enableAutoSizing = false; u.fontSize = .78f; u.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
        Hang(1, "Choose", NurserySurfaces.SignText, 4.75f, -6.9f, 76, Col.Ochre); Hang(2, "Plant", "Pick a soil and sow", 2.5f, -3.63f, 90, Col.TerraDark); Hang(3, "Care", "Water it just right", 4.95f, 4.9f, 90, Col.Blue); Hang(4, "Order", "Light and growth", -4.45f, -3.0f, -90, Col.LeafDark);

        // standing signs: heading, short line, two calm lines, and a button only when the sign can be selected
        void Wooden(string path, string title, string body, string button, Col line, bool back = false)
        {
            var t = wing.Find("Nursery Props/" + path); string name = back ? "Sign Back" : "Sign Face"; var old = t.Find(name); if (old) Object.DestroyImmediate(old.gameObject); float lift = button == null ? -.025f : 0;
            var lp = new LowPoly().Slab(.66f, .345f, .012f, Col.Ivory, .004f, V(0, -.1725f, 0)).Slab(.09f, .008f, .006f, line, .001f, V(0, .062f + lift, -.007f)); if (button != null) lp.Slab(.3f, .062f, .012f, Col.TerraDark, .005f, V(0, -.15f, -.008f));
            var f = NurseryKit.Part(t, name, lp, V(0, 1.257f, back ? .058f : -.058f), back ? 180 : 0, 1, NurseryKit.Sign).transform;
            NurseryKit.Title(f, title, V(0, .115f + lift, -.009f), .62f, .08f, NurseryKit.ColorOf(Col.Dark), .56f); var b = NurseryKit.Text(f, body, V(0, -.018f + lift, -.009f), .58f, .13f, NurseryKit.ColorOf(Col.Dark), .36f); b.enableAutoSizing = false; b.fontSize = .36f; b.lineSpacing = 0;
            if (button != null) NurseryKit.Title(f, button, V(0, -.119f, -.017f), .28f, .05f, NurseryKit.ColorOf(Col.Ivory), .33f);
        }
        const string display = "01 Growth and Specimen Displays/Display Sign ";
        Wooden("05 Nursery Shelving/Nursery Sign", "Seed & Growth Nursery", "Grow one seed\nuntil it blooms", "Start", Col.Leaf);
        Wooden(display + "02", "Final check", "Three questions about\nyour sunflower", "Begin", Col.Ochre); Wooden(display + "02", "Final check", "Come back here when\nyour plant has grown", null, Col.Ochre, true); // its back faces the door
        Wooden(display + "01", "Two halves of a plant", "Roots take in water.\nLeaves catch the light.", null, Col.Leaf);

        // easel for the task board
        var e = new LowPoly(); foreach (int k in new[] { -1, 1 }) e.Bar(V(k * .42f, 0, -.05f), V(k * .3f, 2.02f, .1f), .03f, .025f, Col.WoodDark, 4); e.Bar(V(0, 0, .62f), V(0, 1.9f, .1f), .028f, .022f, Col.WoodDark, 4).Slab(1.12f, .05f, .14f, Col.Wood, .012f, V(0, .72f, -.08f)).Slab(1.16f, 1.2f, .03f, Col.Wood, .012f, V(0, .77f, -.055f));
        NurseryKit.Part(s, "Task Board Easel", e, V(-3.0f, .1f, -4.3f), -40);
    }

    // ---------------------------------------------------------------- flower beds that bloom at the end
    static void Blooms()
    {
        var s = NurseryKit.Group(root, "Blooms"); var pal = new[] { (Col.Petal, Col.PetalDeep), (Col.Pink, Col.Coral), (Col.Coral, Col.PetalDeep), (Col.Lavender, Col.Pink), (Col.Ivory, Col.Petal) };
        var open = pal.Select((p, i) => new LowPoly().Sunflower(5, p.Item1, p.Item2).Bake("Bloom " + i)).ToArray(); var bud = new[] { new LowPoly().Sunflower(3).Bake("Bud 3"), new LowPoly().Sunflower(4).Bake("Bud 4") }; var rnd = new System.Random(4); int n = 0;
        void Bloom(float x, float y, float z, float k)
        {
            var g = NurseryKit.Group(s, "Flower " + (++n), V(x, y, z), (float)rnd.NextDouble() * 50 - 25, k);
            NurseryKit.Part(g, "Bud", bud[n % 2], default, 0, .85f); NurseryKit.Part(g, "Open", open[n % 5]).SetActive(false);
        }
        foreach (float x in new[] { -.67f, 1.68f })
        {
            var bed = new LowPoly(8); bed.Tray(.5f, .1f, 2.9f, .03f, Col.WoodDark).Slab(.45f, .07f, 2.84f, Col.Soil, .01f, V(0, .015f, 0)); for (int i = 0; i < 14; i++) bed.Rock(.022f, i % 3 == 0 ? Col.Sub : Col.Soil, .2f, V(bed.Rnd(-.18f, .18f), .085f, bed.Rnd(-1.3f, 1.3f)), .7f);
            NurseryKit.Part(s, "Flower Bed", bed, V(x, .985f, 5f)); for (int i = 0; i < 6; i++) Bloom(x + (float)rnd.NextDouble() * .12f - .06f, 1.065f, 3.8f + i * .48f, .45f + (float)rnd.NextDouble() * .2f);
        }
    }
}
