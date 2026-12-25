#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Wing A UI in the same "Sage Greenhouse" style as Wing C (Seed & Growth Nursery).
//
// Chlorova > UI > 1. Set Up Sage UI Kit
//     Sprite import settings (+ 9-slice borders) for the kit and TextMeshPro font assets:
//       Display  = Honey Nursery Display Bold (Baloo 2)  -> titles, buttons, signs
//       Body     = Source Sans 3 Regular                 -> task text, instructions
//       Quiz     = Honey Nursery Quiz Bold Italic (Lora)  -> quiz answers
// Chlorova > UI > 2. Restyle Wing A (Sage Greenhouse)
//     Task boards (wall + hand), quiz board, info panel, assembly-room slot labels,
//     headset signs, room titles and every other Wing A text. Logic is not changed.
//     Writes a report to DriveUpload/SageRestyleReport.txt. Safe to run again.
// Chlorova > UI > Frame ...  (look at a restyled element in the Scene view)
public static class SageGreenhouseUI
{
    public const string Root = "Assets/_Greenhouse/_Shared/UI/SageGreenhouse";
    const string SpriteDir = Root + "/Sprites";
    const string FontDir = Root + "/Fonts";

    // Palette taken from the Wing C sheet
    public static readonly Color Brown = Hex("3B2A1C");
    public static readonly Color Muted = Hex("6B5B4B");
    public static readonly Color Sage = Hex("7C9A73");
    public static readonly Color SageDark = Hex("4E6E48");
    public static readonly Color Cream = Hex("F6EEDC");

    // ---------------------------------------------------------------- kit

