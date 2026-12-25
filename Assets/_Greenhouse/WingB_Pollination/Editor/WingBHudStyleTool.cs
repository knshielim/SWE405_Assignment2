using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Menu: Bloom Lab > 1d and 1e. Makes Wing B play and look like Wing C's Level 3: the task text on the screen, the yellow star,
// glowing outlines, a Start sign, two quizzes with their signs, the voice and the "Sage" look for boards, quizzes, card and labels.
// Wing C is only READ: its pictures, fonts and materials are used from WingC_Nursery, nothing in there is changed.
// Run 1c first. Safe to run again: it replaces its own pieces.
// SAVE + COMMIT BEFORE RUNNING. If you don't like the result, close the scene without saving.
public static class WingBHudStyleTool
{
    const string WingC = "Assets/_Greenhouse/WingC_Nursery/";
    const string Sage = WingC + "UI/Sage/";
    const string WingB = "Assets/_Greenhouse/WingB_Pollination/";
    const string VoiceDir = WingB + "Audio/Voice/";
    const string MeshFile = WingB + "Models/WingB_LevelMeshes.asset";
    const string MatDir = WingB + "Materials/Interactive/";
    const string Sounds = "Assets/_Greenhouse/WingA_Photosynthesis/Audio/";
    const string LevelName = "WingB_Level";          // everything new this tool builds sits in here
    const string FirstQuizName = "WingB_Quiz_First";
    const string BackName = "Hud_Back";

    public const string LastSignBack = "Come back when your\nseeds have travelled";

    static readonly Color32 Ink = new Color32(0x2B, 0x1B, 0x12, 0xFF);
    static readonly Color32 Moss = new Color32(0x3F, 0x61, 0x48, 0xFF);
    static readonly Color32 Cream = new Color32(0xFB, 0xF4, 0xE2, 0xFF);
    static readonly Color32 Gold = new Color32(0xC9, 0x82, 0x2E, 0xFF);

    static TMP_FontAsset display, quizFont, body;
    static Transform doorway;                        // the EntranceBoard object: floor of the doorway, Z into the wing
    static Material sageMat, ochreMat, woodMat;
    static readonly List<Mesh> newMeshes = new List<Mesh>();

