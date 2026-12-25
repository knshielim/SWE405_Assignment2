#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Chlorova > Hub > Set Up Wing Progress (gates, wing complete screen, congratulations)
// Puts the greenhouse progress rules into the combined scene, using the team's hub scripts
// (GreenhouseProgress, WingGate, CompletionPopup) without changing them:
//  - every wing is open at the start,
//  - walking into a wing closes its doorway behind the player until that wing is finished,
//  - finishing a wing shows "Wing X complete!" with the wings done so far,
//  - finishing all three shows the congratulations with confetti.
// Everything is created under one new root object, "Greenhouse_Progress"; no wing objects are changed.
// Safe to run again (it rebuilds that root).
public static class HubProgressSetup
{
    const string Sage = "Assets/_Greenhouse/WingC_Nursery/UI/Sage/";
    static readonly Color Ink = new Color32(0x2B, 0x1B, 0x12, 255), Moss = new Color32(0x3F, 0x61, 0x48, 255), Rule = new Color32(0xC9, 0x82, 0x2E, 255);

    // doorway, the direction into the wing, and how big the wing is (width across, depth in)
    static readonly (string id, string name, string door, Vector3 into, float width, float depth)[] Wings =
    {
        ("A", "Photosynthesis Lab",    "WingA/Door", Vector3.forward, 16f, 22f),
        ("B", "Flower & Pollination",  "WingB/Door", Vector3.right,   24f, 21f),
        ("C", "Seed & Growth Nursery", "WingC/Door", Vector3.back,    22f, 23f),
    };

    static System.Text.StringBuilder log;
    // Wing A's door frame is deep: its welcome spot is inside the frame, so the gate stands in front of the frame
    public const float WingAGateZ = 5.2f, WingAAreaStartsAfter = 1.8f;

    [MenuItem("Chlorova/Hub/Set Up Wing Progress (gates, wing complete screen, congratulations)")]
    public static void Run()
    {
        if (Application.isPlaying) { Debug.LogWarning("Leave Play mode first."); return; }
        log = new System.Text.StringBuilder("Greenhouse progress\n===================\n");

        var existing = Object.FindObjectsByType<GreenhouseProgress>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => p.transform.root.name != "Greenhouse_Progress").ToArray();
        if (existing.Length > 0) log.AppendLine("  ! another GreenhouseProgress already exists: " + string.Join(", ", existing.Select(e => e.name)));

        var old = GameObject.Find("Greenhouse_Progress"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Greenhouse_Progress");
        Undo.RegisterCreatedObjectUndo(root, "progress");
        var progress = root.AddComponent<GreenhouseProgress>();
        root.AddComponent<WingProgressGuard>();       // a gate only locks if its wing's level is in the scene
        progress.wings = Wings.Select(w => new GreenhouseProgress.Wing { id = w.id, displayName = w.name }).ToList();

        var clip = FindClip("complete", "success", "celebrat", "fanfare", "win", "levelup", "level_up", "victory", "correct");
        var closeClip = FindClip("close", "lock", "deny", "blocked", "wrong", "error");
        log.AppendLine("Sounds: done = " + (clip ? clip.name : "none") + ", closed = " + (closeClip ? closeClip.name : "none"));

        foreach (var w in Wings) Gate(root.transform, w, closeClip, clip);

        WingScreen(root.transform, clip);
        Popup(root.transform, clip);

        // who reports a finished wing in this scene
        log.AppendLine("Wing A reports with QuizManager (final quiz): " + Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        log.AppendLine("Wing B reports with BloomQuiz: " + Count("BloomQuiz"));
        log.AppendLine("Wing C reports with NurseryLevel: " + Count("NurseryLevel"));
        log.AppendLine("Gates that will lock (the wing can be finished in this scene): " + string.Join(", ", Wings.Where(w => WingProgressGuard.CanFinish(w.id)).Select(w => w.id)));

        EditorSceneManager.MarkAllScenesDirty();
        Selection.activeGameObject = root;
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/HubProgressReport.txt"), log.ToString()); } catch { }
        Debug.Log("[Hub] Wing progress set up. Save the scene (Ctrl+S).\n" + log);
    }

    // Play mode: finish a wing by hand, to see the screens (and for report screenshots)
    [MenuItem("Chlorova/Hub/Test/Finish Wing A (Play mode)")] static void TA() => Finish("A", 9);
    [MenuItem("Chlorova/Hub/Test/Finish Wing B (Play mode)")] static void TB() => Finish("B", 7);
    [MenuItem("Chlorova/Hub/Test/Finish Wing C (Play mode)")] static void TC() => Finish("C", 8);
    [MenuItem("Chlorova/Hub/Test/Enter Wing A (Play mode)")] static void EA() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.EnterWing("A"); }
    static void Finish(string id, int score)
    {
        if (!Application.isPlaying || !GreenhouseProgress.Instance) { Debug.LogWarning("Enter Play mode first."); return; }
        GreenhouseProgress.Instance.CompleteWing(id, score);
    }

