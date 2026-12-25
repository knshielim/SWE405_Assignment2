#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Chlorova > UI > 5. Touch feedback, coloured light filters, celebration
//  - touch feedback (glow + buzz) for every Wing A object, like the other wings,
//  - a new Level 2 task at the pondweed experiment: red, blue and green filters for the lamp,
//  - a leaf and petal burst with a sound when a level check is passed (bigger after the final quiz).
// Then it re-applies menu 4 (quiz rules), which rebuilds the boards, quiz board, guide and caption for the new task.
// Only Wing A objects are changed. Safe to run again.
public static class WingAExtras
{
    const string MatDir = "Assets/_Greenhouse/WingA_Photosynthesis/Materials/Filters";
    static System.Text.StringBuilder log;

    [MenuItem("Chlorova/UI/5. Touch feedback, coloured light filters, celebration")]
    public static void Run()
    {
        if (Application.isPlaying) { Debug.LogWarning("[WingA] Leave Play mode first."); return; }
        log = new System.Text.StringBuilder("Wing A extras\n=============\n");
        var home = GameObject.Find("WingA_Interactions")?.transform;
        if (!home) { Debug.LogError("[WingA] WingA_Interactions not found."); return; }

        // 1. touch feedback
        var oldF = home.Find("WingA_Feedback"); if (oldF) Object.DestroyImmediate(oldF.gameObject);
        var fb = new GameObject("WingA_Feedback"); fb.transform.SetParent(home, false);
        fb.AddComponent<WingAFeedback>();
        log.AppendLine("Touch feedback: glow and buzz on every Wing A object (found when the game starts)");

        // 2. coloured filters + the new task
        var tracker = Object.FindObjectsByType<TaskTracker>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => !OtherWing(t.transform));
        var lamp = Object.FindObjectsByType<LampBubbles>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(l => !OtherWing(l.transform));
        if (tracker && lamp) { Filters(lamp); AddTask(tracker); }
        else log.AppendLine("  ! TaskTracker or LampBubbles not found: no filters");

