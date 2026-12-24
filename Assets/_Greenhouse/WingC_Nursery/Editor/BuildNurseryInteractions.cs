using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using static LowPoly;

/// <summary>Step 4 of Level 3: adds the scripts, colliders, boards, particles and sounds to the objects from step 2.
/// Run "2 Build New Objects" first; this tool expects a freshly built "WingC/Level 3".</summary>
public static class BuildNurseryInteractions
{
    const string Sfx = "Assets/_Greenhouse/WingA_Photosynthesis/Audio/", VoiceDir = NurseryKit.Root + "Audio/Voice/", P = "Nursery Props/", G1 = P + "01 Growth and Specimen Displays/";
    static Transform wing, root; static NurseryLevel level; static AudioSource sfx;
    internal static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + n + ".mp3"); if (!c) Debug.LogError("[Wing C] sound missing: " + n); return c; }
    static Transform F(string path) { var t = root.Find(path); if (!t) Debug.LogError("[Wing C] missing " + path); return t; }

    // The story, told when something happens. Say only what is true at that moment, and no instructions: those are in NurserySteps.Says.
    // The id is also the file name of the voice clip.
    static readonly (string id, string text)[] Story = {
        ("Welcome", "Welcome to the Seed and Growth Nursery. Today you will grow one seed until it blooms."),
        ("Wrong_Pea", "That is a pea. It is round and green. Look for stripes."),
        ("Wrong_Tomato", "That is a tomato seed. It is flat and pale. Look for stripes."),
        ("Right_Seed", "Yes, a sunflower seed: striped, and pointed at one end."),
        ("Wrong_Sand", "Water runs straight through sand, so the seed would dry out."),
        ("Wrong_Clay", "Clay packs tight, so roots get very little air."),
        ("Right_Soil", "Right. Potting mix holds water and still has air gaps."),
        ("Right_Plant", "In it goes, about two centimetres deep."),
        ("Intro_Water", "The seed is asleep. It needs water to wake up."),
        ("Water_Nearly", "Nearly there."),
        ("Wrong_Flooded", "Too much. Water fills the air gaps, and the seed cannot get oxygen."),
        ("Water_Drained", "Drained. Try again with a little less."),
        ("Water_NothingToDrain", "There is nothing to drain right now."),
        ("Right_Water", "Just right. The root comes out first, then the shoot."),
        ("Intro_Lamp", "A green shoot needs light to make food."),
        ("Right_Lamp", "Light on. Now the leaves can make food, and the roots spread to find more water."),
        ("Wrong_OrderFirst", "Not yet. Every plant starts from something smaller."),
        ("Wrong_Order", "Not that one. Look at the height and the leaves. What comes just before it?"),
        ("Right_Order", "Seed, sprout, seedling, young plant, flowering plant. Perfect order."),
        ("Right_Quiz", "Well done. Your sunflower is in bloom! Now the rest of the nursery needs you."),
        ("Intro_Climate", "At the back, the air is too hot and too dry for the plants."),
        ("Climate_TempRight", "A good temperature. Now the air needs water."),
        ("Climate_HumidRight", "The air is moist enough now."),
        ("Wrong_TooCold", "Cold air slows the plants down."),
        ("Wrong_TooDamp", "Too damp. Mould likes wet air."),
        ("Right_Climate", "In air like this, leaves stay cool and do not dry out."),
        ("Intro_Repot", "These seedlings are too crowded. Each one needs its own pot."),
        ("Repot_One", "Good. Its roots have room now."),
        ("Repot_Two", "One more."),
        ("Wrong_PotFull", "This pot already has a plant."),
        ("Right_Repot", "Now every seedling gets its own water, light and food."),
        ("Intro_Doctor", "Three plants are sick. The leaves and the soil show you why."),
        ("Wrong_Wilted", "Not that. The leaves hang down. Look at the soil: it is dry and cracked."),
        ("Wrong_Pale", "Not that. This plant is pale, tall and thin. It is stretching to find something."),
        ("Wrong_Soggy", "Not that. The soil is soaking wet and the leaves turn yellow. The roots cannot breathe."),
        ("Right_Wilted", "Yes, it was thirsty. Water fills the leaves, and they stand up again."),
        ("Right_Pale", "Yes, it was reaching for light. Now it can make food and turn green."),
        ("Right_Soggy", "Yes. Dry soil has air gaps, so the roots can breathe again."),
        ("Right_Doctor", "All three will recover. You read the signs like a real gardener."),
        ("Intro_Delivery", "Three customers are waiting for their plants."),
        ("Wrong_Delivery", "Not this one. Read the card again, then look at the leaves, the bud and the petals."),
        ("Right_Delivery", "All three orders are right. The cart is ready to go."),
        ("Finale", "Your sunflower is in bloom, and the whole nursery with it. You finished Level 3. Well done!") };
    // Everything Aria says: the story and the tasks.
    public static (string id, string text)[] Lines => Story.Concat(NurserySteps.Says).ToArray();

    [MenuItem("Chlorova/Wing C/4 Build Interactions")]
    static void Build()
    {
        wing = WingCPhotos.FindWing(); root = wing.Find(BuildNurseryObjects.RootName);
        if (root.Find("Systems")) { Debug.LogError("[Wing C] Run step 2 first."); return; }
        var sys = NurseryKit.Group(root, "Systems"); sfx = Source(sys, "Sound Effects", null, .8f, false);
        var ambience = Source(sys, "Garden Ambience", Clip("Nature"), .22f, true); ambience.playOnAwake = true;
        var tracker = sys.gameObject.AddComponent<NurseryTracker>(); tracker.sfx = sfx; tracker.taskDoneClip = Clip("TaskComplete");
        level = sys.gameObject.AddComponent<NurseryLevel>(); level.tracker = tracker; level.sfx = sfx; level.rightClip = Clip("Success"); level.wrongClip = Clip("Fail"); level.clickClip = Clip("Click");
        Voice(sys); Tank(); Seeds(); Soils(); Water(); Lamp(); Order(); Boards(); Marker(sys); Finale(sys); Scene();
        LinkVoice(); NurserySizes.Apply(root); BuildNurseryLayout.Done("Interactions built");
    }

    // ---- small helpers
    internal static AudioSource Source(Transform parent, string name, AudioClip clip, float volume, bool loop) { var s = NurseryKit.Group(parent, name).gameObject.AddComponent<AudioSource>(); s.clip = clip; s.volume = volume; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0; return s; }
    internal static BoxCollider Box(GameObject g, float grow = 0, float maxHeight = 99)
    {
        var b = g.GetComponent<MeshFilter>().sharedMesh.bounds; var c = g.AddComponent<BoxCollider>(); float h = Mathf.Min(b.size.y, maxHeight);
        c.center = V(b.center.x, b.min.y + h / 2, b.center.z); c.size = V(b.size.x + grow, h + grow, b.size.z + grow); return c;
    }
    internal static XRSimpleInteractable Select(GameObject g, params Renderer[] glow) { var s = g.AddComponent<XRSimpleInteractable>(); var n = g.AddComponent<NurseryGlow>(); n.targets = glow; return s; }
    internal static XRGrabInteractable Grab(GameObject g)
    {
        var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; var x = g.AddComponent<XRGrabInteractable>(); x.movementType = XRBaseInteractable.MovementType.Instantaneous; x.throwOnDetach = false; x.useDynamicAttach = true; x.attachEaseInTime = .12f;
        g.AddComponent<NurseryGlow>(); return x;
    }
    internal static XRSocketInteractor Socket(Transform parent, Vector3 p, float r, NurserySocketFilter.Kind kind)
    {
        var g = NurseryKit.Group(parent, "Socket", p).gameObject; var c = g.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = r; c.center = V(0, r * .6f, 0);
        var s = g.AddComponent<XRSocketInteractor>(); s.showInteractableHoverMeshes = false; s.recycleDelayTime = .6f; s.attachTransform = NurseryKit.Group(g.transform, "Attach"); g.AddComponent<NurserySocketFilter>().accepts = kind; return s;
    }
    internal static ParticleSystem Particles(Transform parent, string name, Vector3 p, Mesh mesh, Material mat, float rate, float life, float speed, float gravity, float size, ParticleSystemShapeType shape, Vector3 scale, bool loop = true)
    {
        var g = NurseryKit.Group(parent, name, p).gameObject; var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.playOnAwake = false; m.loop = loop; m.startLifetime = life; m.startSpeed = speed; m.gravityModifier = gravity; m.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size * 1.2f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 160;
        m.startRotation3D = true; m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
        var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = shape; s.scale = scale; if (shape == ParticleSystemShapeType.Cone) { s.angle = 4; s.radius = scale.x; s.scale = Vector3.one; s.rotation = V(90, 0, 0); }
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return ps;
    }
    static Mesh drop; static Material dropMat;

    // ---- voice. The texts on the screen are made in step 11 (BuildNurserySage.Hud)
    static void Voice(Transform sys)
    {
        var v = sys.gameObject.AddComponent<NurseryVoice>(); v.source = Source(sys, "Aria Voice", null, 1, false); v.lines = MakeLines(null);
    }
    internal static List<NurseryVoice.Line> MakeLines(Dictionary<string, AudioClip> clips) => Lines.Select(l => new NurseryVoice.Line { id = l.id, text = l.text, clip = clips != null && clips.TryGetValue(l.id, out var c) ? c : null }).ToList();

    static void Tank()
    {
        drop = new LowPoly(2).Rock(.5f, Col.Water, .05f).Bake("Water Drop"); dropMat = NurseryKit.Plain("M_Nursery_WaterDrop", Col.Water, .25f);
        var tr = F("Soil Tank"); var t = tr.gameObject.AddComponent<NurseryTank>(); level.tank = t;
        t.topsoil = tr.Find("Topsoil"); t.soilWater = tr.Find("Soil Water"); t.seeds = new[] { tr.Find("Seed in Soil Front").gameObject, tr.Find("Seed in Soil Back").gameObject }; t.roots = tr.GetComponentInChildren<NurseryRoots>();
        t.stages = Enumerable.Range(2, 4).Select(i => tr.Find("Giant Stage " + i)).ToArray(); t.liftCup = tr.Find("Seed Lift/Cup");
        t.rain = new[] { -1, 1 }.Select(s => Particles(tr, "Sprinkler Rain", V(s * 1.35f, 2.88f, 0), drop, dropMat, 90, .5f, 1.2f, 1, .045f, ParticleSystemShapeType.Cone, V(.1f, 0, 0))).ToArray();
        level.seedLift = Socket(t.liftCup, V(0, .06f, 0), .15f, NurserySocketFilter.Kind.Seed);
    }

    static void Seeds()
    {
        var s = F("Station 1 Choose");
        foreach (var (kind, _) in BuildNurseryObjects.Drawers)
        {
            var g = s.Find(kind + " Seed"); var home = NurseryKit.Group(s, kind + " Seed Home", g.localPosition); g.SetParent(home, true);
            var c = g.gameObject.AddComponent<SphereCollider>(); c.radius = .085f; Grab(g.gameObject); g.gameObject.AddComponent<ReturnHome>();
            var seed = g.gameObject.AddComponent<NurserySeed>(); seed.kind = kind; seed.home = home; seed.level = level;
        }
        level.seedDish = NurseryKit.Group(F("Station 2 Plant/Seed Dish"), "Seed Spot", V(0, .055f, 0));
    }

    static void Soils()
    {
        level.soils = BuildNurseryObjects.Soils.Select(x =>
        {
            var h = F("Station 2 Plant/" + x.kind + " Heap"); var c = h.gameObject.AddComponent<BoxCollider>(); c.center = V(0, .03f, 0); c.size = V(.38f, .17f, .43f);
            return new NurseryLevel.Soil { kind = x.kind, box = Select(h.gameObject, h.GetComponent<Renderer>()), answerLine = x.kind == "Potting mix" ? "Right_Soil" : "Wrong_" + x.kind };
        }).ToArray();
    }

    static void Water()
    {
        var s = F("Station 3 Care"); var g = s.Find("Water Gauge"); var body = g.gameObject.AddComponent<BoxCollider>(); body.center = V(0, .88f, 0); body.size = V(.34f, 1.76f, .2f);
        var can = s.Find("Watering Can"); var cc = can.gameObject.AddComponent<BoxCollider>(); cc.center = V(0, .2f, 0); cc.size = V(.6f, .44f, .36f); Grab(can.gameObject).useDynamicAttach = true; can.gameObject.AddComponent<ReturnHome>().flyTime = .8f;
        var w = can.gameObject.AddComponent<WateringCan>(); w.spout = NurseryKit.Group(can, "Spout", V(.42f, .37f, 0)); w.fillPoint = NurseryKit.Group(can, "Fill Point", V(0, .32f, 0)); w.capacity = 6; w.fillRate = 2.5f;
        w.waterLevel = NurseryKit.Part(can, "Water Level", new LowPoly().Lathe(new[] { .12f, 0, 0, .001f }, Col.Water, 8), V(0, .2f, 0), 0, 1, dropMat, false).transform; w.levelEmptyY = .06f; w.levelFullY = .27f;
        w.pourParticles = Particles(w.spout, "Pour", default, drop, dropMat, 70, .5f, .3f, 1, .022f, ParticleSystemShapeType.Sphere, V(.03f, .03f, .03f));
        w.pourSound = Source(can, "Pour Sound", Clip("WateringCan"), .7f, true); w.fillSound = Source(can, "Fill Sound", Clip("FillingWateringCan"), .7f, true); foreach (var a in new[] { w.pourSound, w.fillSound }) { a.spatialBlend = .8f; a.maxDistance = 8; }

        var n = g.gameObject.AddComponent<NurseryWater>(); n.level = level; n.tank = level.tank; n.can = w; n.sfx = sfx; n.drainClip = Clip("Bubble"); n.funnel = NurseryKit.Group(g, "Funnel Top", V(0, .98f, -.4f)); n.gaugeFill = g.Find("Gauge Fill"); n.valve = g.Find("Drain Valve");
        var hit = n.valve.gameObject.AddComponent<BoxCollider>(); hit.size = V(.28f, .28f, .16f); n.valveHandle = Select(n.valve.gameObject, n.valve.GetComponent<Renderer>());
        n.tapOutlet = NurseryKit.Group(s.Find("Sink Tap"), "Outlet", V(0, .28f, -.08f)); n.tapWater = Particles(n.tapOutlet, "Tap Water", default, drop, dropMat, 60, .3f, .6f, 1, .02f, ParticleSystemShapeType.Cone, V(.012f, 0, 0));
    }

    static void Lamp()
    {
        var l = F("Station 4 Order/Lamp Lever"); var c = l.gameObject.AddComponent<BoxCollider>(); c.center = V(0, .44f, -.1f); c.size = V(.3f, .42f, .4f); var arm = l.Find("Arm");
        Select(l.gameObject, arm.GetComponent<Renderer>()); var n = l.gameObject.AddComponent<NurseryLever>(); n.level = level; n.arm = arm; n.sfx = sfx; n.clickClip = Clip("Button");
        var lamp = wing.Find(P + "07 Interior Lighting/Linear Grow Light"); n.lamps = lamp.GetComponentsInChildren<Light>(true); var lens = lamp.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Warm diffuser strip");
        lens.sharedMaterial = NurseryKit.Plain("M_Nursery_LampLens", Col.Ivory); n.lampLenses = new[] { lens };
    }

    static void Order()
    {
        var s = F("Station 4 Order"); var o = s.gameObject.AddComponent<NurseryOrder>(); o.level = level; o.sfx = sfx; o.rightClip = Clip("Success"); o.wrongClip = Clip("Fail");
        o.slots = Enumerable.Range(1, 5).Select(i =>
        {
            var p = s.Find("Plinth " + i); float h = .05f + (i - 1) * .06f; return new NurseryOrder.Slot { expectedId = StageNames[i], indicator = p.Find("Light Ring").GetComponent<Renderer>(), socket = Socket(p, V(0, h + .017f, 0), .17f, NurserySocketFilter.Kind.PlantPot) };
        }).ToArray();
        for (int i = 1; i <= 5; i++) { var g = s.Find("Pot " + StageNames[i]).gameObject; var b = Box(g, 0, .75f); b.size = V(.3f, b.size.y, .3f); b.center = V(0, b.center.y, 0); Grab(g); g.AddComponent<ReturnHome>(); g.AddComponent<NameTag>().tagId = StageNames[i]; }
    }

    // ---------------------------------------------------------------- boards (same layout as Wing A's task board, in Wing C's colours)
    static void Boards()
    {
        level.startSign = SignButton(P + "05 Nursery Shelving/Nursery Sign"); level.quizSign = SignButton(G1 + "Display Sign 02");

        // task board on the easel
        var easel = F("Signs/Task Board Easel"); var c = Canvas(easel, "Task Board", 1000, 1060, .00108f, false); c.localPosition = V(0, 1.37f, -.076f); var bg = Panel(c, "Paper", NurseryKit.ColorOf(Col.Ivory)); Stretch(bg, 0, 0, 0, 0);
        var head = Panel(bg, "Header", NurseryKit.ColorOf(Col.LeafDark) * .72f); Band(head, 0, 170, 0); head.GetComponent<Image>().color = new Color(.18f, .38f, .26f); var title = Label(head, "Title", "Wing C  ·  Seed & Growth Nursery", 54, Color.white, TextAlignmentOptions.MidlineLeft); Band(title.rectTransform, 22, 76, 40); Band(Label(head, "Subtitle", "Follow the yellow marker, one task at a time", 34, new Color(.80f, .92f, .72f), TextAlignmentOptions.MidlineLeft).rectTransform, 100, 48, 40);
        var view = c.gameObject.AddComponent<NurseryTaskBoard>(); Band(Label(bg, "Progress Label", "Progress", 34, new Color(.35f, .38f, .34f), TextAlignmentOptions.MidlineLeft).rectTransform, 190, 46, 40); view.progressText = Label(bg, "Progress", "0 / 8", 36, new Color(.18f, .38f, .26f), TextAlignmentOptions.MidlineRight); Band(view.progressText.rectTransform, 190, 46, 40);
        var track = Panel(bg, "Track", new Color(.86f, .83f, .74f)); Band(track, 244, 18, 40); var fill = Panel(track, "Fill", NurseryKit.ColorOf(Col.Leaf)); fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.offsetMin = fill.offsetMax = Vector2.zero; view.progressFill = fill;
        var tick = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"); int i = 0;
        foreach (var t in level.tracker.tasks)
        {
            var row = NewRect(bg, "Row " + t.id); Band(row, 286 + i++ * 93, 86, 28); var hi = Panel(row, "Highlight", new Color(.98f, .80f, .30f)); Stretch(hi, 0, 0, 0, 0);
            var box = Panel(row, "Box", new Color(.18f, .38f, .26f)); Left(box, 14, 56); var inner = Panel(box, "Inner", Color.white); Stretch(inner, 5, 5, 5, 5); var ck = Panel(inner, "Check", new Color(.18f, .45f, .2f)).GetComponent<Image>(); ck.sprite = tick; Stretch(ck.rectTransform, 2, 2, 2, 2); ck.enabled = false; hi.GetComponent<Image>().enabled = t.id == "welcome";
            var l = Label(row, "Label", t.label, 44, NurseryKit.ColorOf(Col.Dark), TextAlignmentOptions.MidlineLeft); Stretch(l.rectTransform, 92, 0, 14, 0); view.rows.Add(new NurseryTaskBoard.Row { id = t.id, label = l, check = ck, highlight = hi.GetComponent<Image>() });
        }

        // quiz board in front of the quiz sign
        var qs = wing.Find(G1 + "Display Sign 02"); var q = Canvas(root, "Quiz Board", 1100, 860, .00115f, true); q.rotation = qs.rotation; q.position = qs.TransformPoint(V(0, 1.257f, -.12f)) + Vector3.up * .02f; var qb = Panel(q, "Paper", NurseryKit.ColorOf(Col.Dark)); Stretch(qb, 0, 0, 0, 0); var quiz = q.gameObject.AddComponent<NurseryQuiz>(); level.quiz = quiz;
        quiz.progressText = Label(qb, "Progress", "Question 1 of 3", 34, new Color(.80f, .92f, .72f), TextAlignmentOptions.Center); Band(quiz.progressText.rectTransform, 26, 46, 40); quiz.questionText = Label(qb, "Question", "", 52, Color.white, TextAlignmentOptions.Center); Band(quiz.questionText.rectTransform, 80, 150, 50);
        quiz.answerButtons = Enumerable.Range(0, 3).Select(k => { var r = Panel(qb, "Answer " + (k + 1), NurseryKit.ColorOf(Col.Ivory)); Band(r, 250 + k * 138, 120, 90); r.GetComponent<Image>().raycastTarget = true; var b = r.gameObject.AddComponent<Button>(); var cb = b.colors; cb.highlightedColor = new Color(1, .93f, .66f); cb.disabledColor = Color.white; b.colors = cb; Stretch(Label(r, "Text", "", 46, NurseryKit.ColorOf(Col.Dark), TextAlignmentOptions.Center).rectTransform, 20, 6, 20, 6); return b; }).ToArray();
        quiz.feedbackText = Label(qb, "Feedback", "", 36, new Color(1, .86f, .55f), TextAlignmentOptions.Center); Band(quiz.feedbackText.rectTransform, 676, 150, 60); quiz.sfx = sfx; quiz.rightClip = Clip("Success"); quiz.wrongClip = Clip("Fail");
        quiz.questions = new[] {
            new NurseryQuiz.Question { text = "Which part grows out of the seed first?", answers = new[] { "The flower", "The root", "The leaves" }, correctIndex = 1, hint = "Not quite. Think of the tank just after you gave it water." },
            new NurseryQuiz.Question { text = "Why is flooded soil bad for a seed?", answers = new[] { "It gets no oxygen", "It gets too much light", "It grows too fast" }, correctIndex = 0, hint = "Not quite. Water fills the air gaps in the soil. What was in those gaps?" },
            new NurseryQuiz.Question { text = "What does the green shoot need to make its own food?", answers = new[] { "Darkness", "More seeds", "Light" }, correctIndex = 2, hint = "Not quite. What did you switch on for the young plant?" } };
        q.gameObject.SetActive(false); // the level opens it
    }
    static XRSimpleInteractable SignButton(string path)
    {
        var t = wing.Find(path); foreach (var n in t.GetComponentsInChildren<NurseryGlow>()) Object.DestroyImmediate(n); foreach (var x in t.GetComponentsInChildren<XRSimpleInteractable>()) Object.DestroyImmediate(x);
        var f = t.Find("Sign Face").gameObject; var c = f.AddComponent<BoxCollider>(); c.size = V(.72f, .4f, .06f); return Select(f, f.GetComponent<Renderer>());
    }

    static void Marker(Transform sys)
    {
        var g = NurseryKit.Group(root, "Yellow Marker"); var m = g.gameObject.AddComponent<NurseryMarker>(); var yellow = NurseryKit.Plain("M_Nursery_Marker", Col.Petal, .7f);
        m.arrow = NurseryKit.Part(g, "Arrow", new LowPoly().Lathe(new[] { 0, 0, .13f, .2f, .05f, .24f, 0, .42f }, Col.Petal, 6), default, 0, .8f, yellow, false).transform;
        var ring = new LowPoly(); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; Vector3 A = V(Mathf.Cos(a), 0, Mathf.Sin(a)), B = V(Mathf.Cos(b), 0, Mathf.Sin(b)); ring.Tri(A * .42f, B * .42f, B * .52f, Vector3.up, Col.Petal); ring.Tri(A * .42f, B * .52f, A * .52f, Vector3.up, Col.Petal); } m.ring = NurseryKit.Part(g, "Floor Ring", ring, default, 0, 1, yellow, false).transform;
        m.spots = new (string, Vector3, float, float)[] { ("welcome", V(1.45f, 2.05f, -7.15f), .75f, -8.35f), ("seed", V(4.5f, 2.12f, -6.9f), 3.4f, -7.1f), ("soil", V(2.2f, 1.6f, -3.63f), .65f, -3.7f), ("plant", V(1.35f, 1.5f, -.74f), 1.2f, -1.75f), ("water", V(4.95f, 1.92f, 4.97f), 3.85f, 4.75f), ("lamp", V(-4.2f, 1.55f, .8f), -3.15f, .8f), ("order", V(-4.25f, 2.05f, -1.6f), -3.1f, -1.6f), ("quiz", V(-2.4f, 2.32f, -6.3f), -1.95f, -5.1f) }
            .Select(x => { var s = NurseryKit.Group(g, "Spot " + x.Item1, x.Item2); NurseryKit.Group(s, "Stand Here", V(x.Item3, .125f, x.Item4) - x.Item2); return s; }).ToArray();
    }

    static void Finale(Transform sys)
    {
        var f = sys.gameObject.AddComponent<NurseryFinale>(); level.finale = f; f.sfx = sfx; f.celebrateClip = Clip("TaskComplete"); f.flowers = root.Find("Blooms").Cast<Transform>().Where(t => t.name.StartsWith("Flower ") && t.Find("Bud")).ToArray();
        f.petals = Particles(root, "Falling Petals", V(0, 4.3f, -1.5f), new LowPoly().Leaf(1, .6f, Col.Petal, .2f, .2f).Bake("Petal"), NurseryKit.Main, 14, 7, .1f, .035f, .12f, ParticleSystemShapeType.Box, V(8, .3f, 13));
        var n = f.petals.noise; n.enabled = true; n.strength = .25f; n.frequency = .3f; var ro = f.petals.rotationOverLifetime; ro.enabled = true; ro.separateAxes = true; ro.x = ro.y = ro.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
        var l = NurseryKit.Group(root, "Sunset Glow", V(0, 4.6f, .2f)).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .72f, .38f); l.range = 11; l.intensity = 0; l.shadows = LightShadows.None; f.sunsetGlow = l; f.glowIntensity = 9;
    }

    // ---- things only this scene needs so the wing can be played on its own
    static void Scene()
    {
        var s = EditorSceneManager.GetActiveScene(); var rig = s.GetRootGameObjects().First(g => g.GetComponent<XROrigin>()); rig.SetActive(true); rig.transform.SetPositionAndRotation(wing.TransformPoint(V(.3f, .1f, -9f)), wing.rotation);
        if (!Object.FindFirstObjectByType<EventSystem>()) { var e = new GameObject("EventSystem (only for this test scene)"); e.AddComponent<EventSystem>(); e.AddComponent<XRUIInputModule>(); }
        var floor = wing.Find("Floor").gameObject; var area = floor.GetComponent<TeleportationArea>(); if (!area) area = floor.AddComponent<TeleportationArea>(); area.interactionLayers = InteractionLayerMask.GetMask("Teleport");
        foreach (var p in new[] { G1 + "Specimen Display Table 01", G1 + "Specimen Display Table 02" }) wing.Find(p).gameObject.SetActive(true);
    }

    [MenuItem("Chlorova/Wing C/5 Link Voice Clips")]
    static void LinkVoiceMenu() { wing = WingCPhotos.FindWing(); root = wing.Find("Level 3"); LinkVoice(); BuildNurseryLayout.Done("Voice clips linked"); }
    static void LinkVoice()
    {
        Directory.CreateDirectory(VoiceDir); var v = root.GetComponentInChildren<NurseryVoice>(); int n = 0;
        foreach (var l in v.lines) { l.clip = new[] { ".mp3", ".wav", ".ogg" }.Select(x => AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + l.id + x)).FirstOrDefault(x => x); if (l.clip) n++; }
        EditorUtility.SetDirty(v); Debug.Log($"[Wing C] Voice clips found: {n} of {v.lines.Count}. Put the files in {VoiceDir}");
    }

    // ---- UI helpers
    static RectTransform NewRect(Transform p, string n) { var g = new GameObject(n, typeof(RectTransform)); g.layer = 5; var r = (RectTransform)g.transform; r.SetParent(p, false); return r; }
    internal static RectTransform Canvas(Transform p, string n, float w, float h, float scale, bool buttons)
    { var r = NewRect(p, n); var c = r.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; r.gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2; if (buttons) r.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>(); r.sizeDelta = new Vector2(w, h); r.localScale = Vector3.one * scale; return r; }
    internal static RectTransform Panel(Transform p, string n, Color c) { var r = NewRect(p, n); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return r; }
    internal static TextMeshProUGUI Label(Transform p, string n, string t, float size, Color c, TextAlignmentOptions a) { var x = NewRect(p, n).gameObject.AddComponent<TextMeshProUGUI>(); x.font = NurseryKit.Font; x.text = t; x.fontSize = size; x.color = c; x.alignment = a; x.raycastTarget = false; return x; }
    internal static void Stretch(RectTransform r, float l, float b, float right, float t) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-right, -t); }
    static void Band(RectTransform r, float y, float h, float pad) { r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(-2 * pad, h); r.anchoredPosition = new Vector2(0, -y); }
    static void Left(RectTransform r, float x, float size) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, .5f); r.sizeDelta = Vector2.one * size; r.anchoredPosition = new Vector2(x, 0); }
}
