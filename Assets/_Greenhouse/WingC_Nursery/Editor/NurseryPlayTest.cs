using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Plays the whole level by itself in Play Mode with a pretend hand: wrong answers first, then the right ones.
/// Writes PASS or FAIL lines to the Console and photographs every step.</summary>
// ini test otomatis, level dimainin sendiri terus dicek PASS atau FAIL
[InitializeOnLoad]
public static class NurseryPlayTest
{
    const string Key = "WingC.PlayTest"; static IEnumerator run; static float wait; static System.Func<bool> until; static float limit; static int pass, fail, errors;
    static Transform root, wing; static NurseryLevel level; static NurseryTracker tracker; static XRDirectInteractor hand; static NurseryVoice voice;

    // biar Tick jalan terus di editor
    static NurseryPlayTest() { EditorApplication.update += Tick; }
    // test semuanya
    [MenuItem("Chlorova/Wing C/Play Test")] static void Begin() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 1); EditorApplication.EnterPlaymode(); }
    // test part 2 aja
    [MenuItem("Chlorova/Wing C/Play Test Part 2")] static void Begin2() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 2); EditorApplication.EnterPlaymode(); }
    // test mulai dari hub
    [MenuItem("Chlorova/Wing C/Play Test Start")] static void Begin3() { SessionState.SetInt(Key, 3); EditorApplication.EnterPlaymode(); }

    // test laci
    [MenuItem("Chlorova/Wing C/Play Test Drawers")] static void Begin4() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 4); EditorApplication.EnterPlaymode(); }

    // test tulisan di layar
    [MenuItem("Chlorova/Wing C/Play Test Screens")] static void Begin6() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 6); EditorApplication.EnterPlaymode(); }
    // test suara
    [MenuItem("Chlorova/Wing C/Play Test Voice")] static void Begin7() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 7); EditorApplication.EnterPlaymode(); }
    // test pot sama papan quiz
    [MenuItem("Chlorova/Wing C/Play Test Pots and Boards")] static void Begin8() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 8); EditorApplication.EnterPlaymode(); }
    // test bintang
    [MenuItem("Chlorova/Wing C/Play Test Stars")] static void Begin5() { NurseryEntrance.SkipNext(); SessionState.SetInt(Key, 5); EditorApplication.EnterPlaymode(); }

    // jalanin testnya selangkah-selangkah, terus nulis hasilnya
    static void Tick()
    {
        if (!Application.isPlaying || SessionState.GetInt(Key, 0) == 0 || Time.frameCount < 5) return;
        if (run == null) { int k = SessionState.GetInt(Key, 0); run = k == 8 ? OnlyPots() : k == 7 ? OnlyVoice() : k == 6 ? OnlyScreens() : k == 5 ? OnlyStars() : k == 4 ? OnlyDrawers() : k == 3 ? HubStart() : k == 2 ? OnlyPart2() : Test(); pass = fail = errors = 0; Time.timeScale = k == 3 || k == 7 ? 1 : 3; Application.logMessageReceived += OnLog; Log("start"); }
        if (until != null) { if (!until() && Time.time < limit) return; if (Time.time >= limit) Check(false, "timeout while waiting"); until = null; }
        if (Time.time < wait) return;
        bool more; try { more = run.MoveNext(); } catch (System.Exception e) { Log("FAIL exception " + e); fail++; more = false; }
        if (more) { if (run.Current is float f) wait = Time.time + f; else if (run.Current is System.Func<bool> u) { until = u; limit = Time.time + 40; } return; }
        Log($"RESULT {pass} passed, {fail} failed, {errors} errors in the Console"); SessionState.SetInt(Key, 0); run = null; Application.logMessageReceived -= OnLog; EditorApplication.ExitPlaymode();
    }
    // buat ngitung error di Console
    static void OnLog(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error) { errors++; if (errors < 8) Log("CONSOLE " + m.Split('\n')[0]); } }
    // buat nulis ke Console
    static void Log(string m) => Debug.Log("[PT] " + m);
    // buat nyatet PASS atau FAIL
    static void Check(bool ok, string what) { if (ok) pass++; else fail++; Log((ok ? "PASS " : "FAIL ") + what); }
    // singkatan buat bikin posisi
    static Vector3 L(float x, float y, float z) => new Vector3(x, y, z);
    // buat ambil foto pas test
    static void Shot(string n, Vector3 a, Vector3 b, float fov = 60) => Shoot("05_Tahap_Main/" + n, a, b, fov);
    // buat ambil satu foto bukti pas test, disimpen di luar project
    const string Out = "../../Paper_WingC/Foto/";
    static void Shoot(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        var wing = FindWing();
        var go = new GameObject("Photo Camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f; cam.fieldOfView = fov; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.enabled = false; if (Application.isPlaying) cam.cullingMask = Camera.main.cullingMask;
        go.transform.position = wing.TransformPoint(from); go.transform.LookAt(wing.TransformPoint(lookAt));
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
        var file = (name.StartsWith("DIAG/") ? "../Backup/diag/" + name.Substring(5) : Out + name) + ".jpg"; System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)); System.IO.File.WriteAllBytes(file, tex.EncodeToJPG(92));
        Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
    // buat nyari object WingC di scene
    static Transform FindWing()
    {
        var root = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == "WingC");
        return root ? root.transform : null;
    }
    // nunggu suaranya selesai
    static System.Func<bool> Quiet => () => !voice.IsTalking;

    // tangan test ngambil barang
    static void Take(Component c, Vector3 offset = default) { hand.transform.SetPositionAndRotation(c.transform.position + offset, c.transform.rotation); hand.StartManualInteraction((IXRSelectInteractable)c.GetComponent<XRBaseInteractable>()); }
    // buat ngukur barang nembus seberapa dalem
    static float Overlap(NurserySolid s)       // deepest place of the thing inside anything it must stay out of
    {
        float deep = 0; var ball = new GameObject("Measure") { layer = 2 }.AddComponent<SphereCollider>(); ball.isTrigger = true; ball.transform.position = Vector3.down * 90;
        foreach (var b in s.shape) { ball.radius = b.w; var at = s.transform.position + s.transform.rotation * (Vector3)b; foreach (var o in s.obstacles) if (Physics.ComputePenetration(ball, at, Quaternion.identity, o, o.transform.position, o.transform.rotation, out _, out float d)) deep = Mathf.Max(deep, d); }
        Object.Destroy(ball.gameObject); return deep;
    }
    // tangan test ngelepas barang
    static void Drop() { if (hand.isPerformingManualInteraction) hand.EndManualInteraction(); }
    // tangan test mencet sesuatu
    static IEnumerable Press(XRBaseInteractable i) { hand.transform.position = i.transform.position; hand.StartManualInteraction((IXRSelectInteractable)i); yield return .1f; Drop(); yield return .1f; }

    // Can the player really point at it from the spot with the yellow ring?
    // dari ring kuning, barangnya bisa ditunjuk ga
    static void Reach(string what, int spot, Component target)
    {
        var stand = root.GetComponentInChildren<NurseryMarker>().spots[spot].GetChild(0).position + Vector3.up * 1.5f; var col = target.GetComponentInChildren<Collider>(); var d = col.bounds.center - stand;
        bool hit = Physics.Raycast(stand, d.normalized, out var h, d.magnitude + .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); bool same = hit && (h.collider.transform.IsChildOf(target.transform) || target.TryGetComponent<XRBaseInteractable>(out var me) && me.colliders.Contains(h.collider)); Check(same, $"point at {what} from its ring ({d.magnitude:F1} m){(hit ? "" : ", nothing hit")}{(hit && !same ? ", blocked by " + h.collider.name + " in " + h.collider.transform.parent?.name : "")}");
    }

    // Puts the player on the yellow ring of a task, looking at its marker or at a thing.
    // buat mindahin player ke ring kuning
    static void Stand(int spot, Vector3? at = null)
    {
        var s = root.GetComponentInChildren<NurseryMarker>().spots[spot]; var cam = Camera.main.transform; var rig = cam.root; var body = rig.GetComponentInChildren<CharacterController>(); if (body) body.enabled = false;
        var d = (at ?? s.position + Vector3.down * .7f) - s.GetChild(0).position; rig.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        var to = s.GetChild(0).position - cam.position; rig.position += new Vector3(to.x, 0, to.z); if (body) body.enabled = true;
    }
    // foto dari mata player
    static void PlayerPhoto(string n, float fov = 80) { var cam = Camera.main.transform; Shot(n, wing.InverseTransformPoint(cam.position), wing.InverseTransformPoint(cam.position + cam.forward), fov); }
    // What the player sees on the screen at a station: the task fits this step, it can be read, and the things to use have an outline.
    static NurseryHud Hud => voice.hud; static NurserySteps Steps => voice.hud.steps;
    // screenshot layar game
    static void Snap(string n) { var f = System.IO.Path.GetFullPath("../Backup/diag/hud/" + n + ".png"); System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(f)); ScreenCapture.CaptureScreenshot(f); }
    // benda apa aja yang lagi ada garisnya
    static string Outlined => string.Join(", ", Steps.Targets.Where(x => x).Select(x => x.transform.parent.name + "/" + x.name).Distinct().Take(14));
    // buat ngecek instruksi sama garisnya bener
    static void Step(string says, int least, string what) => Check(Steps.Text.Contains(says) && Hud.taskText.text == Steps.Text && Steps.Targets.Count(x => x && x.enabled) >= least && root.GetComponentInChildren<NurseryOutline>().Drawn >= least, $"{what}: \"{Steps.Text}\", outline on {Outlined}");
    static bool lookAtTargets;
    // player disuruh liat ke benda yang bergaris
    static void LookAtTargets() { var on = Steps.Targets.Where(x => x && x.enabled && x.gameObject.activeInHierarchy).ToArray(); if (on.Length == 0) return; var b = on[0].bounds; foreach (var x in on) b.Encapsulate(x.bounds); aim = b.center; }
    // buat ngecek tulisan task kebaca di satu station
    static IEnumerable CaptionAt(int spot, string what, Vector3? at = null)
    {
        Stand(spot, at); if (lookAtTargets) { yield return .3f; LookAtTargets(); } yield return .9f; Snap(spot.ToString("00") + "_" + what.Replace(" ", "_")); yield return .1f; var t = Hud.taskText; t.ForceMeshUpdate();
        Check(Steps.Text != "" && t.text == Steps.Text && Hud.taskGroup.alpha > .95f && !t.isTextOverflowing, $"task can be read: {what}: \"{Steps.Text}\""); Check(Steps.TaskId == tracker.Current, "task belongs to " + tracker.Current); Check(Steps.Targets.Count > 0 && root.GetComponentInChildren<NurseryOutline>().Drawn == Steps.Targets.Count(x => x.enabled && x.gameObject.activeInHierarchy), $"outline on {Outlined}");
    }
    // buat ngecek semua teks cerita muat di layar
    static void StoryFits()
    {
        var bad = new List<string>(); var s = Hud.storyText; string old = s.text; foreach (var l in voice.lines) foreach (var x in new[] { l.text }) if (!l.id.StartsWith("Do_")) { s.text = "\"" + x + "\""; s.ForceMeshUpdate(); if (s.isTextOverflowing) bad.Add(l.id); } s.text = old;
        Check(bad.Count == 0, "every story line fits on the screen" + (bad.Count > 0 ? ", not: " + string.Join(", ", bad) : ""));
    }
    // The small arrow lies flat and points to the star.
    // buat ngecek panahnya nunjuk ke bintang
    static void Arrow(string when)
    {
        var m = root.GetComponentInChildren<NurseryMarker>(); var cam = Camera.main.transform; var guide = cam.Find("Nursery Guide Arrow"); if (!m.GuideShown || !guide) { Check(false, "arrow is shown " + when); return; }
        var d = Vector3.ProjectOnPlane(m.arrow.position - cam.position, Vector3.up); float off = Vector3.Angle(Vector3.ProjectOnPlane(guide.up, Vector3.up), d), lean = Vector3.Angle(guide.forward, Vector3.up), roll = Mathf.Abs(Vector3.Dot(guide.forward, cam.right)); Check(off < (cam.forward.y > .3f ? 20 : 8) && lean < (cam.forward.y > .3f ? 50 : 25) && roll < .06f, $"arrow lies flat and points at the star {when} ({off:F0} degrees off, leans {lean:F0}, sideways {roll:F2})");
    }

    // test utama, main dari awal sampe akhir
    static IEnumerator Test()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); yield return .5f;
        Transform T(string p) => root.Find(p); var pots = Object.FindObjectsByType<NameTag>(FindObjectsSortMode.None).Where(p => p.transform.IsChildOf(T("Station 4 Order"))).ToDictionary(p => p.tagId); var seeds = Object.FindObjectsByType<NurserySeed>(FindObjectsSortMode.None).ToDictionary(s => s.kind); var drawers = root.GetComponentsInChildren<NurseryDrawer>(true);
        var lever = root.GetComponentInChildren<NurseryLever>(); var water = root.GetComponentInChildren<NurseryWater>(); var can = water.can;
        Check(Camera.main != null, "player camera is on"); Check(tracker.Current == "welcome", "starts at the welcome");
        var dark = root.GetComponentsInChildren<NurseryGlow>(true).SelectMany(x => x.targets).Where(r => r && !r.sharedMaterial.IsKeywordEnabled("_EMISSION")).Select(r => r.name).ToArray(); Check(dark.Length == 0, "everything selectable can glow" + (dark.Length > 0 ? ", not: " + string.Join(", ", dark) : ""));
        Reach("start sign", 0, level.startSign); foreach (var d in drawers) Reach(d.Kind + " drawer", 1, d); foreach (var s in level.soils) Reach(s.kind, 2, s.box); Reach("watering can", 4, can); Reach("drain valve", 4, water.valveHandle); Reach("lever", 5, lever); foreach (var p in pots.Values) Reach(p.tagId + " pot", 6, p); Reach("quiz sign", 7, level.quizSign);
        foreach (var x in Stars(false)) yield return x;
        Shot("01_mulai", L(-1.2f, 1.6f, -8.9f), L(1.0f, 1.45f, -6.0f), 62);

        { var glow = level.startSign.GetComponent<NurseryGlow>(); var set = typeof(NurseryGlow).GetMethod("Set", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); set.Invoke(glow, new object[] { glow.glow }); Shot("01b_papan_ditunjuk", L(.75f, 1.6f, -8.4f), L(1.45f, 1.5f, -7.15f), 45); set.Invoke(glow, new object[] { Color.black }); }
        // too early
        lever.Pull(); yield return .3f; Check(tracker.Current == "welcome" && voice.LastId == "Do_Start" && !lever.lamps[0].enabled, "lever too early: stays off and says what to do");
        foreach (var x in Press(level.startSign)) yield return x; Check(voice.LastId == "Welcome", "sign starts the welcome"); yield return .4f; { Snap("00_narasi"); Check(Hud.storyText.text.StartsWith("\"Welcome") && Hud.storyGroup.alpha > .9f, "story is at the bottom, between quotation marks"); Check(tracker.Current == "seed" && Hud.taskText.text.Contains("drawers"), "the first task is shown at once"); StoryFits(); } yield return Quiet; yield return .3f; Check(tracker.Current == "seed", "welcome done"); yield return Quiet; yield return .5f; Check(voice.ShownId == "" && Hud.storyGroup.alpha < .05f && Hud.taskGroup.alpha > .9f, "story goes away, the task stays"); foreach (var x in CaptionAt(1, "laci tertutup")) yield return x;

        // drawers: closed at first, and the seeds can only be taken when they are open
        Check(drawers.Length == 3 && drawers.All(d => !d.IsOpen) && seeds.Values.All(s => !s.GetComponent<XRGrabInteractable>().enabled), "three drawers start closed"); Shot("02a_laci_tertutup", L(3.2f, 1.75f, -7.6f), L(4.9f, 1.3f, -6.8f), 52);
        foreach (var d in drawers) foreach (var x in Press(d.GetComponent<XRSimpleInteractable>())) yield return x;
        yield return (System.Func<bool>)(() => drawers.All(d => d.IsOpen)); Check(drawers.All(d => d.IsOpen) && seeds.Values.All(s => s.GetComponent<XRGrabInteractable>().enabled), "drawers slide open"); yield return .2f; foreach (var s in seeds.Values) Reach(s.kind + " seed", 1, s); foreach (var x in CaptionAt(1, "laci terbuka")) yield return x;
        foreach (var x in Edges(seeds)) yield return x;
        hand.transform.position = root.position + Vector3.up * 3; yield return .5f;
        // nobody can climb the drawers or tables
        { var body = Object.FindFirstObjectByType<CharacterController>(); float floor = body.transform.position.y; foreach (var (spot, what) in new[] { (1, "drawers"), (2, "soil table"), (4, "sink"), (6, "growth bench"), (3, "tank") }) { Stand(spot); yield return .2f; float y0 = body.transform.position.y, high = 0; var way = body.transform.forward; for (int i = 0; i < 60; i++) { body.Move(way * .05f + Vector3.up * -.02f); high = Mathf.Max(high, body.transform.position.y - y0); yield return .01f; } Check(high < .25f, $"cannot climb the {what} (went {high:F2} m up)"); } Stand(1); }

        // seed
        Take(seeds["Pea"]); yield return .3f; Check(voice.LastId == "Wrong_Pea", "pea explained"); hand.transform.position += Vector3.up * .3f; yield return .3f; Shot("02_pilih_benih", L(3.2f, 1.75f, -7.6f), L(4.9f, 1.3f, -6.8f), 52); Drop(); yield return .3f; yield return (System.Func<bool>)(() => Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position) < .002f); Check(Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position) < .002f, "pea flies back to its drawer, distance " + Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position));
        Take(seeds["Tomato"]); yield return .3f; Check(voice.LastId == "Wrong_Tomato", "tomato explained"); Drop(); yield return 1.2f;
        Take(seeds["Sunflower"]); yield return .3f; Check(tracker.Current == "soil", "sunflower seed accepted"); Drop(); yield return 1.5f; Check(Vector3.Distance(seeds["Sunflower"].transform.position, level.seedDish.position) < .02f, "seed waits in the brass dish");

        // soil
        foreach (var x in CaptionAt(2, "meja tanah")) yield return x;
        foreach (var k in new[] { "Sand", "Clay" }) { foreach (var x in Press(level.soils.First(s => s.kind == k).box)) yield return x; Check(voice.LastId == "Wrong_" + k && tracker.Current == "soil", k + " explained"); }
        Shot("03_pilih_tanah", L(.2f, 1.6f, -3.2f), L(2.1f, .95f, -4.6f), 55); foreach (var x in Press(level.soils.First(s => s.kind == "Potting mix").box)) yield return x; Check(tracker.Current == "plant", "potting mix accepted"); yield return 2f; Check(level.tank.topsoil.gameObject.activeSelf && level.tank.topsoil.localScale.y > .99f, "tank is filled with soil");

        foreach (var x in CaptionAt(3, "lift benih")) yield return x;
        // plant: take the seed out of the dish and drop it over the lift cup
        Take(seeds["Sunflower"]); yield return .3f; Step("cup beside", 1, "seed in the hand"); hand.transform.position = level.seedLift.transform.position + Vector3.up * .06f; yield return .4f; Drop(); yield return 1.6f; Shot("04_lift_benih", L(-.2f, 1.7f, -2.9f), L(1.0f, 1.75f, -.3f), 58);
        yield return (System.Func<bool>)(() => tracker.Current == "water"); Check(tracker.Current == "water" && level.tank.seeds[0].activeSelf, "seed lift planted the seed"); yield return Quiet;

        // water: tilt the real can over the funnel
        Check(can.Fill01 > .99f, "can starts full"); Take(can); yield return .5f; var start = can.transform.rotation;
        void Tilt(bool on) { hand.transform.rotation = on ? Quaternion.AngleAxis(-65, start * Vector3.forward) * start : start; }
        void Over() { hand.transform.position += water.funnel.position + Vector3.up * .22f - can.spout.position; }
        yield return .1f; foreach (var x in CaptionAt(4, "pegang teko", water.funnel.position)) yield return x;
        // the can stays out of the funnel, however hard the hand pushes
        { var solid = can.GetComponent<NurserySolid>(); hand.transform.position += water.funnel.position + Vector3.down * .1f - can.transform.position; yield return .4f; var p1 = can.transform.position; Shot("05b_teko_didorong", L(3.6f, 1.6f, 5.4f), L(5.0f, 1.0f, 4.8f), 45); yield return .2f; Check(solid.Pushed.magnitude > .03f && Overlap(solid) < .006f && Vector3.Distance(p1, can.transform.position) < .003f, $"can does not go through the funnel (moved out {solid.Pushed.magnitude * 100:F0} cm, {Overlap(solid) * 1000:F1} mm inside, shakes {Vector3.Distance(p1, can.transform.position) * 1000:F1} mm)"); }
        Over(); yield return .3f; Tilt(true); yield return .15f; for (int i = 0; i < 5; i++) { Over(); yield return .1f; }
        yield return (System.Func<bool>)(() => water.Amount > .3f); Check(water.PourStream.IsVisible && Vector3.Distance(water.PourStream.End, water.funnel.position) < .1f, "poured water ends in the funnel"); Shot("05_menuang_air", L(3.3f, 1.75f, 5.3f), L(5.0f, 1.2f, 4.8f), 50); Shot("06_hujan_di_tangki", L(-2.4f, 1.5f, -2.6f), L(0, 1.9f, .3f), 62);
        yield return (System.Func<bool>)(() => water.Amount > .8f); yield return .2f; Tilt(false); Check(voice.LastId == "Wrong_Flooded", "flood explained"); foreach (var x in CaptionAt(4, "kebanyakan air", water.funnel.position)) yield return x; yield return Quiet; yield return 1f; Step("drain valve", 1, "after too much water"); yield return 2.5f; Check(tracker.Current == "water", "flooded soil does not pass"); Shot("07_kebanjiran", L(3.7f, 1.6f, 4.4f), L(5.1f, 1.15f, 4.97f), 46);
        water.Drain(); yield return .3f; Check(water.DrainIsHeard, "drain is heard while water runs out"); yield return 1.7f; Check(!water.DrainIsHeard, "drain is silent when the water is gone"); Check(water.Amount < .01f && voice.LastId == "Water_Drained", "drain valve empties the soil"); water.Drain(); yield return .3f; Check(!water.DrainIsHeard, "empty soil makes no water sound"); yield return 1.6f;
        // refill under the tap
        hand.transform.position += water.tapOutlet.position + Vector3.down * .02f - can.fillPoint.position; yield return .2f; float before = can.Fill01; yield return (System.Func<bool>)(() => can.IsFull); Check(can.IsFull && before < .5f, $"can refills under the tap (was {before:P0})");
        Over(); yield return .3f; Tilt(true); yield return .15f; for (int i = 0; i < 3; i++) { Over(); yield return .1f; } yield return (System.Func<bool>)(() => water.Amount > .58f); Tilt(false); yield return .3f; Check(water.Amount > .5f && water.Amount < .75f, $"stopped in the green zone ({water.Amount:F2})"); yield return 2f; Check(tracker.Current == "lamp", "right amount accepted"); Drop(); yield return 3f; Shot("08_akar_pertama", L(1.1f, 1.45f, -2.6f), L(0, 1.75f, .3f), 55); yield return Quiet;

        // lamp
        foreach (var x in CaptionAt(5, "tuas lampu")) yield return x;
        Shot("09_lampu_mati", L(-2.2f, 1.65f, 2.0f), L(-4.4f, 1.2f, -.6f), 60); foreach (var x in Press(lever.GetComponent<XRSimpleInteractable>())) yield return x; yield return 1.2f; Check(tracker.Current == "order" && lever.lamps[0].enabled, "lamp on"); yield return 2f; Shot("10_lampu_nyala", L(-2.2f, 1.65f, 2.0f), L(-4.4f, 1.2f, -.6f), 60); yield return Quiet;

        // order
        foreach (var x in CaptionAt(6, "urutan tahap")) yield return x;
        var order = root.GetComponentInChildren<NurseryOrder>(); IEnumerable Put(string pot, int plinth) { Take(pots[pot]); yield return .3f; if (plinth == 1) { Step("plinth", 4, "pot in the hand"); Snap("06b_pot_di_tangan"); } hand.transform.position = order.slots[plinth].socket.transform.position + Vector3.up * .03f; yield return .4f; Drop(); yield return .5f; }
        foreach (var x in Put("Seedling", 0)) yield return x; Check(voice.LastId == "Wrong_OrderFirst", "wrong first pot explained"); yield return 2.5f; Check(!order.slots[0].socket.hasSelection, "wrong pot goes back");
        string[] names = { "Seed", "Sprout", "Seedling", "Young plant", "Flowering plant" }; for (int i = 0; i < 5; i++) { foreach (var x in Put(names[i], i)) yield return x; Check(order.slots[i].correct, names[i] + " on plinth " + (i + 1)); if (i == 2) Shot("11_menyusun_tahap", L(-2.6f, 1.55f, -3.4f), L(-4.5f, 1.05f, -1.3f), 58); }
        yield return .8f; Check(tracker.Current == "quiz", "order done"); var up = pots["Flowering plant"].transform; Check(Vector3.Angle(up.up, Vector3.up) < 3 && Mathf.Abs(up.position.y - order.slots[4].socket.attachTransform.position.y) < .02f, "pots stand straight on the plinths"); Shot("12_urutan_benar", L(-2.5f, 1.8f, .4f), L(-4.5f, 1.0f, -1.7f), 58); yield return 2f; Shot("13_akar_menyebar", L(-1.9f, 1.3f, -2.3f), L(.2f, 1.45f, .3f), 60); yield return Quiet;

        // the flower stays under the roof
        { var top = level.tank.stages[2].GetComponent<Renderer>().bounds.max.y - wing.position.y; Check(top < 3f, $"plant fits in the room ({top:F1} m high)"); }

        foreach (var x in Quiz1()) yield return x;
        foreach (var x in Part2()) yield return x;
        Check(voice.lines.All(l => l.text.Length > 0), "every line has a text");
    }

    // Footsteps: heard while walking, silent while standing and after a teleport. The small arrow points at the star.
    // test suara langkah
    static IEnumerable Walking()
    {
        var f = root.GetComponentInChildren<NurseryFootsteps>(); Check(f && f.steps.Length > 3 && f.steps.All(s => s), "footstep sounds are linked"); var rig = Camera.main.transform.root; var body = rig.GetComponentInChildren<CharacterController>(); body.enabled = false; var home = rig.position;
        rig.position = wing.TransformPoint(L(-1.6f, .1f, -8f)); yield return .5f; int n = f.Count; yield return 1f; Check(f.Count == n, "no footsteps while standing");
        float until = Time.time + 2.5f; while (Time.time < until) { rig.position += wing.TransformDirection(Vector3.forward) * 1.6f * Time.deltaTime; yield return 0f; } int walked = f.Count - n; Check(walked >= 4 && walked <= 8, $"footsteps while walking ({walked} in 4 m)");
        yield return .4f; n = f.Count; rig.position = home; yield return .5f; Check(f.Count == n, "no footstep after a teleport"); body.enabled = true;
        yield return .2f; Arrow("in the wing");
    }

    // buat ngecek teks quiz muat di kotaknya
    static void QuizFits(NurseryQuiz quiz)
    {
        var t = quiz.answerButtons[0].GetComponentInChildren<TMPro.TMP_Text>(); var bad = new List<string>();
        void Try(TMPro.TMP_Text box, string text) { string old = box.text; box.text = text; box.ForceMeshUpdate(); var b = box.textBounds.size; var r = box.rectTransform.rect.size; if (box.isTextOverflowing || b.x > r.x + 2 || b.y > r.y + 2) bad.Add(text); box.text = old; box.ForceMeshUpdate(); }
        foreach (var q in quiz.questions) { Try(quiz.questionText, q.text); Try(quiz.feedbackText, q.hint); foreach (var a in q.answers) Try(t, "A. " + a); }
        Check(bad.Count == 0, "all quiz texts fit in their boxes" + (bad.Count > 0 ? ", not: " + string.Join(" | ", bad) : ""));
    }

    // test quiz pertama
    static IEnumerable Quiz1()
    {
        foreach (var x in CaptionAt(7, "papan quiz")) yield return x;
        foreach (var x in Press(level.quizSign)) yield return x; var quiz = level.quiz; Check(quiz.gameObject.activeSelf, "quiz opens"); yield return .3f; quiz.answerButtons[0].onClick.Invoke(); yield return .3f; Check(quiz.feedbackText.text.StartsWith("Not quite"), "wrong answer gives a hint"); QuizFits(quiz); Shot("14_quiz", L(-1.7f, 1.65f, -4.5f), L(-2.45f, 1.7f, -6.3f), 50);
        foreach (int a in new[] { 1, 0, 2 }) { quiz.answerButtons[a].onClick.Invoke(); yield return 1.8f; }
        Check(tracker.Current == "climate" && tracker.DoneCount == 8, "part 1 done, part 2 starts"); yield return 1f; Shot("14b_babak_1_selesai", L(-1.2f, 1.65f, -4.6f), L(.1f, 2.0f, .3f), 66); yield return 6f; Check(!quiz.gameObject.activeSelf, "first quiz board closes");
        var board = root.Find("Signs/Task Board Easel 2").GetComponentInChildren<NurseryTaskBoard>(); Check(board.rows.All(r => r.label.transform.parent.gameObject.activeSelf == (r.part == 1)), "task board shows part 2");
    }

    // ---- the mouse, as a player on a laptop uses it
    static Vector3? aim; static bool press; static NurseryMouseMode mouse;
    // pura-pura jadi mouse player
    static void Mouse()
    {
        mouse = Object.FindFirstObjectByType<NurseryMouseMode>(); aim = null; press = false; if (!mouse) return;
        NurseryMouseMode.testInput = () =>
        {
            var now = new NurseryMouseMode.Inputs { press = press }; if (aim == null) return now; var cam = Camera.main.transform; var want = Quaternion.LookRotation(aim.Value - cam.position).eulerAngles; var e = cam.eulerAngles;
            now.look = new Vector2(Mathf.DeltaAngle(e.y, want.y), -Mathf.DeltaAngle(e.x, want.x)); return now;
        };
    }
    // buat ngambil barang pake mouse pura-pura
    static IEnumerable MouseTake(Component c) { press = false; aim = c.GetComponentInChildren<Collider>().bounds.center; yield return .4f; press = true; yield return .4f; var held = mouse.Hand.hasSelection ? mouse.Hand.interactablesSelected[0].transform : null; Check(held == c.transform, "mouse picks up " + c.name + (held && held != c.transform ? ", but got " + held.name : "")); }

    // The start: the player stands still in the hub, and walks to the star at the door and then to the Start sign with W, as a player on a laptop does.
    // Nothing in the hub points to this wing: the player is free to choose. Everything comes at the door, and goes again when the player leaves.
    // test jalan dari hub ke wing C
    static IEnumerator HubStart()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance; var cam = Camera.main.transform; var rig = cam.root; var body = rig.GetComponentInChildren<CharacterController>(); bool own = NurseryEntrance.HasHub;
        var m = root.GetComponentInChildren<NurseryMarker>(); var outline = root.GetComponentInChildren<NurseryOutline>(); var steps = root.GetComponentInChildren<NurseryFootsteps>(); Vector3 Me() => root.InverseTransformPoint(cam.position); void See(string n) => Shot("../16_Mulai_di_Hub/" + n, wing.InverseTransformPoint(cam.position), wing.InverseTransformPoint(cam.position + cam.forward), 75);
        string Signs() { var on = new List<string>(); if (m.arrow.gameObject.activeSelf) on.Add("star"); if (m.ring.gameObject.activeSelf) on.Add("ring"); if (m.GuideShown) on.Add("arrow"); if (Hud.canvas.enabled) on.Add("text"); if (outline.Drawn > 0) on.Add("outline"); if (voice.IsTalking) on.Add("voice"); return string.Join(", ", on); }
        void Free(string when) { var on = Signs(); Check(on == "", $"nothing points to Wing C {when} (at {Me():F1})" + (on == "" ? "" : ": " + on)); }
        var first = Me(); if (own) { Check(first.z < -11.5f && first.z > -21 && Mathf.Abs(first.x) < 5, "starts in the hub " + first.ToString("F1")); Check(Vector3.Angle(Vector3.ProjectOnPlane(cam.forward, Vector3.up), root.forward) < 8, "looks at the nursery"); Check(body && body.enabled, "player can walk at once"); } yield return 1.5f;
        Check((Me() - first).magnitude < .1f, "nothing moves the player"); Free("at the start"); See("01_mulai_di_hub");
        bool click = false; Vector2 go = default; Vector3 to = cam.position + cam.forward; Snap("20_hub"); yield return .1f; NurseryMouseMode.testInput = () => { var now = new NurseryMouseMode.Inputs { move = go, press = click }; var a = cam.eulerAngles; var w = Quaternion.LookRotation(to - cam.position).eulerAngles; now.look = new Vector2(Mathf.DeltaAngle(a.y, w.y), -Mathf.DeltaAngle(a.x, w.x)) * .2f; return now; };
        if (!own) { body.enabled = false; rig.position += root.TransformPoint(new Vector3(0, .01f, -13.4f)) - new Vector3(cam.position.x, rig.position.y, cam.position.z); body.enabled = true; yield return .5f; }
        foreach (var (n, side) in new[] { ("left", -3f), ("right", 3f) }) { to = cam.position + root.right * side; yield return .8f; Free("while looking " + n + " in the hub"); }
        // to the door
        var doorway = root.TransformPoint(new Vector3(.05f, 1.6f, -9.9f)); to = doorway; yield return .8f; float t0 = Time.time; string early = ""; go = Vector2.up; while (!Hud.Here && Time.time < t0 + 12) { if (Me().z < -11f && Signs() != "") early = Signs(); yield return 0f; }
        Check(Hud.Here && early == "", $"walks to the door in {Time.time - t0:F1} s, the signs wait until then ({Me().z:F2})" + early); yield return .1f; Check(m.arrow.localScale.x < .9f * m.spots[0].localScale.x, "star grows, it does not pop up"); yield return .5f; go = default; yield return .3f;
        Check(m.arrow.gameObject.activeSelf && (m.arrow.position - m.spots[0].position).magnitude < .1f, "star is at the Start sign"); Check(m.GuideShown && Hud.canvas.enabled && Hud.taskGroup.alpha > .95f, "arrow and task are there inside"); Step("Start sign", 1, "inside the door"); See("02_di_pintu"); Snap("20b_di_pintu"); yield return .1f;
        to = cam.position - root.forward * 3; yield return 1.2f; Arrow("behind the player"); to = cam.position + root.right * 3; yield return 1.2f; Arrow("beside the player"); to = cam.position + root.right * 2 + Vector3.up * 1.5f; yield return 1f; Arrow("while looking up"); NurseryHud.testHeadset = true; to = m.spots[0].position; yield return 1.5f; Check(Hud.InHeadset && Vector3.Distance(Hud.transform.position, cam.position) < 1.6f && Vector3.Angle(Hud.transform.position - cam.position, cam.forward) < 10, "headset: the texts float in front of the player"); Snap("23_mode_headset"); yield return .2f; NurseryHud.testHeadset = false; yield return .3f; Check(!Hud.InHeadset, "laptop: the texts are fixed to the screen");
        var stand = m.spots[0].GetChild(0); to = stand.position + Vector3.up * 1.6f; yield return .8f; t0 = Time.time; go = Vector2.up;
        float Far() { var d = Me() - root.InverseTransformPoint(stand.position); d.y = 0; return d.magnitude; } while (Far() > .3f && Time.time < t0 + 12) yield return 0f; go = default;
        string By() => ", stopped at " + Me().ToString("F2") + " by " + string.Join(", ", Physics.OverlapCapsule(body.transform.position + Vector3.up * .1f, body.transform.position + Vector3.up * 1.6f, body.radius + .12f, ~0, QueryTriggerInteraction.Ignore).Where(c => c != body).Select(c => c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name).Distinct()); bool there = Far() <= .3f; Check(there, $"walks through the door to the ring in {Time.time - t0:F1} s" + (there ? "" : By()));
        Check(steps.Count > 3, $"footsteps heard on the way ({steps.Count})"); to = level.startSign.GetComponentInChildren<Collider>().bounds.center; yield return .6f; See("03_papan_start"); click = true; yield return .4f; click = false; yield return .3f; Check(voice.LastId == "Welcome", "Start begins the welcome"); yield return .5f; Snap("24_setelah_start");
        // and out again, in the middle of the level. In the shared scene the team's gate keeps the player in until the wing is done.
        var gate = Object.FindObjectsByType<WingGate>(FindObjectsSortMode.None).FirstOrDefault(x => x.wingId == "C"); if (gate && gate.blocker && gate.blocker.enabled) { Check(m.arrow.gameObject.activeSelf && Hud.canvas.enabled, "the hub's gate is closed: the signs stay while the level goes on"); NurseryMouseMode.testInput = null; yield break; }
        to = doorway; yield return 1f; go = Vector2.up; t0 = Time.time; while (Me().z > -9.9f && Time.time < t0 + 12) yield return 0f; to = root.TransformPoint(new Vector3(0, 1.6f, -14)); while (Me().z > -13f && Time.time < t0 + 20) yield return 0f; there = Me().z <= -13f; Check(there, $"walks out to the hub in {Time.time - t0:F1} s" + (there ? "" : By())); go = default; yield return 1f; Free("back in the hub"); Snap("25_keluar_ke_hub"); yield return .1f;
        to = doorway; yield return 1f; go = Vector2.up; t0 = Time.time; while (Me().z < -9.9f && Time.time < t0 + 12) yield return 0f; go = default; yield return 1f; Check(m.arrow.gameObject.activeSelf && Hud.canvas.enabled && tracker.Current == "seed", "comes back: the level goes on where it was");
        if (own) foreach (var (n, d) in new[] { ("left", Vector3.left), ("back", Vector3.back), ("right", Vector3.right) }) Check(Physics.Raycast(root.TransformPoint(new Vector3(n == "back" ? 3 : 0, 1.2f, -13)), root.TransformDirection(d), 11, ~0, QueryTriggerInteraction.Ignore), "hub is closed on the " + n);
        NurseryMouseMode.testInput = null;
    }

    // test ngambil biji di pinggir laci
    static IEnumerable Edges(Dictionary<string, NurserySeed> seeds)
    {
        // the edge of the pile works too: point at the corners with the mouse, as a player does. A corner behind the front of the drawer, or less than 1 cm beside it, does not count.
        hand.transform.position = root.position + Vector3.up * 3; Mouse(); var eye = Camera.main.transform;
        foreach (var s in seeds.Values)
        {
            var pile = root.Find("Station 1 Choose/" + s.kind + " Seeds"); var im = s.GetComponent<XRGrabInteractable>(); float worst = 0; int seen = 0; string why = "";
            foreach (var c in new[] { L(.09f, 0, .16f), L(-.09f, 0, .16f), L(.09f, 0, -.16f), L(-.09f, 0, -.16f) })
            {
                var p = pile.TransformPoint(c); p.y = s.home.position.y; var d = p - eye.position; aim = p; yield return seen == 0 ? 1.2f : .6f;      // the first corner of a drawer needs a longer turn of the head
                string front = ""; foreach (var o in new[] { Vector3.zero, eye.right, -eye.right, eye.up, -eye.up }) if (Physics.Raycast(eye.position, d + o * .01f, out var h, d.magnitude + .2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !im.colliders.Contains(h.collider)) front = h.collider.name;
                if (front != "") { why += $" [corner {c.x},{c.z} behind {front}]"; continue; }
                seen++; float off = Vector3.Distance(s.transform.position, p); if (!im.isHovered) off = 9; worst = Mathf.Max(worst, off); if (off > .05f) why += $" [corner {c.x},{c.z}: hovered {im.isHovered}, {off * 100:F0} cm off, view {Vector3.Angle(eye.forward, d):F1} deg away, looks at {(Physics.Raycast(eye.position, eye.forward, out var g, 5, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? g.collider.name + "/" + g.collider.transform.parent?.name : "nothing")}, ray {Vector3.Angle(eye.forward, mouse.Hand.transform.forward):F1} deg from view, hovers {string.Join("+", mouse.Hand.interactablesHovered.Select(i => i.transform.name))}, hand ray meets {(mouse.Hand.TryGetCurrent3DRaycastHit(out var q) ? q.collider.name + "/" + q.collider.transform.parent?.name + " at " + q.distance.ToString("F2") : "nothing")}, screen {(mouse.Hand.TryGetCurrentUIRaycastResult(out var u) && u.isValid ? u.gameObject.name + "/" + u.gameObject.transform.parent?.name : "none")}, manager knows it {(q.collider && mouse.Hand.interactionManager.TryGetInteractableForCollider(q.collider, out var who) ? who.transform.name : "no")}]";
            }
            Check(worst < .05f && seen >= 2, $"{s.kind}: {seen} of 4 corners can be seen, and the seed comes to all of them ({worst * 100:F1} cm){why}");
        }
        aim = root.Find("Station 1 Choose/Pea Seeds").TransformPoint(L(.09f, 0, -.16f)); yield return 1.2f; press = true; yield return .4f; Check(mouse.Hand.hasSelection && mouse.Hand.interactablesSelected[0].transform == seeds["Pea"].transform, "a pea can be taken at the edge of its drawer"); press = false; yield return 2f; NurseryMouseMode.testInput = null; aim = null;
    }

    // The star must not cover a text, seen from its ring and from further back.
    // buat ngecek bintangnya ga nutupin tulisan
    static IEnumerable Stars(bool photos)
    {
        var m = root.GetComponentInChildren<NurseryMarker>(); var texts = root.GetComponentsInChildren<TMPro.TMP_Text>().Where(x => x.text.Trim() != "" && !x.transform.IsChildOf(voice.hud.transform)).ToArray();
        foreach (var spot in m.spots.Where(x => x.name == "Spot seed"))      // the other stations later
        {
            var bad = new List<string>(); var star = m.arrow.GetComponent<MeshFilter>().sharedMesh.bounds; var stand = spot.GetChild(0).position; var away = Vector3.ProjectOnPlane(stand - spot.position, Vector3.up).normalized;
            foreach (float back in new[] { 0f, .6f, 1.2f, 2.5f })
            {
                var eye = stand + away * back + Vector3.up * 1.6f; var turn = Quaternion.Inverse(Quaternion.LookRotation(spot.position - eye)); float k = m.arrow.lossyScale.y;
                Rect On(IEnumerable<Vector3> ps, out float near) { near = 1e9f; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var p in ps) { var q = turn * (p - eye); near = Mathf.Min(near, q.z); if (q.z < .05f) continue; x0 = Mathf.Min(x0, q.x / q.z); x1 = Mathf.Max(x1, q.x / q.z); y0 = Mathf.Min(y0, q.y / q.z); y1 = Mathf.Max(y1, q.y / q.z); } return Rect.MinMaxRect(x0, y0, x1, y1); }
                var side = Vector3.Cross(Vector3.up, away) * star.extents.x * k; var low = spot.position + Vector3.up * star.min.y * k; var high = spot.position + Vector3.up * star.max.y * k; var mine = On(new[] { low - side, low + side, high - side, high + side }, out float mineAt);
                foreach (var x in texts) { if (Vector3.Dot(x.transform.forward, x.transform.position - eye) < 0) continue; var b = x.textBounds; var his = On(new[] { V3(b.min.x, b.min.y), V3(b.max.x, b.min.y), V3(b.min.x, b.max.y), V3(b.max.x, b.max.y) }.Select(x.transform.TransformPoint), out float at); if (at > mineAt && his.Overlaps(mine) && (x.transform.position - eye).magnitude < 7) bad.Add($"'{x.text.Split('\n')[0]}' from {back:F1} m back"); }
                if (photos && back < 2) { m.enabled = false; m.arrow.gameObject.SetActive(true); m.arrow.position = spot.position; yield return .1f; Shoot("DIAG/star/" + spot.name.Replace(" ", "_") + "_" + back.ToString("F0"), wing.InverseTransformPoint(eye), wing.InverseTransformPoint(Vector3.Lerp(spot.position, eye + (spot.position - eye).normalized, .1f)), 60); }
            }
            Check(bad.Count == 0, $"star of {spot.name} covers no text" + (bad.Count > 0 ? ", but: " + string.Join(" | ", bad.Distinct()) : ""));
        }
        m.enabled = true;
    }
    // singkatan juga, tapi z-nya 0
    static Vector3 V3(float x, float y) => new Vector3(x, y, 0);
    // Every station for a moment, without playing it: the task on the screen, the outlines, and what they become when something is in the hand.
    // test tulisan di tiap station
    static IEnumerator OnlyScreens()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); hand.transform.position = root.position + Vector3.up * 5; yield return .6f; StoryFits(); Mouse(); lookAtTargets = true;
        IEnumerable InHand(Component c, string says, int least, string what) { Take(c); hand.transform.position = Camera.main.transform.position + Camera.main.transform.TransformDirection(new Vector3(.32f, -.3f, .9f)); yield return .3f; LookAtTargets(); yield return .7f; Step(says, least, what); Snap("hand_" + what.Replace(" ", "_")); yield return .15f; Drop(); hand.transform.position = root.position + Vector3.up * 5; yield return .2f; }
        foreach (var x in CaptionAt(0, "start")) yield return x; level.Begin(); yield return .4f; Check(Steps.TaskId == "seed" && Hud.storyText.text.Contains("Welcome"), "task changes at once, also while the story is told");
        foreach (var x in CaptionAt(1, "drawers")) yield return x; Check(Steps.Targets.Count >= 3, "all three drawers have an outline"); foreach (var d in root.GetComponentsInChildren<NurseryDrawer>(true)) foreach (var x in Press(d.GetComponent<XRSimpleInteractable>())) yield return x; yield return 1.6f; LookAtTargets(); yield return .5f; var seeds = Object.FindObjectsByType<NurserySeed>(FindObjectsSortMode.None); Check(seeds.All(s => Steps.Targets.Contains(s.GetComponent<Renderer>())), "all three seeds have an outline"); Snap("01b_seeds"); yield return .15f;
        var right = seeds.First(s => s.kind == "Sunflower"); Take(right); yield return .4f; Drop(); hand.transform.position = root.position + Vector3.up * 5; yield return 1.5f; foreach (var x in CaptionAt(2, "soil")) yield return x; Check(level.soils.All(s => Steps.Targets.Contains(s.box.GetComponent<Renderer>())), "all three soils have an outline");
        foreach (var x in Press(level.soils.First(s => s.kind == "Potting mix").box)) yield return x; yield return 1f; foreach (var x in CaptionAt(3, "dish", level.seedDish.position)) yield return x; Stand(3); foreach (var x in InHand(right, "cup beside", 1, "seed")) yield return x;
        tracker.Complete("plant"); var water = root.GetComponentInChildren<NurseryWater>(); yield return .3f; foreach (var x in CaptionAt(4, "can")) yield return x; Stand(4, water.funnel.position); foreach (var x in InHand(water.can, "brass funnel", 1, "can")) yield return x;
        while (water.Amount <= water.greenTo + .03f) { water.Pour(.1f); yield return 0f; } yield return .5f; LookAtTargets(); yield return .4f; Step("drain valve", 1, "after too much water"); Snap("04c_flood"); yield return .15f; Check(voice.ShownId == "Wrong_Flooded" && Hud.warning.activeSelf, "flood is explained at the bottom");
        tracker.Complete("water"); foreach (var x in CaptionAt(5, "lever")) yield return x; tracker.Complete("lamp"); foreach (var x in CaptionAt(6, "stages")) yield return x; var orders = root.GetComponentsInChildren<NurseryOrder>(); var o = orders.First(x => x.task != "delivery"); Check(o.Pots.Length == 5 && o.Pots.All(p => Steps.Targets.Any(x => x.transform.IsChildOf(p.transform))), "all five pots have an outline"); foreach (var x in InHand(o.Pots[0], "right plinth", 5, "stage")) yield return x;
        tracker.Complete("order"); foreach (var x in CaptionAt(7, "quiz")) yield return x; foreach (var x in Press(level.quizSign)) yield return x; aim = level.quiz.transform.position; NurseryVoice.Say("Right_Order"); yield return .8f; Step("three questions", 0, "quiz is open"); Snap("07b_quiz_open"); yield return .15f; level.quiz.gameObject.SetActive(false); tracker.Complete("quiz"); var clim = root.GetComponentInChildren<NurseryClimate>(); foreach (var x in CaptionAt(8, "crank", clim.wheel.position)) yield return x;
        tracker.Complete("climate"); var trowel = root.GetComponentInChildren<NurseryTrowel>(); foreach (var x in CaptionAt(9, "trowel", trowel.pots[0].position)) yield return x; foreach (var x in InHand(trowel, "still on a seedling", 9, "trowel")) yield return x;
        tracker.Complete("repot"); var doctor = root.GetComponentInChildren<NurseryDoctor>(); foreach (var x in CaptionAt(10, "cures", doctor.cures[1].transform.position)) yield return x; Check(doctor.cures.All(c => Steps.Targets.Any(x => x.transform.IsChildOf(c.transform))), "all three cures have an outline"); Stand(10, doctor.patients[1].top.position); foreach (var x in InHand(doctor.cures.First(c => c.kind == "Water"), "over the plant", 3, "cure")) yield return x;
        yield return 1f; var light = doctor.cures.First(c => c.kind == "Light"); Take(light); yield return .1f; hand.transform.position += doctor.patients[1].top.position - light.tip.position; yield return (System.Func<bool>)(() => doctor.patients[1].cured); Drop(); hand.transform.position = root.position + Vector3.up * 5; yield return 3.5f; var pale = doctor.patients[1]; var leaf = pale.healthy.transform.GetChild(0).GetComponent<Renderer>().bounds; var bulb = pale.extra.transform.Find("Bulb").GetComponent<Renderer>().bounds; Check(leaf.max.y < bulb.min.y - .02f, $"plant fits under its lamp ({(bulb.min.y - leaf.max.y) * 100:F0} cm free)"); Shot("28b_tanaman_dan_lampu", L(-3.4f, 1.6f, 5.0f), L(-4.57f, 1.15f, 4.8f), 52);
        tracker.Complete("doctor"); var last = orders.First(x => x.task == "delivery"); foreach (var x in CaptionAt(11, "orders", last.slots[1].socket.transform.position)) yield return x; Check(last.Pots.Length == 5 && last.Pots.All(p => Steps.Targets.Any(x => x.transform.IsChildOf(p.transform))), "all five plants have an outline"); Stand(11, last.slots[1].socket.transform.position); foreach (var x in InHand(last.Pots[1], "under the card", 3, "plant")) yield return x;
        tracker.Complete("delivery"); foreach (var x in CaptionAt(12, "last quiz", level.quizSign2.transform.position)) yield return x; tracker.Complete("quiz2"); yield return 1f; Check(Hud.taskGroup.alpha < .05f && Steps.Targets.Count == 0, "no task and no outline after the end"); lookAtTargets = false; NurseryMouseMode.testInput = null;
    }
    // A player who does not wait: what is heard has to fit what happens and what can be read, in every frame.
    // buat buang hitungan kayak (1 of 3) dari teks
    static string Bare(string s) => System.Text.RegularExpressions.Regex.Replace(s, @" \(\d of \d\)", "");
    // test suaranya cocok sama tulisan
    static IEnumerator OnlyVoice()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); void Away() { Drop(); hand.transform.position = root.position + Vector3.up * 5; } Away();
        float t0 = Time.time; string last = ""; int wrong = 0; float bad = 0; var heard = new List<string>();
        void Watch()
        {
            var clip = voice.source.isPlaying ? voice.source.clip.name : ""; if (clip != last) { Log($"  {Time.time - t0:F1} s  {(clip == "" ? "(quiet)" : clip)}   task: {Steps.Id}"); last = clip; if (clip != "") heard.Add(clip); }
            bool ok = clip == "" || (voice.ShownId == clip ? Hud.storyText.text == "\"" + voice.lines.Find(l => l.id == clip).text + "\"" : clip == Steps.Id && Bare(Hud.taskText.text) == voice.lines.Find(l => l.id == clip).text);
            bad = ok ? 0 : bad + Time.deltaTime; if (bad > .3f) { wrong++; bad = -99; Log($"  out of step: hears {clip}, reads {voice.ShownId} / {Steps.Id}"); }
        }
        IEnumerable For(float s) { float end = Time.time + s; while (Time.time < end) { Watch(); yield return 0f; } }
        IEnumerable Until(string id, float most) { float end = Time.time + most; while (Time.time < end && !(voice.source.isPlaying && voice.source.clip.name == id)) { Watch(); yield return 0f; } Check(voice.source.isPlaying && voice.source.clip.name == id, "hears " + id); }
        Stand(0); foreach (var x in Until("Do_Start", 3)) yield return x; foreach (var x in For(.8f)) yield return x; level.Begin(); foreach (var x in Until("Welcome", 1)) yield return x; foreach (var x in Until("Do_Seed", 12)) yield return x;
        foreach (var d in root.GetComponentsInChildren<NurseryDrawer>(true)) foreach (var x in Press(d.GetComponent<XRSimpleInteractable>())) yield return x; foreach (var x in For(1.6f)) yield return x; var seeds = Object.FindObjectsByType<NurserySeed>(FindObjectsSortMode.None);
        Take(seeds.First(s => s.kind == "Pea")); foreach (var x in Until("Wrong_Pea", 1)) yield return x; foreach (var x in For(.8f)) yield return x; Away(); foreach (var x in For(.7f)) yield return x; var seed = seeds.First(s => s.kind == "Sunflower"); Take(seed); foreach (var x in Until("Right_Seed", 1)) yield return x; foreach (var x in For(.6f)) yield return x; Away(); foreach (var x in For(1.2f)) yield return x;
        level.soils.First(s => s.kind == "Potting mix").box.transform.GetComponent<XRSimpleInteractable>(); foreach (var x in Press(level.soils.First(s => s.kind == "Potting mix").box)) yield return x; foreach (var x in Until("Right_Soil", 1)) yield return x; foreach (var x in For(1f)) yield return x; Away();
        Take(seed); foreach (var x in For(.4f)) yield return x; Check(voice.ShownId == "" , "the soil story stops when the seed is taken"); foreach (var x in Until("Do_SeedDrop", 3)) yield return x; hand.transform.position = level.seedLift.transform.position + Vector3.up * .06f; foreach (var x in For(.4f)) yield return x; Away(); foreach (var x in Until("Right_Plant", 8)) yield return x;
        var water = root.GetComponentInChildren<NurseryWater>(); Take(water.can); foreach (var x in Until("Do_Pour", 12)) yield return x; void Fill(float to) { while (water.Amount < to) water.Pour(.05f); }
        float a = water.Amount; while (water.Amount < water.greenFrom + .02f) { water.Pour(Time.deltaTime); Watch(); yield return 0f; } foreach (var x in Until("Do_StopPouring", .5f)) yield return x; Fill(water.greenTo + .03f); foreach (var x in Until("Wrong_Flooded", .5f)) yield return x; foreach (var x in For(.8f)) yield return x; water.Drain(); foreach (var x in For(.5f)) yield return x; Check(voice.ShownId == "", "the flood warning stops when the valve is turned"); foreach (var x in Until("Water_Drained", 3)) yield return x;
        Fill(.6f); foreach (var x in Until("Right_Water", 4)) yield return x; Away(); foreach (var x in For(1f)) yield return x; level.LampOn(); foreach (var x in Until("Right_Lamp", .5f)) yield return x; foreach (var x in For(1f)) yield return x;
        var pot = root.GetComponentsInChildren<NurseryOrder>().First(o => o.task != "delivery").Pots[0]; Take(pot); foreach (var x in For(.4f)) yield return x; Check(voice.ShownId == "", "the lamp story stops when a pot is taken"); foreach (var x in Until("Do_StagePut", 3)) yield return x; Away(); level.OrderDone(); foreach (var x in Until("Right_Order", .5f)) yield return x; level.OpenQuiz(); foreach (var x in For(.4f)) yield return x; Check(voice.ShownId == "", "the order story stops when the quiz opens"); foreach (var x in Until("Do_Answer", 3)) yield return x;
        Check(wrong == 0, "the voice always fits the text on the screen"); Check(voice.lines.All(l => l.clip), "every line has a voice" + string.Join(", ", voice.lines.Where(l => !l.clip).Select(l => " " + l.id))); foreach (var l in voice.lines) if (l.text.Length == 0) Check(false, l.id + " has no text");
    }
    // test bintangnya aja
    static IEnumerator OnlyStars() { wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance; yield return .5f; foreach (var x in Stars(true)) yield return x; }

    // Growth stage 4 comes from the table right in front of plinth 4: held in front of it, it only looks as if it is there. And what both quiz boards look like.
    // test potnya aja
    static IEnumerator OnlyPots()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance; NurseryHud.testHeadset = true;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); void Away() { Drop(); hand.transform.position = root.position + Vector3.up * 5; } Away(); yield return .6f;
        level.Begin(); foreach (var t in new[] { "seed", "soil", "plant", "water", "lamp" }) tracker.Complete(t); yield return .3f; Check(tracker.Current == "order", "at the growth stages");
        var o = root.GetComponentsInChildren<NurseryOrder>().First(x => x.task != "delivery"); Transform At(int i) => o.slots[i].socket.attachTransform; var pots = o.Pots.ToDictionary(x => x.GetComponent<NameTag>().tagId); Stand(6, At(3).position); yield return .4f;
        IEnumerable Put(string pot, Vector3 to) { Take(pots[pot]); yield return .3f; hand.transform.position = to; yield return .4f; Away(); yield return 1.2f; }
        o.helps = false; foreach (var (pot, i) in new[] { ("Seed", 0), ("Sprout", 1), ("Seedling", 2), ("Flowering plant", 4) }) { foreach (var x in Put(pot, At(i).position + Vector3.up * .03f)) yield return x; Check(o.slots[i].correct, pot + " stands on " + (i + 1)); }
        Vector3 Eye() => Camera.main.transform.position; Vector3 InFront(int i) => Vector3.Lerp(At(i).position + Vector3.up * .14f, Eye(), .3f) - Vector3.up * .14f;
        var home = pots["Young plant"].transform.position; Log($"plinth 4 is {Vector3.Distance(home, At(3).position):F2} m from its pot's place on the table; held {Vector3.Distance(InFront(3), At(3).position):F2} m in front of it");
        foreach (var x in Put("Young plant", InFront(3))) yield return x; Check(!o.slots[3].correct && Vector3.Distance(pots["Young plant"].transform.position, home) < .02f, "without help: looks right, but goes back to the table");
        foreach (var x in Put("Seed", root.position + Vector3.up * 3)) yield return x; Check(!o.slots[0].correct, "seed taken off again"); foreach (var x in Put("Young plant", At(3).position + Vector3.up * .03f)) yield return x; Check(o.slots[3].correct, "without help: exactly on plinth 4 it stays, next to the flower");
        foreach (var x in Put("Young plant", root.position + Vector3.up * 3)) yield return x; Check(!o.slots[3].correct, "young plant taken off again"); o.helps = true;
        foreach (var x in Put("Young plant", home + Vector3.up * .1f)) yield return x; Check(!pots["Young plant"].isSelected, "with help: let go over the table, it stays on the table");
        foreach (var x in Put("Young plant", InFront(3))) yield return x; Check(o.slots[3].correct && Vector3.Distance(pots["Young plant"].transform.position, At(3).position) < .02f, "with help: it goes on plinth 4"); Snap("pot4");
        yield return .1f; foreach (var x in Put("Seed", InFront(0))) yield return x; Check(o.slots[0].correct && tracker.Current == "quiz", "with help: plinth 1 too, and all five are done");
        foreach (var (q, sign, name) in new[] { (level.quiz, level.quizSign, "part 1"), (level.quiz2, level.quizSign2, "level 3") })
        {
            if (q == level.quiz2) foreach (var t in new[] { "climate", "repot", "doctor", "delivery" }) tracker.Complete(t);
            foreach (var x in Press(sign)) yield return x; Check(q.gameObject.activeSelf, name + " quiz opens"); var c = q.transform; Vector3 P(float back) => wing.InverseTransformPoint(c.position - c.forward * back);
            for (int i = 0; i < q.questions.Length; i++)
            {
                int right = q.questions[i].correctIndex; if (i == 1) { q.Answer((right + 1) % 3); yield return .2f; Check(q.hintTag.activeSelf && !q.rightTag.activeSelf && q.feedbackText.text != "", "a hint after a wrong answer"); }
                q.Answer(right); yield return .3f; Check(q.rightTag.activeSelf && !q.hintTag.activeSelf && q.feedbackText.text == "", "the plate Correct!"); if (i == 0) Shoot("DIAG/papan/correct_" + (q == level.quiz ? 1 : 2), P(1.15f), P(0), 60); yield return 1.6f;
            }
            Check(q.endBoard.activeSelf && !q.hintRow.activeSelf && q.endScore.text == "2 / 3" && q.endTicks[0].sprite == q.tickOn && q.endTicks[1].sprite == q.tickOff && q.endTicks[2].sprite == q.tickOn, name + " result: " + q.endScore.text); Shoot("DIAG/papan/complete_" + (q == level.quiz ? 1 : 2), P(1.15f), P(0), 60); yield return .5f;
        }
        NurseryHud.testHeadset = false;
    }
    // test lacinya aja
    static IEnumerator OnlyDrawers()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); yield return .5f;
        foreach (var x in Press(level.startSign.GetComponent<XRBaseInteractable>())) yield return x; yield return 1f; var drawers = root.GetComponentsInChildren<NurseryDrawer>(true); foreach (var d in drawers) d.Open(); yield return 2f; Stand(1); yield return .5f;
        foreach (var x in Edges(Object.FindObjectsByType<NurserySeed>(FindObjectsSortMode.None).ToDictionary(s => s.kind))) yield return x;
    }

    // langsung lompat ke part 2
    static IEnumerator OnlyPart2()
    {
        wing = FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); yield return .5f;
        var clim = root.GetComponentInChildren<NurseryClimate>(); clim.Turn(); yield return .2f; Check(clim.Notch == 0 && voice.LastId == "Do_Start", "crank too early: stays closed and says what to do");
        foreach (var id in new[] { "welcome", "seed", "soil", "plant", "water", "lamp", "order" }) tracker.Complete(id); level.tank.FillSoil(); level.tank.Grow(2, .85f); NurseryVoice.Say("Right_Order"); yield return 3f;
        foreach (var x in Walking()) yield return x;
        foreach (var x in Quiz1()) yield return x;
        foreach (var x in Part2()) yield return x;
    }

    // test semua task part 2
    static IEnumerable Part2()
    {
        var clim = root.GetComponentInChildren<NurseryClimate>(); var spray = clim.spray; var trowel = root.GetComponentInChildren<NurseryTrowel>(); var doctor = root.GetComponentInChildren<NurseryDoctor>(); var marker = root.GetComponentInChildren<NurseryMarker>();
        var order = root.GetComponentsInChildren<NurseryOrder>().First(o => o.task == "delivery"); var pots = order.GetComponentsInChildren<NameTag>().ToDictionary(p => p.tagId);
        Mouse(); Check(mouse, "mouse mode is on"); Reach("crank", 8, clim.crank); Reach("trowel", 9, trowel); foreach (var c in doctor.cures) Reach(c.name, 10, c); foreach (var p in pots.Values) Reach(p.tagId, 11, p); Reach("last quiz sign", 12, level.quizSign2);

        // 5 air
        foreach (var x in CaptionAt(8, "engkol jendela", clim.wheel.position)) yield return x; var shut = clim.window.rotation;
        Shot("20_udara_panas", L(-3.7f, 1.65f, 6.5f), L(-5.9f, 1.75f, 7.4f), 72);
        for (int i = 0; i < 3; i++) { foreach (var x in Press(clim.crank)) yield return x; yield return 1f; } yield return (System.Func<bool>)(() => clim.Temperature < 19); yield return .2f; Check(clim.Notch == 3 && voice.LastId == "Wrong_TooCold", "window too far open is explained");
        foreach (var x in Press(clim.crank)) yield return x; yield return 1f; yield return (System.Func<bool>)(() => clim.TempRight); yield return .3f; Check(clim.Notch == 2 && Quaternion.Angle(shut, clim.window.rotation) > 30, $"window is open ({Quaternion.Angle(shut, clim.window.rotation):F0} degrees)"); Check(marker.focus == clim.bottleSpot, "marker goes to the spray bottle"); Shot("21_jendela_terbuka", L(-2.6f, 1.6f, 7.0f), L(-6f, 2.1f, 5.6f), 70);
        Reach("spray bottle", 8, spray);
        { var cam = Camera.main.transform; void To(Vector3 p) { var body = Object.FindFirstObjectByType<CharacterController>(); body.enabled = false; body.transform.position = wing.TransformPoint(p); body.enabled = true; }
          To(L(-1.45f, .13f, 7.35f)); yield return .3f; foreach (var x in MouseTake(spray)) yield return x; To(L(.4f, .13f, 5.4f)); aim = wing.TransformPoint(L(-.95f, 1.4f, 5f)); yield return .8f; Check(spray.Misting, "bottle sprays over the plants"); Shot("22_semprot", L(1.2f, 1.6f, 6.7f), L(-.8f, 1.25f, 4.9f), 60);
          yield return (System.Func<bool>)(() => clim.Humidity > 80); yield return .1f; Check(voice.LastId == "Wrong_TooDamp", "too damp is explained"); aim = wing.TransformPoint(L(.45f, 1.6f, 2.5f)); yield return .4f; Check(!spray.Misting, "no mist away from the plants"); press = false; }
        yield return (System.Func<bool>)(() => tracker.Current == "repot"); Check(tracker.Current == "repot" && clim.TempRight && clim.HumidRight, $"air is right ({clim.Temperature:F0} C, {clim.Humidity:F0} %)"); yield return Quiet;

        // 6 repot
        foreach (var x in CaptionAt(9, "pindah bibit", trowel.pots[0].position)) yield return x; Shot("23_bibit_sesak", L(-2.4f, 1.6f, 4.4f), L(-1.2f, 1.0f, 4.7f), 60); Mouse(); foreach (var x in MouseTake(trowel)) yield return x;
        for (int i = 0; i < 3; i++)
        {
            if (i == 1) { Step("still on a seedling", 9, "trowel in the hand"); Snap("09b_sekop_di_tangan"); } var s = trowel.seedlings[i * 2]; aim = s.position; yield return 1.6f; Check(trowel.Carried, "trowel lifts a seedling"); if (i == 1) { Step("empty pot", 2, "seedling on the trowel"); Snap("09c_bibit_di_sekop"); } if (i == 1) Shot("24_sekop_bibit", L(-2.2f, 1.6f, 5.2f), L(-1.2f, 1.05f, 4.8f), 52);
            aim = trowel.pots[i].position; yield return .9f; Check(trowel.Planted == i + 1 && trowel.IsFull(trowel.pots[i]), $"seedling {i + 1} planted"); yield return .3f;
        }
        press = false; yield return 2f; Check(tracker.Current == "doctor", "repotting done"); Shot("25_bibit_lega", L(-2.4f, 1.6f, 5.4f), L(-1.2f, 1.0f, 5.1f), 60); yield return Quiet;

        // 7 doctor: a wrong cure first
        foreach (var x in CaptionAt(10, "dokter tanaman", doctor.patients[1].top.position)) yield return x; Shot("26_tanaman_sakit", L(-3.0f, 1.55f, 4.76f), L(-4.5f, .95f, 4.76f), 62); Mouse();
        NurseryCure Cure(string k) => doctor.cures.First(c => c.kind == k); foreach (var x in MouseTake(Cure("Water"))) yield return x; Step("over the plant", 3, "cure in the hand"); aim = doctor.patients[1].top.position; yield return 1f; Check(voice.LastId == "Wrong_Pale" && !doctor.patients[1].cured, "water does not help the pale plant");
        aim = doctor.patients[0].top.position; yield return 1f; Check(doctor.patients[0].cured && voice.LastId == "Right_Wilted", "water helps the dry plant"); Shot("27_beri_air", L(-3.1f, 1.45f, 4.3f), L(-4.5f, 1.0f, 4.35f), 50); press = false; yield return 1.2f;
        foreach (var x in MouseTake(Cure("Light"))) yield return x; aim = doctor.patients[1].top.position; yield return 1f; Check(doctor.patients[1].cured, "light helps the pale plant"); press = false; yield return 1f;
        foreach (var x in MouseTake(Cure("Soil"))) yield return x; aim = doctor.patients[2].top.position; yield return 1f; Check(doctor.patients[2].cured && tracker.Current == "delivery", "dry soil helps the wet plant"); press = false; yield return 2.4f; Check(doctor.patients.All(p => p.healthy.activeSelf && !p.sick.activeSelf), "all plants look healthy"); { var pale = doctor.patients[1]; var leaf = pale.healthy.transform.GetChild(0).GetComponent<Renderer>().bounds; var bulb = pale.extra.transform.Find("Bulb").GetComponent<Renderer>().bounds; Check(leaf.max.y < bulb.min.y - .02f, $"plant fits under its lamp ({(bulb.min.y - leaf.max.y) * 100:F0} cm free)"); Shot("28b_tanaman_dan_lampu", L(-3.5f, 1.5f, 4.95f), L(-4.57f, 1.05f, 4.8f), 52); } Shot("28_tanaman_sembuh", L(-3.0f, 1.55f, 4.76f), L(-4.5f, .95f, 4.76f), 62); yield return Quiet;

        // 8 orders
        foreach (var x in CaptionAt(11, "pesanan", order.slots[1].socket.transform.position)) yield return x; aim = null; IEnumerable Put(string pot, int slot) { Take(pots[pot]); yield return .3f; if (slot == 1) Step("under the card", 2, "plant in the hand"); hand.transform.position = order.slots[slot].socket.transform.position + Vector3.up * .03f; yield return .4f; Drop(); yield return .6f; }
        foreach (var x in Put("Faded flower", 0)) yield return x; Check(voice.LastId == "Wrong_Delivery", "wrong plant explained"); yield return 2.5f; Check(!order.slots[0].socket.hasSelection, "wrong plant goes back");
        for (int i = 0; i < 3; i++) { foreach (var x in Put(order.slots[i].expectedId, i)) yield return x; Check(order.slots[i].correct, order.slots[i].expectedId + " fits order " + (i + 1)); if (i == 1) Shot("29_siapkan_pesanan", L(2.9f, 1.65f, 5.8f), L(3.5f, 1.25f, 7.5f), 58); }
        yield return .8f; Check(tracker.Current == "quiz2", "orders done"); Shot("30_pesanan_benar", L(3.9f, 1.6f, 6.1f), L(3.5f, 1.3f, 7.5f), 58); yield return Quiet;

        // last quiz and the ending
        foreach (var x in CaptionAt(12, "quiz terakhir", level.quizSign2.transform.position)) yield return x; foreach (var x in Press(level.quizSign2)) yield return x; var quiz = level.quiz2; Check(quiz.gameObject.activeSelf && Vector3.Distance(quiz.transform.position, level.quizSign2.transform.position) < .4f && Vector3.Dot(quiz.transform.forward, Camera.main.transform.position - quiz.transform.position) < 0, "last quiz opens at its sign and faces the player"); QuizFits(quiz); yield return .3f; Shot("31_quiz_terakhir", L(3.3f, 1.65f, 3.5f), L(3.1f, 1.6f, 1.6f), 55);
        foreach (int a in new[] { 1, 0, 2 }) { quiz.answerButtons[a].onClick.Invoke(); yield return 1.8f; }
        Check(tracker.Current == "" && tracker.DoneCount == 13, "all 13 tasks done"); yield return 6f; Check(root.GetComponentInChildren<NurseryFinale>().flowers.All(f => f.Find("Open").gameObject.activeSelf), "all flowers bloom"); Check(!marker.arrow.gameObject.activeSelf, "marker is gone"); Check(Hud.taskGroup.alpha < .05f && Steps.Targets.Count == 0, "no task and no outline after the end");
        Shot("15_ending_dari_pintu", L(-.6f, 1.65f, -7.6f), L(0, 2.6f, .3f), 72); Shot("16_ending_bunga", L(.6f, 1.55f, 7.2f), L(.2f, 1.35f, 2f), 70); Shot("17_ending_dari_belakang", L(2.9f, 2.1f, 7.6f), L(-.3f, 1.8f, 0), 68); Shot("18_papan_tugas_selesai", L(.5f, 1.6f, 3.9f), L(.5f, 1.5f, 2.1f), 48); Shot("19_ending_rendah", L(-1.5f, .55f, -2.7f), L(.1f, 3.0f, .3f), 74);
        NurseryMouseMode.testInput = null;
    }
}