    [MenuItem("Bloom Lab/1d. Match Wing C Level (run 1c first)")]
    static void Run()
    {
        if (!SceneIsOpen()) return;
        var tracker = Object.FindFirstObjectByType<BloomTracker>();
        var boards = Object.FindObjectsByType<BloomTaskBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var quiz = Object.FindObjectsByType<BloomQuiz>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => q.name != FirstQuizName);
        var card = Object.FindFirstObjectByType<BloomInfoCard>(FindObjectsInactive.Include);
        var entrance = Object.FindFirstObjectByType<EntranceBoard>(FindObjectsInactive.Include);
        var bee = Object.FindFirstObjectByType<PollenCarrier>(FindObjectsInactive.Include);
        var flower = Object.FindFirstObjectByType<FertilisationSequence>(FindObjectsInactive.Include);
        var labels = Object.FindFirstObjectByType<LabelSocketChecker>(FindObjectsInactive.Include);
        if (!tracker || !quiz || !entrance || !bee || !flower || !labels)
        {
            Say("Can't find all of Wing B's stations. Run Bloom Lab > 1 and 1c first, then this.");
            return;
        }
        string missing = MissingFile();
        if (missing != null) { Say("Missing Wing C file:\n" + missing + "\n\nPull the latest project in GitHub Desktop. Nothing was changed."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This makes the open Wing B scene work and look like Wing C's level.\n\nDid you save and commit in GitHub Desktop first?", "Yes, do it", "Cancel")) return;

        Prepare();
        doorway = entrance.transform;
        var root = tracker.transform;
        var old = root.Find(LevelName);
        if (old) Object.DestroyImmediate(old.gameObject);
        var levelRoot = Group(root, LevelName);
        levelRoot.SetPositionAndRotation(doorway.position, doorway.rotation);

        // Tasks: "Hear the welcome" comes first, the first quiz comes before the bee, the final quiz is the last task.
        // The quizzes open from their signs, not by themselves.
        if (!tracker.tasks.Exists(t => t.id == BloomTracker.WelcomeId))
            tracker.tasks.Insert(0, new BloomTracker.Task { id = BloomTracker.WelcomeId, label = "Hear the welcome" });
        if (!tracker.tasks.Exists(t => t.id == BloomTracker.FirstQuizId))
        {
            int at = tracker.tasks.FindIndex(t => t.id == "pollinate");
            tracker.tasks.Insert(at < 0 ? tracker.tasks.Count : at, new BloomTracker.Task { id = BloomTracker.FirstQuizId, label = "Pass the quiz" });
        }
        var last = tracker.tasks.Find(t => t.id == BloomTracker.QuizId) ?? new BloomTracker.Task { id = BloomTracker.QuizId };
        last.label = "Pass the last quiz";
        tracker.tasks.Remove(last);
        tracker.tasks.Add(last);
        tracker.quizBoard = null;

        var level = levelRoot.gameObject.AddComponent<BloomLevel>();
        level.tracker = tracker;
        level.quiz = quiz;
        level.startSign = StartSign(levelRoot, new Vector3(1.95f, 0f, 2.6f));
        level.firstQuizSign = QuizSign(levelRoot, "First Quiz", "Come back when you\nknow every part", new Vector3(-2.4f, 0f, 5.2f), -25f);
        level.quizSign = QuizSign(levelRoot, "Final Quiz", LastSignBack, new Vector3(-2.2f, 0f, 12.6f), -20f);

        foreach (var b in boards) StyleBoard(b, tracker);
        Easel(levelRoot, boards.FirstOrDefault(b => b.name == "TaskBoard"));
        var first = Object.Instantiate(quiz.gameObject, levelRoot).GetComponent<BloomQuiz>();
        first.name = FirstQuizName;
        level.firstQuiz = first;
        first.questions = BloomQuiz.First;
        first.endTitle = "Part 1 complete!";
        first.endText = "You know the parts of a flower. Now bring it a bee.";
        quiz.questions = BloomQuiz.Final;
        quiz.endTitle = "Level 2 complete!";
        quiz.endText = "Your flower is a fruit. The door is open.";
        StyleQuiz(first, level.firstQuizSign.transform);
        StyleQuiz(quiz, level.quizSign.transform);
        if (card) StyleCard(card);
        int labelCount = StyleLabels(root);

        var hud = Hud(levelRoot);
        var marker = Marker(levelRoot, hud);
        var steps = levelRoot.gameObject.AddComponent<BloomSteps>();
        steps.tracker = tracker;
        steps.level = level;
        steps.marker = marker;
        steps.doorway = doorway;
        Spots(steps, levelRoot, level, bee, flower);
        hud.steps = steps;
        level.hud = hud;

        var outline = levelRoot.gameObject.AddComponent<BloomOutline>();
        outline.steps = steps;
        outline.hud = hud;
        outline.looks = new[] { SageLevelMat("M_Nursery_OutlineMask"), SageLevelMat("M_Nursery_Outline"), SageLevelMat("M_Nursery_OutlineGlow") };
        outline.signMask = SageLevelMat("M_Nursery_OutlineMaskSign");
        levelRoot.gameObject.AddComponent<BloomComfort>();

        SoundAndEnding(levelRoot, level, tracker, bee, flower, labels);
        var voice = levelRoot.gameObject.AddComponent<BloomVoice>();
        voice.source = Source(levelRoot, "Aria Voice", 1f);
        voice.hud = hud;
        int clips = LinkVoice(voice);
        HoverGlow(root, bee);
        SaveMeshes();

        first.gameObject.SetActive(false);
        quiz.gameObject.SetActive(false);
        foreach (var o in new Object[] { tracker, level, first, quiz, hud, marker, steps, voice, outline, bee, flower, labels }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = levelRoot.gameObject;
        Say($"Wing B now works like Wing C's level.\n\n{boards.Length} task boards, the two quizzes, the info card and {labelCount} labels restyled.\nVoice clips found: {clips} of {voice.lines.Count}."
            + (clips < voice.lines.Count ? "\nMake the missing ones with Docs/WingB_Voice, then run 1e." : "") + "\n\nNow File > Save, then press Play.");
    }

    [MenuItem("Bloom Lab/1e. Link Wing B Voice Clips")]
    static void LinkVoiceMenu()
    {
        if (!SceneIsOpen()) return;
        var voice = Object.FindFirstObjectByType<BloomVoice>(FindObjectsInactive.Include);
        if (!voice) { Say("Run Bloom Lab > 1d first."); return; }
        AssetDatabase.Refresh();
        int clips = LinkVoice(voice);
        EditorUtility.SetDirty(voice);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Say($"Voice clips found: {clips} of {voice.lines.Count}.\n\nNow File > Save.");
    }

    static bool SceneIsOpen()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return false; }
        if (EditorSceneManager.GetActiveScene().name == "WingB_Pollination") return true;
        Say("Open the WingB_Pollination scene first.");
        return false;
    }

    // ------------------------------------------------------------------ voice
    public static int LinkVoice(BloomVoice voice)
    {
        var all = BloomVoice.Story.Concat(BloomSteps.Says);
        voice.lines = all.Select(l => new BloomVoice.Line { id = l.id, text = l.text, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + l.id + ".mp3") }).ToList();

