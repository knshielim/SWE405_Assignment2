using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Builds the Wing B level for you. Menu: Bloom Lab > ...
// Only touches the open scene (Wing B or Hub) and creates assets inside WingB_Pollination.
// SAVE + COMMIT BEFORE RUNNING. If you don't like the result: close the scene without saving.
public static class WingBSetupTool
{
    const string Folder = "Assets/_Greenhouse/WingB_Pollination";
    const string MatFolder = Folder + "/Materials/Interactive";
    const string RigPath = "Assets/Samples/XR Interaction Toolkit/3.4.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string RootName = "WingB_Interactions";

    static readonly (string kind, string job)[] Parts =
    {
        ("Petal",    "Bright coloured petals attract pollinators like bees and butterflies."),
        ("Anther",   "The top of the stamen. It makes pollen."),
        ("Filament", "The thin stalk of the stamen. It holds the anther up where insects brush past it."),
        ("Stigma",   "The sticky top of the pistil. It catches pollen brought by insects."),
        ("Style",    "The tube between the stigma and the ovary. A pollen tube grows down through it."),
        ("Ovary",    "Holds the ovules. After fertilisation the ovules become seeds and the ovary becomes the fruit."),
    };

    // ------------------------------------------------------------------ WING B
    [MenuItem("Bloom Lab/1. Set Up Wing B Level (open WingB_Pollination scene first)")]
    static void SetUpWingB()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WingB_Pollination") { Fail("Open the WingB_Pollination scene first."); return; }
        if (GameObject.Find(RootName)) { Fail("Wing B is already set up (" + RootName + " exists). Close the scene without saving to start over."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This changes the open Wing B scene a lot.\n\nDid you commit in GitHub Desktop first?\n(If you don't like the result, close the scene WITHOUT saving.)", "Yes, set it up", "Cancel")) return;

        var wingRoot = GameObject.Find("WingB_Root");
        if (!wingRoot) { Fail("Can't find WingB_Root in the scene."); return; }
        if (PrefabUtility.IsPartOfPrefabInstance(wingRoot))
            PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(wingRoot), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        var flowerRoot = Find(wingRoot.transform, "Flower_Root");
        var bee = Find(wingRoot.transform, "Bee");
        if (!flowerRoot || !bee) { Fail("Can't find Flower_Root or Bee under WingB_Root."); return; }

        EnsureFolder(MatFolder);
        var log = new List<string>();
        var root = new GameObject(RootName).transform;
        root.SetParent(wingRoot.transform, true);

        // ---------- the giant flower's parts
        var crown = Find(flowerRoot, "Crown");
        var grabs = new Dictionary<string, List<Transform>>();
        foreach (var p in Parts) grabs[p.kind] = new List<Transform>();

        var petalsSrc = flowerRoot.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Flower Petal").ToList();
        var anthersSrc = crown ? crown.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Flower_Ovary")).ToList() : new List<Transform>();
        var filamentsSrc = crown ? crown.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Cylinder").ToList() : new List<Transform>();
        var ovarySrc = flowerRoot.Cast<Transform>().FirstOrDefault(t => t.name == "Flower_Ovary");

        foreach (var t in petalsSrc) grabs["Petal"].Add(Wrap(t, "Part_Petal"));
        foreach (var t in anthersSrc) grabs["Anther"].Add(Wrap(t, "Part_Anther"));
        foreach (var t in filamentsSrc) grabs["Filament"].Add(Wrap(t, "Part_Filament"));
        if (ovarySrc) grabs["Ovary"].Add(Wrap(ovarySrc, "Part_Ovary"));
        log.Add($"Wrapped {petalsSrc.Count} petals, {anthersSrc.Count} anthers, {filamentsSrc.Count} filaments, ovary: {(ovarySrc ? "yes" : "NOT FOUND")}");

        // ---------- the missing pistil: style + stigma (built from the anther + ovary positions)
        Bounds antherB = Union(grabs["Anther"]);
        Bounds ovaryB = grabs["Ovary"].Count > 0 ? Union(grabs["Ovary"]) : new Bounds(antherB.center - Vector3.up * 0.3f, Vector3.one * 0.15f);
        Bounds filB = grabs["Filament"].Count > 0 ? BoundsOf(grabs["Filament"][0]) : new Bounds(Vector3.zero, Vector3.one * 0.03f);
        Vector3 axis = new Vector3(antherB.center.x, 0, antherB.center.z);
        float filW = Mathf.Max(0.02f, Mathf.Min(filB.size.x, filB.size.z));
        float styleBottom = ovaryB.max.y;
        float styleTop = antherB.max.y + 0.04f;
        float styleLen = Mathf.Max(0.15f, styleTop - styleBottom);
        if (styleTop - styleBottom < 0.15f) styleBottom = styleTop - styleLen;

        var style = Primitive(PrimitiveType.Cylinder, "Flower_Style", flowerRoot, Mat("M_Int_Style", new Color(0.61f, 0.8f, 0.4f)));
        style.position = axis + Vector3.up * (styleBottom + styleLen / 2f);
        style.localScale = Div(new Vector3(filW * 1.6f, styleLen / 2f, filW * 1.6f), flowerRoot.lossyScale);
        grabs["Style"].Add(Wrap(style, "Part_Style"));

        float stigD = Mathf.Max(0.06f, antherB.size.magnitude * 0.12f);
        var stigma = Primitive(PrimitiveType.Sphere, "Flower_Stigma", flowerRoot, Mat("M_Int_Stigma", new Color(0.8f, 0.86f, 0.22f)));
        stigma.position = axis + Vector3.up * (styleTop + stigD * 0.25f);
        stigma.localScale = Div(new Vector3(stigD, stigD * 0.55f, stigD), flowerRoot.lossyScale);
        grabs["Stigma"].Add(Wrap(stigma, "Part_Stigma"));

        // ---------- make every part grabbable + inspectable
        var voice = root.gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        foreach (var p in Parts)
            foreach (var w in grabs[p.kind])
            {
                MakeGrabbable(w.gameObject);
                var fp = w.gameObject.AddComponent<FlowerPart>();
                fp.partName = p.kind; fp.job = p.job; fp.voice = voice; fp.partsNeeded = Parts.Length;
            }

        // ---------- ovules (inside the ovary) + seeds (shown after fertilisation)
        var ovules = new List<Renderer>();
        GameObject seeds = null;
        if (grabs["Ovary"].Count > 0)
        {
            var ov = grabs["Ovary"][0];
            float s = Mathf.Max(0.02f, Mathf.Min(ovaryB.size.x, ovaryB.size.z) * 0.18f);
            for (int i = 0; i < 4; i++)
            {
                var o = Primitive(PrimitiveType.Sphere, "Flower_Ovule_" + (i + 1), ov, Mat("M_Int_Ovule", new Color(1f, 0.96f, 0.62f)));
                float a = i * Mathf.PI / 2f;
                o.position = ovaryB.center + new Vector3(Mathf.Cos(a), 0.3f * (i % 2), Mathf.Sin(a)) * s * 0.9f;
                o.localScale = Div(Vector3.one * s, ov.lossyScale);
                ovules.Add(o.GetComponent<Renderer>());
            }
            seeds = new GameObject("Fruit_Seeds");
            seeds.transform.SetParent(ov, false);
            seeds.transform.position = ovaryB.center;
            for (int i = 0; i < 8; i++)
            {
                var sd = Primitive(PrimitiveType.Sphere, "Seed_" + (i + 1), seeds.transform, Mat("M_Int_Seed", new Color(0.36f, 0.25f, 0.2f)));
                float a = i * Mathf.PI / 4f;
                sd.position = ovaryB.center + new Vector3(Mathf.Cos(a), (i % 2 == 0 ? 0.25f : -0.25f), Mathf.Sin(a)) * ovaryB.extents.x * 1.15f;
                sd.localScale = Div(new Vector3(s, s * 0.6f, s * 1.3f), seeds.transform.lossyScale);
            }
            seeds.SetActive(false);
        }

        // ---------- pollen tube (grows down the style)
        var tube = new GameObject("PollenTube").transform;
        tube.SetParent(flowerRoot, false);
        tube.position = axis + Vector3.up * styleTop;
        var tubeMesh = Primitive(PrimitiveType.Cylinder, "PollenTube_Mesh", tube, UnlitMat("M_Int_PollenTube", new Color(1f, 0.6f, 0.1f)));
        tubeMesh.localPosition = Div(Vector3.down * styleLen / 2f, tube.lossyScale);
        tubeMesh.localScale = Div(new Vector3(filW * 0.7f, styleLen / 2f, filW * 0.7f), tube.lossyScale);
        tube.gameObject.SetActive(false);

        // ---------- fertilisation sequence
        var fs = flowerRoot.gameObject.AddComponent<FertilisationSequence>();
        fs.pollenTube = tube;
        fs.ovules = ovules.ToArray();
        fs.petals = grabs["Petal"].ToArray();
        fs.ovary = grabs["Ovary"].FirstOrDefault();
        fs.seeds = seeds;
        fs.voice = voice;
        fs.sfx = voice;
        fs.disableDuring = grabs.Values.SelectMany(l => l).Select(w => (Behaviour)w.GetComponent<XRGrabInteractable>()).ToArray();

        // ---------- pollen spots on the giant flower
        foreach (var a in grabs["Anther"]) Spot(a, "Spot_OwnAnther", PollenSpot.Kind.OwnAnther, BoundsOf(a).extents.magnitude * 0.9f, null);
        Spot(grabs["Stigma"][0], "Spot_Stigma", PollenSpot.Kind.Stigma, stigD * 0.9f, fs);

        // ---------- the bee
        var beeW = Wrap(bee, "Grab_Bee");
        MakeGrabbable(beeW.gameObject);
        var carrier = beeW.gameObject.AddComponent<PollenCarrier>();
        carrier.glowRenderers = beeW.GetComponentsInChildren<Renderer>();
        carrier.pollenParticles = PollenParticles(beeW, BoundsOf(beeW).extents.magnitude);
        carrier.sfx = voice; carrier.voice = voice;

        // ---------- donor flower (a second flower, so it's CROSS-pollination)
        Vector3 beeC = BoundsOf(beeW).center;
        var donor = DonorFlower(root, new Vector3(beeC.x - 0.8f, 0f, beeC.z));
        log.Add("Donor flower placed at " + donor.position.ToString("F1") + " (next to the bee). Move it if it overlaps something.");

        // ---------- managers: tracker, info card, task board
        Vector3 fc = new Vector3(axis.x, 0f, axis.z);
        var tracker = root.gameObject.AddComponent<BloomTracker>();
        tracker.sfx = voice;

        var card = WorldCanvas("InfoCard", root, new Vector2(420, 200), fc + new Vector3(0, 1.8f, -1f), new Color(1f, 0.97f, 0.88f, 0.95f));
        var cardTitle = Text(card, "Title", "Part", 40, FontStyles.Bold, new Color(0.76f, 0.09f, 0.36f), new Vector2(0, 55), new Vector2(400, 60));
        var cardBody = Text(card, "Body", "", 24, FontStyles.Normal, new Color(0.2f, 0.2f, 0.2f), new Vector2(0, -25), new Vector2(390, 110));
        var info = card.gameObject.AddComponent<BloomInfoCard>();
        info.titleText = cardTitle; info.bodyText = cardBody;

        var boardC = WorldCanvas("TaskBoard", root, new Vector2(600, 430), fc + new Vector3(-1.9f, 1.55f, -1.4f), new Color(1f, 0.97f, 0.88f, 0.95f));
        Text(boardC, "Header", "Bloom Lab Tasks", 44, FontStyles.Bold, new Color(0.76f, 0.09f, 0.36f), new Vector2(0, 170), new Vector2(560, 60));
        var board = boardC.gameObject.AddComponent<BloomTaskBoard>();
        for (int i = 0; i < tracker.tasks.Count; i++)
        {
            float y = 95 - i * 62;
            var tick = Img(boardC, "Tick_" + tracker.tasks[i].id, new Color(0.23f, 0.43f, 0.07f), new Vector2(-250, y), new Vector2(30, 30));
            var lbl = Text(boardC, "Task_" + tracker.tasks[i].id, tracker.tasks[i].label, 30, FontStyles.Normal, Color.black, new Vector2(30, y), new Vector2(500, 50));
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            board.rows.Add(new BloomTaskBoard.Row { id = tracker.tasks[i].id, label = lbl, tick = tick });
        }
        board.progressText = Text(boardC, "Progress", "0 / " + tracker.tasks.Count, 30, FontStyles.Bold, new Color(0.23f, 0.43f, 0.07f), new Vector2(0, -180), new Vector2(560, 50));

        // ---------- labelling game: tray of name tags + 6 sockets
        var checker = new GameObject("LabelGame").AddComponent<LabelSocketChecker>();
        checker.transform.SetParent(root, false);
        checker.sfx = voice;
        checker.confetti = Confetti(checker.transform, antherB.center + Vector3.up * 0.3f);
        var slots = new List<LabelSocketChecker.Slot>();
        Vector3[] fixedDir = { new Vector3(-0.45f, 0.1f, -0.3f), new Vector3(0.45f, 0f, -0.3f), new Vector3(0f, -0.1f, -0.5f) };
        int fixedI = 0;
        foreach (var p in Parts)
        {
            if (grabs[p.kind].Count == 0) continue;
            var rep = grabs[p.kind].OrderBy(w => w.position.z).First();     // the one nearest the entrance
            Vector3 c = BoundsOf(rep).center;
            Vector3 outward = new Vector3(c.x - axis.x, 0, c.z - axis.z);
            Vector3 pos = outward.magnitude > 0.08f ? c + outward.normalized * 0.4f + Vector3.down * 0.05f : c + fixedDir[fixedI++ % 3];
            slots.Add(Socket(checker.transform, p.kind, pos, c));
        }
        checker.slots = slots.ToArray();

        Vector3 trayPos = fc + new Vector3(1.9f, 0f, -1.3f);
        var tray = Primitive(PrimitiveType.Cube, "NameTag_Tray", root, Mat("M_Int_Wood", new Color(0.55f, 0.43f, 0.39f)));
        tray.position = trayPos + Vector3.up * 0.9f; tray.localScale = Div(new Vector3(1.05f, 0.04f, 0.3f), root.lossyScale);
        AddBoxCollider(tray.gameObject);
        var post = Primitive(PrimitiveType.Cylinder, "NameTag_TrayPost", root, Mat("M_Int_Wood", Color.white));
        post.position = trayPos + Vector3.up * 0.44f; post.localScale = Div(new Vector3(0.08f, 0.44f, 0.08f), root.lossyScale);
        Label3D(root, "Drag each name tag to the right part of the flower", trayPos + new Vector3(0, 1.25f, 0.05f), 0.6f, Color.white);
        for (int i = 0; i < Parts.Length; i++)
            NameTagObj(root, Parts[i].kind, trayPos + new Vector3(-0.45f + i * 0.18f, 0.96f, 0f));

        // ---------- reset button (for the next tester)
        var reset = Primitive(PrimitiveType.Cube, "ResetFlower_Button", root, Mat("M_Int_Reset", new Color(0.85f, 0.33f, 0.31f)));
        reset.position = trayPos + new Vector3(0.75f, 0.92f, 0f); reset.localScale = Div(new Vector3(0.14f, 0.08f, 0.14f), root.lossyScale);
        AddBoxCollider(reset.gameObject);
        var resetI = reset.gameObject.AddComponent<XRSimpleInteractable>();
        UnityEventTools.AddVoidPersistentListener(resetI.selectEntered, fs.ResetFlower);
        Label3D(root, "Reset flower", reset.position + new Vector3(0, 0.1f, 0), 0.35f, Color.white);

        // ---------- quiz (appears when all tasks are done)
        var quizC = WorldCanvas("WingB_Quiz", root, new Vector2(900, 640), fc + new Vector3(0f, 1.6f, -2.4f), new Color(1f, 0.97f, 0.88f, 0.97f));
        quizC.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        var quiz = quizC.gameObject.AddComponent<BloomQuiz>();
        Text(quizC, "Header", "Bloom Lab Assessment", 40, FontStyles.Bold, new Color(0.76f, 0.09f, 0.36f), new Vector2(0, 280), new Vector2(860, 60));
        quiz.questionText = Text(quizC, "Question", "", 32, FontStyles.Normal, Color.black, new Vector2(0, 190), new Vector2(840, 110));
        quiz.answerButtons = new Button[3];
        for (int i = 0; i < 3; i++) quiz.answerButtons[i] = QuizButton(quizC, i, new Vector2(0, 95 - i * 64));
        quiz.feedbackText = Text(quizC, "Feedback", "", 25, FontStyles.Normal, Color.black, new Vector2(0, -150), new Vector2(840, 150));
        quiz.progressText = Text(quizC, "Progress", "", 22, FontStyles.Normal, new Color(0.3f, 0.3f, 0.3f), new Vector2(0, -285), new Vector2(840, 40));
        quiz.sfx = voice;
        quizC.gameObject.SetActive(false);
        tracker.quizBoard = quizC.gameObject;
        AddTestPlayer(fc, log);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root.gameObject;
        EditorUtility.DisplayDialog("Bloom Lab: done", string.Join("\n", log) + "\n\nNow: press Play and test (XR Device Simulator in the Editor), then File > Save.", "OK");
    }

    // ------------------------------------------------------------------ test player (also on its own menu)
    [MenuItem("Bloom Lab/1b. Add VR Player to Wing B (fixes 'can't move')")]
    static void AddTestPlayerMenu()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WingB_Pollination") { Fail("Open the WingB_Pollination scene first."); return; }
        var flower = GameObject.Find("Flower_Root");
        if (!flower) { Fail("Can't find Flower_Root in the scene."); return; }
        var c = BoundsOf(flower.transform).center;
        var log = new List<string>();
        AddTestPlayer(new Vector3(c.x, 0f, c.z), log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("Bloom Lab: done", (log.Count > 0 ? string.Join("\n", log) : "Everything was already there.") + "\n\nNow: File > Save, then press Play and click in the Game view.", "OK");
    }

    // VR player in front of the flower, UI event system for the quiz, teleport floor. Skips anything already there.
    static void AddTestPlayer(Vector3 fc, List<string> log)
    {
        if (!Object.FindFirstObjectByType<EventSystem>()) { EnsureEventSystem(); log.Add("EventSystem (XR UI Input Module) added."); }
        else
        {
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (!es.GetComponent<XRUIInputModule>())
            {
                foreach (var m in es.GetComponents<BaseInputModule>()) Object.DestroyImmediate(m);
                es.gameObject.AddComponent<XRUIInputModule>();
                log.Add("EventSystem switched to XR UI Input Module.");
            }
        }

        if (!Object.FindFirstObjectByType<XROrigin>())
        {
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (rigAsset)
            {
                var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset);
                rig.transform.SetPositionAndRotation(fc + new Vector3(0, 0, -5.2f), Quaternion.identity);
                log.Add("XR Origin (XR Rig) added in front of the giant flower.");
            }
            else log.Add("!! XR Origin prefab not found at " + RigPath);
        }
        var origin = Object.FindFirstObjectByType<XROrigin>();
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (origin && !cam.transform.IsChildOf(origin.transform) && cam.CompareTag("MainCamera"))
            { cam.gameObject.SetActive(false); log.Add("Old Main Camera switched off: " + cam.name); }

        if (!GameObject.Find("WingB_TeleportFloor"))
        {
            var floor = new GameObject("WingB_TeleportFloor");
            floor.transform.position = fc + Vector3.up * 0.005f;
            var fcol = floor.AddComponent<BoxCollider>(); fcol.size = new Vector3(7.6f, 0.01f, 11.6f);
            floor.AddComponent<TeleportationArea>();
            log.Add("Teleport floor added.");
        }
    }

    // ------------------------------------------------------------------ HUB
    [MenuItem("Bloom Lab/2. Set Up Hub (open Hub scene first)")]
    static void SetUpHub()
    {
        if (EditorApplication.isPlaying) { Fail("Stop Play mode first."); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Hub") { Fail("Open your Hub scene (WingB_Pollination/Scenes/Hub) first."); return; }
        var old = GameObject.Find("Hub_LevelSystem");
        if (old)
        {
            if (!EditorUtility.DisplayDialog("Bloom Lab", "Replace the old Hub_LevelSystem (locked wings) with the new one (open wings, finish before leaving)?", "Replace", "Cancel")) return;
            Object.DestroyImmediate(old);
        }
        EnsureFolder(MatFolder);

        var root = new GameObject("Hub_LevelSystem").transform;
        root.gameObject.AddComponent<GreenhouseProgress>();
        // Your hub layout: Wing A north (+Z), Wing B east (+X), Wing C south (-Z), entrance west (-X).
        // doorway position, direction from the wing towards the hub. The wing area follows each gate.
        Gate(root, "A", new Vector3(0f, 1.4f, 4f),  Vector3.back);
        Gate(root, "B", new Vector3(4f, 1.4f, 0f),  Vector3.left);
        Gate(root, "C", new Vector3(0f, 1.4f, -4f), Vector3.forward);

        // congratulations popup
        var popupGo = new GameObject("CompletionPopup"); popupGo.transform.SetParent(root, false);
        var popup = popupGo.AddComponent<CompletionPopup>();
        var panel = WorldCanvas("Popup_Panel", popupGo.transform, new Vector2(900, 520), new Vector3(0, 1.5f, 0), new Color(1f, 0.97f, 0.88f, 0.97f));
        panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        popup.panel = panel.gameObject;
        popup.titleText = Text(panel, "Title", "Congratulations on completing Chlorova!", 54, FontStyles.Bold, new Color(0.23f, 0.43f, 0.07f), new Vector2(0, 150), new Vector2(860, 160));
        popup.detailText = Text(panel, "Details", "", 30, FontStyles.Normal, new Color(0.2f, 0.2f, 0.2f), new Vector2(0, -40), new Vector2(820, 200));
        var close = QuizButton(panel, 0, new Vector2(0, -200));
        close.name = "Close"; close.GetComponentInChildren<TMP_Text>().text = "Close";
        UnityEventTools.AddVoidPersistentListener(close.onClick, popup.Hide);
        popup.confetti = Confetti(popupGo.transform, new Vector3(0, 2f, 0));
        popup.sfx = popupGo.AddComponent<AudioSource>(); popup.sfx.playOnAwake = false;
        EnsureEventSystem();

        // test player + hub teleport floor
        var log = "";
        if (!Object.FindFirstObjectByType<XROrigin>())
        {
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (rigAsset)
            {
                var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset);
                rig.transform.position = new Vector3(0, 0, -3f);
                log = "\nAdded the XR Origin (XR Rig) at (0, 0, -3).";
            }
        }
        if (!GameObject.Find("Hub_TeleportFloor"))
        {
            var floor = new GameObject("Hub_TeleportFloor");
            floor.transform.position = new Vector3(0, 0.005f, 0);
            floor.AddComponent<BoxCollider>().size = new Vector3(7.8f, 0.01f, 7.8f);
            floor.AddComponent<TeleportationArea>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root.gameObject;
        EditorUtility.DisplayDialog("Bloom Lab: hub done",
            "All wings are open. Walking into a wing closes its doorway until that wing is completed. " +
            "When all 3 are complete, the Chlorova congratulations popup appears." + log +
            "\n\nSelect a Gate_Wing object to see its wing area (orange box) and its doorway; move them if they don't line up.\n\n" +
            "Test (Play mode), right-click GreenhouseProgress:\n- Test: Enter Wing B (the gate closes)\n- Test: Complete the wing I'm in (it opens)\nDo all 3 to see the popup.\n\nThen File > Save.", "OK");
    }

    // ------------------------------------------------------------------ EXPORT
    [MenuItem("Bloom Lab/3. Export Wing B as a prefab for merging")]
    static void Export()
    {
        var wingRoot = GameObject.Find("WingB_Root");
        if (!wingRoot || !GameObject.Find(RootName)) { Fail("Open the set-up Wing B scene first."); return; }
        string path = Folder + "/Prefabs/WingB_Root_Interactive.prefab";
        PrefabUtility.SaveAsPrefabAsset(wingRoot, path);
        EditorUtility.DisplayDialog("Bloom Lab", "Saved " + path + "\nGive this to whoever merges the main scene.\n(The test XR rig and teleport floor are not included.)", "OK");
    }

    // ================================================================== helpers
    static void Gate(Transform root, string wingId, Vector3 doorPos, Vector3 towardHub)
    {
        var g = new GameObject("Gate_Wing" + wingId).transform;
        g.SetParent(root, false);
        g.position = doorPos;
        g.rotation = Quaternion.LookRotation(towardHub);      // local +Z points out of the wing, so the sign faces the player inside
        var barrier = new GameObject("Barrier").transform; barrier.SetParent(g, false);
        var glass = Primitive(PrimitiveType.Cube, "Glass", barrier, TransparentMat("M_Int_GateGlass", new Color(0.95f, 0.6f, 0.1f, 0.3f)));
        glass.localScale = new Vector3(4f, 4f, 0.05f);          // wide and tall so the doorway is fully covered
        glass.localPosition = new Vector3(0f, 0.6f, 0f);
        var col = AddBoxCollider(glass.gameObject);
        var sign = Label3D(barrier, "", Vector3.zero, 1.8f, Color.white);
        sign.transform.localPosition = new Vector3(0, 0.3f, -0.06f);   // on the wing side
        sign.transform.localRotation = Quaternion.identity;
        var gate = g.gameObject.AddComponent<WingGate>();
        gate.wingId = wingId;
        gate.barrier = barrier.gameObject; gate.blocker = col; gate.signText = sign;
        gate.sfx = g.gameObject.AddComponent<AudioSource>(); gate.sfx.playOnAwake = false;
    }

    static Transform Wrap(Transform part, string name)
    {
        var b = BoundsOf(part);
        var w = new GameObject(name).transform;
        w.SetParent(part.parent, false);
        w.position = b.center;
        w.rotation = Quaternion.identity;
        part.SetParent(w, true);
        foreach (var c in part.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var box = w.gameObject.AddComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = Vector3.Max(Div(b.size, w.lossyScale), Vector3.one * 0.04f);
        return w;
    }

    static void MakeGrabbable(GameObject go)
    {
        var rb = go.GetComponent<Rigidbody>();
        if (!rb) rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var g = go.GetComponent<XRGrabInteractable>();
        if (!g) g = go.AddComponent<XRGrabInteractable>();
        g.throwOnDetach = false;
        g.movementType = XRBaseInteractable.MovementType.Instantaneous;
        g.useDynamicAttach = true;
        if (!go.GetComponent<ReturnHome>()) go.AddComponent<ReturnHome>();
    }

    static void Spot(Transform parent, string name, PollenSpot.Kind kind, float radius, FertilisationSequence fs)
    {
        var s = new GameObject(name);
        s.transform.SetParent(parent, false);
        var sc = s.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = Mathf.Max(0.04f, radius) / Mathf.Max(0.0001f, s.transform.lossyScale.x);
        var spot = s.AddComponent<PollenSpot>(); spot.kind = kind; spot.flower = fs;
    }

    static Transform DonorFlower(Transform root, Vector3 groundPos)
    {
        var d = new GameObject("DonorFlower").transform; d.SetParent(root, false); d.position = groundPos;
        var stem = Primitive(PrimitiveType.Cylinder, "Donor_Stem", d, Mat("M_Int_Stem", new Color(0.11f, 0.5f, 0.23f)));
        stem.localPosition = new Vector3(0, 0.5f, 0); stem.localScale = new Vector3(0.04f, 0.5f, 0.04f);
        var head = Primitive(PrimitiveType.Cylinder, "Donor_Petals", d, Mat("M_Int_DonorPetal", new Color(0.94f, 0.38f, 0.57f)));
        head.localPosition = new Vector3(0, 1.0f, 0); head.localScale = new Vector3(0.32f, 0.02f, 0.32f);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f;
            var an = Primitive(PrimitiveType.Sphere, "Donor_Anther_" + (i + 1), d, Mat("M_Int_Pollen", new Color(1f, 0.76f, 0.03f)));
            an.localPosition = new Vector3(Mathf.Cos(a) * 0.05f, 1.06f, Mathf.Sin(a) * 0.05f); an.localScale = Vector3.one * 0.035f;
        }
        var spot = new GameObject("Spot_DonorAnther"); spot.transform.SetParent(d, false); spot.transform.localPosition = new Vector3(0, 1.05f, 0);
        var sc = spot.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.12f;
        spot.AddComponent<PollenSpot>().kind = PollenSpot.Kind.DonorAnther;
        Label3D(d, "Another flower:\ncollect pollen here with the bee", d.position + new Vector3(0, 1.35f, 0), 0.4f, Color.white);
        return d;
    }

    static ParticleSystem PollenParticles(Transform parent, float size)
    {
        var go = new GameObject("PollenParticles"); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.playOnAwake = false; m.loop = true; m.startLifetime = 1.2f; m.startSpeed = 0.05f; m.startSize = 0.025f;
        m.startColor = new Color(1f, 0.8f, 0.1f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 0.02f;
        var e = ps.emission; e.rateOverTime = 25;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.03f, size * 0.5f);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat();
        return ps;
    }

    static ParticleSystem Confetti(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Confetti"); go.transform.SetParent(parent, false); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.playOnAwake = false; m.loop = false; m.duration = 1f; m.startLifetime = 2f; m.startSpeed = 2f; m.startSize = 0.04f; m.gravityModifier = 0.4f;
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.94f, 0.38f, 0.57f), new Color(1f, 0.76f, 0.03f));
        var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)80) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35; sh.rotation = new Vector3(-90, 0, 0);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat();
        return ps;
    }

    static LabelSocketChecker.Slot Socket(Transform parent, string kind, Vector3 pos, Vector3 partCenter)
    {
        var s = new GameObject("Socket_" + kind); s.transform.SetParent(parent, false); s.transform.position = pos;
        var sc = s.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.09f;
        var sock = s.AddComponent<XRSocketInteractor>();
        var filter = s.AddComponent<NameTagOnlyFilter>();
        sock.startingHoverFilters.Add(filter);
        sock.startingSelectFilters.Add(filter);
        var disc = Primitive(PrimitiveType.Cylinder, "Indicator", s.transform, Mat("M_Int_Indicator", Color.gray));
        disc.localPosition = new Vector3(0, -0.05f, 0); disc.localScale = new Vector3(0.12f, 0.005f, 0.12f);
        var line = s.AddComponent<LineRenderer>();
        line.positionCount = 2; line.useWorldSpace = true; line.SetPosition(0, pos); line.SetPosition(1, partCenter);
        line.startWidth = line.endWidth = 0.004f; line.sharedMaterial = UnlitMat("M_Int_Line", Color.white);
        line.shadowCastingMode = ShadowCastingMode.Off;
        return new LabelSocketChecker.Slot { socket = sock, expectedId = kind, indicator = disc.GetComponent<Renderer>() };
    }

    static void NameTagObj(Transform parent, string kind, Vector3 pos)
    {
        var w = new GameObject("NameTag_" + kind).transform; w.SetParent(parent, false); w.position = pos;
        var plate = Primitive(PrimitiveType.Cube, "Plate", w, Mat("M_Int_TagPlate", new Color(1f, 0.97f, 0.88f)));
        plate.localScale = new Vector3(0.16f, 0.06f, 0.012f);
        var t = Label3D(w, kind, Vector3.zero, 0.15f, new Color(0.2f, 0.2f, 0.2f));
        t.transform.localPosition = new Vector3(0, 0, -0.008f); t.transform.localRotation = Quaternion.identity;
        var box = w.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(0.16f, 0.06f, 0.03f);
        MakeGrabbable(w.gameObject);
        w.gameObject.AddComponent<NameTag>().tagId = kind;
    }

    static TextMeshPro Label3D(Transform parent, string text, Vector3 worldPos, float width, Color color)
    {
        var go = new GameObject("Label"); go.transform.SetParent(parent, false); go.transform.position = worldPos;
        var t = go.AddComponent<TextMeshPro>();
        t.text = text; t.color = color; t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = true;
        t.fontSizeMin = 0.1f; t.fontSizeMax = 3f;
        t.rectTransform.sizeDelta = new Vector2(width, width * 0.35f);
        return t;
    }

    static Canvas WorldCanvas(string name, Transform parent, Vector2 size, Vector3 pos, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
        go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10;
        var rt = (RectTransform)go.transform; rt.sizeDelta = size; rt.position = pos; rt.rotation = Quaternion.identity;
        rt.localScale = Div(Vector3.one * 0.001f, parent.lossyScale);
        var img = go.AddComponent<Image>(); img.color = bg;
        return c;
    }

    static TextMeshProUGUI Text(Canvas c, string name, string text, float size, FontStyles style, Color color, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(c.transform, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal;
        var rt = t.rectTransform; rt.anchoredPosition = pos; rt.sizeDelta = box;
        return t;
    }

    static Image Img(Canvas c, string name, Color color, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(c.transform, false);
        var i = go.AddComponent<Image>(); i.color = color;
        i.rectTransform.anchoredPosition = pos; i.rectTransform.sizeDelta = size;
        return i;
    }

    static Button QuizButton(Canvas c, int i, Vector2 pos)
    {
        var go = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        go.name = "Answer_" + (i + 1);
        go.transform.SetParent(c.transform, false);
        var rt = (RectTransform)go.transform; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(760, 54);
        go.GetComponent<Image>().color = new Color(0.94f, 0.38f, 0.57f);
        var t = go.GetComponentInChildren<TMP_Text>(); t.fontSize = 28; t.color = Color.white;
        return go.GetComponent<Button>();
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>()) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();
    }

    static Transform Primitive(PrimitiveType type, string name, Transform parent, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static BoxCollider AddBoxCollider(GameObject go)
    {
        var b = go.GetComponent<BoxCollider>();
        return b ? b : go.AddComponent<BoxCollider>();
    }

    static Bounds BoundsOf(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.05f);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Bounds Union(List<Transform> ts)
    {
        if (ts.Count == 0) return new Bounds(Vector3.up * 1.5f, Vector3.one * 0.2f);
        var b = BoundsOf(ts[0]);
        foreach (var t in ts) b.Encapsulate(BoundsOf(t));
        return b;
    }

    static Transform Find(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    static Vector3 Div(Vector3 a, Vector3 b) =>
        new Vector3(a.x / NZ(b.x), a.y / NZ(b.y), a.z / NZ(b.z));
    static float NZ(float f) => Mathf.Abs(f) < 1e-5f ? 1e-5f : f;

    static Material Mat(string name, Color c) => GetMat(name, "Universal Render Pipeline/Lit", c, m => m.SetFloat("_Smoothness", 0.3f));
    static Material UnlitMat(string name, Color c) => GetMat(name, "Universal Render Pipeline/Unlit", c, null);
    static Material ParticleMat() => GetMat("M_Int_Particle", "Universal Render Pipeline/Particles/Unlit", Color.white, null);

    static Material TransparentMat(string name, Color c) => GetMat(name, "Universal Render Pipeline/Lit", c, m =>
    {
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    });

    static Material GetMat(string name, string shader, Color c, System.Action<Material> extra)
    {
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find(shader));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        extra?.Invoke(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static void Fail(string msg) => EditorUtility.DisplayDialog("Bloom Lab", msg, "OK");
}