    [MenuItem("Chlorova/UI/1. Set Up Sage UI Kit")]
    public static void SetUpKit()
    {
        AssetDatabase.ImportAsset(SpriteDir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        Display(); Body(); Quiz();
        AssetDatabase.SaveAssets();
        Debug.Log("[SageUI] Kit ready: sprites imported, TMP fonts in " + FontDir);
    }

    public static TMP_FontAsset Display() => FontAsset("HoneyNurseryDisplay-Bold");
    public static TMP_FontAsset Body() => FontAsset("SourceSans3-Regular");
    public static TMP_FontAsset Quiz() => FontAsset("HoneyNurseryQuiz-BoldItalic");

    static readonly Dictionary<string, TMP_FontAsset> fontCache = new Dictionary<string, TMP_FontAsset>();

    static TMP_FontAsset FontAsset(string ttfName)
    {
        if (fontCache.TryGetValue(ttfName, out var cached) && cached) return cached;
        string path = FontDir + "/" + ttfName + " SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (!fa)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/" + ttfName + ".ttf");
            if (!ttf) { Debug.LogError("[SageUI] Missing font " + ttfName + ".ttf in " + FontDir); return null; }
            fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = ttfName + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = ttfName + " SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.atlasTextures[0].name = ttfName + " SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            // anything the font lacks (symbols) falls back to Nunito, the old project font
            var nunito = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Greenhouse/_Shared/UI/Fonts/Nunito-Bold SDF.asset");
            if (nunito) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { nunito };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
        }
        fontCache[ttfName] = fa;
        return fa;
    }

    public static Sprite S(string folderAndName)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/" + folderAndName + ".png");
        if (!sp) Debug.LogWarning("[SageUI] Sprite not found: " + folderAndName + " (run 1. Set Up Sage UI Kit)");
        return sp;
    }

    // ---------------------------------------------------------------- restyle

    static StringBuilder report;
    static HashSet<TMP_Text> handled;

    [MenuItem("Chlorova/UI/2. Restyle Wing A (Sage Greenhouse)")]
    public static void Restyle()
    {
        if (!Display() || !Body() || !Quiz()) { Debug.LogError("[SageUI] Fonts missing, run 1. Set Up Sage UI Kit first."); return; }
        report = new StringBuilder("Sage Greenhouse restyle of Wing A\n=================================\n");
        handled = new HashSet<TMP_Text>();
        Undo.SetCurrentGroupName("Restyle Wing A UI");

        // Wing B and Wing C are never touched
        foreach (var v in Object.FindObjectsByType<TaskBoardView>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!Skip(v.transform)) TaskBoard(v);
        foreach (var q in Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!Skip(q.transform)) QuizBoard(q);
        foreach (var p in Object.FindObjectsByType<InfoPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!Skip(p.transform)) Info(p);

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t || InOtherWing(t)) continue;   // the pass can delete old plates, so skip anything already gone
            if (t.name.StartsWith("AssemblyRoom_")) AssemblyRoom(t);
            else if (t.name.StartsWith("HeadsetStation_")) HeadsetStation(t);
        }

        GenericWingA();

        EditorSceneManager.MarkAllScenesDirty();
        WriteReport();
        Debug.Log("[SageUI] Wing A restyled. Report: DriveUpload/SageRestyleReport.txt. Save the scene (Ctrl+S).");
    }

    // ---- task boards (wall + hand)
    static void TaskBoard(TaskBoardView v)
    {
        var root = v.transform;
        Line("Task board: " + Path(root));
        if (root.Find("Paper")) { foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) handled.Add(t); Line("  already in the Wing C layout (menu 3), left as it is"); return; }
        var border = root.Find("Board_Border");
        if (!border) { Line("  ! no Board_Border, skipped (not built by Create Task Board)"); return; }
        Panel(border, S("08_Quiz/quiz_board_blank"));
        var bg = border.Find("Board_Background");
        if (bg)
        {
            Off(bg.GetComponent<Image>());
            Inset((RectTransform)bg, 34);
            Off(bg.Find("Header")?.GetComponent<Image>());
            var header = bg.Find("Header");
            Txt(header?.Find("Title"), Display(), Brown, FontStyles.Normal);
            Txt(header?.Find("Subtitle"), Display(), SageDark, FontStyles.Normal);
            // the subtitle becomes the level line: "Level 1 of 3 · Leaf Explorer"
            var sub = header?.Find("Subtitle")?.GetComponent<TMP_Text>();
            if (sub) { Undo.RecordObject(v, "style"); v.levelText = sub; Undo.RecordObject(sub, "style"); sub.text = "Level 1 of 3 \u00B7 Leaf Explorer"; }
            Rule(bg, "TitleRule", 116);
            Txt(bg.Find("ProgressLabel"), Body(), Muted, FontStyles.Normal);
            Txt(bg.Find("ProgressText"), Display(), SageDark, FontStyles.Normal);

            var track = bg.Find("ProgressTrack") as RectTransform;
            if (track)
            {
                Img(track, S("06_Task_Board/progress_track"), Image.Type.Sliced, 2f);
                track.sizeDelta = new Vector2(track.sizeDelta.x, 24);
                track.anchoredPosition = new Vector2(track.anchoredPosition.x, -180);
                var fill = track.Find("ProgressFill");
                if (fill) Img(fill, S("06_Task_Board/progress_fill"), Image.Type.Sliced, 2f);
            }
            var footer = bg.Find("FooterLine");
            if (footer) { var im = footer.GetComponent<Image>(); Undo.RecordObject(im, "style"); im.color = new Color(Sage.r, Sage.g, Sage.b, 0.6f); }
            Txt(bg.Find("Hint"), Body(), Muted, FontStyles.Italic);
        }

        Undo.RecordObject(v, "style");
        v.pendingColor = Brown;
        v.doneColor = SageDark;
        bool hand = root.GetComponent<HandBoardToggle>();
        foreach (var row in v.rows)
        {
            if (!row.label) continue;
            var rowRT = row.label.transform.parent as RectTransform;
            Txt(row.label.transform, Body(), Brown, FontStyles.Normal);

            var box = rowRT.Find("Box");
            if (box)
            {
                Img(box, S("06_Task_Board/checkbox_empty"), Image.Type.Simple, 1f, true);
                var inner = box.Find("Inner");
                if (inner) { Off(inner.GetComponent<Image>()); Inset((RectTransform)inner, 0); }
                if (row.check) { Img(row.check.transform, S("06_Task_Board/checkbox_checked"), Image.Type.Simple, 1f, true); Inset((RectTransform)row.check.transform, 0); }
            }

            var hl = rowRT.Find("Highlight");
            if (!hl)
            {
                var go = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "style");
                hl = go.transform;
                hl.SetParent(rowRT, false);
                hl.SetAsFirstSibling();
            }
            var hrt = (RectTransform)hl;
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-10, 3); hrt.offsetMax = new Vector2(10, -3);
            var himg = Img(hl, S("06_Task_Board/current_task_highlight"), Image.Type.Sliced, 1f);
            himg.raycastTarget = false;
            himg.enabled = false;
            row.highlight = himg;
        }
        v.highlightCurrentTask = true;
        v.showLevels = true;
        EditorUtility.SetDirty(v);
        if (hand) foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) handled.Add(t);
        Line("  restyled " + v.rows.Count + " rows" + (hand ? " (hand board)" : ""));
    }

    // ---- quiz board
    static void QuizBoard(QuizManager q)
    {
        var root = q.transform;
        Line("Quiz board: " + Path(root));
        if (root.Find("Paper")) { foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) handled.Add(t); Line("  already in the Wing C layout (menu 3), left as it is"); return; }
        var border = root.Find("Board_Border");
        if (border)
        {
            Panel(border, S("08_Quiz/quiz_board_blank"));
            var bg = border.Find("Board_Background");
            if (bg)
            {
                Off(bg.GetComponent<Image>());
                Inset((RectTransform)bg, 40);
                var header = bg.Find("Header");
                Off(header?.GetComponent<Image>());
                Txt(header?.Find("Title"), Display(), Brown, FontStyles.Normal);
                Rule(bg, "TitleRule", 88);
            }
        }
        Txt(q.progressText ? q.progressText.transform : null, Display(), SageDark, FontStyles.Normal);
        Txt(q.questionText ? q.questionText.transform : null, Display(), Brown, FontStyles.Normal);
        Txt(q.feedbackText ? q.feedbackText.transform : null, Display(), SageDark, FontStyles.Normal);

        var normal = S("08_Quiz/answer_normal_blank");
        foreach (var b in q.answerButtons)
        {
            if (!b) continue;
            AnswerButton(b, normal);
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (label) { Txt(label.transform, Quiz(), Brown, FontStyles.Normal); }
        }
        Undo.RecordObject(q, "style");
        q.normalSprite = normal;
        q.correctSprite = S("08_Quiz/answer_correct_blank");
        q.wrongSprite = S("08_Quiz/answer_wrong_blank");
        EditorUtility.SetDirty(q);
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) handled.Add(t);
        Line("  restyled question, " + q.answerButtons.Length + " answer buttons (normal/hover/pressed/disabled/correct/wrong art)");
    }

    static void AnswerButton(Button b, Sprite normal)
    {
        var img = b.targetGraphic as Image ?? b.GetComponent<Image>();
        if (img) { Undo.RecordObject(img, "style"); img.sprite = normal; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = Color.white; img.overrideSprite = null; }
        Undo.RecordObject(b, "style");
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = S("08_Quiz/answer_hover_blank"),
            pressedSprite = S("08_Quiz/answer_pressed_blank"),
            selectedSprite = null,
            disabledSprite = S("08_Quiz/answer_disabled_blank"),
        };
        EditorUtility.SetDirty(b);
    }

    // ---- floating info panel (title + body)
    static void Info(InfoPanel p)
    {
        Line("Info panel: " + Path(p.transform));
        var images = p.GetComponentsInChildren<Image>(true);
        if (images.Length > 0)
        {
            Panel(images[0].transform, S("07_Captions/caption_normal_blank"));
            for (int i = 1; i < images.Length; i++)
                if (images[i].transform.parent == images[0].transform && images[i].name.ToLower().Contains("background")) Off(images[i]);
        }
        else Line("  (no Image to put the panel art on: texts only)");
        Txt(p.titleText ? p.titleText.transform : null, Display(), Brown, FontStyles.Normal);
        Txt(p.bodyText ? p.bodyText.transform : null, Body(), Brown, FontStyles.Normal);
        foreach (var t in p.GetComponentsInChildren<TMP_Text>(true)) handled.Add(t);
    }

    // ---- assembly rooms (VR-in-VR)
    static void AssemblyRoom(Transform room)
    {
        int cards = 0;
        foreach (Transform slot in room)
        {
            if (!slot.name.StartsWith("Slot_")) continue;
            var card = slot.Find("LabelCard");
            if (!card) continue;
            // the card keeps its own cube shapes, recoloured like the Sage caption (cream face, sage frame).
            // Unlit, so they read the same in the dark assembly rooms.
            CardPart(card.Find("Border"), CardMat("SageCard_Border", Sage));
            CardPart(card.Find("Face"), CardMat("SageCard_Face", Cream));
            var oldPlate = card.Find("Plate");
            if (oldPlate) Undo.DestroyObjectImmediate(oldPlate.gameObject);
            var text = card.GetComponentInChildren<TMP_Text>(true);
            if (text) { Txt(text.transform, Display(), Brown, FontStyles.Normal); handled.Add(text); }
            cards++;
        }
        var title = room.Find("Title");
        if (title) { Txt(title, Display(), Cream, FontStyles.Normal); handled.Add(title.GetComponent<TMP_Text>()); }
        Line("Assembly room " + room.name + ": " + cards + " slot label cards in Sage cream/green, title font");
    }

    static void CardPart(Transform t, Material m)
    {
        var r = t ? t.GetComponent<Renderer>() : null;
        if (!r || !m) return;
        Undo.RecordObject(r, "style");
        r.enabled = true;
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        EditorUtility.SetDirty(r);
    }

    static Material CardMat(string name, Color c)
    {
        var dir = Root + "/Materials";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root, "Materials");
        var path = dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (!sh) return null;
        if (!m) { m = new Material(sh) { name = name }; AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void HeadsetStation(Transform station)
    {
        var sign = station.Find("Sign");
        if (!sign) return;
        Plate(sign, "Plate", S("04_Quiz_Invite/quiz_invite_sign_blank"), new Vector2(1.0f, 0.3f), new Vector3(0, 0, 0.01f));
        Txt(sign, Display(), Brown, FontStyles.Normal);
        var t = sign.GetComponent<TMP_Text>();
        if (t) { Undo.RecordObject(t, "style"); t.fontSize = 0.6f; handled.Add(t); }
        Line("Headset sign " + station.name + ": Sage sign plate");
    }

    // ---- everything else in Wing A: fonts (bold -> Display, rest -> Body) and plain UI buttons
    static void GenericWingA()
    {
        int texts = 0, buttons = 0;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (handled.Contains(t) || !InWingA(t.transform) || InOtherWing(t.transform) || t.GetComponentInParent<WingAHud>(true)) continue;
            bool bold = (t.fontStyle & FontStyles.Bold) != 0;
            Undo.RecordObject(t, "style");
            t.font = bold ? Display() : Body();
            t.fontSharedMaterial = t.font.material;
            if (bold) t.fontStyle &= ~FontStyles.Bold;
            NoTruncate(t);
            EditorUtility.SetDirty(t);
            texts++;
        }
        var builtIn = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var normal = S("08_Quiz/answer_normal_blank");
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!InWingA(b.transform) || InOtherWing(b.transform) || b.GetComponentInParent<QuizManager>(true)) continue;
            var img = b.targetGraphic as Image;
            if (!img || (img.sprite && img.sprite != builtIn)) continue;   // keep buttons that already have their own art
            AnswerButton(b, normal);
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (label) Txt(label.transform, Display(), Brown, FontStyles.Normal);
            buttons++;
        }
        Line("Other Wing A texts: " + texts + " switched to Display/Body fonts; " + buttons + " plain UI buttons given Sage button art");
    }

    static string Norm(string n) => n.Replace(" ", "").Replace("_", "").ToLowerInvariant();

    static bool InOtherWing(Transform t)
    {
        if (!t) return false;
        for (; t; t = t.parent)
        {
            string n = Norm(t.name);
            if (n.StartsWith("wingb") || n.StartsWith("wingc")) return true;
        }
        return false;
    }

    static bool Skip(Transform t)
    {
        if (!InOtherWing(t)) return false;
        Line("Skipped (belongs to Wing B/C): " + Path(t));
        return true;
    }

    static bool InWingA(Transform t)
    {
        for (; t; t = t.parent)
        {
            string n = t.name;
            if (Norm(n).StartsWith("winga")) return true;
            if (n == "WingA" || n.StartsWith("WingA_") || n.StartsWith("AssemblyRoom_") || n.StartsWith("HeadsetStation_")
                || n == "Quiz_Canvas" || n.Contains("TaskBoard")) return true;
            if (n.StartsWith("WingB") || n.StartsWith("WingC")) return false;
        }
        return false;
    }

    // ---------------------------------------------------------------- helpers

    static void Panel(Transform t, Sprite sprite) { Img(t, sprite, Image.Type.Sliced, 1f); }

    static Image Img(Transform t, Sprite sprite, Image.Type type, float ppum, bool keepAspect = false)
    {
        if (!t) return null;
        var img = t.GetComponent<Image>();
        if (!img) return null;
        Undo.RecordObject(img, "style");
        img.enabled = true;
        img.sprite = sprite;
        img.type = type;
        img.pixelsPerUnitMultiplier = ppum;
        img.preserveAspect = keepAspect;
        img.color = Color.white;
        EditorUtility.SetDirty(img);
        return img;
    }

    static void Off(Image img) { if (img && img.enabled) { Undo.RecordObject(img, "style"); img.enabled = false; } }

    static void Inset(RectTransform r, float inset)
    {
        if (!r) return;
        Undo.RecordObject(r, "style");
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    // thin sage line under a title
    static void Rule(Transform parent, string name, float y)
    {
        var r = parent.Find(name) as RectTransform;
        if (!r)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "style");
            r = (RectTransform)go.transform;
            r.SetParent(parent, false);
        }
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.sizeDelta = new Vector2(-56, 3); r.anchoredPosition = new Vector2(0, -y);
        var img = r.GetComponent<Image>();
        img.sprite = null; img.color = Sage; img.raycastTarget = false;
    }

    static void Txt(Transform t, TMP_FontAsset font, Color color, FontStyles style)
    {
        if (!t || !font) return;
        var tx = t.GetComponent<TMP_Text>();
        if (!tx) return;
        Undo.RecordObject(tx, "style");
        tx.font = font;
        tx.fontSharedMaterial = font.material;
        tx.color = color;
        tx.fontStyle = style;
        NoTruncate(tx);
        EditorUtility.SetDirty(tx);
    }

    // The kit fonts have taller line metrics than Nunito, so a line that fitted before can
    // become "too tall" for its box. With Truncate/Ellipsis TextMeshPro then hides the whole line.
    static void NoTruncate(TMP_Text tx)
    {
        if (tx.overflowMode == TextOverflowModes.Truncate || tx.overflowMode == TextOverflowModes.Ellipsis)
            tx.overflowMode = TextOverflowModes.Overflow;
    }

    // a world-space sprite plate (9-sliced) behind a 3D text; size in metres
    static void Plate(Transform parent, string name, Sprite sprite, Vector2 sizeMetres, Vector3 localPos)
    {
        if (!sprite) return;
        var p = parent.Find(name);
        if (!p)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            Undo.RegisterCreatedObjectUndo(go, "style");
            p = go.transform;
            p.SetParent(parent, false);
        }
        const float k = 0.1f;   // 1 sprite unit = 10 cm, keeps the 9-slice borders a sensible size
        p.localPosition = localPos;
        p.localRotation = Quaternion.identity;
        // undo any scale on the parent so the plate is the size asked for
        var ls = parent.lossyScale;
        p.localScale = new Vector3(k / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), k / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), 1f);
        var sr = p.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = sizeMetres / k;
        sr.sortingOrder = -1;
        var mat = UnlitSpriteMaterial();
        if (mat) sr.sharedMaterial = mat;
    }

    // plates must not depend on scene lighting (the assembly rooms are dark), so use the unlit sprite material
    static Material UnlitSpriteMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if (m) return m;
        foreach (var guid in AssetDatabase.FindAssets("Sprite-Unlit-Default t:Material"))
        {
            m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m) return m;
        }
        var path = Root + "/SagePlate_Unlit.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
        if (!sh) return null;
        m = new Material(sh) { name = "SagePlate_Unlit" };
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Line(string s) { report.AppendLine(s); }

    static string Path(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void WriteReport()
    {
        try
        {
            var dir = System.IO.Path.Combine(Application.dataPath, "../DriveUpload");
            Directory.CreateDirectory(dir);
            File.WriteAllText(System.IO.Path.Combine(dir, "SageRestyleReport.txt"), report.ToString());
        }
        catch (System.Exception e) { Debug.LogWarning("[SageUI] Could not write report: " + e.Message); }
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    // ---------------------------------------------------------------- look at things

    [MenuItem("Chlorova/UI/Frame/Task Board")] static void F1() => Frame<TaskBoardView>(v => !v.GetComponent<HandBoardToggle>());
    [MenuItem("Chlorova/UI/Frame/Quiz Board")] static void F2() => Frame<QuizManager>(null);
    [MenuItem("Chlorova/UI/Frame/Info Panel")] static void F3() => Frame<InfoPanel>(null);
    [MenuItem("Chlorova/UI/Frame/Leaf Room Labels")] static void F4() => FrameName("AssemblyRoom_Leaf", "Slot_palisade");
    [MenuItem("Chlorova/UI/Frame/Headset Sign")] static void F5() => FrameName("HeadsetStation_Leaf", "Sign");

    static void Frame<T>(System.Func<T, bool> pick) where T : Component
    {
        foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (pick == null || pick(c)) { Show(c.gameObject); return; }
        Debug.LogWarning("[SageUI] Nothing to frame: no " + typeof(T).Name);
    }

    static void FrameName(string root, string child)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == root) { var c = t.Find(child); Show((c ? c : t).gameObject); return; }
    }

    static void Show(GameObject go)
    {
        Selection.activeGameObject = go;
        var sv = SceneView.lastActiveSceneView;
        if (sv) { sv.Focus(); sv.FrameSelected(); }
    }
}

