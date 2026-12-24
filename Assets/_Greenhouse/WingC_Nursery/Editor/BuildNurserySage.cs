using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static BuildNurseryInteractions;
using static LowPoly;
using Object = UnityEngine.Object;

/// <summary>Step 11 of Level 3: the "Sage Greenhouse" look for everything that can be read: signs, labels, task boards, captions, quiz, seed card, water gauge and guide.
/// The pictures are in UI/Sage (cleaned copies of the sprite pack). Flat boards in the room share one picture and one material. All words stay live text.
/// Only changes how things look; places, tasks and links stay the same. Safe to run again. Step 9 and 10 call it by themselves.</summary>
public static class BuildNurserySage
{
    const string UI = NurseryKit.Root + "UI/Sage/", G1 = "Nursery Props/01 Growth and Specimen Displays/";
    static readonly Color Ink = new Color32(0x2B, 0x1B, 0x12, 255), Soft = new Color32(0x5B, 0x47, 0x36, 255), Moss = new Color32(0x3F, 0x61, 0x48, 255);
    static Transform wing, root; static NurseryLevel level;

    [MenuItem("Chlorova/Wing C/11 Apply Sage UI", true)] static bool Can() => !Application.isPlaying;
    [MenuItem("Chlorova/Wing C/11 Apply Sage UI")]
    static void Menu() { if (Apply()) BuildNurseryLayout.Done("Sage UI applied"); }