        // The voice maker reads this list, so the clips always match the text on the screen
        const string listDir = "Docs/WingB_Voice";
        Directory.CreateDirectory(listDir);
        File.WriteAllText(listDir + "/lines.txt", string.Join("\n", voice.lines.Select(l => l.id + "\t" + l.text.Replace("\n", " "))) + "\n", new UTF8Encoding(false));
        return voice.lines.Count(l => l.clip);
    }

    // ------------------------------------------------------------------ signs
    static XRSimpleInteractable StartSign(Transform parent, Vector3 pos)
    {
        const float w = 0.86f, h = w * 392f / 596f, dw = 0.56f, dh = dw * 218f / 592f;
        var sign = Post(parent, "Start Sign", pos, 0f, 1.2f);
        var gable = new[] { new Vector2(-0.5f, 0.19f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.19f), new Vector2(0.5f, -0.37f), new Vector2(0.42f, -0.5f), new Vector2(-0.42f, -0.5f), new Vector2(-0.5f, -0.37f) };
        var face = Board(sign, "Sign Face", "welcome", w, h, 0f, new Vector3(0f, 1.335f, -0.082f), 0f, 0.03f, gable.Select(q => new Vector2(q.x * w, q.y * h)).ToArray(), sageMat);
        Text3D(face, "Flower &\nPollination", new Vector3(0f, -0.012f, -0.004f), 0.72f, 0.2f, 0.9f, display).lineSpacing = -42f;
        var drawer = Board(face, "Start Drawer", "drawer", dw, dh, 0f, new Vector3(0f, -h / 2f - dh / 2f - 0.012f, -0.03f), 0f, 0.06f, Octagon(dw, dh, 0.02f), ochreMat);
        Text3D(drawer, "Start", new Vector3(0f, 0.006f, -0.004f), 0.27f, 0.12f, 0.92f, display);
        return Pressable(face, new Vector3(0f, -0.09f, -0.02f), new Vector3(w, h + dh, 0.09f), drawer);
    }

    static XRSimpleInteractable QuizSign(Transform parent, string title, string backText, Vector3 pos, float yaw)
    {
        const float w = 0.8f, h = 0.42f, border = 0.11f;
        var sign = Post(parent, title + " Sign", pos, yaw, 1.2f);
        var face = Board(sign, "Sign Face", "panel", w, h, border, new Vector3(0f, 1.29f, -0.078f), 0f, 0.03f, Octagon(w, h, border * 0.66f), sageMat);
        Text3D(face, title, new Vector3(0f, 0f, -0.004f), 0.64f, 0.24f, 1.3f, display);
        var begin = Board(face, "Begin Button", "button", 0.44f, 0.175f, 0.055f, new Vector3(0f, -0.31f, -0.01f), 0f, 0.034f, Octagon(0.44f, 0.175f, 0.036f), sageMat);
        Text3D(begin, "Begin", new Vector3(0f, 0f, -0.004f), 0.34f, 0.11f, 0.84f, display);

        var back = Board(sign, "Sign Back", "panel", w, h, border, new Vector3(0f, 1.29f, 0.078f), 180f, 0.03f, Octagon(w, h, border * 0.66f), sageMat);
        Text3D(back, title, new Vector3(0f, 0.062f, -0.004f), 0.62f, 0.13f, 0.95f, display);
        Text3D(back, backText, new Vector3(0f, -0.072f, -0.004f), 0.62f, 0.12f, 0.46f, body).lineSpacing = -14f;
        return Pressable(face, new Vector3(0f, -0.09f, -0.01f), new Vector3(0.82f, 0.62f, 0.07f), begin);
    }

    static XRSimpleInteractable Pressable(Transform face, Vector3 centre, Vector3 size, Transform button)
    {
        var box = face.gameObject.AddComponent<BoxCollider>();
        box.center = centre;
        box.size = size;
        var press = face.gameObject.AddComponent<XRSimpleInteractable>();
        face.gameObject.AddComponent<BloomGlow>().targets = new[] { face.GetComponent<Renderer>(), button.GetComponent<Renderer>() };
        return press;
    }

    static Transform Post(Transform parent, string name, Vector3 pos, float yaw, float height)
    {
        var sign = Group(parent, name);
        sign.localPosition = pos;
        sign.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Cube(sign, "Post", new Vector3(0f, height / 2f, 0f), new Vector3(0.07f, height, 0.07f));
        Cube(sign, "Foot", new Vector3(0f, 0.025f, 0f), new Vector3(0.42f, 0.05f, 0.3f));
        return sign;
    }

    static void Easel(Transform parent, BloomTaskBoard board)
    {
        if (!board) return;
        var easel = Group(parent, "Task Board Easel");
        var at = board.transform.position;
        at.y = doorway.position.y;
        easel.SetPositionAndRotation(at, board.transform.rotation);
        float bottom = board.transform.position.y - at.y - 0.5f * ((RectTransform)board.transform).rect.height * board.transform.lossyScale.y;
        foreach (int side in new[] { -1, 1 }) Cube(easel, "Leg", new Vector3(side * 0.3f, 0.95f, 0.04f), new Vector3(0.05f, 1.9f, 0.05f));
        Cube(easel, "Ledge", new Vector3(0f, bottom - 0.02f, 0.01f), new Vector3(1.05f, 0.04f, 0.1f));
    }

    static void Cube(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = woodMat;
    }

    // A flat picture from Wing C's sign sheet, with a block just behind it that gives it a real edge. Front is -Z.
    static Transform Board(Transform parent, string name, string pic, float w, float h, float border, Vector3 pos, float yaw, float depth, Vector2[] outline, Material edge)
    {
        var t = MeshObject(parent, name, Flat(pic, w, h, border), SageLevelMat("M_Nursery_Sage"), false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        float shrink = 1f - 0.012f / Mathf.Min(w, h);
        MeshObject(t, "Edge", Block(outline.Select(q => q * shrink).ToArray(), 0.004f, 0.004f + depth), edge, true);     // the name tells BloomOutline that it is a sign
        return t;
    }

    static Transform MeshObject(Transform parent, string name, Mesh mesh, Material mat, bool shadows)
    {
        mesh.name = parent.name + " " + name;
        newMeshes.Add(mesh);
        var t = Group(parent, name);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return t;
    }

    // With a border the corners keep their size and only the middle stretches.
    static Mesh Flat(string pic, float w, float h, float border)
    {
        var lines = File.ReadAllLines(Sage + "SageAtlas.txt");
        var sheet = Numbers(lines[0]);
        var p = Numbers(lines.First(l => l.StartsWith(pic + " ")).Substring(pic.Length + 1));      // x y w h border, from the top left
        float b = p[4] > 0f ? Mathf.Min(border, w * 0.49f, h * 0.49f) : 0f;
        float[] xs = { -w / 2f, -w / 2f + b, w / 2f - b, w / 2f }, ys = { -h / 2f, -h / 2f + b, h / 2f - b, h / 2f };
        float[] us = { 0f, p[4], p[2] - p[4], p[2] }, vs = { 0f, p[4], p[3] - p[4], p[3] };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                v.Add(new Vector3(xs[x], ys[y], 0f));
                uv.Add(new Vector2((p[0] + us[x]) / sheet[0], (sheet[1] - p[1] - p[3] + vs[y]) / sheet[1]));
            }
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                if (xs[x + 1] - xs[x] < 0.0001f || ys[y + 1] - ys[y] < 0.0001f) continue;      // no border: only the middle
                int i = y * 4 + x;
                tris.AddRange(new[] { i, i + 4, i + 5, i, i + 5, i + 1 });
            }
        return Make(v, uv, tris);
    }

    static float[] Numbers(string line) => line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    // The outline goes clockwise as seen from the front.
    static Mesh Block(Vector2[] o, float front, float back)
    {
        var v = new List<Vector3>(); var tris = new List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c) { tris.AddRange(new[] { v.Count, v.Count + 1, v.Count + 2 }); v.Add(a); v.Add(b); v.Add(c); }
        for (int i = 0; i < o.Length; i++)
        {
            Vector2 a = o[i], b = o[(i + 1) % o.Length];
            Vector3 af = new Vector3(a.x, a.y, front), bf = new Vector3(b.x, b.y, front), ab = new Vector3(a.x, a.y, back), bb = new Vector3(b.x, b.y, back);
            Tri(new Vector3(0f, 0f, front), af, bf);
            Tri(new Vector3(0f, 0f, back), bb, ab);
            Tri(af, ab, bb);
            Tri(af, bb, bf);
        }
        return Make(v, null, tris);
    }

    static Mesh Make(List<Vector3> v, List<Vector2> uv, List<int> tris)
    {
        var m = new Mesh();
        m.SetVertices(v);
        if (uv != null) m.SetUVs(0, uv);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Vector2[] Octagon(float w, float h, float c)
    {
        w /= 2f; h /= 2f;
        return new[] { new Vector2(-w + c, h), new Vector2(w - c, h), new Vector2(w, h - c), new Vector2(w, -h + c), new Vector2(w - c, -h), new Vector2(-w + c, -h), new Vector2(-w, -h + c), new Vector2(-w, h - c) };
    }

    static TextMeshPro Text3D(Transform parent, string text, Vector3 pos, float w, float h, float size, TMP_FontAsset font)
    {
        var t = Group(parent, "Text").gameObject.AddComponent<TextMeshPro>();
        t.transform.localPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.text = text;
        Font(t, font, Ink);
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMin = 0.1f;
        t.fontSizeMax = size;
        return t;
    }

    // ------------------------------------------------------------------ star, ring and places
    static BloomMarker Marker(Transform parent, BloomHud hud)
    {
        var holder = Group(parent, "Yellow Marker");
        var m = holder.gameObject.AddComponent<BloomMarker>();
        m.hud = hud;
        m.arrow = MeshObject(holder, "Star", WingCMesh("S Star"), SageLevelMat("M_Nursery_Star"), false);
        m.arrow.localScale = Vector3.one * 0.5f;
        var glow = MeshObject(m.arrow, "Glow", WingCMesh("S Star Glow"), SageLevelMat("M_Nursery_StarGlow"), false);
        glow.localPosition = new Vector3(0f, 0.34f, 0f);
        glow.localScale = Vector3.one * 1.75f;
        m.ring = MeshObject(holder, "Ring", WingCMesh("S Ring"), SageLevelMat("M_Nursery_Ring"), false);
        foreach (var r in holder.GetComponentsInChildren<MeshRenderer>()) r.receiveShadows = false;
        return m;
    }

    static void Spots(BloomSteps steps, Transform levelRoot, BloomLevel level, PollenCarrier bee, FertilisationSequence flower)
    {
        var holder = Group(levelRoot, "Star Places");
        var spots = Object.FindObjectsByType<PollenSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var tags = levelRoot.parent.GetComponentsInChildren<NameTag>(true);
        var donor = spots.FirstOrDefault(s => s.kind == PollenSpot.Kind.DonorAnther);
        var stigma = spots.FirstOrDefault(s => s.kind == PollenSpot.Kind.Stigma);

        steps.doorSpot = Spot(holder, "Door", new Vector3(0.05f, 1.98f, 0.1f), new Vector3(0.05f, 0f, 0.8f), 1.9f);
        steps.startSpot = Spot(holder, "Start", Local(level.startSign.transform.position) + Vector3.up * 0.5f, new Vector3(1.35f, 0f, 1.35f), 1.4f);
        steps.firstQuizSpot = InFrontOf(holder, "First quiz", level.firstQuizSign.transform);
        steps.quizSpot = InFrontOf(holder, "Final quiz", level.quizSign.transform);

        var top = Local(stigma ? stigma.transform.position : flower.transform.position + Vector3.up * 1.8f);
        steps.flowerSpot = Spot(holder, "Flower", top + Vector3.up * 0.2f, Floor(top) + Vector3.back * 1.4f, 1f);
        var tray = tags.Aggregate(Vector3.zero, (sum, t) => sum + Local(t.transform.position)) / Mathf.Max(1, tags.Length);
        steps.traySpot = Spot(holder, "Name tags", tray + Vector3.up * 0.55f, Floor(tray) + Vector3.back * 0.85f, 1f);
        var beeAt = Local(bee.transform.position);
        steps.beeSpot = Spot(holder, "Bee", beeAt + Vector3.up * 0.3f, Floor(beeAt) + Vector3.back * 0.85f, 1f);
        var donorAt = donor ? Local(donor.transform.position) : beeAt;
        steps.donorSpot = Spot(holder, "Second flower", donorAt + Vector3.up * 0.25f, Floor(donorAt) + Vector3.back * 0.85f, 1f);
    }

    static Transform InFrontOf(Transform holder, string name, Transform sign) =>
        Spot(holder, name, Local(sign.position) + Vector3.up * 0.5f, Floor(Local(sign.TransformPoint(new Vector3(0f, 0f, -1.35f)))), 1f);

    static Vector3 Local(Vector3 world) => doorway.InverseTransformPoint(world);
    static Vector3 Floor(Vector3 local) => new Vector3(local.x, 0f, local.z);

    static Transform Spot(Transform parent, string name, Vector3 star, Vector3 stand, float scale)
    {
        var s = Group(parent, name);
        s.localPosition = star;
        s.localScale = Vector3.one * scale;                  // how big the star is there
        Group(s, "Stand Here").position = doorway.TransformPoint(stand);
        return s;
    }

    static Mesh WingCMesh(string name) => Object.Instantiate(FindWingCMesh(name));
    static Mesh FindWingCMesh(string name) => AssetDatabase.LoadAllAssetsAtPath(WingC + "Models/NurseryLevel3Meshes.asset").OfType<Mesh>().FirstOrDefault(m => m.name == name);

    static void SaveMeshes()
    {
        AssetDatabase.DeleteAsset(MeshFile);
        var holder = new Mesh { name = "WingB_LevelMeshes" };
        AssetDatabase.CreateAsset(holder, MeshFile);
        foreach (var m in newMeshes) AssetDatabase.AddObjectToAsset(m, MeshFile);
        newMeshes.Clear();
    }

    // ------------------------------------------------------------------ text on the screen
    static BloomHud Hud(Transform parent)
    {
        var go = new GameObject("HUD", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var h = go.AddComponent<BloomHud>();
        h.canvas = go.AddComponent<Canvas>();
        h.scaler = go.AddComponent<CanvasScaler>();
        h.canvas.renderMode = RenderMode.WorldSpace;
        h.canvas.enabled = false;
        var c = (RectTransform)go.transform;
        c.sizeDelta = new Vector2(1920f, 1080f);
        c.localScale = Vector3.one * (1.25f / 1920f);
        c.localPosition = new Vector3(0f, -3f, 0f);

        var task = Picture(c, "Task", "plate", 0f, 0f, 1080f, 124f, 0.72f);
        Pin(task.rectTransform, -26f, 1080f, 124f);
        h.taskBox = task.rectTransform;
        h.taskGroup = Group(task);
        Words(task.transform, "Tag", "TASK", 32f, 20f, display, new Color32(0xB5, 0x6A, 0x16, 0xFF), TextAlignmentOptions.Bottom, 40f, 18f, 130f, 46f);
        h.taskCount = Words(task.transform, "Count", "1 / 6", 28f, 18f, body, Ink, TextAlignmentOptions.Top, 40f, 62f, 130f, 40f);
        Bar(task.transform, "Line", new Color32(0x7F, 0x99, 0x7A, 0xFF), 184f, 28f, 3f, 68f);
        h.taskText = Words(task.transform, "Text", "", 44f, 28f, display, Ink, TextAlignmentOptions.MidlineLeft, 212f, 14f, 824f, 96f);
        h.taskText.lineSpacing = -22f;

        h.storyColor = new Color32(0x2F, 0x45, 0x3A, 0xF0);
        h.wrongColor = new Color32(0x84, 0x34, 0x1E, 0xF4);
        var story = Picture(c, "Story", "plate", 0f, 0f, 1240f, 136f, 0.72f);
        Pin(story.rectTransform, 30f, 1240f, 136f);
        story.color = h.storyColor;
        h.storyPanel = story;
        h.storyGroup = Group(story);
        h.warning = Picture(story.transform, "Warning", "warning", 40f, 30f, 80f, 75f).gameObject;
        h.warning.SetActive(false);
        h.storyText = Words(story.transform, "Text", "", 38f, 26f, quizFont, Cream, TextAlignmentOptions.Center, 134f, 12f, 972f, 112f);
        h.storyText.lineSpacing = -10f;
        return h;
    }

    static CanvasGroup Group(Image panel)
    {
        var g = panel.gameObject.AddComponent<CanvasGroup>();
        g.interactable = g.blocksRaycasts = false;
        return g;
    }

    // In the middle, at the top (y below 0) or at the bottom (y above 0) of the screen.
    static void Pin(RectTransform r, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, y > 0f ? 0f : 1f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(0f, y);
    }

    // ------------------------------------------------------------------ task boards
    // Builds the boards again after a task was added (used by 1j).
    public static int RefreshBoards(BloomTracker tracker, Transform door, Transform levelRoot)
    {
        Prepare();
        doorway = door;
        var boards = Object.FindObjectsByType<BloomTaskBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var b in boards) StyleBoard(b, tracker);
        var easel = levelRoot.Find("Task Board Easel");
        if (easel) Object.DestroyImmediate(easel.gameObject);
        Easel(levelRoot, boards.FirstOrDefault(b => b.name == "TaskBoard"));
        return boards.Length;
    }

    static void StyleBoard(BloomTaskBoard board, BloomTracker tracker)
    {
        const float W = 1040f, x = 62f, w = 916f, row = 104f, top = 62f;
        int count = tracker.tasks.Count;
        float H = top + count * row + 206f;
        bool big = board.name == "EntranceTaskBoard";
        var root = ClearCanvas(board.transform, W, H);
        board.transform.localScale = Vector3.one * (big ? 1.8f / H : 0.00096f);          // EntranceBoard sets the big one again in Play mode

        var paper = Picture(root, "Paper", "panel", 0f, 0f, W, H, 0.85f).transform;
        for (int i = 1; i <= count; i++) Bar(paper, "Line " + i, new Color(0.72f, 0.72f, 0.64f, 0.7f), x, top + i * row - 1.5f, w, 3f);
        var highlight = Picture(paper, "Highlight", "row", x, top + 4f, w, row - 8f);

        board.rows.Clear();
        for (int i = 0; i < count; i++)
        {
            var task = tracker.tasks[i];
            float y = top + i * row;
            var box = Picture(paper, "Box " + task.id, "check_off", x + 34f, y + 21f, 64f, 62f);
            var check = Picture(box.transform, "Check", "check_on", -1f, -1f, 66f, 64f);
            Pivot(check.rectTransform);                                                      // so the tick pops from its middle
            check.gameObject.SetActive(false);

            var label = Words(paper, "Task_" + task.id, task.label, 48f, 48f, body, Ink, TextAlignmentOptions.MidlineLeft, x + 134f, y + 4f, w - 150f, row - 8f);
            label.enableAutoSizing = false;                                                  // the cross-out line measures the text
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var strike = Bar(label.transform, "Strike", Moss, 0f, 0f, 100f, 5f);
            strike.anchorMin = strike.anchorMax = strike.pivot = new Vector2(0f, 0.5f);
            strike.anchoredPosition = Vector2.zero;
            strike.localScale = new Vector3(0f, 1f, 1f);
            board.rows.Add(new BloomTaskBoard.Row { id = task.id, label = label, check = check.gameObject, strike = strike });
        }

        Picture(paper, "Track Edge", "track", x + 14f, H - 158f, 650f, 76f).color = new Color32(0x6B, 0x8C, 0x70, 0xFF);
        var track = Picture(paper, "Track", "track", x + 21f, H - 151f, 636f, 62f);
        var fill = Picture(track.transform, "Fill", "fill", 0f, 0f, 10f, 62f).rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0.5f, 0.5f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;

        board.progressText = Words(paper, "Progress", "0 / " + count, 66f, 40f, display, Ink, TextAlignmentOptions.Center, x + 676f, H - 162f, 226f, 84f);
        board.progressBar = fill;
        board.progressFill = null;
        board.highlight = highlight.rectTransform;
        board.pendingColor = Ink;
        board.doneColor = Moss;
        EditorUtility.SetDirty(board);
    }

    static void Pivot(RectTransform r)
    {
        var size = r.sizeDelta;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition += new Vector2(size.x / 2f, -size.y / 2f);
    }

    // ------------------------------------------------------------------ quiz
    static void StyleQuiz(BloomQuiz quiz, Transform sign)
    {
        const float W = 1440f, H = 800f, w = 408f, h = 190f;
        var root = ClearCanvas(quiz.transform, W, H);
        root.localScale = Vector3.one * 0.00092f;
        root.SetPositionAndRotation(sign.TransformPoint(new Vector3(0f, -0.094f, -0.09f)), sign.rotation);      // covers the sign and its button

        var paper = Picture(root, "Paper", "panel", 0f, 0f, W, H).transform;
        quiz.questionText = Words(paper, "Question", "", 84f, 48f, display, Ink, TextAlignmentOptions.Center, 90f, 56f, W - 180f, 168f);
        quiz.questionText.lineSpacing = -30f;
        Bar(paper, "Line", Gold, 90f, 232f, W - 180f, 5f);

        quiz.answerButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            var img = Picture(paper, "Answer " + (i + 1), "answer_normal", 76f + i * (w + 32f), 268f, w, h, h / 102f);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.SpriteSwap;
            var text = Words(img.transform, "Text", "", 52f, 28f, quizFont, Ink, TextAlignmentOptions.Center, 36f, 22f, w - 72f, h - 48f);
            text.lineSpacing = -18f;
            quiz.answerButtons[i] = button;
        }
        quiz.normalSprite = Pic("answer_normal");
        quiz.hoverSprite = Pic("answer_hover");
        quiz.pressedSprite = Pic("answer_pressed");
        quiz.correctSprite = Pic("answer_correct");
        quiz.wrongSprite = Pic("answer_wrong");

        var row = Bar(paper, "Hint Row", new Color(1f, 1f, 1f, 0.42f), 76f, 504f, W - 152f, 218f);
        quiz.hintRow = row.gameObject;
        quiz.hintTag = Picture(row, "Hint", "hint", 0f, 66f, 224f, 88f).gameObject;
        quiz.feedbackText = Words(row, "Feedback", "", 54f, 32f, body, Ink, TextAlignmentOptions.MidlineLeft, 252f, 12f, 780f, 194f);
        quiz.badge = Picture(row, "Badge", "row", W - 366f, 58f, 190f, 102f).gameObject;
        quiz.progressText = Words(quiz.badge.transform, "Progress", "1 / 3", 64f, 40f, display, Ink, TextAlignmentOptions.Center, 8f, 4f, 174f, 94f);
        quiz.rightTag = Picture(row, "Right", "answer_correct", 0f, 36f, W - 390f, 146f, 1.4f).gameObject;
        Words(quiz.rightTag.transform, "Text", "Correct!", 78f, 48f, display, Moss, TextAlignmentOptions.Center, 40f, 14f, W - 470f, 112f);
        quiz.endLabel = Words(paper, "End", "", 66f, 40f, body, Ink, TextAlignmentOptions.Center, 110f, 256f, W - 220f, 130f);

        int n = quiz.questions.Length;
        var end = Picture(paper, "Result", "button", 170f, 404f, W - 340f, 316f).transform;
        quiz.endBoard = end.gameObject;
        Words(end, "Label", "Right on the first try", 58f, 40f, display, Moss, TextAlignmentOptions.Center, 60f, 44f, W - 460f, 84f);
        float step = Mathf.Min(140f, 770f / n);
        quiz.endTicks = Enumerable.Range(0, n).Select(k => Picture(end, "Tick " + (k + 1), "check_off", 60f + k * step, 158f, step * 0.86f, step * 0.83f)).ToArray();
        var score = Picture(end, "Score", "row", W - 340f - 264f, 146f, 204f, 108f);
        quiz.endScore = Words(score.transform, "Text", "", 74f, 44f, display, Ink, TextAlignmentOptions.Center, 8f, 4f, 188f, 100f);
        quiz.tickOn = Pic("check_on");
        quiz.tickOff = Pic("check_off");
        foreach (var hidden in new[] { quiz.hintTag, quiz.rightTag, quiz.endBoard }) hidden.SetActive(false);

        EditorUtility.SetDirty(quiz);
    }

    // ------------------------------------------------------------------ info card, name tags and floating labels
    static void StyleCard(BloomInfoCard card)
    {
        var root = (RectTransform)card.transform;
        var img = root.GetComponent<Image>();
        img.sprite = Pic("panel");
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2f;
        img.color = Color.white;
        var old = root.Find(BackName);
        if (old) Object.DestroyImmediate(old.gameObject);
        var line = Bar(root, BackName, Gold, 35f, 67f, 350f, 2f);
        line.SetAsFirstSibling();
        CardText(card.titleText, display, 38f, new Vector2(0f, 58f), new Vector2(360f, 48f));
        CardText(card.bodyText, body, 25f, new Vector2(0f, -28f), new Vector2(356f, 108f));
    }

    static void CardText(TMP_Text t, TMP_FontAsset font, float size, Vector2 pos, Vector2 box)
    {
        Font(t, font, Ink);
        t.enableAutoSizing = true;
        t.fontSizeMin = 18f;
        t.fontSizeMax = size;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
    }

    static int StyleLabels(Transform root)
    {
        int count = 0;
        foreach (var label in root.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (label.name != "Label") continue;
            bool isTag = label.GetComponentInParent<NameTag>(true);
            Vector2 size = isTag ? new Vector2(0.16f, 0.06f) : label.rectTransform.rect.size;

            var old = label.transform.Find(BackName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var back = Group(label.transform, BackName);
            back.localPosition = new Vector3(0f, 0f, isTag ? 0.0015f : 0.004f);              // just behind the text
            var pic = back.gameObject.AddComponent<SpriteRenderer>();
            pic.sprite = Pic("plate");
            pic.drawMode = SpriteDrawMode.Sliced;
            pic.sortingOrder = -1;                                                            // always drawn before the text
            float scale = size.y / pic.sprite.bounds.size.y;                                  // keeps the frame in proportion
            back.localScale = Vector3.one * scale;
            pic.size = size / scale;

            Font(label, display, Ink);
            label.margin = new Vector4(size.x * 0.09f, size.y * 0.14f, size.x * 0.09f, size.y * 0.14f);
            var plate = isTag ? label.transform.parent.Find("Plate") : null;
            if (plate) plate.GetComponent<Renderer>().sharedMaterial = sageMat;
            count++;
        }
        return count;
    }

    // ------------------------------------------------------------------ sound, footsteps, ending
    static void SoundAndEnding(Transform parent, BloomLevel level, BloomTracker tracker, PollenCarrier bee, FertilisationSequence flower, LabelSocketChecker labels)
    {
        AudioClip right = Sound("Success"), wrong = Sound("Fail"), done = Sound("TaskComplete");
        level.sfx = Source(parent, "Sound Effects", 0.8f);
        level.clickClip = Sound("Click");
        level.celebrateClip = done;
        level.ambience = Source(parent, "Garden Ambience", level.ambienceVolume);
        level.ambience.clip = Sound("Nature");
        level.ambience.loop = true;

        // Only where nothing was chosen yet
        tracker.taskDoneClip = tracker.taskDoneClip ? tracker.taskDoneClip : done;
        foreach (var quiz in new[] { level.firstQuiz, level.quiz })
        {
            quiz.correctClip = quiz.correctClip ? quiz.correctClip : right;
            quiz.wrongClip = quiz.wrongClip ? quiz.wrongClip : wrong;
        }
        labels.rightClip = labels.rightClip ? labels.rightClip : right;
        labels.wrongClip = labels.wrongClip ? labels.wrongClip : wrong;
        bee.pickUpPollenClip = bee.pickUpPollenClip ? bee.pickUpPollenClip : right;
        bee.deliverClip = bee.deliverClip ? bee.deliverClip : right;

        var steps = Source(parent, "Footsteps", 1f);
        var feet = steps.gameObject.AddComponent<BloomFootsteps>();
        feet.hud = level.hud;
        feet.source = steps;
        feet.steps = AssetDatabase.FindAssets("t:AudioClip", new[] { WingC + "Audio/Footsteps" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

        var glow = Group(parent, "Sunset Glow");
        glow.localPosition = new Vector3(0f, 4.4f, 9f);
        var light = glow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.72f, 0.38f);
        light.range = 12f;
        light.intensity = 0f;
        light.shadows = LightShadows.None;
        light.enabled = false;
        level.sunsetGlow = light;
        level.petals = Petals(parent);
    }

    static ParticleSystem Petals(Transform parent)
    {
        var t = Group(parent, "Falling Petals");
        t.localPosition = new Vector3(0f, 4.2f, 8f);
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 7f;
        main.startSpeed = 0.1f;
        main.gravityModifier = 0.035f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.084f, 0.144f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var emission = ps.emission;
        emission.rateOverTime = 14f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(8f, 0.3f, 14f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.3f;
        var turn = ps.rotationOverLifetime;
        turn.enabled = true;
        turn.separateAxes = true;
        turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
        var petal = WingCMesh("Petal");
        petal.name = "Falling Petal";
        newMeshes.Add(petal);
        var r = t.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = petal;
        r.sharedMaterial = SageLevelMat("M_Nursery_Palette");
        r.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    static AudioSource Source(Transform parent, string name, float volume)
    {
        var s = Group(parent, name).gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = volume;
        return s;
    }

    static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + name + ".mp3");

    // Flower parts, name tags and the bee glow when a hand or ray points at them.
    static void HoverGlow(Transform root, PollenCarrier bee)
    {
        var things = Object.FindObjectsByType<FlowerPart>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(p => p.gameObject)
            .Concat(root.GetComponentsInChildren<NameTag>(true).Select(t => t.gameObject)).Append(bee.gameObject);
        foreach (var go in things)
        {
            if (!go.GetComponent<BloomGlow>()) go.AddComponent<BloomGlow>();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && AssetDatabase.GetAssetPath(m).StartsWith(WingB)) CanGlow(m);
        }
    }

    // Emission on, but almost black: looks the same until something points at it.
    static void CanGlow(Material m)
    {
        if (!m.HasProperty("_EmissionColor") || m.IsKeywordEnabled("_EMISSION")) return;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.001f, 0.001f, 0.001f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
    }

    // ------------------------------------------------------------------ files
    static readonly string[] Pictures = { "panel", "plate", "row", "track", "fill", "button", "hint", "warning", "check_on", "check_off", "answer_normal", "answer_hover", "answer_pressed", "answer_correct", "answer_wrong" };
    static readonly string[] Materials = { "Sage", "Star", "StarGlow", "Ring", "Outline", "OutlineGlow", "OutlineMask", "OutlineMaskSign", "Palette" };

    static string MissingFile()
    {
        foreach (var p in Pictures) if (!Pic(p)) return Sage + p + ".png";
        foreach (var f in new[] { "Display", "Quiz", "Text" }) if (!SageFont(f)) return Sage + "Fonts/Sage " + f + " SDF.asset";
        foreach (var m in Materials) if (!SageLevelMat("M_Nursery_" + m)) return WingC + "Materials/Level3/M_Nursery_" + m + ".mat";
        foreach (var m in new[] { "S Star", "S Star Glow", "S Ring", "Petal" }) if (!FindWingCMesh(m)) return WingC + "Models/NurseryLevel3Meshes.asset (" + m + ")";
        if (!File.Exists(Sage + "SageAtlas.txt")) return Sage + "SageAtlas.txt";
        if (!Resources.Load<GameObject>("Nursery/GuideChevron") || !Resources.Load<Shader>("Nursery/GuideChevronSurface")) return WingC + "Resources/Nursery/GuideChevron";
        return null;
    }

    static void Prepare()
    {
        newMeshes.Clear();
        display = SageFont("Display");
        quizFont = SageFont("Quiz");
        body = SageFont("Text");
        foreach (var dir in new[] { WingB + "Models", MatDir, VoiceDir }) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        sageMat = Plain("M_Int_HudSage", new Color32(0x6E, 0x8F, 0x73, 0xFF));
        ochreMat = Plain("M_Int_HudOchre", new Color32(0xC9, 0x82, 0x2E, 0xFF));
        woodMat = Plain("M_Int_HudWood", new Color32(0x8A, 0x5A, 0x3A, 0xFF));
    }

    static Material Plain(string name, Color color)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            m.SetColor("_BaseColor", color);
            m.SetColor("_SpecColor", Color.black);
            AssetDatabase.CreateAsset(m, path);
        }
        CanGlow(m);
        return m;
    }

    static Sprite Pic(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Sage + name + ".png");
    static TMP_FontAsset SageFont(string kind) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Sage + "Fonts/Sage " + kind + " SDF.asset");
    static Material SageLevelMat(string name) => AssetDatabase.LoadAssetAtPath<Material>(WingC + "Materials/Level3/" + name + ".mat");

    // ------------------------------------------------------------------ canvas helpers (places are measured from the top left corner)
    static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static RectTransform ClearCanvas(Transform canvas, float w, float h)
    {
        for (int i = canvas.childCount - 1; i >= 0; i--) Object.DestroyImmediate(canvas.GetChild(i).gameObject);
        if (canvas.TryGetComponent<Image>(out var old)) Object.DestroyImmediate(old);
        var r = (RectTransform)canvas;
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static RectTransform Place(RectTransform r, float left, float top, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(left, -top);
        return r;
    }

    static RectTransform Bar(Transform parent, string name, Color color, float left, float top, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return Place(img.rectTransform, left, top, w, h);
    }

    static Image Picture(Transform parent, string name, string pic, float left, float top, float w, float h, float cornerScale = 1f)
    {
        var img = Bar(parent, name, Color.white, left, top, w, h).GetComponent<Image>();
        img.sprite = Pic(pic);
        img.type = img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = 1f / cornerScale;
        return img;
    }

    static TextMeshProUGUI Words(Transform parent, string name, string text, float size, float min, TMP_FontAsset font, Color color, TextAlignmentOptions align, float left, float top, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        Place(t.rectTransform, left, top, w, h);
        t.text = text;
        Font(t, font, color);
        t.alignment = align;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = min;
        t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    static void Font(TMP_Text t, TMP_FontAsset font, Color color)
    {
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.fontStyle = FontStyles.Normal;
        t.color = color;
        EditorUtility.SetDirty(t);
    }

    static void Say(string msg) => EditorUtility.DisplayDialog("Bloom Lab", msg, "OK");
}