// Import settings for every PNG in the Sage kit: UI sprite, no mipmaps, full-rect mesh (needed for
// 9-slicing on world-space plates) and the 9-slice borders of the panel art.
public class SageSpriteImporter : AssetPostprocessor
{
    static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        // x = left, y = bottom, z = right, w = top (pixels)
        { "quiz_board_blank", new Vector4(48, 48, 48, 48) },
        { "task_board_blank", new Vector4(40, 40, 40, 40) },
        { "caption_normal_blank", new Vector4(40, 40, 40, 40) },
        { "caption_wrong_blank", new Vector4(130, 40, 40, 40) },
        { "answer_normal_blank", new Vector4(32, 32, 32, 32) },
        { "answer_hover_blank", new Vector4(32, 32, 32, 32) },
        { "answer_pressed_blank", new Vector4(32, 32, 32, 32) },
        { "answer_disabled_blank", new Vector4(32, 32, 32, 32) },
        { "answer_correct_blank", new Vector4(78, 32, 32, 32) },
        { "answer_wrong_blank", new Vector4(78, 32, 32, 32) },
        { "quiz_invite_sign_blank", new Vector4(45, 45, 45, 45) },
        { "begin_button_blank", new Vector4(40, 40, 40, 40) },
        { "clue_card_blank", new Vector4(200, 40, 40, 40) },
        { "current_task_highlight", new Vector4(12, 8, 12, 8) },
        { "progress_track", new Vector4(24, 8, 24, 8) },
        { "progress_fill", new Vector4(24, 8, 24, 8) },
    };

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(SageGreenhouseUI.Root + "/Sprites/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = 100;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(s);
        var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        ti.spriteBorder = Borders.TryGetValue(name, out var b) ? b : Vector4.zero;
    }
}
#endif
