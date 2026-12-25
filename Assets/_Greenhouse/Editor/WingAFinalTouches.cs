#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Chlorova > UI > 6. Wing A final touches
//  - Level 1: the leaf, cell and chloroplast tasks are done by building the model in the headset room (studying the big model is optional)
//  - Level 3: new task at the plant rack (pale plants from the dark shelf turn green in the light)
//  - watered seedlings open a flower
//  - voice hints at every station, voices in the assembly rooms, birds and wind in the wing
// Safe to run again. Only Wing A objects are changed.
public static class WingAFinalTouches
{
    const string Audio = "Assets/_Greenhouse/WingA_Photosynthesis/Audio/";
    const string Flowers = "Assets/StylizedLowPolyVillageNature/NaturePack/Prefabs/Flowers/";
    static System.Text.StringBuilder log;

    static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => !OtherWing(c.transform)).ToArray();
    static bool OtherWing(Transform t)
    {
        for (; t; t = t.parent) { var n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant(); if (n.StartsWith("wingb") || n.StartsWith("wingc")) return true; }
        return false;
    }
    static Transform Named(string n) => All<Transform>().FirstOrDefault(t => t.name == n);
    static AudioClip Clip(string n)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + n + ".mp3");
        if (!c) log.AppendLine("  ! no sound " + n);
        return c;
    }
    static void Dirty(Object o) { EditorUtility.SetDirty(o); if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o); }
    static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;
    static string V(Vector3 v) => $"({v.x:0.00},{v.y:0.00},{v.z:0.00})";
    static Bounds Box(Transform t) { var r = t.GetComponentsInChildren<Renderer>(true).Where(x => !(x is ParticleSystemRenderer)).ToArray(); var b = r.Length > 0 ? r[0].bounds : new Bounds(t.position, Vector3.zero); foreach (var x in r) b.Encapsulate(x.bounds); return b; }
    static void Write(string file) { try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/" + file), log.ToString()); } catch { } }

    // ---------------------------------------------------------------- report only
    [MenuItem("Chlorova/Test/Wing A sound and task report")]
    public static void Scan()
    {
        log = new System.Text.StringBuilder("Wing A sounds and tasks\n");
        var used = new Dictionary<AudioClip, string>();
        foreach (var c in Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!c || c is Transform || c is Renderer || c is Collider || c is MeshFilter || c.GetType().Name.StartsWith("ProBuilder") || c is TMP_Text) continue;
            var p = new SerializedObject(c).GetIterator();
            while (p.Next(true))
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is AudioClip a && !used.ContainsKey(a)) used[a] = c.name + " (" + c.GetType().Name + "." + p.name + ")";
        }
        var folder = AssetDatabase.FindAssets("t:AudioClip", new[] { Audio.TrimEnd('/') }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(c => c.name).ToArray();
        log.AppendLine("USED " + folder.Count(used.ContainsKey) + " of " + folder.Length);
        foreach (var c in folder) log.AppendLine((used.ContainsKey(c) ? "  used    " : "  UNUSED  ") + c.name + " " + c.length.ToString("0.0") + "s" + (used.TryGetValue(c, out var w) ? "  <- " + w : ""));

        var tr = All<TaskTracker>().First();
        for (int i = 0; i < tr.levels.Count; i++) { log.AppendLine("L" + (i + 1) + " " + tr.levels[i].title); foreach (var t in tr.levels[i].taskIds) log.AppendLine("   " + t + " = " + tr.tasks.Find(x => x.id == t)?.label); }
        foreach (var h in All<HeadsetPortal>()) log.AppendLine("headset " + Path(h.transform) + V(h.transform.position) + " room " + (h.roomSpawn ? V(h.roomSpawn.position) : "-") + " return " + (h.returnSpot ? V(h.returnSpot.position) : "-") + " enter " + h.enterClip + " exit " + h.exitClip + " sfx " + (h.sfx ? h.sfx.spatialBlend.ToString() : "-"));
        foreach (var a in All<AssemblyChecker>()) log.AppendLine("room " + a.name + V(a.transform.position) + " active " + a.gameObject.activeInHierarchy + " task " + a.taskId + " portal " + (a.portal ? a.portal.name : "-") + " narr " + a.slots.Count(s => s.narration) + "/" + a.slots.Length + " done " + a.onComplete.GetPersistentEventCount() + " wrong " + a.wrongClip);
        foreach (var g in All<LayerInfo>().GroupBy(l => l.taskId)) log.AppendLine("LayerInfo task '" + g.Key + "': " + string.Join(", ", g.Select(l => l.name + (l.narration ? "" : "(no voice)"))));
        foreach (var p in All<PlantGrowth>()) log.AppendLine("plant " + Path(p.transform) + V(p.transform.position) + " s" + V(p.transform.lossyScale) + " visual " + (p.visual ? p.visual.name : "-") + " box " + V(Box(p.transform).center) + V(Box(p.transform).size) + " counts " + p.countsForWaterTask + " sparkle " + (p.sparkle ? p.sparkle.name : "-") + " flower " + (p.flower ? p.flower.name + V(Box(p.flower.transform).size) : "-"));
        foreach (var f in AssetDatabase.FindAssets("t:Prefab", new[] { Flowers.TrimEnd('/') })) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(f)); var b = Box(g.transform); log.AppendLine("flower " + g.name + " " + V(b.center) + V(b.size) + " tris " + g.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh ? m.sharedMesh.triangles.Length / 3 : 0) + " mat " + string.Join(",", g.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name + ":" + m.shader.name).Distinct())); }
        foreach (var w in All<WateringCan>()) log.AppendLine("can " + Path(w.transform) + " grab " + (bool)w.GetComponentInParent<XRGrabInteractable>());
        foreach (var w in All<WaterTap>()) log.AppendLine("tap " + V(w.transform.position));
        foreach (var x in All<XRBaseInteractable>()) for (int i = 0; i < x.selectEntered.GetPersistentEventCount(); i++) { var t = x.selectEntered.GetPersistentTarget(i); if (t is FactoryController || t is SunShadeTimelapse || t is LampBubbles || t is VoiceHints) log.AppendLine("press " + x.name + V(x.transform.position) + " -> " + t.name + "." + x.selectEntered.GetPersistentMethodName(i)); }
        foreach (var e in All<EquationChecker>()) log.AppendLine("equation " + V(e.transform.position) + " sockets " + Refs<XRSocketInteractor>(e).Count());
        foreach (var m in All<Molecule>().Where(m => m.transform.position.x < 100)) log.AppendLine("piece " + m.name + V(m.transform.position) + " " + m.moleculeId + " grab " + (bool)m.GetComponentInParent<XRGrabInteractable>());
        foreach (var g in Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)) log.AppendLine("gate " + g.wingId + V(g.transform.position) + " open " + g.openClip + " close " + g.closeClip + " sfx " + (g.sfx ? g.sfx.name : "-"));
        foreach (var t in All<Transform>().Where(t => t.name.StartsWith("TP_"))) log.AppendLine("anchor " + t.name + V(t.position));
        foreach (var h in All<VoiceHints>()) log.AppendLine("hints " + h.name + V(h.transform.position) + " r" + h.radius + " task '" + h.stationTaskId + "' " + string.Join(" > ", h.steps.Select(s => s.id + (s.optional ? "*" : "") + ":" + (s.clip ? s.clip.name : "NONE"))) + " done " + (h.allDoneClip ? h.allDoneClip.name : "-") + " active " + h.gameObject.activeSelf);
        var rack = Named("PlantRack");
        if (rack) foreach (var t in rack.GetComponentsInChildren<Transform>(true).Where(t => t.parent == rack || t.parent.parent == rack)) log.AppendLine("rack " + t.parent.name + "/" + t.name + V(t.position) + " box " + V(Box(t).min) + V(Box(t).max) + " " + string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name)) + " static " + (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) + (t.GetComponent<Renderer>() && t.GetComponent<Renderer>().sharedMaterial ? " " + t.GetComponent<Renderer>().sharedMaterial.name + ":" + t.GetComponent<Renderer>().sharedMaterial.shader.name : ""));
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.loop)) log.AppendLine("loop " + Path(s.transform) + V(s.transform.position) + " " + (s.clip ? s.clip.name : "-") + " vol " + s.volume + " 3D " + s.spatialBlend + " awake " + s.playOnAwake);
        Write("WingAScan.txt");
        Debug.Log(log.ToString());
    }

    static IEnumerable<T> Refs<T>(Component c) where T : Object
    {
        var p = new SerializedObject(c).GetIterator();
        var list = new List<T>();
        while (p.Next(true)) if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is T t && !list.Contains(t)) list.Add(t);
        return list;
    }

    // ---------------------------------------------------------------- everything
    [MenuItem("Chlorova/UI/6. Wing A final touches (build tasks, plant rack, flowers, voice hints, sounds)")]
    public static void Run()
    {
        if (Application.isPlaying) { Debug.LogWarning("[WingA] Leave Play mode first."); return; }
        log = new System.Text.StringBuilder("Wing A final touches\n====================\n");
        try { Tasks(); Rack(); Bloom(); Rooms(); Hints(); Ambience(); }
        catch (System.Exception e) { log.AppendLine("STOPPED: " + e); Write("WingAFinalTouches.txt"); throw; }
        WingAQuizRules.Run();       // boards, quiz board, guide and caption with the new tasks
        EditorSceneManager.MarkAllScenesDirty();
        Write("WingAFinalTouches.txt");
        Debug.Log("[WingA] Final touches done. Save the scene (Ctrl+S).\n" + log);
    }

    static Transform Home()
    {
        var h = Named("WingA_Interactions");
        if (!h) h = new GameObject("WingA_Interactions").transform;
        return h;
    }

    // 1. tasks
    static void Tasks()
    {
        var tr = All<TaskTracker>().First();
        Undo.RecordObject(tr, "final touches");
        void Label(string id, string text) { var t = tr.tasks.Find(x => x.id == id); if (t != null) t.label = text; else log.AppendLine("  ! no task " + id); }
        Label("leaf", "Headset: build a leaf");
        Label("cell", "Headset: build a palisade cell");
        Label("chloroplast", "Headset: build a chloroplast");
        Label("water", "Water 3 seedlings until they flower");
        if (tr.tasks.Find(x => x.id == "rack") == null)
            tr.tasks.Insert(tr.tasks.FindIndex(x => x.id == "water"), new TaskTracker.Task { id = "rack", label = "Move 3 pale plants into the light" });
        var level = tr.levels.First(L => L.taskIds.Contains("water"));
        var ids = level.taskIds.Where(x => x != "rack").ToList(); ids.Insert(ids.IndexOf("water"), "rack"); level.taskIds = ids.ToArray();
        Dirty(tr);

        int n = 0;
        foreach (var l in All<LayerInfo>().Where(l => l.taskId == "leaf" || l.taskId == "cell" || l.taskId == "chloroplast")) { Undo.RecordObject(l, "final touches"); l.taskId = ""; Dirty(l); n++; }
        log.AppendLine("Tasks: " + tr.tasks.Count + "; " + n + " model parts are optional reading now");
    }

    static string RoomTask(AssemblyChecker a) { float x = a.transform.position.x; return x < 320 ? "leaf" : x < 360 ? "cell" : "chloroplast"; }

    // 2. assembly rooms: finish the task, talk to the player
    static void Rooms()
    {
        RemovePartVoices();
        foreach (var a in All<AssemblyChecker>().Where(a => a.portal))     // the equation wall uses the same script, but has no headset
        {
            Undo.RecordObject(a, "final touches");
            a.taskId = RoomTask(a);
            string n = a.taskId == "leaf" ? "Leaf" : a.taskId == "cell" ? "Cell" : "Chloroplast";
            a.introVoice = Clip("Room_" + n + "_Intro"); a.doneVoice = Clip("Room_" + n + "_Done"); a.exitVoice = Clip("Room_Exit"); a.wrongVoice = Clip("Room_Wrong");
            Dirty(a);
            log.AppendLine("Room " + a.name + " completes '" + a.taskId + "' and has its voices");
        }
    }

    // placing a part only plays the correct or wrong sound; the explanations stay on the big models in the wing
    [MenuItem("Chlorova/Assembly Room/Remove Part Voices (correct and wrong sound only)")]
    public static void RemovePartVoices()
    {
        if (Application.isPlaying) { Debug.LogWarning("[WingA] Leave Play mode first."); return; }
        var sb = new System.Text.StringBuilder("Part voices\n");
        foreach (var a in All<AssemblyChecker>().Where(a => a.portal))
        {
            Undo.RecordObject(a, "part voices");
            int n = 0;
            foreach (var s in a.slots) if (s.narration) { s.narration = null; n++; }
            Dirty(a);
            sb.AppendLine(a.name + ": removed " + n + ", left " + a.slots.Count(s => s.narration) + ", correct " + (a.correctClip ? a.correctClip.name : "NONE") + ", wrong " + (a.wrongClip ? a.wrongClip.name : "NONE"));
        }
        sb.AppendLine("Big models with a voice: " + All<LayerInfo>().Count(l => l.taskId == "" && l.narration) + " of " + All<LayerInfo>().Count(l => l.taskId == ""));
        EditorSceneManager.MarkAllScenesDirty();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAPartVoices.txt"), sb.ToString()); } catch { }
        Debug.Log(sb.ToString());
    }

    // 3. the plant rack
    static readonly Color Pale = new Color(2.6f, 1.6f, 2.6f, 1f), Healthy = new Color(0.62f, 0.95f, 0.6f, 1f);
    static void Rack()
    {
        var rack = Named("PlantRack");
        if (!rack) { log.AppendLine("  ! no PlantRack"); return; }
        if (rack.GetComponent<RackLight>())
        {
            foreach (var p in rack.GetComponentsInChildren<RackPlant>(true)) { Undo.RecordObject(p, "rack"); p.pale = Pale; p.healthy = Healthy; Dirty(p); }
            log.AppendLine("Plant rack: already there");
            return;
        }
        var front = rack.Cast<Transform>().Where(t => t.name.StartsWith("Pot_Terracotta") && t.position.y < 1.1f).OrderBy(t => t.position.x).ToArray();
        var frame = rack.Find("Frame");
        var shelfT = frame.Cast<Transform>().First(t => t.name.StartsWith("Planks") && Box(t).max.y < 0.5f);
        var shelf = Box(shelfT); var frameBox = Box(frame);
        if (front.Length != 6) { log.AppendLine("  ! expected 6 pots in front, found " + front.Length); return; }
        if (!shelfT.GetComponentInChildren<Collider>()) { var sc = shelfT.gameObject.AddComponent<BoxCollider>(); sc.center = shelfT.InverseTransformPoint(shelf.center); var ss = shelfT.InverseTransformVector(shelf.size); sc.size = new Vector3(Mathf.Abs(ss.x), Mathf.Abs(ss.y), Mathf.Abs(ss.z)); }

        Undo.RegisterFullObjectHierarchyUndo(rack.gameObject, "plant rack");
        var task = rack.gameObject.AddComponent<RackLight>();
        var ringMesh = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Greenhouse/WingC_Nursery" }).SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<Mesh>()).FirstOrDefault(m => m.name == "S Ring");
        var ringMat = AssetDatabase.FindAssets("M_Nursery_Ring t:Material").Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m => m && m.name == "M_Nursery_Ring");
        var places = new List<XRSocketInteractor>(); var rings = new List<GameObject>(); var plants = new List<RackPlant>();
        for (int i = 0; i < 3; i++)
        {
            var pot = front[i * 2 + 1];
            pot.name = "Pale Plant " + (i + 1);
            foreach (var t in pot.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            foreach (var c in pot.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            float bottom = Box(pot).min.y;

            // the empty place on the sunny shelf
            var place = new GameObject("Sunny Place " + (i + 1)).transform; place.SetParent(rack, true);
            place.SetPositionAndRotation(pot.position, pot.rotation); place.localScale = Vector3.one;
            var col = place.gameObject.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.15f / place.lossyScale.x; col.center = place.InverseTransformPoint(new Vector3(pot.position.x, bottom + 0.12f, pot.position.z));
            var socket = place.gameObject.AddComponent<XRSocketInteractor>(); socket.attachTransform = place; socket.showInteractableHoverMeshes = false; socket.recycleDelayTime = 0.5f;
            places.Add(socket);
            var ring = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer)).transform; ring.SetParent(place, true);
            ring.SetPositionAndRotation(new Vector3(pot.position.x, bottom + 0.012f, pot.position.z), Quaternion.identity);
            ring.localScale = Vector3.one * 0.32f / place.lossyScale.x;
            ring.GetComponent<MeshFilter>().sharedMesh = ringMesh; var rr = ring.GetComponent<MeshRenderer>(); rr.sharedMaterial = ringMat; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rings.Add(ring.gameObject);

            // the pot moves to the dark shelf and can be picked up
            pot.position = new Vector3(shelf.max.x - 0.94f + i * 0.34f, pot.position.y + shelf.max.y + 0.004f - bottom, shelf.max.z - 0.22f);   // right of the hidden O2 piece
            var potBox = Box(pot.Find("Pot") ? pot.Find("Pot") : pot);
            var bc = pot.gameObject.AddComponent<BoxCollider>(); bc.center = pot.InverseTransformPoint(potBox.center); var s = pot.InverseTransformVector(potBox.size); bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            var rb = pot.gameObject.AddComponent<Rigidbody>(); rb.mass = 1f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = pot.gameObject.AddComponent<XRGrabInteractable>(); grab.throwOnDetach = false; grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            var plant = pot.gameObject.AddComponent<RackPlant>();
            plant.leaves = pot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Decoration_Plant"));
            float room = front[0].position.y - 0.12f - shelf.max.y;
            if (plant.leaves) plant.paleSize = Mathf.Min(0.85f, 0.85f * (room - potBox.size.y) / Mathf.Max(0.05f, Box(plant.leaves).size.y));
            plant.pale = Pale; plant.healthy = Healthy;
            plants.Add(plant);
            log.AppendLine("Pale plant " + V(pot.position) + " leaves " + (plant.leaves ? V(Box(plant.leaves).size) : "?") + " pale size " + plant.paleSize.ToString("0.00") + ", place " + V(place.position));
        }

        // sign on the front of the sunny shelf
        var signT = new GameObject("Rack Sign").transform; signT.SetParent(rack, true);
        signT.SetPositionAndRotation(new Vector3(shelf.center.x, front[0].position.y - 0.09f, frameBox.max.z + 0.025f), Quaternion.Euler(0, 180, 0)); Unscale(signT);
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube).transform; board.name = "Board"; Object.DestroyImmediate(board.GetComponent<Collider>());
        board.SetParent(signT, false); board.localScale = new Vector3(2.0f, 0.16f, 0.02f); board.localPosition = new Vector3(0, 0, 0.012f);
        board.GetComponent<Renderer>().sharedMaterial = AssetDatabase.FindAssets("Wood t:Material", new[] { "Assets" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m => m && m.name == "Wood") ?? frame.GetComponentInChildren<Renderer>().sharedMaterial;
        var text = new GameObject("Text", typeof(TextMeshPro)).GetComponent<TextMeshPro>(); text.transform.SetParent(signT, false);
        text.rectTransform.sizeDelta = new Vector2(1.9f, 0.14f); text.font = SageGreenhouseUI.Display(); text.enableAutoSizing = true; text.fontSizeMin = 0.3f; text.fontSizeMax = 0.75f;
        text.alignment = TextAlignmentOptions.Center; text.color = new Color32(0xFF, 0xF6, 0xDC, 0xFF); text.text = task.startText; text.textWrappingMode = TextWrappingModes.NoWrap;

        var sfx = rack.gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0.8f; sfx.volume = 0.8f;
        task.places = places.ToArray(); task.rings = rings.ToArray(); task.plants = plants.ToArray(); task.sign = text; task.sfx = sfx; task.placeClip = Clip("Click"); task.greenClip = Clip("Success");
        EditorUtility.SetDirty(task);

        var tp = Named("TP_PlantRack");
        if (!tp) { tp = new GameObject("TP_PlantRack").transform; tp.SetParent(Home(), true); }
        tp.SetPositionAndRotation(new Vector3(shelf.center.x, 0.105f, frameBox.max.z + 0.75f), Quaternion.Euler(0, 180, 0));
        log.AppendLine("Plant rack task built");
    }
    static void Unscale(Transform t) { var s = t.parent.lossyScale; t.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); }

    // 4. watered seedlings open a flower; the sun / shade plants don't count as watered
    static void Bloom()
    {
        var race = new HashSet<PlantGrowth>(All<SunShadeTimelapse>().SelectMany(s => (s.sunPlants ?? new PlantGrowth[0]).Concat(s.shadePlants ?? new PlantGrowth[0])).Where(p => p));
        foreach (var p in race) if (p.countsForWaterTask) { Undo.RecordObject(p, "bloom"); p.countsForWaterTask = false; Dirty(p); }
        log.AppendLine("Sun and shade plants (" + race.Count + ") no longer count as watered seedlings");

        var kinds = new[] { "Flower_01_Red", "Flower_01_Yellow", "Flower_01_White", "Flower_02_Red", "Flower_02_Yellow" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Flowers + n + ".prefab")).Where(g => g).ToArray();
        if (kinds.Length == 0) { log.AppendLine("  ! no flower prefabs"); return; }
        int i = 0;
        foreach (var p in All<PlantGrowth>().Where(p => !race.Contains(p)).OrderBy(p => p.transform.position.z).ThenBy(p => p.transform.position.x))
        {
            Undo.RecordObject(p, "bloom");
            if (p.flower) Object.DestroyImmediate(p.flower);
            var plant = Box(p.transform);
            var f = (GameObject)PrefabUtility.InstantiatePrefab(kinds[i++ % kinds.Length]);
            f.name = "Flower";
            foreach (var c in f.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var t in f.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            var ft = f.transform;
            ft.SetParent(p.transform.parent, true);
            ft.rotation = Quaternion.Euler(0, i * 67f, 0) * ft.rotation;
            float h = Box(ft).size.y;
            ft.localScale *= plant.size.y * FlowerHeight / Mathf.Max(0.01f, h);
            var b = Box(ft);
            ft.position += new Vector3(plant.center.x - b.center.x, plant.min.y - b.min.y, plant.center.z - b.center.z);
            f.SetActive(false);
            p.flower = f;
            Dirty(p);
        }
        log.AppendLine("Flowers added to " + i + " seedlings");
    }
    const float FlowerHeight = 1.7f;

    // 5. voice hints
    static void Hints()
    {
        var home = Home();
        var old = home.Find("VoiceHints"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("VoiceHints").transform; root.SetParent(home, false);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "voice hints");

        VoiceHints H(string name, float x, float z, float r, string task, string done, params (string id, string clip, bool tip)[] steps)
        {
            var h = new GameObject("Hint " + name).AddComponent<VoiceHints>();
            h.transform.SetParent(root, false); h.transform.position = new Vector3(x, 1.2f, z);
            h.radius = r; h.stationTaskId = task; h.allDoneClip = done == null ? null : Clip(done);
            h.steps = steps.Select(s => new VoiceHints.Step { id = s.id, clip = Clip(s.clip), optional = s.tip }).ToList();
            return h;
        }

        H("Posters", -3.4f, 11.49f, 2.1f, "posters", "Hint_Done_General", ("point", "Hint_Posters_Point", false));
        var sets = All<HeadsetPortal>().Where(p => p.roomSpawn).OrderBy(p => p.roomSpawn.position.x).ToArray();
        string[] names = { "leaf", "cell", "chloroplast" };
        for (int i = 0; i < sets.Length && i < 3; i++)
        {
            var at = sets[i].transform.position;
            var h = H("Model " + names[i], at.x - 0.4f, at.z + 0.6f, 1.4f, names[i], null, ("study", "Hint_Models_Point", true), ("headset", "Hint_Headset", false));
            Hook(sets[i].GetComponent<XRGrabInteractable>(), x => x.selectEntered, h, "headset");
        }

        var factory = H("Factory", -3.2f, 18.58f, 1.2f, "factory", "Hint_Done_General", ("press", "Hint_Factory_Press", false));
        var shade = H("Sun vs Shade", 3.9f, 21.1f, 1.6f, "sunshade", "Hint_Done_General", ("press", "Hint_SunShade_Press", false));
        foreach (var x in All<XRBaseInteractable>())
            for (int i = x.selectEntered.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                var t = x.selectEntered.GetPersistentTarget(i);
                if (t is FactoryController) { Hook(x, y => y.selectEntered, factory, "press"); break; }
                if (t is SunShadeTimelapse) { Hook(x, y => y.selectEntered, shade, "press"); break; }
            }

        var eq = H("Equation", 4.0f, 15.8f, 1.8f, "equation", "Hint_Done_General", ("hunt", "Hint_Equation_Hunt", false), ("place", "Hint_Equation_Place", false));
        foreach (var m in All<Molecule>().Where(m => m.transform.position.x < 100)) { var g = m.GetComponentInParent<XRGrabInteractable>(true); if (g) Hook(g, x => x.selectEntered, eq, "hunt"); }
        foreach (var e in All<AssemblyChecker>().Where(e => e.taskId == "equation")) foreach (var s in e.slots.Select(k => k.socket)) Hook(s, x => x.selectEntered, eq, "place");

        var exp = H("Experiment", 1.0f, 24.0f, 1.0f, "lamp", "Hint_Exp_Done", ("co2", "Hint_Exp_CO2", false), ("lampon", "Hint_Exp_LampOn", false), ("slide", "Hint_Exp_Slide", false), ("best", "Hint_Exp_Best", false));
        foreach (var l in All<LampBubbles>()) { Hook(l, x => x.onCO2Opened, exp, "co2"); Hook(l, x => x.onLampTurnedOn, exp, "lampon"); Hook(l, x => x.onLampMoved, exp, "slide"); }

        var micro = H("Microscope", 2.69f, 24.0f, 0.75f, "", "Hint_Micro_Done", ("place", "Hint_Micro_Place", false), ("look", "Hint_Micro_Look", true), ("swap", "Hint_Micro_Swap", false));
        foreach (var m in All<MicroscopeViewer>()) { Hook(m, x => x.onSlidePlaced, micro, "place"); Hook(m, x => x.onSlideSwapped, micro, "swap"); }

        var tap = H("Water tap", -4.4f, 24.0f, 2.0f, "water", null, ("tap", "Hint_Water_Tap", false), ("grab", "Hint_Water_Grab", false), ("hose", "Hint_Water_Hose", false), ("carry", "Hint_Water_Carry", false));
        var pour = H("Planter", 4.6f, 11.0f, 2.2f, "water", "Hint_Done_General", ("pour", "Hint_Water_Pour", false));
        pour.gameObject.SetActive(false);         // starts once a can is full
        foreach (var t in All<WaterTap>()) Hook(t, x => x.onTurnedOn, tap, "tap");
        foreach (var c in All<WateringCan>())
        {
            var g = c.GetComponentInParent<XRGrabInteractable>(true); if (g) Hook(g, x => x.selectEntered, tap, "grab");
            Hook(c, x => x.onFull, tap, "hose"); Hook(c, x => x.onFirstPour, tap, "carry"); Hook(c, x => x.onFirstPour, pour, "pour");
            UnityEventTools.AddBoolPersistentListener(c.onFull, pour.gameObject.SetActive, true); Dirty(c);
        }

        var basket = All<XRGrabInteractable>().Where(b => b.name.StartsWith("HangingBasket")).OrderBy(b => b.transform.position.z).FirstOrDefault(b => b.transform.position.x > 0);
        if (basket) { var p = basket.transform.position; H("Hanging plant", p.x, p.z + 1.0f, 0.9f, "", null, ("swing", "Hint_Plant_Swing", true)); }

        // the rack has a sign; it also speaks if somebody adds Hint_Rack.mp3 to the Audio folder
        if (AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "Hint_Rack.mp3")) H("Plant rack", -3.3f, 8.4f, 1.6f, "rack", "Hint_Done_General", ("move", "Hint_Rack", false));
        log.AppendLine("Voice hints: " + root.childCount + " stations");
    }

    static void Hook<T>(T owner, System.Func<T, UnityEventBase> which, VoiceHints h, string step) where T : Component
    {
        if (!owner) return;
        Undo.RecordObject(owner, "voice hints");
        var e = which(owner);
        for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            var t = e.GetPersistentTarget(i); string m = e.GetPersistentMethodName(i);
            if (!t && (m == "MarkDone" || m == "SetActive")) UnityEventTools.RemovePersistentListener(e, i);     // from an earlier run
        }
        UnityEventTools.AddStringPersistentListener(e, h.MarkDone, step);
        Dirty(owner);
    }

    // 6. birds and wind in the wing, door sound at the gate
    static void Ambience()
    {
        var clip = Clip("Nature");
        var home = Home();
        var a = home.Find("WingA_Ambience"); if (!a) { a = new GameObject("WingA_Ambience").transform; a.SetParent(home, false); }
        a.position = new Vector3(0f, 2.5f, 15.5f);
        var s = a.GetComponent<AudioSource>(); if (!s) s = a.gameObject.AddComponent<AudioSource>();
        s.clip = clip; s.loop = true; s.playOnAwake = true; s.volume = 0.3f; s.priority = 200; s.dopplerLevel = 0f;
        s.spatialBlend = 1f; s.spread = 180f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 11f; s.maxDistance = 16f;   // all of Wing A, silent in the hub and the assembly rooms
        if (clip && clip.length > 20f)
        {
            var im = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)); var set = im.defaultSampleSettings;
            if (set.loadType != AudioClipLoadType.Streaming) { set.loadType = AudioClipLoadType.Streaming; im.defaultSampleSettings = set; im.SaveAndReimport(); }   // a long sound: keeps the headset's memory free
        }
        EditorUtility.SetDirty(s);
        log.AppendLine("Ambience: " + (clip ? clip.name + " " + clip.length.ToString("0") + " s" : "missing"));

        foreach (var g in Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(g => g.wingId == "A"))
        {
            log.AppendLine("Gate A: open sound was " + (g.openClip ? g.openClip.name : "empty") + ", close " + (g.closeClip ? g.closeClip.name : "empty"));
            Undo.RecordObject(g, "door sound"); g.openClip = Clip("OpenDoor"); if (!g.closeClip) g.closeClip = Clip("CloseDoor"); Dirty(g);
        }
    }
}
#endif