    public static bool Apply()
    {
        wing = WingCPhotos.FindWing(); root = wing ? wing.Find(BuildNurseryObjects.RootName) : null; if (!root) { Debug.LogError("[Wing C] Open WingC_Level3 first."); return false; }
        level = root.GetComponentInChildren<NurseryLevel>(true); Import(); NurseryKit.StartBuild();
        Hanging(); Standing(); SmallLabels(); SeedCard(); Gauge(); ClimateBoard(); OrderCards(); Marker();
        foreach (var v in root.GetComponentsInChildren<NurseryTaskBoard>(true)) TaskBoard(v);
        foreach (var q in new[] { level.quiz, level.quiz2 }) if (q) Quiz(q);
        Hud(root.GetComponentInChildren<NurseryVoice>(true)); Footsteps(); NurserySurfaces.Overlaps(wing, root);
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(NurseryKit.MeshFile)); return true;
    }

    // ---------------------------------------------------------------- pictures, material and fonts
    struct Pic { public Rect uv; public float w, h, border; }
    static Dictionary<string, Pic> pics;

    static void Import()
    {
        var borders = new Dictionary<string, Vector4> { ["panel"] = V4(62), ["plate"] = V4(48), ["plate_wrong"] = V4(48), ["button"] = V4(50), ["track"] = V4(28), ["fill"] = V4(28), ["row"] = V4(10) };
        foreach (var n in new[] { "normal", "hover", "pressed", "right", "correct", "wrong" }) borders["answer_" + n] = new Vector4(64, 30, 64, 30);
        foreach (var file in Directory.GetFiles(UI, "*.png"))
        {
            var path = file.Replace('\\', '/'); var i = (TextureImporter)AssetImporter.GetAtPath(path); string n = Path.GetFileNameWithoutExtension(path); bool atlas = n == "SageAtlas"; if (!i) continue;
            var s = new TextureImporterSettings(); i.ReadTextureSettings(s); var want = atlas ? TextureImporterType.Default : TextureImporterType.Sprite; var border = borders.TryGetValue(n, out var b) ? b : Vector4.zero;
            if (i.textureType == want && i.userData == "sage 1" && i.spriteBorder == border) continue;
            i.textureType = want; i.alphaIsTransparency = true; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Clamp; i.filterMode = FilterMode.Trilinear; i.anisoLevel = 8; i.maxTextureSize = 2048; i.textureCompression = TextureImporterCompression.CompressedHQ; i.userData = "sage 1";
            if (!atlas) { i.ReadTextureSettings(s); s.textureType = want; s.spriteMode = 1; s.spriteBorder = border; s.spriteMeshType = SpriteMeshType.FullRect; s.mipmapEnabled = true; s.alphaIsTransparency = true; i.SetTextureSettings(s); }
            else { i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .5f; }
            i.SaveAndReimport();
        }
        var lines = File.ReadAllLines(UI + "SageAtlas.txt"); var size = lines[0].Split(' ').Select(float.Parse).ToArray(); pics = new Dictionary<string, Pic>();
        foreach (var l in lines.Skip(1).Where(l => l.Length > 0)) { var p = l.Split(' '); float x = float.Parse(p[1]), y = float.Parse(p[2]), w = float.Parse(p[3]), h = float.Parse(p[4]); pics[p[0]] = new Pic { uv = new Rect(x / size[0], 1 - (y + h) / size[1], w / size[0], h / size[1]), w = w, h = h, border = float.Parse(p[5]) }; }
    }
    static Vector4 V4(float f) => new Vector4(f, f, f, f);
    static Sprite Pict(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(UI + n + ".png") ?? throw new Exception("[Wing C] missing picture " + n);

    /// <summary>All flat boards in the room. Cut out at the edge instead of see-through, so it is always drawn in the right order.</summary>
    static Material Mat => NurseryKit.Mat("M_Nursery_Sage", m =>
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(UI + "SageAtlas.png"); m.mainTexture = t; m.SetTexture("_BaseMap", t); m.SetTexture("_EmissionMap", t); m.SetColor("_BaseColor", new Color(.66f, .66f, .66f)); m.SetColor("_SpecColor", Color.black);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.38f, .38f, .38f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f); m.SetFloat("_AlphaToMask", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
    });

    static readonly Dictionary<string, TMP_FontAsset> fonts = new Dictionary<string, TMP_FontAsset>();
    /// <summary>Display = headings and buttons, Quiz = answers and the story (italic), Text = the rest.</summary>
    static TMP_FontAsset Font(string kind)
    {
        if (fonts.TryGetValue(kind, out var f) && f) return f; string path = NurseryKit.Root + "UI/Sage/Fonts/Sage " + kind + " SDF.asset"; f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (!f)
        {
            string ttf = kind == "Display" ? "HoneyNurseryDisplay-Bold" : kind == "Quiz" ? "HoneyNurseryQuiz-BoldItalic" : "SourceSans3-Regular";
            f = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(UI + "Fonts/" + ttf + ".ttf"), 84, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            if (!f.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;?!&'\"-/%()+", out string missing)) Debug.LogWarning("[Wing C] font " + kind + " has no " + missing);
            f.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(f, path); f.atlasTexture.name = "Atlas"; f.material.name = "Sage " + kind; AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f); AssetDatabase.SaveAssets();
        }
        return fonts[kind] = f;
    }

    // ---------------------------------------------------------------- flat boards in the room
    /// <summary>One flat picture, front to -Z. With a border the corners keep their size and only the middle stretches.</summary>
    static Mesh Flat(string pic, float w, float h, float border, string name)
    {
        var p = pics[pic]; var m = new Mesh { name = "S " + name }; float b = p.border > 0 ? Mathf.Min(border, w * .49f, h * .49f) : 0;
        float[] xs = b > 0 ? new[] { -w / 2, -w / 2 + b, w / 2 - b, w / 2 } : new[] { -w / 2, w / 2 }, ys = b > 0 ? new[] { -h / 2, -h / 2 + b, h / 2 - b, h / 2 } : new[] { -h / 2, h / 2 };
        float[] us = b > 0 ? new[] { 0, p.border / p.w, 1 - p.border / p.w, 1 } : new[] { 0f, 1 }, vs = b > 0 ? new[] { 0, p.border / p.h, 1 - p.border / p.h, 1 } : new[] { 0f, 1 }; int n = xs.Length;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { v.Add(V(xs[x], ys[y], 0)); uv.Add(new Vector2(p.uv.x + us[x] * p.uv.width, p.uv.y + vs[y] * p.uv.height)); }
        for (int y = 0; y < n - 1; y++) for (int x = 0; x < n - 1; x++) { int i = y * n + x; t.AddRange(new[] { i, i + n, i + n + 1, i, i + n + 1, i + 1 }); }
        m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(v.Select(_ => Vector3.back).ToList()); m.SetTriangles(t, 0); m.RecalculateBounds(); return NurseryKit.Save(m);
    }
    /// <summary>A block with the outline of the picture, just behind it, so the board has a real edge.</summary>
    static LowPoly Block(Vector2[] o, float front, float back, Col c)
    {
        var lp = new LowPoly(); Vector2 mid = o.Aggregate(Vector2.zero, (a, b) => a + b) / o.Length; Vector3 P(Vector2 q, float z) => V(q.x, q.y, z);
        for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; lp.Quad(P(a, front), P(b, front), P(b, back), P(a, back), P((a + b) / 2 - mid, 0), c); lp.Tri(P(mid, front), P(a, front), P(b, front), Vector3.back, c); lp.Tri(P(mid, back), P(a, back), P(b, back), Vector3.forward, c); } return lp;
    }
    static Vector2[] Octagon(float w, float h, float c) { w /= 2; h /= 2; Vector2 Q(float x, float y) => new Vector2(x, y); return new[] { Q(-w + c, h), Q(w - c, h), Q(w, h - c), Q(w, -h + c), Q(w - c, -h), Q(-w + c, -h), Q(-w, -h + c), Q(-w, h - c) }; }

    /// <summary>A board: the picture, and behind it a block that gives it an edge. depth 0 = only the picture.</summary>
    static Transform Board(Transform parent, string name, string pic, float w, float h, float border, Vector3 p, float yaw = 0, float depth = .03f, Vector2[] outline = null, Col edge = Col.Sage)
    {
        var t = NurseryKit.Part(parent, name, Flat(pic, w, h, border, name), p, yaw, 1, Mat, false).transform; if (depth <= 0) return t;
        var o = (outline ?? Octagon(w, h, border * .66f)).Select(q => q * (1 - .012f / Mathf.Min(w, h))).ToArray(); NurseryKit.Part(t, "Edge", Block(o, .004f, .004f + depth, edge).Bake("S " + name + " Edge")); return t;
    }
    static TextMeshPro Text(Transform parent, string text, Vector3 p, float w, float h, float size, string font = "Display", Color? c = null, TextAlignmentOptions a = TextAlignmentOptions.Center, bool wrap = false)
    {
        var t = NurseryKit.Text(parent, text, p, w, h, c ?? Ink, size); Style(t, font, c ?? Ink); t.alignment = a; t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; return t;
    }
    static void Style(TMP_Text t, string font, Color c) { t.font = Font(font); t.fontSharedMaterial = Font(font).material; t.color = c; t.fontStyle = FontStyles.Normal; EditorUtility.SetDirty(t); }
    static void Clear(Transform t, params string[] keep) { foreach (var c in t.Cast<Transform>().ToArray()) if (!keep.Contains(c.name)) Object.DestroyImmediate(c.gameObject); }
    static void Swap(Transform t, Mesh mesh, Material mat) { t.GetComponent<MeshFilter>().sharedMesh = mesh; t.GetComponent<MeshRenderer>().sharedMaterial = mat; }

    // ---------------------------------------------------------------- 5 stations: a wooden rod under the roof, two hooks and the board, the same on both sides
    static void Hanging()
    {
        foreach (var g in root.GetComponentsInChildren<Transform>(true).Where(t => t.parent.name.StartsWith("Signs") && t.name.StartsWith("Sign ") && char.IsDigit(t.name[5])).ToArray())
        {
            int number = g.name[5] - '0'; string name = g.name.Substring(7); Clear(g); float roof = 3f + (6f - Mathf.Abs(root.InverseTransformPoint(g.position).x)) / 2 - 2.55f; var lp = new LowPoly();
            lp.Bar(V(-.6f, .33f, 0), V(.6f, .33f, 0), .032f, .032f, Col.Wood, 8); foreach (int k in new[] { -1, 1 }) lp.Bar(V(k * .6f, .33f, 0), V(k * .63f, .33f, 0), .038f, .038f, Col.WoodDark, 8).Slab(.05f, .2f, .02f, Col.SeedDark, .004f, V(k * .4f, .19f, 0)).Slab(.062f, .082f, .076f, Col.SeedDark, .01f, V(k * .4f, .289f, 0)).Bar(V(k * .5f, .35f, 0), V(k * .5f, roof, 0), .008f, .008f, Col.Dark, 4);
            Swap(g, lp.Bake("S Hanger " + number), NurseryKit.Main);
            foreach (int side in new[] { 0, 180 }) { var b = Board(g, side == 0 ? "Front" : "Back", "panel", 1.24f, .5f, .13f, side == 0 ? V(0, 0, -.022f) : V(0, 0, .022f), side, side == 0 ? .036f : 0); Text(b, number + " " + name, V(0, .002f, -.004f), 1.04f, .34f, 2.45f); }
        }
    }

    // ---------------------------------------------------------------- 3 and 4: the signs on a post
    static readonly Vector2[] Gable = { new Vector2(-.5f, .19f), new Vector2(0, .5f), new Vector2(.5f, .19f), new Vector2(.5f, -.37f), new Vector2(.42f, -.5f), new Vector2(-.42f, -.5f), new Vector2(-.5f, -.37f) };
    static Transform Fresh(string path, string name) { var t = wing.Find(path); if (!t) throw new Exception("[Wing C] missing " + path); var old = t.Find(name); if (old) Object.DestroyImmediate(old.gameObject); return t; }
    static XRSimpleInteractable Button(Transform face, Vector3 centre, Vector3 size, params Transform[] glow) { var c = face.gameObject.AddComponent<BoxCollider>(); c.center = centre; c.size = size; return Select(face.gameObject, glow.Select(g => g.GetComponent<Renderer>()).ToArray()); }

    static void Standing()
    {
        // welcome: the greenhouse gable, and the seed drawer to press
        const float w = .86f, h = w * 392 / 596;
        var f = Board(Fresh("Nursery Props/05 Nursery Shelving/Nursery Sign", "Sign Face"), "Sign Face", "welcome", w, h, 0, V(0, 1.335f, -.082f), 0, .03f, Gable.Select(q => new Vector2(q.x * w, q.y * h)).ToArray());
        Text(f, "Seed & Growth\nNursery", V(0, -.012f, -.004f), .72f, .2f, .9f).lineSpacing = -42;
        const float dw = .56f, dh = dw * 218 / 592; var d = Board(f, "Start Drawer", "drawer", dw, dh, 0, V(0, -h / 2 - dh / 2 - .012f, -.03f), 0, .06f, Octagon(dw, dh, .02f), Col.Ochre); Text(d, "Start", V(0, .006f, -.004f), .27f, .12f, .92f);
        level.startSign = Button(f, V(0, -.09f, -.02f), V(w, h + dh, .09f), f, d);

        // quiz: the invitation and the button under it
        XRSimpleInteractable Invite(string sign, string name, string text, float z, float yaw) { var i = Board(Fresh(G1 + sign, name), name, "panel", .8f, .42f, .11f, V(0, 1.29f, z), yaw); Text(i, text, V(0, 0, -.004f), .64f, .24f, 1.3f); var b = Board(i, "Begin Button", "button", .44f, .175f, .055f, V(0, -.31f, -.01f), 0, .034f); Text(b, "Begin", V(0, 0, -.004f), .34f, .11f, .84f); return Button(i, V(0, -.09f, -.01f), V(.82f, .62f, .07f), i, b); }
        level.quizSign = Invite("Display Sign 02", "Sign Face", "First Quiz", -.078f, 0); if (level.quiz2) level.quizSign2 = Invite("Display Sign 01", "Sign Back", "Final Quiz", .078f, 180);
        var back = Board(Fresh(G1 + "Display Sign 02", "Sign Back"), "Sign Back", "panel", .8f, .42f, .11f, V(0, 1.29f, .078f), 180); Text(back, "First Quiz", V(0, .062f, -.004f), .62f, .13f, .95f); Text(back, "Come back when\nyour plant has grown", V(0, -.072f, -.004f), .62f, .12f, .46f, "Text").lineSpacing = -14;
        var fact = Board(Fresh(G1 + "Display Sign 01", "Sign Face"), "Sign Face", "panel", .8f, .42f, .11f, V(0, 1.29f, -.078f)); Text(fact, "Two halves of a plant", V(0, .072f, -.004f), .64f, .11f, .66f); Text(fact, "Roots take in water.\nLeaves catch the light.", V(0, -.06f, -.004f), .62f, .13f, .48f, "Text").lineSpacing = -14;

        var tank = root.Find("Soil Tank/Tank Label"); Clear(tank); Swap(tank, Flat("panel", 2.3f, .34f, .1f, "Tank Label"), Mat); NurseryKit.Part(tank, "Edge", Block(Octagon(2.29f, .33f, .066f), .004f, .034f, Col.Sage).Bake("S Tank Label Edge")); Text(tank, "What happens underground?", V(0, 0, -.004f), 2.06f, .22f, 1.6f);
        foreach (var o in new Object[] { level, level.quiz }) EditorUtility.SetDirty(o);
    }

    // ---------------------------------------------------------------- 11 small labels
    /// <summary>Puts a small plate behind a text that is already there. The plate hangs on the text, so it moves with it.</summary>
    static void Plate(TMP_Text t, float w, float h, float size, float border = .028f)
    {
        var old = t.transform.Find("Plate"); if (old) Object.DestroyImmediate(old.gameObject); Style(t, "Display", Ink); t.enableAutoSizing = true; t.fontSizeMin = .1f; t.fontSizeMax = size; t.textWrappingMode = TextWrappingModes.NoWrap; t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(w - border * 1.6f, h - border * .9f);
        var p = Board(t.transform, "Plate", "plate", w, h, border, V(0, 0, .004f), 0, 0); var s = t.transform.lossyScale; p.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
        if (Mathf.Abs(s.x - 1) > .01f) { t.rectTransform.sizeDelta = new Vector2((w - border * 1.6f) / s.x, (h - border * .9f) / s.y); t.fontSizeMax = size / s.y; }
    }
    static void SmallLabels()
    {
        foreach (var t in root.Find("Station 1 Choose").GetComponentsInChildren<TMP_Text>(true)) if (t.text.StartsWith("Drawer ")) Plate(t, .36f, .125f, .74f, .034f);
        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Tag ") && t.GetComponent<MeshFilter>()).ToArray()) { var x = t.GetComponentInChildren<TMP_Text>(true); float w = t.name == "Tag Window" ? .28f : .26f; Swap(t, Flat("plate", w, .1f, .028f, t.name), Mat); x.transform.localPosition = V(0, 0, -.004f); Fit(x, w, .1f, .56f); t.localPosition = V(t.localPosition.x, TagHeight(t), t.localPosition.z); if (t.GetComponent<MeshRenderer>()) t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (!t.Find("Edge")) NurseryKit.Part(t, "Edge", Block(Octagon(w - .004f, .096f, .018f), .003f, .013f, Col.Sage).Bake("S " + t.name + " Edge")); }
        for (int i = 1; i <= 5; i++) { var n = root.Find($"Station 4 Order/Plinth {i}/Number"); Swap(n, Flat("plate", .17f, .17f, .046f, "Number " + i), Mat); var x = n.GetComponentInChildren<TMP_Text>(true); n.localPosition = V(0, .082f, -.262f); x.transform.localPosition = V(0, .002f, -.004f); Fit(x, .17f, .17f, 1.15f); if (!n.Find("Edge")) NurseryKit.Part(n, "Edge", Block(Octagon(.165f, .165f, .03f), .003f, .016f, Col.Sage).Bake("S Number Edge " + i)); }
        foreach (var t in root.Find("Station 4 Order/Lamp Lever").GetComponentsInChildren<TMP_Text>(true)) { t.text = "Grow Lamp"; t.transform.localPosition = V(0, .69f, -.07f); Plate(t, .36f, .115f, .62f, .032f); }
        // the names on the soil trays are part of the old table; they get the same plates
        var trays = wing.Find("Nursery Props/05 Nursery Shelving/Nursery Display Table/Plants and Soils Display/Soil Sample Display");
        foreach (var t in trays.GetComponentsInChildren<TMP_Text>(true)) { string s = t.text.Trim(); t.text = s.Length < 2 ? s : char.ToUpper(s[0]) + s.Substring(1).ToLower(); Plate(t, .33f, .1f, .58f); PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
    }
    static float TagHeight(Transform t) => t.name == "Tag Window" ? .8375f : .72f;
    static void Fit(TMP_Text t, float w, float h, float size) { Style(t, "Display", Ink); t.enableAutoSizing = true; t.fontSizeMin = .1f; t.fontSizeMax = size; t.textWrappingMode = TextWrappingModes.NoWrap; t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(w * .84f, h * .8f); }

    // ---------------------------------------------------------------- 9 clue card
    static void SeedCard()
    {
        var c = root.Find("Station 1 Choose/Seed Wanted Card"); Clear(c); const float w = .78f, h = .36f; const float y = .21f;
        Swap(c, new LowPoly().Slab(.5f, .03f, .1f, Col.WoodDark, .008f, V(0, 0, .02f)).Bake("S Seed Card Foot"), NurseryKit.Main); var f = Board(c, "Card", "panel", w, h, .075f, V(0, y, -.02f));
        Board(f, "Seed", "seed", .2f, .2f * 202 / 168, 0, V(-.24f, 0, -.004f), 0, 0); Text(f, NurserySurfaces.CardTitle, V(.105f, .05f, -.004f), .43f, .1f, .66f, "Quiz"); Text(f, NurserySurfaces.CardHint, V(.105f, -.052f, -.004f), .43f, .08f, .46f, "Text");
    }

    // ---------------------------------------------------------------- 10 water gauge
    static void Gauge()
    {
        var g = root.Find("Station 3 Care/Water Gauge"); var n = g.GetComponent<NurseryWater>(); foreach (var t in g.GetComponentsInChildren<TMP_Text>(true)) if (t.text != "Drain" && t.text != "Drain Valve") Object.DestroyImmediate(t.gameObject);
        var b = new LowPoly(); b.Taper(.3f, .75f, .24f, .7f, Col.Ivory).Bar(V(0, .7f, .03f), V(0, 1.7f, .03f), .03f, .03f, Col.Brass, 8).Slab(.12f, .05f, .12f, Col.Brass, .012f, V(0, .745f, .03f));
        b.Tube(new[] { V(0, 1.68f, .03f), V(0, 2.2f, .05f), V(0, 2.62f, .2f), V(0, 2.68f, .55f) }, .025f, .025f, Col.Brass, 6, 9).Tube(new[] { V(0, .84f, -.4f), V(0, .7f, -.38f), V(0, .62f, -.25f), V(0, .6f, -.1f) }, .028f, .028f, Col.Brass, 6, 8).Lathe(new[] { 0, 0, .035f, 0, .16f, .15f, .145f, .155f, .03f, .03f, 0, .03f }, Col.Brass, 10, 0, V(0, .83f, -.4f));
        g.Find("Gauge Body").GetComponent<MeshFilter>().sharedMesh = b.Bake("S Gauge Body"); if (g.Find("Gauge Fill")) g.Find("Gauge Fill").gameObject.SetActive(false);
        if (g.Find("Dial")) Object.DestroyImmediate(g.Find("Dial").gameObject); const float w = .84f, k = w / 688, h = 314 * k; var round = Enumerable.Range(0, 15).Select(i => { float a = Mathf.PI * i / 14; return new Vector2(Mathf.Cos(a) * w * .495f, -h * .42f + Mathf.Sin(a) * h * .915f); }).Concat(new[] { new Vector2(-w * .495f, -h * .5f), new Vector2(w * .495f, -h * .5f) }).ToArray();
        var d = Board(g, "Dial", "gauge", w, h, 0, V(0, 1.45f, -.05f), 0, .035f, round); var hub = NurseryKit.Group(d, "Pointer", V(0, h / 2 - 286 * k, -.014f)); const float s = 1.12f; Board(hub, "Hand", "pointer", 108 * k * s, 126 * k * s, 0, V(0, 55 * k * s, 0), 0, 0);
        n.pointer = hub; hub.localRotation = Quaternion.Euler(0, 0, 66); n.gaugeFill = null; EditorUtility.SetDirty(n);
        var label = g.GetComponentsInChildren<TMP_Text>(true).First(t => t.text.StartsWith("Drain")); label.text = "Drain Valve"; label.transform.localPosition = V(0, .19f, -.15f); Plate(label, .32f, .105f, .56f);
        var body = g.GetComponent<BoxCollider>(); body.center = V(0, .37f, 0); body.size = V(.34f, .75f, .26f); foreach (var c in d.GetComponents<Collider>()) Object.DestroyImmediate(c); var hit = d.gameObject.AddComponent<BoxCollider>(); hit.center = V(0, 0, .02f); hit.size = V(w, h, .05f);
    }

    // ---------------------------------------------------------------- the boards of part 2 get the same frame
    static void ClimateBoard()
    {
        var b = root.Find("Part 2 Stations/Station 5 Air/Climate Board"); if (!b) return; Swap(b, Flat("panel", 1.4f, .92f, .14f, "Climate Board"), Mat);
        foreach (var n in new[] { "Edge" }) if (b.Find(n)) Object.DestroyImmediate(b.Find(n).gameObject); NurseryKit.Part(b, "Edge", Block(Octagon(1.388f, .908f, .092f), .004f, .04f, Col.Sage).Bake("S Climate Board Edge"));
        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.name == "Value") { Style(t, "Display", Ink); continue; } bool title = t.name == "Title"; Style(t, "Display", Ink); t.enableAutoSizing = true; t.fontSizeMax = title ? .95f : .62f; t.textWrappingMode = TextWrappingModes.NoWrap; if (title) t.text = "Greenhouse Climate";
            var p = t.transform.localPosition; t.transform.localPosition = V(p.x, title ? .3f : -.325f, -.004f); t.rectTransform.sizeDelta = title ? new Vector2(1.1f, .13f) : new Vector2(.5f, .09f);
        }
        foreach (var n in new[] { "Temperature", "Humidity" }) { var d = b.Find(n); if (d.Find("Rim")) Object.DestroyImmediate(d.Find("Rim").gameObject); d.localPosition = V(d.localPosition.x, -.03f, -.006f); NurseryKit.Part(d, "Rim", new LowPoly().Lathe(new[] { .272f, 0, .268f, .012f, .246f, .012f, .246f, 0 }, Col.Sage, 20, 0, default, V(-90, 0, 0)).Bake("S Rim " + n), default, 0, 1, NurseryKit.Sign, false); }
    }
    static void OrderCards()
    {
        for (int i = 1; i <= 3; i++)
        {
            var c = root.Find("Part 2 Stations/Station 8 Orders/Order Board/Order Card " + i); if (!c) return; var ring = root.Find("Part 2 Stations/Station 8 Orders/Order Ring " + i);
            var texts = c.GetComponentsInChildren<TMP_Text>(true).OrderByDescending(t => t.transform.localPosition.y).ToArray(); Swap(c, Flat("panel", .41f, .43f, .066f, "Order Card " + i), Mat); foreach (var n in new[] { "Edge", "Colour" }) if (c.Find(n)) Object.DestroyImmediate(c.Find(n).gameObject);
            NurseryKit.Part(c, "Edge", Block(Octagon(.404f, .424f, .044f), .003f, .012f, Col.Sage).Bake("S Order Card Edge " + i)); var strip = new LowPoly().Slab(.25f, .02f, .008f, new[] { Col.Ochre, Col.Leaf, Col.Coral }[i - 1], .002f, V(0, -.01f, 0)).Bake("S Order Colour " + i); NurseryKit.Part(c, "Colour", strip, V(0, .052f, -.004f), 0, 1, NurseryKit.Sign, false);     // the colour of its place on the cart
            Style(texts[0], "Display", Ink); texts[0].transform.localPosition = V(0, .11f, -.004f); texts[0].enableAutoSizing = true; texts[0].fontSizeMax = .58f; texts[0].rectTransform.sizeDelta = new Vector2(.33f, .08f); Style(texts[1], "Text", Ink); texts[1].transform.localPosition = V(0, -.06f, -.004f); texts[1].enableAutoSizing = false; texts[1].fontSize = .35f; texts[1].textWrappingMode = TextWrappingModes.NoWrap; texts[1].rectTransform.sizeDelta = new Vector2(.335f, .16f); texts[1].lineSpacing = -12;
        }
    }

    // ---------------------------------------------------------------- 1 and 2: the star and the ring
    const float StarSize = .5f;
    static Material Glowing(string name, string shader)
    {
        string path = NurseryKit.Root + "Materials/Level3/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var s = Shader.Find(shader); if (!s) throw new Exception("[Wing C] missing shader " + shader);
        if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static void Marker()
    {
        var m = root.GetComponentInChildren<NurseryMarker>(true);
        // six points, the lowest one long and pointing at the thing to use; every point has light and dark sides
        var star = new LowPoly(); Vector3 mid = V(0, .34f, 0);
        foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
        {
            Vector3 X = V(sx * .17f, 0, 0), Y = V(0, sy > 0 ? .2f : -.34f, 0), Z = V(0, 0, sz * .17f), o = V(sx, sy, sz) * .03f; Vector3 E(Vector3 a, Vector3 b) => (a.normalized + b.normalized) * .036f; bool even = sx * sy * sz > 0; Col a1 = even ? Col.Petal : Col.PetalDeep, a2 = even ? Col.PetalDeep : Col.Petal;
            void T(Vector3 a, Vector3 b, Col c) => star.Tri(mid + a, mid + b, mid + o, o, c); T(X, E(X, Y), a1); T(Y, E(X, Y), a2); T(Y, E(Y, Z), a1); T(Z, E(Y, Z), a2); T(Z, E(Z, X), a1); T(X, E(Z, X), a2);
        }
        // small and see-through, with a soft light around it, so the boards behind it stay readable
        Swap(m.arrow, star.Bake("S Star"), Glowing("M_Nursery_Star", "Nursery/Star")); m.arrow.localScale = Vector3.one * StarSize; Clear(m.arrow);
        var flat = new LowPoly(); flat.Quad(V(-.5f, -.5f, 0), V(.5f, -.5f, 0), V(.5f, .5f, 0), V(-.5f, .5f, 0), Vector3.back, Col.White); var square = flat.Bake("S Star Glow"); square.bounds = new Bounds(Vector3.zero, Vector3.one); EditorUtility.SetDirty(square);
        var glow = NurseryKit.Part(m.arrow, "Glow", square, mid, 0, 1.75f, Glowing("M_Nursery_StarGlow", "Nursery/Glow"), false); glow.GetComponent<MeshRenderer>().receiveShadows = false; m.arrow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // station 1: in front of the two empty top drawers, away from every board, with its tip at drawers A and B
        var cabinet = wing.Find("Nursery Props/04 Potting and Seed Storage/Six-Drawer Seed Cabinet"); Bounds da = BuildNurseryLayout.Box(cabinet.Find("Cube (4)")), db = BuildNurseryLayout.Box(cabinet.Find("Cube (5)"));
        var spot = m.spots.First(x => x.name == "Spot seed"); var stand = spot.GetChild(0).position; spot.position = root.TransformPoint(V(da.min.x - .12f, da.max.y + .04f, (da.center.z + db.center.z) / 2)); spot.GetChild(0).position = stand; EditorUtility.SetDirty(spot);
        Debug.Log($"[Wing C] star of station 1 at {root.InverseTransformPoint(spot.position):F2}, drawers {da.min:F2} {da.max:F2}");
        // the ring is one flat square; the picture on it comes from the shader. Smaller than before, never cut off by the floor, and nothing can bump into it.
        const float RingSize = .84f; var ring = new LowPoly(); const float h = RingSize / 2; ring.Quad(V(-h, 0, -h), V(h, 0, -h), V(h, 0, h), V(-h, 0, h), Vector3.up, Col.White); var disc = ring.Bake("S Ring"); disc.bounds = new Bounds(Vector3.zero, V(1, .1f, 1)); var look = Glowing("M_Nursery_Ring", "Nursery/Ring"); look.SetFloat("_Half", h); EditorUtility.SetDirty(disc);
        Swap(m.ring, disc, look); foreach (var c in m.ring.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); var rr = m.ring.GetComponent<MeshRenderer>(); rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false; EditorUtility.SetDirty(rr); EditorUtility.SetDirty(m);
    }

    // ---------------------------------------------------------------- canvases
    static Image Image(Transform p, string n, string pic, float l, float t, float w, float h, float scale = 1, bool slice = true)
    {
        var r = Panel(p, n, Color.white); Place(r, l, t, w, h); var i = r.GetComponent<Image>(); i.sprite = Pict(pic); i.type = slice && i.sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple; i.pixelsPerUnitMultiplier = 1 / scale; return i;
    }
    /// <summary>Place from the top left corner.</summary>
    static void Place(RectTransform r, float l, float t, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(l, -t); }
    static TextMeshProUGUI Words(Transform p, string n, string text, float size, float min, string font, Color c, TextAlignmentOptions a) { var t = Label(p, n, text, size, c, a); Style(t, font, c); t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = size; t.textWrappingMode = TextWrappingModes.Normal; return t; }      // said out loud: a text made on a hidden board does not wrap by itself

    static void TaskBoard(NurseryTaskBoard v)
    {
        var c = (RectTransform)v.transform; Clear(c); c.sizeDelta = new Vector2(1040, 1100); var paper = Image(c, "Paper", "panel", 0, 0, 1040, 1100, .85f).transform; v.rows.Clear(); const float x = 62, w = 916, row = 104, y0 = 62; string[] part2 = { "climate", "repot", "doctor", "delivery", "quiz2" }; int a = 0, b = 0;
        for (int i = 1; i < 9; i++) { var line = Panel(paper, "Line " + i, new Color(.72f, .72f, .64f, .7f)); Place(line, x, y0 + i * row - 1.5f, w, 3); }
        foreach (var t in level.tracker.tasks)
        {
            int part = Array.IndexOf(part2, t.id) >= 0 ? 1 : 0, i = part == 1 ? b++ : a++; var r = Panel(paper, "Row " + t.id, Color.clear); Object.DestroyImmediate(r.GetComponent<Image>()); Object.DestroyImmediate(r.GetComponent<CanvasRenderer>()); Place(r, x, y0 + i * row, w, row);
            var hi = Image(r, "Highlight", "row", 0, 4, w, row - 8); hi.enabled = t.id == "welcome"; var box = Image(r, "Box", "check_off", 34, 21, 64, 62); var inner = Panel(box.transform, "Inner", Color.clear); Object.DestroyImmediate(inner.GetComponent<Image>()); Stretch(inner, 0, 0, 0, 0); var check = Image(inner, "Check", "check_on", 0, 0, 64, 62); Stretch(check.rectTransform, -1, -1, -1, -1); check.enabled = false;
            var l = Words(r, "Label", t.label, 60, 40, "Text", Ink, TextAlignmentOptions.MidlineLeft); Place(l.rectTransform, 134, 4, w - 160, row - 8); l.textWrappingMode = TextWrappingModes.NoWrap; v.rows.Add(new NurseryTaskBoard.Row { id = t.id, part = part, label = l, check = check, highlight = hi }); r.gameObject.SetActive(part == 0);
        }
        var edge = Image(paper, "Track Edge", "track", x + 14, 942, 650, 76); edge.color = new Color32(0x6B, 0x8C, 0x70, 255); var track = Image(paper, "Track", "track", x + 21, 949, 636, 62); var fill = Image(track.transform, "Fill", "fill", 0, 0, 10, 62).rectTransform; fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.pivot = new Vector2(.5f, .5f); fill.offsetMin = fill.offsetMax = Vector2.zero;
        v.progressFill = fill; v.progressText = Words(paper, "Progress", "0 / " + level.tracker.tasks.Count, 66, 40, "Display", Ink, TextAlignmentOptions.Center); Place(v.progressText.rectTransform, x + 676, 938, 226, 84); v.pendingColor = Ink; v.doneColor = Moss; foreach (var g in c.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false; EditorUtility.SetDirty(v);
    }

    static void Quiz(NurseryQuiz q)
    {
        var c = (RectTransform)q.transform; Clear(c); const float W = 1440, H = 800; c.sizeDelta = new Vector2(W, H); c.localScale = Vector3.one * .00092f;
        var sign = (q == level.quiz ? level.quizSign : level.quizSign2).transform; c.rotation = sign.rotation; c.anchoredPosition3D = c.parent.InverseTransformPoint(sign.TransformPoint(V(0, -.094f, -.09f)));      // covers the invitation and its button
        var p = Image(c, "Paper", "panel", 0, 0, W, H).transform; q.questionText = Words(p, "Question", "", 84, 54, "Display", Ink, TextAlignmentOptions.Center); Place(q.questionText.rectTransform, 90, 56, W - 180, 168); q.questionText.lineSpacing = -30; var line = Panel(p, "Line", new Color32(0xC9, 0x82, 0x2E, 255)); Place(line, 90, 232, W - 180, 5);
        const float w = 408, h = 190; q.answerButtons = Enumerable.Range(0, 3).Select(k => { var i = Image(p, "Answer " + (k + 1), "answer_normal", 76 + k * (w + 32), 268, w, h, h / 102); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; var t = Words(i.transform, "Text", "", 52, 34, "Quiz", Ink, TextAlignmentOptions.Center); Stretch(t.rectTransform, 36, 22, 36, 26); t.lineSpacing = -18; return b; }).ToArray();
        q.normalSprite = Pict("answer_normal"); q.hoverSprite = Pict("answer_hover"); q.pressedSprite = Pict("answer_pressed"); q.rightSprite = Pict("answer_correct"); q.wrongSprite = Pict("answer_wrong");
        var row = Panel(p, "Hint Row", new Color(1, 1, 1, .42f)); Place(row, 76, 504, W - 152, 218); var tag = Image(row, "Hint", "hint", 0, 66, 224, 88); q.hintTag = tag.gameObject; tag.gameObject.SetActive(false); q.feedbackText = Words(row, "Feedback", "", 54, 36, "Text", Ink, TextAlignmentOptions.MidlineLeft); Place(q.feedbackText.rectTransform, 252, 12, 780, 194);
        var badge = Image(row, "Badge", "row", W - 152 - 214, 58, 190, 102); q.badge = badge.gameObject; q.progressText = Words(badge.transform, "Progress", "1 / 3", 64, 40, "Display", Ink, TextAlignmentOptions.Center); Stretch(q.progressText.rectTransform, 8, 4, 8, 4); q.endLabel = Words(p, "End", "", 66, 44, "Text", Ink, TextAlignmentOptions.Center); Place(q.endLabel.rectTransform, 110, 256, W - 220, 130);
        // a right answer: the same green plate with a tick as on the answers. It covers the place of the hint.
        var ok = Image(row, "Right", "answer_correct", 0, 36, W - 152 - 238, 146, 1.4f); q.rightTag = ok.gameObject; var yes = Words(ok.transform, "Text", "Correct!", 78, 48, "Display", Moss, TextAlignmentOptions.Center); Stretch(yes.rectTransform, 40, 14, 40, 20); ok.gameObject.SetActive(false);
        // the end: a tick for each question that was right on the first try, and the score
        var end = Image(p, "Result", "button", 220, 404, W - 440, 316, 1); q.endBoard = end.gameObject; q.hintRow = row.gameObject; q.tickOn = Pict("check_on"); q.tickOff = Pict("check_off");
        var said = Words(end.transform, "Label", "Right on the first try", 58, 40, "Display", Moss, TextAlignmentOptions.Center); Place(said.rectTransform, 60, 44, W - 560, 84);
        q.endTicks = Enumerable.Range(0, q.questions.Length).Select(k => Image(end.transform, "Tick " + (k + 1), "check_off", 164 + k * 140, 146, 112, 108, 1, false)).ToArray();
        var score = Image(end.transform, "Score", "row", 604, 146, 232, 108); q.endScore = Words(score.transform, "Text", "", 74, 44, "Display", Ink, TextAlignmentOptions.Center); Stretch(q.endScore.rectTransform, 8, 4, 8, 4); end.gameObject.SetActive(false);
        EditorUtility.SetDirty(q);
    }

    // The text on the screen: the task at the top on light paper, the story at the bottom on a dark one, so the two cannot be mixed up. And the outlines.
    static void Hud(NurseryVoice v)
    {
        foreach (var n in new[] { "Caption", "HUD" }) { var o = root.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var c = Canvas(root, "HUD", 1920, 1080, 1.25f / 1920, false); c.localPosition = V(0, -3, 0); var h = c.gameObject.AddComponent<NurseryHud>(); h.canvas = c.GetComponent<Canvas>(); h.scaler = c.GetComponent<CanvasScaler>(); h.canvas.enabled = false;
        void At(RectTransform r, float y, float w, float high) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, y > 0 ? 0 : 1); r.sizeDelta = new Vector2(w, high); r.anchoredPosition = new Vector2(0, y); }

        var task = Image(c, "Task", "plate", 0, 0, 1080, 124, .72f); At(task.rectTransform, -26, 1080, 124); h.taskBox = task.rectTransform; h.taskGroup = task.gameObject.AddComponent<CanvasGroup>();
        var tag = Words(task.transform, "Tag", "TASK", 32, 20, "Display", new Color32(0xB5, 0x6A, 0x16, 0xFF), TextAlignmentOptions.Bottom); Place(tag.rectTransform, 40, 18, 130, 46);
        h.taskCount = Words(task.transform, "Count", "1 / 13", 28, 18, "Text", Ink, TextAlignmentOptions.Top); Place(h.taskCount.rectTransform, 40, 62, 130, 40); var line = Panel(task.transform, "Line", new Color32(0x7F, 0x99, 0x7A, 0xFF)); Place(line, 184, 28, 3, 68);
        h.taskText = Words(task.transform, "Text", "", 44, 28, "Display", Ink, TextAlignmentOptions.MidlineLeft); Place(h.taskText.rectTransform, 212, 14, 824, 96); h.taskText.lineSpacing = -22;

        h.storyColor = new Color32(0x2F, 0x45, 0x3A, 0xF0); h.wrongColor = new Color32(0x84, 0x34, 0x1E, 0xF4);
        var story = Image(c, "Story", "plate", 0, 0, 1240, 136, .72f); At(story.rectTransform, 30, 1240, 136); story.color = h.storyColor; h.storyPanel = story; h.storyGroup = story.gameObject.AddComponent<CanvasGroup>();
        var w = Image(story.transform, "Warning", "warning", 40, 30, 80, 75); h.warning = w.gameObject; w.gameObject.SetActive(false);
        h.storyText = Words(story.transform, "Text", "", 38, 26, "Quiz", new Color32(0xFB, 0xF4, 0xE2, 0xFF), TextAlignmentOptions.Center); Place(h.storyText.rectTransform, 134, 12, 972, 112); h.storyText.lineSpacing = -10;
        // temperature and humidity, only while the player works on the air
        var air = Image(c, "Air", "plate", 0, 0, 1080, 118, .72f); At(air.rectTransform, -156, 1080, 118); h.airGroup = air.gameObject.AddComponent<CanvasGroup>(); h.goodColor = new Color32(0x2F, 0x7A, 0x34, 0xFF); h.badColor = new Color32(0xA8, 0x3A, 0x1C, 0xFF);
        NurseryHud.Meter Meter(string name, float x, float from, float to, Color low, Color high)
        {
            const float w = 456; var label = Words(air.transform, name, name, 30, 20, "Display", Ink, TextAlignmentOptions.MidlineLeft); Place(label.rectTransform, x, 14, 200, 42); var value = Words(air.transform, name + " Value", "", 30, 20, "Display", Ink, TextAlignmentOptions.MidlineRight); Place(value.rectTransform, x + 200, 14, w - 200, 42); value.textWrappingMode = TextWrappingModes.NoWrap;
            var bar = Panel(air.transform, name + " Bar", low); Place(bar, x, 66, w, 26); void Zone(string n, float a, float b, Color k) { var z = Panel(bar, n, k); z.anchorMin = new Vector2(a, 0); z.anchorMax = new Vector2(b, 1); z.offsetMin = z.offsetMax = Vector2.zero; } Zone("Good", from, to, new Color32(0x5F, 0xB0, 0x4A, 0xFF)); Zone("High", to, 1, high);
            var p = Panel(bar, "Pointer", new Color32(0xFB, 0xF4, 0xE2, 0xFF)); p.sizeDelta = new Vector2(16, 44); var ink = Panel(p, "Ink", Ink); ink.anchorMin = Vector2.zero; ink.anchorMax = Vector2.one; ink.offsetMin = new Vector2(4, 4); ink.offsetMax = new Vector2(-4, -4); return new NurseryHud.Meter { pointer = p, value = value };
        }
        Color blue = new Color32(0x5B, 0x9F, 0xCF, 0xFF), red = new Color32(0xD8, 0x5A, 0x3C, 0xFF), sand = new Color32(0xE2, 0xB3, 0x4C, 0xFF);
        h.temperature = Meter("Temperature", 48, Mathf.InverseLerp(NurseryClimate.TempMin, NurseryClimate.TempMax, NurseryClimate.TempFrom), Mathf.InverseLerp(NurseryClimate.TempMin, NurseryClimate.TempMax, NurseryClimate.TempTo), blue, red);
        h.humidity = Meter("Humidity", 576, Mathf.InverseLerp(NurseryClimate.HumidMin, NurseryClimate.HumidMax, NurseryClimate.HumidFrom), Mathf.InverseLerp(NurseryClimate.HumidMin, NurseryClimate.HumidMax, NurseryClimate.HumidTo), sand, blue);
        foreach (var g in new[] { h.taskGroup, h.storyGroup, h.airGroup }) { g.interactable = g.blocksRaycasts = false; } foreach (var g in c.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

        var steps = level.GetComponent<NurserySteps>(); if (!steps) steps = level.gameObject.AddComponent<NurserySteps>(); steps.level = level; h.steps = steps; v.hud = h;
        var outline = level.GetComponent<NurseryOutline>(); if (!outline) outline = level.gameObject.AddComponent<NurseryOutline>(); outline.steps = steps; outline.hud = h;
        Material Look(string name, string shader, int queue, Color? light = null, float width = 0, float most = 0) { var m = Glowing(name, shader); m.renderQueue = queue; if (light != null) { m.SetColor("_Color", light.Value); m.SetFloat("_Width", width); m.SetFloat("_Most", most); } return m; }
        outline.looks = new[] { Look("M_Nursery_OutlineMask", "Nursery/Outline Mask", 3030), Look("M_Nursery_Outline", "Nursery/Outline", 3031, new Color(1, .88f, .3f, .95f), .004f, .02f), Look("M_Nursery_OutlineGlow", "Nursery/Outline", 3032, new Color(1, .74f, .12f, .38f), .011f, .055f) };
        outline.signMask = Look("M_Nursery_OutlineMaskSign", "Nursery/Outline Mask", 3030); outline.signMask.SetFloat("_Test", 8); EditorUtility.SetDirty(outline.signMask);
        if (!level.GetComponent<NurseryComfort>()) level.gameObject.AddComponent<NurseryComfort>();
        foreach (var o in new Object[] { v, h, steps, outline }) EditorUtility.SetDirty(o);
    }

    static void Footsteps()
    {
        var old = root.Find("Footsteps"); if (old) Object.DestroyImmediate(old.gameObject); var s = Source(root, "Footsteps", null, 1, false); var f = s.gameObject.AddComponent<NurseryFootsteps>(); f.source = s;
        f.steps = AssetDatabase.FindAssets("t:AudioClip", new[] { NurseryKit.Root + "Audio/Footsteps" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray(); if (f.steps.Length == 0) Debug.LogError("[Wing C] no footstep sounds found");
    }
}
