#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Chlorova > UI > 3. Match Wing C (boards, quiz, guide, task caption)
// Rebuilds the Wing A task boards and quiz board with the same layout, pictures and colours as Wing C's final
// build (BuildNurserySage), and adds the same guide (yellow star, floor ring, arrow in the view) and the task
// caption at the top of the view. Only Wing A objects are changed; Wing C's assets are only read. Safe to run again.
public static class WingAMatchWingC
{
    const string WingCUI = "Assets/_Greenhouse/WingC_Nursery/UI/Sage/";
    const string WingCMats = "Assets/_Greenhouse/WingC_Nursery/Materials/Level3/";
    const string WingCMeshes = "Assets/_Greenhouse/WingC_Nursery/Models/NurseryLevel3Meshes.asset";

    // Wing C's colours
    public static readonly Color Ink = new Color32(0x2B, 0x1B, 0x12, 255), Soft = new Color32(0x5B, 0x47, 0x36, 255), Moss = new Color32(0x3F, 0x61, 0x48, 255);
    static readonly Color RuleOrange = new Color32(0xC9, 0x82, 0x2E, 255), LineColor = new Color(.72f, .72f, .64f, .7f), TrackEdge = new Color32(0x6B, 0x8C, 0x70, 255);
    static readonly Color TaskTag = new Color32(0xB5, 0x6A, 0x16, 0xFF), TaskLine = new Color32(0x7F, 0x99, 0x7A, 0xFF);

    static System.Text.StringBuilder log;