        // 3. the quiz board inside Wing A (it was on the hub side of the entrance wall), and the gate in front of the door frame
        var quiz = Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => !OtherWing(q.transform));
        if (quiz) MoveQuiz(quiz);
        MoveGate();

        // 4. celebration
        if (quiz) Celebration(home, quiz);

        // 5. no teleporting in Wing A, like the other wings
        NoTeleport();

        // 4. questions, boards, guide and caption for the new task
        WingAQuizRules.Run();

        EditorSceneManager.MarkAllScenesDirty();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAExtrasReport.txt"), log.ToString()); } catch { }
        Debug.Log("[WingA] Extras added. Save the scene (Ctrl+S).\n" + log);
    }

    static bool OtherWing(Transform t)
    {
        for (; t; t = t.parent) { var n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant(); if (n.StartsWith("wingb") || n.StartsWith("wingc")) return true; }
        return false;
    }

    // the right-hand wall just inside the entrance, between the big plant pot and the seedling planters
    static readonly Vector3 QuizBoardAt = new Vector3(5.93f, 1.45f, 8.9f), QuizStandAt = new Vector3(4.55f, 0.11f, 8.9f);

    static void MoveQuiz(QuizManager quiz)
    {
        Undo.RecordObject(quiz.transform, "extras");
        quiz.transform.SetPositionAndRotation(QuizBoardAt, Quaternion.LookRotation(Vector3.right, Vector3.up));
        var tp = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "TP_Quiz" && !OtherWing(t));
        if (tp) { Undo.RecordObject(tp, "extras"); tp.SetPositionAndRotation(QuizStandAt, Quaternion.LookRotation(Vector3.right, Vector3.up)); }
        log.AppendLine("Quiz board moved inside Wing A to " + QuizBoardAt + (tp ? ", standing spot TP_Quiz to " + QuizStandAt : " (TP_Quiz not found!)"));
    }

    static void MoveGate()
    {
        var g = GameObject.Find("Greenhouse_Progress/Gate Wing A");
        if (!g) { log.AppendLine("  ! Gate Wing A not found (run Chlorova > Hub > Set Up Wing Progress)"); return; }
        var gate = g.GetComponent<WingGate>();
        Undo.RecordObject(g.transform, "extras"); Undo.RecordObject(gate, "extras");
        g.transform.position = new Vector3(0f, 0f, HubProgressSetup.WingAGateZ);
        gate.areaStartsAfter = HubProgressSetup.WingAAreaStartsAfter;
        EditorUtility.SetDirty(gate);
        log.AppendLine("Gate Wing A in front of the door frame at z " + HubProgressSetup.WingAGateZ + "; the wing starts " + gate.areaStartsAfter + " m behind it");
    }

    // The other wings move by walking with the thumbstick, so Wing A has no teleport targets either.
    // The anchor objects stay as invisible position markers (the guide's floor rings and the editor tools use them).
    static void NoTeleport()
    {
        int anchors = 0, areas = 0;
        foreach (var rootName in new[] { "Teleport", "WingA", "WingA_Props", "WingA_Interactions" })
        {
            var root = GameObject.Find(rootName); if (!root) continue;
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true).ToArray())
            {
                if (!mb) continue;
                var n = mb.GetType().Name;
                if (n == "TeleportationAnchor")
                {
                    var go = mb.gameObject;
                    Object.DestroyImmediate(mb);
                    foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var f = r.GetComponent<MeshFilter>(); Object.DestroyImmediate(r); if (f) Object.DestroyImmediate(f); }
                    anchors++;
                }
                else if (n == "TeleportationArea" || n == "TeleportationMultiAnchorVolume") { Object.DestroyImmediate(mb); areas++; }
            }
        }
        log.AppendLine("Teleporting removed from Wing A: " + anchors + " anchors (kept as invisible markers), " + areas + " teleport areas (floor kept)");

        // how the shared player moves (only read, not changed)
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (origin)
            foreach (var mb in origin.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m && m.GetType().Name.Contains("Provider")))
                log.AppendLine("  player: " + mb.GetType().Name + (mb.enabled && mb.gameObject.activeInHierarchy ? " (on)" : " (off)"));
    }

    static void AddTask(TaskTracker tracker)
    {
        Undo.RecordObject(tracker, "extras");
        if (!tracker.tasks.Exists(t => t.id == "colour"))
        {
            int at = tracker.tasks.FindIndex(t => t.id == "lamp");
            tracker.tasks.Insert(at + 1, new TaskTracker.Task { id = "colour", label = "Test red, blue and green light" });
        }
        var lvl = tracker.levels.FirstOrDefault(l => l.taskIds.Contains("lamp"));
        if (lvl != null && !lvl.taskIds.Contains("colour"))
        {
            var ids = lvl.taskIds.ToList(); ids.Insert(ids.IndexOf("lamp") + 1, "colour"); lvl.taskIds = ids.ToArray();
        }
        EditorUtility.SetDirty(tracker);
        log.AppendLine("Task \"Test red, blue and green light\" added to Level 2 after the lamp task");
    }

    static Material Mat(string name, Color c)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Greenhouse/WingA_Photosynthesis/Materials", "Filters");
        var path = MatDir + "/M_Filter_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.85f); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", c * 0.45f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Filters(LampBubbles lamp)
    {
        var parent = lamp.transform;
        var old = parent.Find("Light Filters"); if (old) Object.DestroyImmediate(old.gameObject);
        if (lamp.lampHead) { var oldS = lamp.lampHead.Find("Filter Holder"); if (oldS) Object.DestroyImmediate(oldS.gameObject); }

        // where the table is: along the ruler, beside its far end
        Vector3 a = lamp.rulerZero ? lamp.rulerZero.position : lamp.beaker.position;
        Vector3 b = lamp.rulerFifty ? lamp.rulerFifty.position : a + lamp.transform.right * 0.5f;
        var along = b - a; along.y = 0; along.Normalize();
        var across = Vector3.Cross(Vector3.up, along);
        float topY = Mathf.Max(a.y, b.y) + 0.012f;

        var group = new GameObject("Light Filters").transform; group.SetParent(parent, true);
        group.position = new Vector3(b.x, topY, b.z) + along * 0.14f + across * 0.2f;
        group.rotation = Quaternion.LookRotation(along, Vector3.up);
        if (FreeSpot(lamp, a, b, out var spot, out var front))
        {
            group.position = spot;
            group.rotation = Quaternion.LookRotation(-front, Vector3.up);    // the card sits on the player's side
            log.AppendLine("Filters placed on a free part of the table top (checked against the table edges and the things on it)");
        }
        else log.AppendLine("  ! couldn't find the table top; filters placed beside the ruler");

        (string name, Color c, Color light, float f)[] kinds =
        {
            ("Red",   new Color(0.85f, 0.16f, 0.12f), new Color(1f, 0.25f, 0.18f), 0.85f),
            ("Blue",  new Color(0.15f, 0.32f, 0.9f),  new Color(0.3f, 0.45f, 1f),  1.0f),
            ("Green", new Color(0.18f, 0.7f, 0.22f),  new Color(0.35f, 1f, 0.35f), 0.15f),
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            var k = kinds[i];
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = k.name + " Filter";
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(group, false);
            disc.transform.localPosition = new Vector3((i - 1) * 0.1f, 0.003f, 0f);
            disc.transform.localScale = new Vector3(0.09f, 0.003f, 0.09f);
            disc.GetComponent<MeshRenderer>().sharedMaterial = Mat(k.name, k.c);
            var box = disc.AddComponent<BoxCollider>(); box.size = new Vector3(1f, 3.4f, 1f);
            var rb = disc.AddComponent<Rigidbody>(); rb.mass = 0.05f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var grab = disc.AddComponent<XRGrabInteractable>(); grab.throwOnDetach = false; grab.useDynamicAttach = true;
            var lf = disc.AddComponent<LightFilter>(); lf.colourName = k.name; lf.lightColour = k.light; lf.photosynthesisFactor = k.f;
        }

        // a little card telling what they are for
        var card = new GameObject("Filters Card", typeof(RectTransform)); card.transform.SetParent(group, false);
        card.transform.localPosition = new Vector3(0f, 0.002f, -0.09f);
        card.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var t = card.AddComponent<TextMeshPro>();
        var font = SageGreenhouseUI.Display(); if (font) { t.font = font; t.fontSharedMaterial = font.material; }
        t.text = "Coloured filters\n<size=70%>Put one on the lamp</size>"; t.fontSize = 0.32f; t.alignment = TextAlignmentOptions.Center;
        t.color = WingAMatchWingC.Ink; t.rectTransform.sizeDelta = new Vector2(0.3f, 0.08f); t.fontSize = 0.26f;

        // the holder on the lamp head, just in front of the bulb
        if (lamp.lampHead && lamp.lampLight)
        {
            var s = new GameObject("Filter Holder").transform; s.SetParent(lamp.lampHead, true);
            var fwd = lamp.lampLight.transform.forward;
            s.position = lamp.lampLight.transform.position + fwd * 0.06f;
            s.rotation = Quaternion.FromToRotation(Vector3.up, fwd);
            var col = s.gameObject.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.09f / Mathf.Max(0.0001f, s.lossyScale.x);
            s.gameObject.AddComponent<FilterOnly>();
            var sock = s.gameObject.AddComponent<XRSocketInteractor>();
            sock.showInteractableHoverMeshes = true;
            var holder = s.gameObject.AddComponent<LampFilterSocket>(); holder.lamp = lamp;
            log.AppendLine("Filter holder on the lamp head at " + s.position + ", facing " + fwd);
        }
        else log.AppendLine("  ! lamp head or lamp light missing: no filter holder");
        log.AppendLine("Filters: red (85%), blue (100%) and green (15%) of the white-light rate, on the table at " + group.position);
    }

    // Finds the table under the ruler and a free row on its top for 3 discs (0.1 m apart) with the card in front of them,
    // away from the table edges and from everything standing on the table. Prefers spots near the ruler's far end.
    static bool FreeSpot(LampBubbles lamp, Vector3 a, Vector3 b, out Vector3 spot, out Vector3 front)
    {
        spot = Vector3.zero; front = Vector3.back;
        var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)).ToArray();
        bool Under(Bounds bb, Vector3 p) => p.x >= bb.min.x && p.x <= bb.max.x && p.z >= bb.min.z && p.z <= bb.max.z;
        var table = all.Where(r => r.bounds.max.y > a.y - 0.07f && r.bounds.max.y < a.y + 0.02f && r.bounds.size.x * r.bounds.size.z > 0.4f && r.bounds.size.y < 1.4f && (Under(r.bounds, a) || Under(r.bounds, b)))
                       .OrderByDescending(r => r.bounds.size.x * r.bounds.size.z).FirstOrDefault();
        if (!table) return false;
        var tb = table.bounds; float top = tb.max.y;
        log.AppendLine("Experiment table: " + table.name + " top at " + top.ToString("0.00") + ", " + tb.size.x.ToString("0.00") + " x " + tb.size.z.ToString("0.00") + " m");
        var things = all.Where(r => r != table && r.bounds.max.y > top + 0.004f && r.bounds.min.y < top + 0.5f && r.bounds.size.magnitude < 3f
                                    && r.bounds.max.x > tb.min.x && r.bounds.min.x < tb.max.x && r.bounds.max.z > tb.min.z && r.bounds.min.z < tb.max.z)
                        .Select(r => r.bounds).ToList();
        bool longX = tb.size.x >= tb.size.z;
        var axis = longX ? Vector3.right : Vector3.forward;
        var tp = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "TP_Experiment");
        var toPlayer = tp ? tp.position - tb.center : -lamp.transform.forward;
        var fr = longX ? new Vector3(0, 0, Mathf.Sign(toPlayer.z)) : new Vector3(Mathf.Sign(toPlayer.x), 0, 0);
        front = fr;

        bool Free(Vector3 c, float halfAlong, float halfFront)
        {
            var ext = axis * halfAlong + fr * halfFront;
            float ex = Mathf.Abs(ext.x), ez = Mathf.Abs(ext.z), m = 0.06f;
            if (c.x - ex < tb.min.x + m || c.x + ex > tb.max.x - m || c.z - ez < tb.min.z + m || c.z + ez > tb.max.z - m) return false;
            foreach (var o in things)
                if (c.x + ex + 0.015f > o.min.x && c.x - ex - 0.015f < o.max.x && c.z + ez + 0.015f > o.min.z && c.z - ez - 0.015f < o.max.z) return false;
            return true;
        }
        float best = float.MaxValue; var found = Vector3.zero;
        for (float x = tb.min.x; x <= tb.max.x; x += 0.025f)
            for (float z = tb.min.z; z <= tb.max.z; z += 0.025f)
            {
                var c = new Vector3(x, top, z);
                if (!Free(c, 0.16f, 0.05f)) continue;                 // the three discs
                if (!Free(c + fr * 0.095f, 0.16f, 0.045f)) continue;  // the card in front of them
                float score = (new Vector3(b.x, top, b.z) - c).magnitude;
                if (score < best) { best = score; found = c + Vector3.up * 0.001f; }
            }
        spot = found;
        return best < float.MaxValue;
    }

    static void Celebration(Transform home, QuizManager quiz)
    {
        var old = home.Find("WingA_Celebration"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("WingA_Celebration"); go.transform.SetParent(home, false);
        go.transform.position = quiz.transform.position + Vector3.up * 0.9f;
        var cel = go.AddComponent<WingACelebration>();

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.startLifetime = 3f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f); main.gravityModifier = 0.3f; main.maxParticles = 800;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Gradient
        {
            colorKeys = new[] { new GradientColorKey(new Color32(0x7F, 0xB0, 0x4A, 255), 0f), new GradientColorKey(new Color32(0xB8, 0xD8, 0x6A, 255), .33f), new GradientColorKey(new Color32(0xF2, 0xC1, 0x4E, 255), .66f), new GradientColorKey(new Color32(0xF0, 0xA8, 0xB8, 255), 1f) },
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) },
        }) { mode = ParticleSystemGradientMode.RandomColor };
        var em = ps.emission; em.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        var pm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        pr.sharedMaterial = pm ? pm : AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        cel.leaves = ps;

        cel.sfx = go.AddComponent<AudioSource>(); cel.sfx.playOnAwake = false; cel.sfx.spatialBlend = 0.5f;
        var clipPath = AssetDatabase.FindAssets("t:AudioClip TaskComplete", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        cel.clip = clipPath != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath) : quiz.passClip;
        cel.plants = Object.FindObjectsByType<PlantGrowth>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => !OtherWing(p.transform)).Select(p => p.transform).ToArray();

        Undo.RecordObject(quiz, "extras");
        for (int i = quiz.onRoundPassed.GetPersistentEventCount() - 1; i >= 0; i--)
            if (quiz.onRoundPassed.GetPersistentTarget(i) is WingACelebration) UnityEventTools.RemovePersistentListener(quiz.onRoundPassed, i);
        UnityEventTools.AddPersistentListener(quiz.onRoundPassed, cel.Play);
        EditorUtility.SetDirty(quiz);
        log.AppendLine("Celebration above the quiz board (leaves and petals, " + (cel.clip ? cel.clip.name : "no sound") + "), final bounce on " + cel.plants.Length + " plants");
    }
}
#endif
