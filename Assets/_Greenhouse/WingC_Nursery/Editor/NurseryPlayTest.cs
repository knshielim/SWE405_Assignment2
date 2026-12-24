using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Plays the whole level by itself in Play Mode with a pretend hand: wrong answers first, then the right ones.
/// Writes PASS or FAIL lines to the Console and photographs every step.</summary>
[InitializeOnLoad]
public static class NurseryPlayTest
{
    const string Key = "WingC.PlayTest"; static IEnumerator run; static float wait; static System.Func<bool> until; static float limit; static int pass, fail, errors;
    static Transform root, wing; static NurseryLevel level; static NurseryTracker tracker; static XRDirectInteractor hand; static NurseryVoice voice;

    static NurseryPlayTest() { EditorApplication.update += Tick; }
    [MenuItem("Chlorova/Wing C/Play Test")] static void Begin() { SessionState.SetInt(Key, 1); EditorApplication.EnterPlaymode(); }

    static void Tick()
    {
        if (!Application.isPlaying || SessionState.GetInt(Key, 0) != 1 || Time.frameCount < 5) return;
        if (run == null) { run = Test(); pass = fail = errors = 0; Time.timeScale = 3; Application.logMessageReceived += OnLog; Log("start"); }
        if (until != null) { if (!until() && Time.time < limit) return; if (Time.time >= limit) Check(false, "timeout while waiting"); until = null; }
        if (Time.time < wait) return;
        bool more; try { more = run.MoveNext(); } catch (System.Exception e) { Log("FAIL exception " + e); fail++; more = false; }
        if (more) { if (run.Current is float f) wait = Time.time + f; else if (run.Current is System.Func<bool> u) { until = u; limit = Time.time + 40; } return; }
        Log($"RESULT {pass} passed, {fail} failed, {errors} errors in the Console"); SessionState.SetInt(Key, 0); run = null; Application.logMessageReceived -= OnLog; EditorApplication.ExitPlaymode();
    }
    static void OnLog(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error) { errors++; if (errors < 8) Log("CONSOLE " + m.Split('\n')[0]); } }
    static void Log(string m) => Debug.Log("[PT] " + m);
    static void Check(bool ok, string what) { if (ok) pass++; else fail++; Log((ok ? "PASS " : "FAIL ") + what); }
    static Vector3 L(float x, float y, float z) => new Vector3(x, y, z);
    static void Shot(string n, Vector3 a, Vector3 b, float fov = 60) => WingCPhotos.Shoot("05_Tahap_Main/" + n, a, b, fov);
    static System.Func<bool> Quiet => () => !voice.IsTalking;

    static void Take(Component c, Vector3 offset = default) { hand.transform.SetPositionAndRotation(c.transform.position + offset, c.transform.rotation); hand.StartManualInteraction((IXRSelectInteractable)c.GetComponent<XRBaseInteractable>()); }
    static void Drop() { if (hand.isPerformingManualInteraction) hand.EndManualInteraction(); }
    static IEnumerable Press(XRBaseInteractable i) { hand.transform.position = i.transform.position; hand.StartManualInteraction((IXRSelectInteractable)i); yield return .1f; Drop(); yield return .1f; }

    // Can the player really point at it from the spot with the yellow ring?
    static void Reach(string what, int spot, Component target)
    {
        var stand = root.GetComponentInChildren<NurseryMarker>().spots[spot].GetChild(0).position + Vector3.up * 1.5f; var col = target.GetComponentInChildren<Collider>(); var d = col.bounds.center - stand;
        bool hit = Physics.Raycast(stand, d.normalized, out var h, d.magnitude + .5f, ~0, QueryTriggerInteraction.Ignore); Check(hit && h.collider.transform.IsChildOf(target.transform), $"point at {what} from its ring ({d.magnitude:F1} m){(hit ? "" : ", nothing hit")}{(hit && !h.collider.transform.IsChildOf(target.transform) ? ", blocked by " + h.collider.name + " in " + h.collider.transform.parent?.name : "")}");
    }

    static IEnumerator Test()
    {
        wing = WingCPhotos.FindWing(); root = wing.Find("Level 3"); level = root.GetComponentInChildren<NurseryLevel>(); tracker = level.tracker; voice = NurseryVoice.Instance;
        var g = new GameObject("Test Hand"); g.AddComponent<SphereCollider>().isTrigger = true; g.GetComponent<SphereCollider>().radius = .01f; hand = g.AddComponent<XRDirectInteractor>(); yield return .5f;
        Transform T(string p) => root.Find(p); var pots = Object.FindObjectsByType<NameTag>(FindObjectsSortMode.None).Where(p => p.transform.IsChildOf(root)).ToDictionary(p => p.tagId); var seeds = Object.FindObjectsByType<NurserySeed>(FindObjectsSortMode.None).ToDictionary(s => s.kind);
        var lever = root.GetComponentInChildren<NurseryLever>(); var water = root.GetComponentInChildren<NurseryWater>(); var can = water.can;
        Check(Camera.main != null, "player camera is on"); Check(tracker.Current == "welcome", "starts at the welcome");
        var dark = root.GetComponentsInChildren<NurseryGlow>(true).SelectMany(x => x.targets).Where(r => r && !r.sharedMaterial.IsKeywordEnabled("_EMISSION")).Select(r => r.name).ToArray(); Check(dark.Length == 0, "everything selectable can glow" + (dark.Length > 0 ? ", not: " + string.Join(", ", dark) : ""));
        Reach("start sign", 0, level.startSign); foreach (var s in seeds.Values) Reach(s.kind + " seed", 1, s); foreach (var s in level.soils) Reach(s.kind, 2, s.box); Reach("watering can", 4, can); Reach("drain valve", 4, water.valveHandle); Reach("lever", 5, lever); foreach (var p in pots.Values) Reach(p.tagId + " pot", 6, p); Reach("quiz sign", 7, level.quizSign);
        Shot("01_mulai", L(-1.2f, 1.6f, -8.9f), L(1.0f, 1.45f, -6.0f), 62);

        { var glow = level.startSign.GetComponent<NurseryGlow>(); var set = typeof(NurseryGlow).GetMethod("Set", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); set.Invoke(glow, new object[] { glow.glow }); Shot("01b_papan_ditunjuk", L(.75f, 1.6f, -8.4f), L(1.45f, 1.5f, -7.15f), 45); set.Invoke(glow, new object[] { Color.black }); }
        // too early
        lever.Pull(); yield return .3f; Check(tracker.Current == "welcome" && voice.LastId == "Next_welcome" && !lever.lamps[0].enabled, "lever too early: stays off and says what to do");
        foreach (var x in Press(level.startSign)) yield return x; Check(voice.LastId == "Welcome", "sign starts the welcome"); yield return .4f; { var cam = Camera.main.transform; WingCPhotos.Shoot("05_Tahap_Main/00_teks_narasi", wing.InverseTransformPoint(cam.position), wing.InverseTransformPoint(cam.position + cam.forward), 80); Check(Vector3.Distance(voice.caption.position, cam.position) < 2.2f && voice.captionGroup.alpha > .9f, "caption is in front of the player"); } yield return Quiet; yield return .3f; Check(tracker.Current == "seed", "welcome done");

        // seed
        Take(seeds["Pea"]); yield return .3f; Check(voice.LastId == "Wrong_Pea", "pea explained"); hand.transform.position += Vector3.up * .3f; yield return .3f; Shot("02_pilih_benih", L(3.2f, 1.75f, -7.6f), L(4.9f, 1.3f, -6.8f), 52); Drop(); yield return .3f; yield return (System.Func<bool>)(() => Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position) < .002f); Check(Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position) < .002f, "pea flies back to its drawer, distance " + Vector3.Distance(seeds["Pea"].transform.position, seeds["Pea"].home.position));
        Take(seeds["Tomato"]); yield return .3f; Check(voice.LastId == "Wrong_Tomato", "tomato explained"); Drop(); yield return 1.2f;
        Take(seeds["Sunflower"]); yield return .3f; Check(tracker.Current == "soil", "sunflower seed accepted"); Drop(); yield return 1.5f; Check(Vector3.Distance(seeds["Sunflower"].transform.position, level.seedDish.position) < .02f, "seed waits in the brass dish");

        // soil
        foreach (var k in new[] { "Sand", "Clay" }) { foreach (var x in Press(level.soils.First(s => s.kind == k).box)) yield return x; Check(voice.LastId == "Wrong_" + k && tracker.Current == "soil", k + " explained"); }
        Shot("03_pilih_tanah", L(.2f, 1.6f, -2.5f), L(2.1f, .95f, -3.9f), 55); foreach (var x in Press(level.soils.First(s => s.kind == "Potting mix").box)) yield return x; Check(tracker.Current == "plant", "potting mix accepted"); yield return 2f; Check(level.tank.topsoil.gameObject.activeSelf && level.tank.topsoil.localScale.y > .99f, "tank is filled with soil");

        // plant: take the seed out of the dish and drop it over the lift cup
        Take(seeds["Sunflower"]); yield return .3f; hand.transform.position = level.seedLift.transform.position + Vector3.up * .06f; yield return .4f; Drop(); yield return 1.6f; Shot("04_lift_benih", L(-.2f, 1.7f, -2.9f), L(1.0f, 1.75f, -.3f), 58);
        yield return (System.Func<bool>)(() => tracker.Current == "water"); Check(tracker.Current == "water" && level.tank.seeds[0].activeSelf, "seed lift planted the seed"); yield return Quiet;

        // water: tilt the real can over the funnel
        Check(can.Fill01 > .99f, "can starts full"); Take(can); yield return .5f; var start = can.transform.rotation;
        void Tilt(bool on) { hand.transform.rotation = on ? Quaternion.AngleAxis(-65, start * Vector3.forward) * start : start; }
        void Over() { hand.transform.position += water.funnel.position + Vector3.up * .22f - can.spout.position; }
        Over(); yield return .3f; Tilt(true); yield return .15f; for (int i = 0; i < 5; i++) { Over(); yield return .1f; }
        yield return (System.Func<bool>)(() => water.Amount > .3f); Shot("05_menuang_air", L(3.3f, 1.75f, 5.3f), L(5.0f, 1.2f, 4.8f), 50); Shot("06_hujan_di_tangki", L(-2.4f, 1.5f, -2.6f), L(0, 1.9f, .3f), 62);
        yield return (System.Func<bool>)(() => water.Amount > .8f); yield return .2f; Tilt(false); Check(voice.LastId == "Wrong_Flooded", "flood explained"); yield return 2.5f; Check(tracker.Current == "water", "flooded soil does not pass"); Shot("07_kebanjiran", L(3.7f, 1.6f, 4.4f), L(5.1f, 1.15f, 4.97f), 46);
        water.Drain(); yield return 2f; Check(water.Amount < .01f && voice.LastId == "Water_Drained", "drain valve empties the soil");
        // refill under the tap
        hand.transform.position += water.tapOutlet.position + Vector3.down * .02f - can.fillPoint.position; yield return .2f; float before = can.Fill01; yield return (System.Func<bool>)(() => can.IsFull); Check(can.IsFull && before < .5f, $"can refills under the tap (was {before:P0})");
        Over(); yield return .3f; Tilt(true); yield return .15f; for (int i = 0; i < 3; i++) { Over(); yield return .1f; } yield return (System.Func<bool>)(() => water.Amount > .58f); Tilt(false); yield return .3f; Check(water.Amount > .5f && water.Amount < .75f, $"stopped in the green zone ({water.Amount:F2})"); yield return 2f; Check(tracker.Current == "lamp", "right amount accepted"); Drop(); yield return 3f; Shot("08_akar_pertama", L(1.1f, 1.45f, -2.6f), L(0, 1.75f, .3f), 55); yield return Quiet;

        // lamp
        Shot("09_lampu_mati", L(-2.2f, 1.65f, 2.0f), L(-4.4f, 1.2f, -.6f), 60); foreach (var x in Press(lever.GetComponent<XRSimpleInteractable>())) yield return x; yield return 1.2f; Check(tracker.Current == "order" && lever.lamps[0].enabled, "lamp on"); yield return 2f; Shot("10_lampu_nyala", L(-2.2f, 1.65f, 2.0f), L(-4.4f, 1.2f, -.6f), 60); yield return Quiet;

        // order
        var order = root.GetComponentInChildren<NurseryOrder>(); IEnumerable Put(string pot, int plinth) { Take(pots[pot]); yield return .3f; hand.transform.position = order.slots[plinth].socket.transform.position + Vector3.up * .03f; yield return .4f; Drop(); yield return .5f; }
        foreach (var x in Put("Seedling", 0)) yield return x; Check(voice.LastId == "Wrong_OrderFirst", "wrong first pot explained"); yield return 2.5f; Check(!order.slots[0].socket.hasSelection, "wrong pot goes back");
        string[] names = { "Seed", "Sprout", "Seedling", "Young plant", "Flowering plant" }; for (int i = 0; i < 5; i++) { foreach (var x in Put(names[i], i)) yield return x; Check(order.slots[i].correct, names[i] + " on plinth " + (i + 1)); if (i == 2) Shot("11_menyusun_tahap", L(-2.6f, 1.55f, -3.4f), L(-4.5f, 1.05f, -1.3f), 58); }
        yield return .8f; Check(tracker.Current == "quiz", "order done"); var up = pots["Flowering plant"].transform; Check(Vector3.Angle(up.up, Vector3.up) < 3 && Mathf.Abs(up.position.y - order.slots[4].socket.attachTransform.position.y) < .02f, "pots stand straight on the plinths"); Shot("12_urutan_benar", L(-2.5f, 1.8f, .4f), L(-4.5f, 1.0f, -1.7f), 58); yield return 2f; Shot("13_akar_menyebar", L(-1.9f, 1.3f, -2.3f), L(.2f, 1.45f, .3f), 60); yield return Quiet;

        // quiz
        foreach (var x in Press(level.quizSign)) yield return x; var quiz = level.quiz; Check(quiz.gameObject.activeSelf, "quiz opens"); yield return .3f; quiz.answerButtons[0].onClick.Invoke(); yield return .3f; Check(quiz.feedbackText.text.StartsWith("Not quite"), "wrong answer gives a hint"); Shot("14_quiz", L(-1.7f, 1.65f, -4.5f), L(-2.45f, 1.7f, -6.3f), 50);
        foreach (int a in new[] { 1, 0, 2 }) { quiz.answerButtons[a].onClick.Invoke(); yield return 1.8f; }
        Check(tracker.Current == "" && tracker.DoneCount == 8, "all 8 tasks done"); yield return 6f; Check(root.GetComponentInChildren<NurseryFinale>().flowers.All(f => f.Find("Open").gameObject.activeSelf), "all flowers bloom"); Check(!root.GetComponentInChildren<NurseryMarker>().arrow.gameObject.activeSelf, "marker is gone");
        Shot("15_ending_dari_pintu", L(-.6f, 1.65f, -7.6f), L(0, 2.6f, .3f), 72); Shot("16_ending_bunga", L(.6f, 1.55f, 2.6f), L(-.4f, 1.35f, 6f), 66); Shot("17_ending_dari_belakang", L(2.9f, 2.1f, 7.6f), L(-.3f, 2.2f, 0), 68); Shot("18_papan_tugas_selesai", L(-1.8f, 1.6f, -6.0f), L(-3.0f, 1.5f, -4.3f), 48); Shot("19_ending_rendah", L(-1.5f, .55f, -2.7f), L(.1f, 3.0f, .3f), 74);
        Check(voice.lines.All(l => l.text.Length > 0), "every line has a caption");
    }
}