    static string Count(string type)
    {
        var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(type)).FirstOrDefault(x => x != null);
        if (t == null) return "script not found";
        var all = Object.FindObjectsByType(t, FindObjectsInactive.Include, FindObjectsSortMode.None);
        return all.Length + (all.Length > 0 ? " (" + string.Join(", ", all.Select(o => ((Component)o).name + (((Component)o).gameObject.activeInHierarchy ? "" : " inactive"))) + ")" : "");
    }

    static AudioClip FindClip(params string[] words)
    {
        var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        foreach (var w in words)
        {
            var hit = paths.FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(w) && !p.Contains("/Voice/"));
            if (hit != null) return AssetDatabase.LoadAssetAtPath<AudioClip>(hit);
        }
        return null;
    }

    // ---------------------------------------------------------------- doorway gates
    static void Gate(Transform root, (string id, string name, string door, Vector3 into, float width, float depth) w, AudioClip closeClip, AudioClip openClip)
    {
        var doorT = GameObject.Find(w.door)?.transform;
        if (!doorT) { log.AppendLine("  ! no " + w.door + ": no gate for Wing " + w.id); return; }

        // size of the opening, from the door's renderers if it has any
        float doorW = 3f, doorH = 3f;
        var rs = doorT.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float across = Mathf.Abs(w.into.x) > 0.5f ? b.size.z : b.size.x;
            if (across > 1f && across < 8f) doorW = across + 0.4f;
            if (b.size.y > 1.8f && b.size.y < 6f) doorH = b.size.y + 0.2f;
        }

        var g = new GameObject("Gate Wing " + w.id).transform; g.SetParent(root, false);
        g.position = new Vector3(doorT.position.x, 0f, doorT.position.z);
        if (w.id == "A") g.position = new Vector3(doorT.position.x, 0f, WingAGateZ);
        g.rotation = Quaternion.LookRotation(-w.into);          // the gate's -Z points into the wing
        var gate = g.gameObject.AddComponent<WingGate>();
        gate.wingId = w.id;
        gate.areaSize = new Vector3(w.width, 5f, w.depth);
        gate.areaStartsAfter = w.id == "A" ? WingAAreaStartsAfter : 1f;
        gate.closedMessage = "Finish Wing " + w.id + "'s tasks\nbefore you leave";
        gate.sendBackIfEscaped = true;
        gate.sfx = g.gameObject.AddComponent<AudioSource>(); gate.sfx.playOnAwake = false; gate.sfx.spatialBlend = 0.8f;
        gate.closeClip = closeClip; gate.blockedClip = closeClip; gate.openClip = openClip;

        // invisible wall in the doorway (stops walking and teleporting through)
        var blocker = new GameObject("Blocker").transform; blocker.SetParent(g, false);
        var box = blocker.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, doorH * 0.5f, 0f); box.size = new Vector3(doorW, doorH, 0.25f);
        gate.blocker = box; box.enabled = false;

        // what the player sees while it's closed: tinted glass and a sign
        var barrier = new GameObject("Barrier").transform; barrier.SetParent(g, false);
        var glass = GameObject.CreatePrimitive(PrimitiveType.Quad); glass.name = "Glass";
        Object.DestroyImmediate(glass.GetComponent<Collider>());
        glass.transform.SetParent(barrier, false);
        glass.transform.localPosition = new Vector3(0f, doorH * 0.5f, -0.05f);
        glass.transform.localRotation = Quaternion.identity;            // seen from inside the wing
        glass.transform.localScale = new Vector3(doorW, doorH, 1f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Greenhouse/WingB_Pollination/Materials/Interactive/M_Int_GateGlass.mat");
        if (mat) glass.GetComponent<MeshRenderer>().sharedMaterial = mat;
        else log.AppendLine("  ! gate glass material not found; the glass uses the default material");

        var signGo = new GameObject("Sign", typeof(RectTransform));
        signGo.transform.SetParent(barrier, false);
        var sign = signGo.AddComponent<TextMeshPro>();
        var font = SageGreenhouseUI.Display();
        if (font) { sign.font = font; sign.fontSharedMaterial = font.material; }
        sign.fontSize = 2.2f; sign.color = Ink; sign.alignment = TextAlignmentOptions.Center;
        sign.rectTransform.sizeDelta = new Vector2(doorW, 1f);
        signGo.transform.localPosition = new Vector3(0f, Mathf.Min(doorH - 0.5f, 2.1f), -0.1f);  // inside the wing, readable from there
        sign.text = "";
        gate.signText = sign;
        barrier.gameObject.SetActive(false);
        gate.barrier = barrier.gameObject;

        EditorUtility.SetDirty(gate);
        log.AppendLine("Gate Wing " + w.id + " at " + g.position + ", into the wing " + w.into + ", opening " + doorW.ToString("0.0") + " x " + doorH.ToString("0.0") + " m, wing area " + w.width + " x " + w.depth + " m");
    }

    // ---------------------------------------------------------------- UI helpers (Wing C's Sage look)
    static Sprite Pict(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Sage + n + ".png");

    static RectTransform Canvas(Transform parent, string name, Vector2 size, float widthMetres)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var r = (RectTransform)go.transform; r.SetParent(parent, false);
        var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.sortingOrder = 60;
        r.sizeDelta = size; r.localScale = Vector3.one * (widthMetres / size.x);
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
        return r;
    }

    static Image Img(Transform p, string n, string pic, float l, float t, float w, float h, float scale = 1f)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var r = (RectTransform)go.transform; r.SetParent(p, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(l, -t);
        var i = go.GetComponent<Image>(); i.sprite = Pict(pic); i.raycastTarget = false;
        i.type = i.sprite && i.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        i.pixelsPerUnitMultiplier = 1f / scale;
        if (!i.sprite) i.color = new Color(.95f, .93f, .86f);
        return i;
    }

    static TextMeshProUGUI Words(Transform p, string n, string text, float size, bool display, Color c, float l, float t, float w, float h, TextAlignmentOptions a = TextAlignmentOptions.Center)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
        var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(l, -t);
        var x = go.AddComponent<TextMeshProUGUI>();
        var font = display ? SageGreenhouseUI.Display() : SageGreenhouseUI.Body();
        if (font) { x.font = font; x.fontSharedMaterial = font.material; }
        x.text = text; x.color = c; x.alignment = a; x.raycastTarget = false;
        x.enableAutoSizing = true; x.fontSizeMax = size; x.fontSizeMin = size * 0.6f;
        x.textWrappingMode = TextWrappingModes.Normal;
        return x;
    }

    static void Line(Transform p, float t, float l, float w)
    {
        var go = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var r = (RectTransform)go.transform; r.SetParent(p, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, 5); r.anchoredPosition = new Vector2(l, -t);
        var i = go.GetComponent<Image>(); i.color = Rule; i.raycastTarget = false;
    }

    // ---------------------------------------------------------------- "Wing X complete!"
    static void WingScreen(Transform root, AudioClip clip)
    {
        var holder = new GameObject("WingCompleteScreen").transform; holder.SetParent(root, false);
        var s = holder.gameObject.AddComponent<WingCompleteScreen>();
        const float W = 1200, H = 760;
        var c = Canvas(holder, "Panel", new Vector2(W, H), 1.3f);
        var paper = Img(c, "Paper", "panel", 0, 0, W, H, .85f).transform;
        s.titleText = Words(paper, "Title", "Wing A complete!", 96, true, Ink, 70, 60, W - 140, 120);
        Line(paper, 196, 70, W - 140);
        s.detailText = Words(paper, "Detail", "", 54, false, Ink, 70, 216, W - 140, 80);
        s.rowChecks = new Image[3]; s.rowLabels = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            float top = 316 + i * 96;
            s.rowChecks[i] = Img(paper, "Check " + (i + 1), "check_off", 180, top + 16, 64, 62);
            s.rowLabels[i] = Words(paper, "Wing " + (i + 1), "", 54, false, Ink, 270, top, W - 450, 96, TextAlignmentOptions.MidlineLeft);
        }
        s.footerText = Words(paper, "Footer", "", 58, true, Moss, 70, 620, W - 140, 90);
        s.checkOn = Pict("check_on"); s.checkOff = Pict("check_off");
        s.panel = c.gameObject;
        s.sfx = holder.gameObject.AddComponent<AudioSource>(); s.sfx.playOnAwake = false;
        s.doneClip = clip;
        c.gameObject.SetActive(false);
        EditorUtility.SetDirty(s);
        log.AppendLine("Wing complete screen: \"Wing X complete!\", score, a tick for each finished wing, shown for " + s.seconds + " s");
    }

    // ---------------------------------------------------------------- congratulations after all three
    static void Popup(Transform root, AudioClip clip)
    {
        var holder = new GameObject("CompletionPopup").transform; holder.SetParent(root, false);
        var pop = holder.gameObject.AddComponent<CompletionPopup>();
        const float W = 1300, H = 800;
        var c = Canvas(holder, "Panel", new Vector2(W, H), 1.45f);
        var paper = Img(c, "Paper", "panel", 0, 0, W, H, .85f).transform;
        pop.titleText = Words(paper, "Title", pop.title, 92, true, Ink, 70, 60, W - 140, 200);
        Line(paper, 280, 70, W - 140);
        pop.detailText = Words(paper, "Detail", "", 54, false, Ink, 70, 310, W - 140, 420, TextAlignmentOptions.Top);
        pop.panel = c.gameObject;
        pop.sfx = holder.gameObject.AddComponent<AudioSource>(); pop.sfx.playOnAwake = false;
        pop.celebrateClip = clip;

        // confetti
        var cf = new GameObject("Confetti").transform; cf.SetParent(holder, false);
        var ps = cf.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 2.5f;
        main.startLifetime = 3.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f); main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.gravityModifier = 0.35f; main.maxParticles = 600; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Gradient
        {
            colorKeys = new[] { new GradientColorKey(new Color32(0xF2, 0xC1, 0x4E, 255), 0f), new GradientColorKey(new Color32(0x8F, 0xBF, 0x6A, 255), .33f), new GradientColorKey(new Color32(0xE8, 0x8B, 0x6A, 255), .66f), new GradientColorKey(new Color32(0x7F, 0xB3, 0xD5, 255), 1f) },
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) },
        }) { mode = ParticleSystemGradientMode.RandomColor };
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 250), new ParticleSystem.Burst(0.6f, 150) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.2f;
        cf.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        var pr = cf.GetComponent<ParticleSystemRenderer>();
        var pm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        pr.sharedMaterial = pm ? pm : AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        pop.confetti = ps;

        c.gameObject.SetActive(false);
        EditorUtility.SetDirty(pop);
        log.AppendLine("Congratulations: \"" + pop.title + "\" with every wing and its quiz score, confetti" + (clip ? " and " + clip.name : ""));
    }
}
#endif