    [MenuItem("Chlorova/UI/3. Match Wing C (boards, quiz, guide, task caption)")]
    public static void Run()
    {
        if (Application.isPlaying) { Debug.LogWarning("[WingA] Leave Play mode first."); return; }
        log = new System.Text.StringBuilder("Wing A matched to Wing C\n========================\n");
        foreach (var v in Object.FindObjectsByType<TaskBoardView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!OtherWing(v.transform)) TaskBoard(v);
        var quiz = Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => !OtherWing(q.transform));
        if (quiz) Quiz(quiz);
        var area = WingArea();
        Guide(area, quiz);
        Hud(area, quiz);
        Recolour();
        EditorSceneManager.MarkAllScenesDirty();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAMatchReport.txt"), log.ToString()); } catch { }
        Debug.Log("[WingA] Matched to Wing C. Save the scene (Ctrl+S).\n" + log);
    }

    // ---------------------------------------------------------------- helpers
    static bool OtherWing(Transform t)
    {
        for (; t; t = t.parent) { var n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant(); if (n.StartsWith("wingb") || n.StartsWith("wingc")) return true; }
        return false;
    }
    static Sprite Pict(string n)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(WingCUI + n + ".png");
        if (!s) log.AppendLine("  ! missing Wing C picture " + n);
        return s;
    }
    static TMP_FontAsset Display => SageGreenhouseUI.Display();
    static TMP_FontAsset Body => SageGreenhouseUI.Body();
    static TMP_FontAsset QuizFont => SageGreenhouseUI.Quiz();

    static RectTransform Panel(Transform p, string n, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = p.gameObject.layer;
        var r = (RectTransform)go.transform; r.SetParent(p, false);
        var i = go.GetComponent<Image>(); i.color = c; i.raycastTarget = false;
        return r;
    }
    static RectTransform Empty(Transform p, string n)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.layer = p.gameObject.layer;
        var r = (RectTransform)go.transform; r.SetParent(p, false); return r;
    }
    // place from the top-left corner, like Wing C
    static void Place(RectTransform r, float l, float t, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(l, -t); }
    static void Stretch(RectTransform r, float l, float t, float rr, float b) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f); r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); }
    static Image Img(Transform p, string n, string pic, float l, float t, float w, float h, float scale = 1, bool slice = true)
    {
        var r = Panel(p, n, Color.white); Place(r, l, t, w, h);
        var i = r.GetComponent<Image>(); i.sprite = Pict(pic);
        i.type = slice && i.sprite && i.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        i.pixelsPerUnitMultiplier = 1 / scale; return i;
    }
    static TextMeshProUGUI Words(Transform p, string n, string text, float size, float min, TMP_FontAsset font, Color c, TextAlignmentOptions a)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.layer = p.gameObject.layer; go.transform.SetParent(p, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.font = font; t.fontSharedMaterial = font.material; t.color = c; t.fontStyle = FontStyles.Normal; t.alignment = a;
        t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = size; t.fontSize = size;
        t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
        return t;
    }
    static void Clear(Transform t, System.Func<Transform, bool> keep = null)
    {
        foreach (var c in t.Cast<Transform>().ToArray()) if (keep == null || !keep(c)) Object.DestroyImmediate(c.gameObject);
    }

    // ---------------------------------------------------------------- task boards (wall + hand)
    static void TaskBoard(TaskBoardView v)
    {
        var tr = Object.FindFirstObjectByType<TaskTracker>(FindObjectsInactive.Include);
        var tasks = tr ? tr.tasks : TaskTracker.DefaultTasks();
        var levels = tr ? tr.levels : TaskTracker.DefaultLevels();
        var c = (RectTransform)v.transform;
        float oldWidth = c.rect.width * c.localScale.x;
        Clear(c);
        const float W = 1040, H = 1100;
        c.sizeDelta = new Vector2(W, H);
        if (oldWidth > 0) c.localScale = Vector3.one * (oldWidth / W);

        var paper = Img(c, "Paper", "panel", 0, 0, W, H, .85f).transform;
        const float x = 62, w = 916, row = 104, top = 236;
        var title = Words(paper, "Title", "Wing A · Photosynthesis Lab", 66, 40, Display, Ink, TextAlignmentOptions.MidlineLeft); Place(title.rectTransform, x, 52, w, 86); title.textWrappingMode = TextWrappingModes.NoWrap;
        var level = Words(paper, "Level", "Level 1 of 3 · Leaf Explorer", 46, 30, Display, Moss, TextAlignmentOptions.MidlineLeft); Place(level.rectTransform, x, 138, w, 62); level.textWrappingMode = TextWrappingModes.NoWrap;
        var rule = Panel(paper, "Title Line", RuleOrange); Place(rule, x, 212, w, 5);
        int most = levels.Count == 0 ? 5 : levels.Max(L => L.taskIds == null ? 0 : L.taskIds.Length);
        for (int i = 1; i <= Mathf.Max(5, most); i++) { var line = Panel(paper, "Line " + i, LineColor); Place(line, x, top + i * row - 1.5f, w, 3); }

        v.rows.Clear();
        foreach (var t in tasks)
        {
            int lv = 0, idx = 0;
            for (int L = 0; L < levels.Count; L++) { int k = System.Array.IndexOf(levels[L].taskIds, t.id); if (k >= 0) { lv = L; idx = k; break; } }
            var r = Empty(paper, "Row_" + t.id); Place(r, x, top + idx * row, w, row);
            var hi = Img(r, "Highlight", "row", 0, 4, w, row - 8); hi.enabled = false;
            var box = Img(r, "Box", "check_off", 34, 21, 64, 62);
            var inner = Empty(box.transform, "Inner"); Stretch(inner, 0, 0, 0, 0);
            var check = Img(inner, "Check", "check_on", 0, 0, 64, 62); Stretch(check.rectTransform, -1, -1, -1, -1); check.enabled = false;
            var l = Words(r, "Label", t.label, 52, 34, Body, Ink, TextAlignmentOptions.MidlineLeft); Place(l.rectTransform, 134, 4, w - 160, row - 8); l.textWrappingMode = TextWrappingModes.NoWrap;
            if (t.id == "quiz1")   // Level 1 only: studying the big models is optional
            {
                var tip = Words(r, "Optional Tip", "Optional: point at a model's parts to learn about them", 34, 24, Body, Moss, TextAlignmentOptions.MidlineLeft);
                Place(tip.rectTransform, 34, row + 4, w - 60, 62); tip.textWrappingMode = TextWrappingModes.NoWrap;
            }
            v.rows.Add(new TaskBoardView.Row { id = t.id, label = l, check = check, highlight = hi });
            r.gameObject.SetActive(lv == 0);
        }

        var edge = Img(paper, "Track Edge", "track", x + 14, 942, 650, 76); edge.color = TrackEdge;
        var track = Img(paper, "Track", "track", x + 21, 949, 636, 62);
        var fill = Img(track.transform, "Fill", "fill", 0, 0, 10, 62).rectTransform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.pivot = new Vector2(.5f, .5f); fill.offsetMin = fill.offsetMax = Vector2.zero;
        var progress = Words(paper, "Progress", "0 / 5", 66, 40, Display, Ink, TextAlignmentOptions.Center); Place(progress.rectTransform, x + 676, 938, 226, 84);

        Undo.RecordObject(v, "match");
        v.progressFill = fill; v.progressText = progress; v.levelText = level;
        v.pendingColor = Ink; v.doneColor = Moss; v.highlightCurrentTask = true; v.showLevels = true;
        foreach (var g in c.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        EditorUtility.SetDirty(v);
        log.AppendLine("Task board " + v.name + ": Wing C layout (paper, ruled rows, yellow current-task bar, progress at the bottom)");
    }

    // ---------------------------------------------------------------- quiz
    static void Quiz(QuizManager q)
    {
        var c = (RectTransform)q.transform;
        float oldWidth = c.rect.width * c.localScale.x;
        // keep anything that is not part of the board (sound sources etc.)
        Clear(c, ch => !(ch is RectTransform) || ch.GetComponent<AudioSource>());
        const float W = 1440, H = 800;
        c.sizeDelta = new Vector2(W, H);
        if (oldWidth > 0) c.localScale = Vector3.one * (oldWidth / W);

        var p = Img(c, "Paper", "panel", 0, 0, W, H).transform;
        q.questionText = Words(p, "Question", "", 84, 54, Display, Ink, TextAlignmentOptions.Center); Place(q.questionText.rectTransform, 90, 56, W - 180, 168); q.questionText.lineSpacing = -30;
        var line = Panel(p, "Line", RuleOrange); Place(line, 90, 232, W - 180, 5);
        const float w = 408, h = 190;
        q.answerButtons = Enumerable.Range(0, 3).Select(k =>
        {
            var i = Img(p, "Answer " + (k + 1), "answer_normal", 76 + k * (w + 32), 268, w, h, h / 102); i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = Pict("answer_hover"), pressedSprite = Pict("answer_pressed"), selectedSprite = null, disabledSprite = null };
            var t = Words(i.transform, "Text", "", 52, 34, QuizFont, Ink, TextAlignmentOptions.Center); Stretch(t.rectTransform, 36, 22, 36, 26); t.lineSpacing = -18;
            return b;
        }).ToArray();
        var row = Panel(p, "Hint Row", new Color(1, 1, 1, .42f)); Place(row, 76, 504, W - 152, 218);
        var tag = Img(row, "Hint", "hint", 0, 66, 224, 88); tag.gameObject.SetActive(false);
        q.feedbackText = Words(row, "Feedback", "", 54, 36, Body, Ink, TextAlignmentOptions.MidlineLeft); Place(q.feedbackText.rectTransform, 252, 12, 780, 194);
        var badge = Img(row, "Badge", "row", W - 152 - 214, 58, 190, 102);
        q.progressText = Words(badge.transform, "Progress", "1 / 5", 64, 40, Display, Ink, TextAlignmentOptions.Center); Stretch(q.progressText.rectTransform, 8, 4, 8, 4);
        var ok = Img(row, "Right", "answer_correct", 0, 36, W - 152 - 238, 146, 1.4f);
        var yes = Words(ok.transform, "Text", "Correct!", 78, 48, Display, Moss, TextAlignmentOptions.Center); Stretch(yes.rectTransform, 40, 14, 40, 20);
        ok.gameObject.SetActive(false);

        // the result at the end of a check (Wing C's end board): what's next, a tick per question, first-try score
        var end = Panel(p, "End", new Color(1, 1, 1, .42f)); Place(end, 76, 504, W - 152, 218);
        var endLabel = Words(end, "Label", "", 50, 32, Body, Ink, TextAlignmentOptions.MidlineLeft); Place(endLabel.rectTransform, 28, 12, 620, 194);
        var ticks = Enumerable.Range(0, 5).Select(k => Img(end, "Tick " + (k + 1), "check_off", 676 + k * 76, 78, 64, 62)).ToArray();
        var endBadge = Img(end, "Score", "row", W - 152 - 214, 58, 190, 102);
        var endScore = Words(endBadge.transform, "Text", "0 / 3", 64, 40, Display, Moss, TextAlignmentOptions.Center); Stretch(endScore.rectTransform, 8, 4, 8, 4);
        end.gameObject.SetActive(false);

        Undo.RecordObject(q, "match");
        q.normalSprite = Pict("answer_normal"); q.correctSprite = Pict("answer_correct"); q.wrongSprite = Pict("answer_wrong");
        q.hoverSprite = Pict("answer_hover"); q.pressedSprite = Pict("answer_pressed");
        q.rightTag = ok.gameObject; q.hintTag = tag.gameObject; q.badge = badge.gameObject; q.hintRow = row.gameObject;
        q.endBoard = end.gameObject; q.endLabel = endLabel; q.endScore = endScore; q.endTicks = ticks;
        q.tickOn = Pict("check_on"); q.tickOff = Pict("check_off");
        foreach (var g in c.GetComponentsInChildren<Graphic>(true)) if (!(g is Image im && im.GetComponent<Button>())) g.raycastTarget = false;
        EditorUtility.SetDirty(q);
        log.AppendLine("Quiz " + q.name + ": Wing C layout (3 answers side by side, orange rule, hint row, 1 / 3 badge, Correct! plate, result board with ticks)");
    }

    // ---------------------------------------------------------------- where Wing A is
    static Bounds WingArea()
    {
        Bounds? b = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("TP_") || OtherWing(t)) continue;
            if (b == null) b = new Bounds(t.position, Vector3.zero); else { var x = b.Value; x.Encapsulate(t.position); b = x; }
        }
        var area = b ?? new Bounds(Vector3.zero, Vector3.one * 1000);
        area.Expand(new Vector3(5f, 8f, 5f));
        log.AppendLine("Wing A area: " + area);
        return area;
    }

    static Transform Find(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name && !OtherWing(t)) return t;
        return null;
    }

    static Transform Home()
    {
        var h = Find("WingA_Interactions");
        if (!h) { h = new GameObject("WingA_Interactions").transform; Undo.RegisterCreatedObjectUndo(h.gameObject, "match"); }
        return h;
    }

    // ---------------------------------------------------------------- guide: star, ring and arrow (Wing C's)
    static readonly (string task, string anchor)[] Stations =
    {
        ("watch", "TP_Welcome"), ("posters", "TP_Posters"), ("leaf", "Headset 0"), ("cell", "Headset 1"), ("chloroplast", "Headset 2"),
        ("factory", "TP_Factory"), ("lamp", "TP_Experiment"), ("colour", "TP_Experiment"), ("equation", "TP_Equation"), ("rack", "TP_PlantRack"), ("water", "TP_Plantation|TP_WateringCan|TP_Watering|TP_Water|TP_Planters|TP_Planter|TP_Seedlings|TP_Hose|TP_WaterTap|TP_Tap"), ("sunshade", "TP_SunShade"),
    };

    static WingAGuide.Spot Spot(Transform guide, string task, string anchorName)
    {
        // the assembly tasks: star over the headset, ring where the player comes back to
        if (anchorName.StartsWith("Headset "))
        {
            var sets = Object.FindObjectsByType<HeadsetPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(h => h.roomSpawn && !OtherWing(h.transform)).OrderBy(h => h.roomSpawn.position.x).ToArray();
            int n = anchorName[anchorName.Length - 1] - '0';
            if (n >= sets.Length) { log.AppendLine("  ! no headset for task " + task); return null; }
            var h0 = sets[n].transform;
            var m = guide.Find("Spot " + task); if (!m) { m = new GameObject("Spot " + task).transform; m.SetParent(guide, false); }
            m.position = new Vector3(h0.position.x, 1.955f, h0.position.z);
            var st = m.Find("Stand"); if (!st) { st = new GameObject("Stand").transform; st.SetParent(m, false); }
            var back = sets[n].returnSpot;
            st.position = back ? Vector3.MoveTowards(new Vector3(back.position.x, 0.105f, back.position.z), new Vector3(h0.position.x, 0.105f, h0.position.z), 0.45f) : new Vector3(h0.position.x - 0.7f, 0.105f, h0.position.z);
            return new WingAGuide.Spot { taskId = task, marker = m, stand = st };
        }

        Transform a = null;
        foreach (var n in anchorName.Split('|')) { a = Find(n); if (a) break; }
        if (!a)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("TP_") && !OtherWing(t)).Select(t => t.name).Distinct().OrderBy(n => n);
            log.AppendLine("  ! no teleport anchor " + anchorName + " for task " + task + ". Anchors found: " + string.Join(", ", all));
            return null;
        }
        var s = guide.Find("Spot " + task);
        if (!s) { s = new GameObject("Spot " + task).transform; s.SetParent(guide, false); }
        var f = a.forward; f.y = 0; if (f.sqrMagnitude < 0.01f) f = Vector3.forward; f.Normalize();
        s.position = a.position + f * 1.0f + Vector3.up * 1.85f;      // above the station, in front of where the player lands
        var stand = s.Find("Stand");
        if (!stand) { stand = new GameObject("Stand").transform; stand.SetParent(s, false); }
        stand.position = a.position;
        return new WingAGuide.Spot { taskId = task, marker = s, stand = stand };
    }

    static void Guide(Bounds area, QuizManager quiz)
    {
        var home = Home();
        var old = home.Find("WingA_Guide"); if (old) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject("WingA_Guide").transform; g.SetParent(home, false);
        Undo.RegisterCreatedObjectUndo(g.gameObject, "match");

        var meshes = AssetDatabase.LoadAllAssetsAtPath(WingCMeshes).OfType<Mesh>().ToArray();
        Mesh M(string n) { var m = meshes.FirstOrDefault(x => x.name == n); if (!m) log.AppendLine("  ! missing Wing C mesh " + n); return m; }
        Material Mat(string n) { var m = AssetDatabase.LoadAssetAtPath<Material>(WingCMats + n + ".mat"); if (!m) log.AppendLine("  ! missing Wing C material " + n); return m; }

        var star = new GameObject("Star", typeof(MeshFilter), typeof(MeshRenderer)).transform; star.SetParent(g, false);
        star.GetComponent<MeshFilter>().sharedMesh = M("S Star"); var sr = star.GetComponent<MeshRenderer>(); sr.sharedMaterial = Mat("M_Nursery_Star"); sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sr.receiveShadows = false;
        star.localScale = Vector3.one * .5f;
        var glow = new GameObject("Glow", typeof(MeshFilter), typeof(MeshRenderer)).transform; glow.SetParent(star, false);
        glow.localPosition = new Vector3(0, .34f, 0); glow.localScale = Vector3.one * 1.75f;
        glow.GetComponent<MeshFilter>().sharedMesh = M("S Star Glow"); var gr = glow.GetComponent<MeshRenderer>(); gr.sharedMaterial = Mat("M_Nursery_StarGlow"); gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; gr.receiveShadows = false;
        var ring = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer)).transform; ring.SetParent(g, false);
        ring.GetComponent<MeshFilter>().sharedMesh = M("S Ring"); var rr = ring.GetComponent<MeshRenderer>(); rr.sharedMaterial = Mat("M_Nursery_Ring"); rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;

        var guide = g.gameObject.AddComponent<WingAGuide>();
        guide.star = star; guide.ring = ring; guide.area = area; guide.quizManager = quiz;
        guide.spots = Stations.Select(s => Spot(g, s.task, s.anchor)).Where(s => s != null).ToArray();
        guide.quiz = Spot(g, "quiz", "TP_Quiz");
        EditorUtility.SetDirty(guide);
        log.AppendLine("Guide: star + ring over " + guide.spots.Length + " stations" + (guide.quiz != null ? " and the quiz" : ""));
    }

    // ---------------------------------------------------------------- task caption at the top of the view (Wing C's HUD)
    static void Hud(Bounds area, QuizManager quiz)
    {
        var home = Home();
        var old = home.Find("WingA_HUD"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("WingA_HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(go, "match");
        var c = (RectTransform)go.transform; c.SetParent(home, false);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.enabled = false;
        c.sizeDelta = new Vector2(1920, 1080); c.localScale = Vector3.one * (1.25f / 1920f); c.localPosition = new Vector3(0, -3, 0);
        var h = go.AddComponent<WingAHud>(); h.canvas = canvas; h.scaler = go.GetComponent<CanvasScaler>(); h.area = area; h.quizManager = quiz;

        var task = Img(c, "Task", "plate", 0, 0, 1080, 124, .72f);
        var r = task.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(1080, 124); r.anchoredPosition = new Vector2(0, -26);
        h.taskBox = r; h.taskGroup = task.gameObject.AddComponent<CanvasGroup>(); h.taskGroup.interactable = h.taskGroup.blocksRaycasts = false;
        var tag = Words(task.transform, "Tag", "TASK", 32, 20, Display, TaskTag, TextAlignmentOptions.Bottom); Place(tag.rectTransform, 40, 18, 130, 46);
        h.taskCount = Words(task.transform, "Count", "1 / 13", 28, 18, Body, Ink, TextAlignmentOptions.Top); Place(h.taskCount.rectTransform, 40, 62, 130, 40);
        var line = Panel(task.transform, "Line", TaskLine); Place(line, 184, 28, 3, 68);
        h.taskText = Words(task.transform, "Text", "", 44, 28, Display, Ink, TextAlignmentOptions.MidlineLeft); Place(h.taskText.rectTransform, 212, 14, 824, 96); h.taskText.lineSpacing = -22;
        foreach (var g in c.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        EditorUtility.SetDirty(h);
        log.AppendLine("Task caption: TASK n / 13 at the top of the view while in Wing A");
    }

    // ---------------------------------------------------------------- Wing A text colours -> Wing C's ink and moss
    static void Recolour()
    {
        int n = 0;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (OtherWing(t.transform) || !InWingA(t.transform)) continue;
            Color to;
            if (Near(t.color, SageGreenhouseUI.Brown)) to = Ink;
            else if (Near(t.color, SageGreenhouseUI.SageDark)) to = Moss;
            else if (Near(t.color, SageGreenhouseUI.Muted)) to = Soft;
            else continue;
            Undo.RecordObject(t, "match"); t.color = to; EditorUtility.SetDirty(t); n++;
        }
        log.AppendLine("Recoloured " + n + " Wing A texts to Wing C's ink / moss / soft brown");
    }
    static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;
    static bool InWingA(Transform t)
    {
        for (; t; t = t.parent)
        {
            string n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
            if (n.StartsWith("winga") || n.StartsWith("assemblyroom") || n.StartsWith("headsetstation") || n == "quizcanvas" || n.Contains("taskboard")) return true;
        }
        return false;
    }
}
#endif
