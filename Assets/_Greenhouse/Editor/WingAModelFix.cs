#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

// Chlorova > Assembly Room > Model Fix - Run Commands
// Runs the steps listed in DriveUpload/ReportShots/commands.txt (fixes for the assembly rooms and the equation wall,
// and report pictures taken without Play mode). Results go to DriveUpload/ReportShots/result.txt.
public static class WingAModelFix
{
    const string MeshDir = "Assets/_Greenhouse/WingA_Photosynthesis/Models/Assembly";
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<Action> undo = new List<Action>();
    static string Dir => Path.Combine(Application.dataPath, "../DriveUpload/ReportShots/");
    static string V(Vector3 v) => $"({v.x:0.###},{v.y:0.###},{v.z:0.###})";
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static Vector3 V3(string s) { var p = s.Split(','); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }
    static string PathOf(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

    [MenuItem("Chlorova/Assembly Room/Model Fix - Run Commands")]
    static void Run()
    {
        sb.Clear();
        foreach (var raw in File.ReadAllLines(Dir + "commands.txt"))
        {
            var line = raw.Trim(); if (line == "" || line.StartsWith("//")) continue;
            var a = line.Split('|').Select(x => x.Trim()).ToArray();
            try { Do(a); } catch (Exception e) { sb.AppendLine("!! " + line + " -> " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
        }
        File.WriteAllText(Dir + "result.txt", sb.ToString());
        Debug.Log("[ModelFix] commands done\n" + sb.ToString().Substring(0, Mathf.Min(1500, sb.Length)));
    }

    // path from the scene root; "#n" after a name picks the n-th child with that name
    static Transform Get(string path)
    {
        var parts = path.Split('/'); Transform cur = null;
        for (int i = 0; i < parts.Length; i++)
        {
            var nm = parts[i]; int k = 0; int h = nm.IndexOf('#'); if (h >= 0) { k = int.Parse(nm.Substring(h + 1)); nm = nm.Substring(0, h); }
            IEnumerable<Transform> kids = i == 0 ? EditorSceneManager.GetActiveScene().GetRootGameObjects().Select(g => g.transform) : cur.Cast<Transform>();
            cur = kids.Where(t => t.name == nm).Skip(k).FirstOrDefault();
            if (!cur) throw new Exception("not found: " + parts[i] + " in " + path);
        }
        return cur;
    }

    static void Do(string[] a)
    {
        switch (a[0])
        {
            case "shot": Shot(V3(a[2]), V3(a[3]), F(a[4]), a[1], a.Length > 5 ? a[5] : ""); break;
            case "shotin": { var r = Get(a[2]); Shot(r.TransformPoint(V3(a[3])), r.TransformPoint(V3(a[4])), F(a[5]), a[1], a.Length > 6 ? a[6] : ""); break; }
            case "active": { var g = Get(a[1]).gameObject; bool o = g.activeSelf; undo.Add(() => g.SetActive(o)); g.SetActive(a[2] == "1"); break; }
            case "move": { var t = Get(a[1]); KeepT(t); t.position = V3(a[2]); if (a.Length > 3) t.eulerAngles = V3(a[3]); break; }
            case "scale": { var t = Get(a[1]); var o = t.localScale; undo.Add(() => t.localScale = o); t.localScale = V3(a[2]); break; }
            case "set": Set(a); break;
            // grow | plant | size : shows a plant at a growth size with its stem still in the soil, like PlantGrowth does in Play mode
            case "grow": { var t = Get(a[1]); KeepT(t); var o = t.localScale; undo.Add(() => t.localScale = o); float k = F(a[2]); float d = t.position.y - B(t).min.y; t.localScale = o * k; t.position += Vector3.down * (d * (1f - k)); break; }
            case "rs": { var p = typeof(RenderSettings).GetProperty(a[1]); var o = p.GetValue(null); undo.Add(() => p.SetValue(null, o)); p.SetValue(null, Parse(p.PropertyType, a[2])); break; }
            case "call": { var t = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType(a[1])).First(x => x != null); t.GetMethod(a[2], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); break; }
            case "send": { var t = Get(a[1]); var c = t.GetComponent(a[2]); var m = c.GetType().GetMethod(a[3], System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null); m.Invoke(c, null); break; }
            // hose | tap : draws the hose tube in Edit mode (in Play mode WaterTap does this itself)
            case "hose": { var w = Get(a[1]).GetComponent<WaterTap>(); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; typeof(WaterTap).GetField("tubeMesh", bf).SetValue(w, null); typeof(WaterTap).GetMethod("DrawHose", bf).Invoke(w, null); break; }
            case "psim": { var ps = Get(a[1]).GetComponent<ParticleSystem>(); ps.Simulate(F(a[2]), true, true); undo.Add(() => ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear)); break; }
            case "restore": for (int i = undo.Count - 1; i >= 0; i--) { try { undo[i](); } catch { } } undo.Clear(); break;
            case "keep": undo.Clear(); EditorSceneManager.MarkAllScenesDirty(); break;
            case "save": sb.AppendLine("saved " + EditorSceneManager.SaveOpenScenes()); break;
            case "dump": Tree(Get(a[1]), 0, int.Parse(a[2])); break;
            case "env": Env(); break;
            case "place": Place(a[1], a[2] == "1"); break;
            case "fixparts": FixParts(Get(a[1])); break;
            case "fixguard": FixGuard(Get(a[1])); break;
            case "fixequation": FixEquation(Get(a[1])); break;
            case "bake": Bake(Get(a[1]), Get(a[2]), V3(a[3]), F(a[4]), F(a[5])); break;
            case "probes": foreach (var r in Get(a[1]).GetComponentsInChildren<Renderer>(true)) { Undo.RecordObject(r, "probes"); r.lightProbeUsage = a[2] == "1" ? UnityEngine.Rendering.LightProbeUsage.BlendProbes : UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; PrefabUtility.RecordPrefabInstancePropertyModifications(r); } break;
            default: sb.AppendLine("unknown " + a[0]); break;
        }
    }

    static void KeepT(Transform t) { var p = t.position; var q = t.rotation; undo.Add(() => { if (t) t.SetPositionAndRotation(p, q); }); }

    static object Parse(Type t, string s)
    {
        if (t == typeof(float)) return F(s); if (t == typeof(int)) return int.Parse(s); if (t == typeof(bool)) return s == "1";
        if (t.IsEnum) return Enum.Parse(t, s); if (t == typeof(Color)) { var p = s.Split(',').Select(F).ToArray(); return new Color(p[0], p[1], p[2], p.Length > 3 ? p[3] : 1); }
        if (t == typeof(Material)) return AssetDatabase.LoadAssetAtPath<Material>(s); return s;
    }

    // set | path | Component | serialized property | value   (undone by "restore", kept by "keep")
    static void Set(string[] a)
    {
        var c = Get(a[1]).GetComponent(a[2]); var so = new SerializedObject(c); var p = so.FindProperty(a[3]); if (p == null) throw new Exception("no property " + a[3]);
        string old = null;
        switch (p.propertyType)
        {
            case SerializedPropertyType.Boolean: old = p.boolValue ? "1" : "0"; p.boolValue = a[4] == "1"; break;
            case SerializedPropertyType.Integer: case SerializedPropertyType.LayerMask: old = p.intValue.ToString(); p.intValue = int.Parse(a[4]); break;
            case SerializedPropertyType.Enum: old = p.intValue.ToString(); p.intValue = int.Parse(a[4]); break;
            case SerializedPropertyType.Float: old = p.floatValue.ToString(CultureInfo.InvariantCulture); p.floatValue = F(a[4]); break;
            case SerializedPropertyType.String: old = p.stringValue; p.stringValue = a[4].Replace("\\n", "\n"); break;
            case SerializedPropertyType.Vector3: { var v = p.vector3Value; old = $"{v.x.ToString(CultureInfo.InvariantCulture)},{v.y.ToString(CultureInfo.InvariantCulture)},{v.z.ToString(CultureInfo.InvariantCulture)}"; p.vector3Value = V3(a[4]); break; }
            case SerializedPropertyType.Color: { var v = p.colorValue; old = string.Join(",", new[] { v.r, v.g, v.b, v.a }.Select(x => x.ToString(CultureInfo.InvariantCulture))); p.colorValue = (Color)Parse(typeof(Color), a[4]); break; }
            case SerializedPropertyType.ObjectReference: { var o = p.objectReferenceValue; p.objectReferenceValue = a[4] == "" ? null : a[4].StartsWith("Assets/") ? AssetDatabase.LoadAssetAtPath<Object>(a[4]) : (Object)Get(a[4]); undo.Add(() => { var s2 = new SerializedObject(c); s2.FindProperty(a[3]).objectReferenceValue = o; s2.ApplyModifiedPropertiesWithoutUndo(); }); break; }
            default: throw new Exception("type " + p.propertyType);
        }
        so.ApplyModifiedProperties();
        if (old != null) { var b = (string[])a.Clone(); b[4] = old; undo.Add(() => { int n = undo.Count; Set(b); }); }
        sb.AppendLine("set " + a[1] + "." + a[3] + ": " + old + " -> " + a[4]);
        if (c is TMPro.TMP_Text tx) tx.ForceMeshUpdate();
    }

    static void Env()
    {
        sb.AppendLine($"ambient {RenderSettings.ambientMode} sky{RenderSettings.ambientSkyColor} light{RenderSettings.ambientLight} int{RenderSettings.ambientIntensity} refl{RenderSettings.reflectionIntensity} fog {RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogColor} {RenderSettings.fogDensity} skybox {(RenderSettings.skybox ? RenderSettings.skybox.name : "-")} sun {(RenderSettings.sun ? RenderSettings.sun.name : "-")}");
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"LIGHT {PathOf(l.transform)} {V(l.transform.position)} rot{V(l.transform.eulerAngles)} {l.type} on={l.isActiveAndEnabled} int={l.intensity} range={l.range} bake={l.lightmapBakeType} mask={l.cullingMask} shadows={l.shadows}");
        foreach (var l in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"RPROBE {PathOf(l.transform)} {V(l.bounds.center)} {V(l.bounds.size)} {l.mode}");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.size.magnitude > 40)) sb.AppendLine($"HUGE {PathOf(r.transform)} {V(r.bounds.center)} {V(r.bounds.size)} {(r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name + " q" + r.sharedMaterial.renderQueue : "-")}");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.center.x > 250 && !(PathOf(r.transform).Contains("AssemblyRoom")))) sb.AppendLine($"FAR {PathOf(r.transform)} {V(r.bounds.center)} {V(r.bounds.size)}");
        foreach (var nm in new[] { "Floor", "Table", "Backdrop", "PartsArea/PartsTable", "LeafCrossSection/Cuticle", "LeafCrossSection/LowerEpidermis/Epidermis" })
        { var r = Get("WingA_Props/AssemblyRoom_Leaf/" + nm).GetComponent<Renderer>(); var m = r.sharedMaterial; sb.AppendLine($"R {nm} lm={r.lightmapIndex} probe={r.lightProbeUsage} refl={r.reflectionProbeUsage} static={GameObjectUtility.GetStaticEditorFlags(r.gameObject)} layer={r.gameObject.layer} batched={r.isPartOfStaticBatch} mat={m.name} sh={m.shader.name} q={m.renderQueue} kw={string.Join(",", m.shaderKeywords)} base={(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")}"); }
        var pa = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; sb.AppendLine("pipeline " + (pa ? pa.name : "-") + " quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
    }

    static Bounds B(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray(); if (rs.Length == 0) return new Bounds(t.position, Vector3.zero); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

    // Shows a room (or the equation wall) with every piece in its slot and every layer visible (layers off if show = false)
    static void Place(string path, bool done)
    {
        var ch = Get(path).GetComponent<AssemblyChecker>();
        foreach (var rv in ch.GetComponentsInChildren<LayerReveal>(true)) foreach (var e in rv.entries.Where(e => e.layer)) { var g = e.layer; bool o = g.activeSelf; undo.Add(() => { if (g) g.SetActive(o); }); g.SetActive(done); }
        if (!done) return;
        var ms = Object.FindObjectsByType<Molecule>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => PathOf(m.transform).StartsWith(path + "/")).ToList();
        foreach (var s in ch.slots.Where(s => s.socket))
        {
            var m = ms.FirstOrDefault(x => x.moleculeId == s.expectedId); if (!m) { sb.AppendLine("place: nothing for " + s.expectedId); continue; }
            ms.Remove(m); var item = m.GetComponentInParent<XRGrabInteractable>(true) ? m.GetComponentInParent<XRGrabInteractable>(true).transform : m.transform;
            KeepT(item); var at = s.socket.attachTransform ? s.socket.attachTransform : s.socket.transform; var gr = item.GetComponent<XRGrabInteractable>();
            var ia = gr && gr.attachTransform ? gr.attachTransform : item;
            var rel = Quaternion.Inverse(item.rotation) * ia.rotation; var lp = item.InverseTransformPoint(ia.position);
            item.rotation = at.rotation * Quaternion.Inverse(rel); item.position = at.position - item.TransformVector(lp);
            sb.AppendLine($"  {s.expectedId}: {item.name} at slot, centre off by {V(B(item).center - at.position)} size {V(B(item).size)}");
            if (s.indicator) { var r = s.indicator; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", new Color(.25f, .8f, .3f)); r.SetPropertyBlock(b); undo.Add(() => { if (r) r.SetPropertyBlock(null); }); }
        }
    }

    // Every part: the shape is moved so its middle sits on the part's own pivot, so it lands ON the slot instead of beside it.
    static void FixParts(Transform room)
    {
        foreach (Transform p in room.Find("PartsArea"))
        {
            if (!p.GetComponent<XRGrabInteractable>() || p.childCount == 0) continue;
            var c = B(p).center; var d = c - p.position; if (d.magnitude < 0.004f) continue;
            var kids = p.Cast<Transform>().Select(k => (k, k.position)).ToArray();
            Undo.RecordObject(p, "centre part"); p.position = c;
            foreach (var (k, pos) in kids) { Undo.RecordObject(k, "centre part"); k.position = pos; PrefabUtility.RecordPrefabInstancePropertyModifications(k); }
            PrefabUtility.RecordPrefabInstancePropertyModifications(p);
            sb.AppendLine($"  {p.name}: pivot was {d.magnitude:0.00} m off, now centred");
        }
        EditorSceneManager.MarkAllScenesDirty();
    }

    // The guard cells' shapes were lying next to Part_GuardCell instead of inside it, so the part was invisible and could not be placed.
    static void FixGuard(Transform room)
    {
        var area = room.Find("PartsArea"); var part = area.Find("Part_GuardCell"); var loose = area.Find("Guard Cells");
        if (!part || !loose) { sb.AppendLine("guard cells already fine"); return; }
        var old = part.Find("Guard Cells Mesh"); if (old) Object.DestroyImmediate(old.gameObject);
        var c = B(loose).center;
        Undo.RecordObject(part, "guard"); part.position = c;
        var go = new GameObject("Guard Cells Mesh"); go.transform.SetParent(part, false); go.transform.position = c; go.transform.rotation = loose.rotation; go.transform.localScale = Vector3.one / Mathf.Max(0.0001f, part.lossyScale.x);
        Combine(loose, go.transform, "Part_GuardCells", go);
        var box = go.AddComponent<BoxCollider>(); box.center = go.GetComponent<MeshFilter>().sharedMesh.bounds.center; box.size = go.GetComponent<MeshFilter>().sharedMesh.bounds.size;
        loose.gameObject.SetActive(false);
        var gr = part.GetComponent<XRGrabInteractable>(); gr.colliders.Clear();
        PrefabUtility.RecordPrefabInstancePropertyModifications(part); PrefabUtility.RecordPrefabInstancePropertyModifications(loose.gameObject);
        var m = part.GetComponent<Molecule>(); sb.AppendLine("guard cells part rebuilt, id " + (m ? m.moleculeId : "none") + " size " + V(B(part).size));
        EditorSceneManager.MarkAllScenesDirty();
    }

    static void Combine(Transform src, Transform space, string asset, GameObject into)
    {
        var groups = new Dictionary<Material, List<CombineInstance>>();
        foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<MeshRenderer>(); if (!r || !mf.sharedMesh || mf.GetComponent<TMPro.TMP_Text>()) continue;
            if (!mf.gameObject.activeSelf && mf.transform != src) continue;
            for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
            {
                var mat = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]; if (!mat) continue;
                if (!groups.TryGetValue(mat, out var l)) groups[mat] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = space.worldToLocalMatrix * mf.transform.localToWorldMatrix });
            }
        }
        var subs = new List<CombineInstance>();
        foreach (var g in groups.Values) { var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(g.ToArray(), true, true); subs.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity }); }
        var full = new Mesh { name = asset, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; full.CombineMeshes(subs.ToArray(), false, false); full.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder(MeshDir)) { Directory.CreateDirectory(MeshDir); AssetDatabase.Refresh(); }
        var path = MeshDir + "/" + asset + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(full, path);
        var f = into.GetComponent<MeshFilter>(); if (!f) f = into.AddComponent<MeshFilter>(); f.sharedMesh = full;
        var mr = into.GetComponent<MeshRenderer>(); if (!mr) mr = into.AddComponent<MeshRenderer>(); mr.sharedMaterials = groups.Keys.ToArray();
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        sb.AppendLine($"  mesh {asset}: {full.vertexCount} verts, {groups.Count} materials");
    }

    // bake | room | Wing A model | local position | yaw | height in metres
    // Replaces the room's demonstration model by one mesh per layer taken straight from the Wing A model.
    static void Bake(Transform room, Transform source, Vector3 at, float yaw, float height)
    {
        var rv = room.GetComponentInChildren<LayerReveal>(true); if (!rv) { sb.AppendLine("no LayerReveal"); return; }
        var old = room.Find("DemoModel"); if (old) Object.DestroyImmediate(old.gameObject);
        var layers = rv.entries.Select(e => source.Find(e.layer ? e.layer.name : "?")).ToArray();
        // when run again the entries point at the baked layers, which keep the Wing A names
        for (int i = 0; i < layers.Length; i++) if (!layers[i]) sb.AppendLine("!! no Wing A layer for " + rv.entries[i].slotId);
        var bs = layers.Where(l => l).Select(l => { var rs = l.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }).ToArray();
        var all = bs[0]; foreach (var b in bs) all.Encapsulate(b);
        var root = new GameObject("DemoModel").transform; root.SetParent(null); root.position = new Vector3(all.center.x, all.min.y, all.center.z); root.rotation = source.rotation;
        var names = new GameObject[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            if (!layers[i]) continue;
            var g = new GameObject(layers[i].name); g.transform.SetParent(root, false); Combine(layers[i], g.transform, room.name.Replace("AssemblyRoom_", "") + "_" + rv.entries[i].slotId, g); names[i] = g;
        }
        root.SetParent(room, false); root.localPosition = at; root.localRotation = Quaternion.Euler(0, yaw, 0); root.localScale = Vector3.one * (height / all.size.y);
        Undo.RecordObject(rv, "reveal"); for (int i = 0; i < names.Length; i++) if (names[i]) rv.entries[i].layer = names[i];
        EditorUtility.SetDirty(rv); PrefabUtility.RecordPrefabInstancePropertyModifications(rv);
        foreach (Transform k in rv.transform) { k.gameObject.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(k.gameObject); }
        sb.AppendLine($"baked {room.name}: Wing A size {V(all.size)}, room size {V(B(root).size)}");
        EditorSceneManager.MarkAllScenesDirty();
    }

    // Equation wall: the molecule goes on the top slot and its name sign on the bottom slot, never the other way round.
    static void FixEquation(Transform wall)
    {
        var ch = wall.GetComponent<AssemblyChecker>(); Undo.RecordObject(ch, "equation");
        foreach (var s in ch.slots) if (s.socket.name.StartsWith("sign_")) { sb.AppendLine($"  slot {s.socket.name}: '{s.expectedId}' -> '{s.socket.name}'"); s.expectedId = s.socket.name; }
        EditorUtility.SetDirty(ch); PrefabUtility.RecordPrefabInstancePropertyModifications(ch);
        foreach (var m in wall.GetComponentsInChildren<Molecule>(true)) if (m.name.StartsWith("Sign_")) { Undo.RecordObject(m, "equation"); sb.AppendLine($"  {m.name}: '{m.moleculeId}' -> '{m.name.ToLower()}'"); m.moleculeId = m.name.ToLower(); EditorUtility.SetDirty(m); PrefabUtility.RecordPrefabInstancePropertyModifications(m); }
        EditorSceneManager.MarkAllScenesDirty();
    }

    static void Tree(Transform t, int d, int max)
    {
        var mf = t.GetComponent<MeshFilter>(); var rn = t.GetComponent<Renderer>();
        sb.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " OFF") + " p" + V(t.position) + " r" + V(t.eulerAngles) + " s" + V(t.lossyScale) + (mf ? " mesh=" + (mf.sharedMesh ? mf.sharedMesh.vertexCount.ToString() : "NULL") : "")
            + (rn ? " " + (rn.sharedMaterial ? rn.sharedMaterial.name : "nomat") + " c" + V(rn.bounds.center) + " b" + V(rn.bounds.size) + (rn.enabled ? "" : " HIDDEN") : "") + " [" + string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter)).Select(c => c.GetType().Name)) + "]" + (d >= max && t.childCount > 0 ? " kids=" + t.childCount : ""));
        if (d >= max) return; int i = 0; foreach (Transform c in t) { if (++i > 60) { sb.AppendLine("..."); break; } Tree(c, d + 1, max); }
    }

    // options: "sun" = plain light from behind the camera instead of the scene sun
    static void Shot(Vector3 pos, Vector3 look, float fov, string name, string opt)
    {
        int pw = 1920, ph = 1080; if (opt.Contains("small")) { pw = 960; ph = 540; }
        Canvas.ForceUpdateCanvases();
        var go = new GameObject("_V") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 150; cam.aspect = (float)pw / ph; cam.useOcclusionCulling = false;
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
        GameObject lg = null; var off = new List<Light>(); var os = RenderSettings.sun;
        if (opt.Contains("sun"))
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.enabled)) { l.enabled = false; off.Add(l); }
            lg = new GameObject("_L"); lg.transform.rotation = Quaternion.LookRotation((look - pos).normalized + Vector3.down * 0.8f); var lt = lg.AddComponent<Light>(); lt.type = LightType.Directional; lt.intensity = 1.1f; lt.shadows = LightShadows.None; RenderSettings.sun = lt;
        }
        var rt = new RenderTexture(pw, ph, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
        if (opt.Contains("plain")) cam.Render();
        else { var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt }; for (int k = 0; k < 2; k++) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); }
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply(); RenderTexture.active = prev;
        File.WriteAllBytes(Dir + name + ".jpg", tex.EncodeToJPG(93));
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        foreach (var l in off) l.enabled = true; RenderSettings.sun = os; if (lg) Object.DestroyImmediate(lg);
        sb.AppendLine("shot " + name);
    }
}
#endif
