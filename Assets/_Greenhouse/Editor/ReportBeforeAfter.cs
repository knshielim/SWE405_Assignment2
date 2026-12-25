#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Chlorova > Report > Snapshot Before and After (Edit mode)
// Renders report pictures of Wing A stations before and after they are completed, without Play mode:
// the equation wall, every assembly room, the microscope, plus close-ups of the headset stations, CO2 valve,
// clipboard and lamp rail. Things are moved only for the picture and put back straight after; nothing is saved.
public static class ReportBeforeAfter
{
    static readonly List<System.Action> undo = new List<System.Action>();
    static System.Text.StringBuilder log;

    [MenuItem("Chlorova/Report/Snapshot Before and After (Edit mode)")]
    static void Run()
    {
        if (Application.isPlaying) return;
        log = new System.Text.StringBuilder("Before / after shots\n====================\n");
        try { Equation(); } catch (System.Exception e) { log.AppendLine("equation: " + e.Message); } finally { Restore(); }
        int r = 0;
        foreach (var ch in Object.FindObjectsByType<AssemblyChecker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            try { Room(ch, ++r); } catch (System.Exception e) { log.AppendLine("room: " + e.Message); } finally { Restore(); }
        }
        try { Microscope(); } catch (System.Exception e) { log.AppendLine("microscope: " + e.Message); } finally { Restore(); }
        try { CloseUps(); } catch (System.Exception e) { log.AppendLine("close-ups: " + e.Message); } finally { Restore(); }
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/ReportShots/before_after.txt"), log.ToString());
        Debug.Log(log.ToString());
    }

    // ---------------------------------------------------------------- helpers
    static void Restore() { for (int i = undo.Count - 1; i >= 0; i--) { try { undo[i](); } catch { } } undo.Clear(); }
    static void Keep(Transform t) { var p = t.position; var q = t.rotation; undo.Add(() => { if (t) t.SetPositionAndRotation(p, q); }); }
    static void KeepActive(GameObject g) { bool a = g.activeSelf; undo.Add(() => { if (g) g.SetActive(a); }); }
    static void KeepMats(Renderer r) { var m = r.sharedMaterials; undo.Add(() => { if (r) r.sharedMaterials = m; }); }
    static void Tint(Renderer r, Color c)
    {
        var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c); b.SetColor("_EmissionColor", c * 0.6f);
        r.SetPropertyBlock(b); undo.Add(() => { if (r) r.SetPropertyBlock(new MaterialPropertyBlock()); });
    }
    static void KeepText(TMP_Text t) { var s = t.text; undo.Add(() => { if (t) t.text = s; }); }

    static Transform Grabbable(Component c)
    {
        var g = c.GetComponentInParent<XRGrabInteractable>(true);
        return g ? g.transform : c.transform;
    }

    // put a grabbable where a socket holds it
    static void IntoSocket(Transform item, XRSocketInteractor socket)
    {
        Keep(item);
        var at = socket.attachTransform ? socket.attachTransform : socket.transform;
        var grab = item.GetComponent<XRGrabInteractable>();
        var a = grab && grab.attachTransform ? grab.attachTransform : item;
        var localRot = Quaternion.Inverse(item.rotation) * a.rotation;
        var rot = at.rotation * Quaternion.Inverse(localRot);
        var localPos = item.InverseTransformPoint(a.position);
        item.rotation = rot;
        item.position = at.position - item.TransformVector(localPos);
    }

    // a camera spot around a target with nothing in between (tries the side facing the player first)
    static Vector3 ClearSpot(Vector3 target, Vector3 preferredDir, float dist, float up)
    {
        preferredDir.y = 0; if (preferredDir.sqrMagnitude < 0.01f) preferredDir = Vector3.back; preferredDir.Normalize();
        for (int k = 0; k < 8; k++)
        {
            var d = Quaternion.AngleAxis((k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 45f, Vector3.up) * preferredDir;
            var cam = target + d * dist + Vector3.up * up;
            if (!Physics.Linecast(cam, target + d * 0.15f)) return cam;
        }
        return target + preferredDir * dist + Vector3.up * up;
    }

    static Transform NearestTP(Vector3 p) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("TP_")).OrderBy(t => (t.position - p).sqrMagnitude).FirstOrDefault();

    // camera at a player's eye height, at a spot, looking at a point
    static void Eye(Vector3 from, Vector3 target, float fov, string name)
    {
        View(from, Quaternion.LookRotation(target - from), fov, name);
        log.AppendLine(name);
    }

    static void View(Vector3 pos, Quaternion rot, float fov, string name)
    {
        int pw = 1600, ph = 900;
        var go = new GameObject("_View") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 150f; cam.aspect = (float)pw / ph;
        go.transform.SetPositionAndRotation(pos, rot);
        var rt = new RenderTexture(pw, ph, 24); cam.targetTexture = rt;
        var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        var dir = System.IO.Path.Combine(Application.dataPath, "../DriveUpload/ReportShots"); System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }

    static Bounds BoundsOf(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    // ---------------------------------------------------------------- equation wall
    static void Equation()
    {
        var eq = Object.FindFirstObjectByType<EquationChecker>(FindObjectsInactive.Include);
        if (!eq) { log.AppendLine("no EquationChecker"); return; }
        var wallCentre = eq.slots.Select(s => s.socket.transform.position).Aggregate(Vector3.zero, (a, b) => a + b) / eq.slots.Length;
        var tp = NearestTP(wallCentre);
        var from = (tp ? tp.position : wallCentre - Vector3.forward * 2f) + Vector3.up * 1.6f;
        var flat = wallCentre - from; flat.y = 0; from -= flat.normalized * 0.5f;
        Eye(from, wallCentre, 62f, "equation_before");

        var molecules = Object.FindObjectsByType<Molecule>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var used = new HashSet<Molecule>();
        foreach (var s in eq.slots)
        {
            var m = molecules.Where(x => x.moleculeId == s.expectedId && !used.Contains(x)).OrderBy(x => (x.transform.position - s.socket.transform.position).sqrMagnitude).FirstOrDefault();
            if (!m) { log.AppendLine("  no molecule " + s.expectedId); continue; }
            used.Add(m);
            IntoSocket(Grabbable(m), s.socket);
            if (s.indicator) Tint(s.indicator, eq.correct);
        }
        Eye(from, wallCentre, 62f, "equation_after");
    }

    // ---------------------------------------------------------------- assembly rooms
    static void Room(AssemblyChecker ch, int n)
    {
        var name = "room" + n + "_" + Clean(ch.name);
        var sockets = ch.slots.Where(s => s.socket).Select(s => s.socket.transform.position).ToArray();
        var c = sockets.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, sockets.Length);
        Vector3 from;
        if (ch.portal && ch.portal.roomSpawn) from = ch.portal.roomSpawn.position + Vector3.up * 1.6f;
        else from = c - ch.transform.forward * 2f + Vector3.up * 0.8f;
        var flatTo = c - from; flatTo.y = 0;
        from = c - flatTo.normalized * Mathf.Clamp(flatTo.magnitude, 1.2f, 2.2f) + Vector3.up * 0.9f;   // a step back from the table, a little above it
        var look = c + Vector3.up * 0.35f;
        // the rooms are lit at run time; for the picture a soft light is added at the camera
        RoomLight(from, look);
        var demo = Object.FindObjectsByType<LayerDemo>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.checker == ch);
        var reveal = Object.FindObjectsByType<LayerReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.checker == ch);

        // before: see-through layers, hidden reveal layers, parts where they start
        if (demo && demo.ghostMaterial)
            foreach (var p in demo.pieces.Where(p => p))
                foreach (var r in p.GetComponentsInChildren<Renderer>(true)) { KeepMats(r); r.sharedMaterials = Enumerable.Repeat(demo.ghostMaterial, r.sharedMaterials.Length).ToArray(); }
        if (reveal) foreach (var e in reveal.entries.Where(e => e.layer)) { KeepActive(e.layer); e.layer.SetActive(false); }
        View(from, Quaternion.LookRotation(look - from), 70f, name + "_before"); log.AppendLine(name + "_before");
        Restore();
        RoomLight(from, look);

        // after: every part in its slot, layers solid and shown, slot lights green, labels green
        var parts = Object.FindObjectsByType<Molecule>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var used = new HashSet<Molecule>();
        foreach (var s in ch.slots.Where(s => s.socket))
        {
            var m = parts.Where(x => x.moleculeId == s.expectedId && !used.Contains(x)).OrderBy(x => (x.transform.position - s.socket.transform.position).sqrMagnitude).FirstOrDefault();
            if (m && (m.transform.position - s.socket.transform.position).magnitude < 12f) { used.Add(m); IntoSocket(Grabbable(m), s.socket); }
            if (s.indicator) Tint(s.indicator, new Color(0.25f, 0.8f, 0.3f));
        }
        if (demo && demo.labels != null)
            foreach (var l in demo.labels.Where(l => l)) { var lc = l.color; var st = l.fontStyle; l.color = new Color(0.55f, 0.95f, 0.45f); l.fontStyle = FontStyles.Bold; var lab = l; undo.Add(() => { if (lab) { lab.color = lc; lab.fontStyle = st; } }); }
        View(from, Quaternion.LookRotation(look - from), 70f, name + "_after"); log.AppendLine(name + "_after");
    }

    // Only the main light works in this project's mobile render settings, and the rooms are closed boxes,
    // so for the picture the sun is swapped for a light without shadows that shines from behind the camera.
    static void RoomLight(Vector3 from, Vector3 look)
    {
        var suns = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.enabled).ToArray();
        foreach (var l in suns) { l.enabled = false; var k = l; undo.Add(() => { if (k) k.enabled = true; }); }
        var go = new GameObject("_RoomLight") { hideFlags = HideFlags.HideAndDontSave };
        go.transform.rotation = Quaternion.LookRotation((look - from).normalized + Vector3.down * 0.8f);
        var lt = go.AddComponent<Light>(); lt.type = LightType.Directional; lt.intensity = 1.3f; lt.shadows = LightShadows.None; lt.color = new Color(1f, 0.97f, 0.92f);
        var oldSun = RenderSettings.sun; RenderSettings.sun = lt;
        undo.Add(() => { RenderSettings.sun = oldSun; if (go) Object.DestroyImmediate(go); });
    }

    static string Clean(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray());

    // ---------------------------------------------------------------- microscope
    static void Microscope()
    {
        var mv = Object.FindFirstObjectByType<MicroscopeViewer>(FindObjectsInactive.Include);
        if (!mv || !mv.stageSocket) { log.AppendLine("no microscope"); return; }
        var target = mv.stageSocket.transform.position + Vector3.up * 0.15f;
        var screen = mv.viewImage ? mv.viewImage.canvas.transform : null;
        var tp = NearestTP(target);
        var stand = tp ? tp.position : target - Vector3.forward;
        var toward = screen ? -screen.forward : stand - target;
        var from = ClearSpot(target, toward, 1.2f, 0.45f);
        Eye(from, screen ? (target + screen.position) * 0.5f : target, 60f, "microscope_before");

        var slide = Object.FindObjectsByType<SlideSample>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(s => (s.transform.position - target).sqrMagnitude).FirstOrDefault();
        if (slide)
        {
            IntoSocket(Grabbable(slide), mv.stageSocket);
            if (mv.viewImage) { var en = mv.viewImage.enabled; var tx = mv.viewImage.texture; mv.viewImage.texture = slide.view; mv.viewImage.enabled = true; var vi = mv.viewImage; undo.Add(() => { if (vi) { vi.texture = tx; vi.enabled = en; } }); }
            if (mv.titleText) { KeepText(mv.titleText); mv.titleText.text = slide.sampleName; }
            if (mv.descriptionText) { KeepText(mv.descriptionText); mv.descriptionText.text = slide.description; }
            if (mv.emptyMessage) { KeepActive(mv.emptyMessage); mv.emptyMessage.SetActive(false); }
            if (mv.stageLight) { var on = mv.stageLight.enabled; mv.stageLight.enabled = true; var li = mv.stageLight; undo.Add(() => { if (li) li.enabled = on; }); }
        }
        Eye(from, screen ? (target + screen.position) * 0.5f : target, 60f, "microscope_after");
        if (screen)
        {
            var sf = screen.forward; var sp = mv.viewImage.transform.position;
            View(sp - sf * 0.9f, Quaternion.LookRotation(sf, Vector3.up), 45f, "microscope_screen_a");
            View(sp + sf * 0.9f, Quaternion.LookRotation(-sf, Vector3.up), 45f, "microscope_screen_b");
            var mid = (target + sp) * 0.5f;
            View(mid - sf * 1.5f + Vector3.up * 0.2f, Quaternion.LookRotation(mid - (mid - sf * 1.5f + Vector3.up * 0.2f)), 60f, "microscope_station_a");
            View(mid + sf * 1.5f + Vector3.up * 0.2f, Quaternion.LookRotation(mid - (mid + sf * 1.5f + Vector3.up * 0.2f)), 60f, "microscope_station_b");
            log.AppendLine("microscope screen and station from both sides");
        }
    }

    // ---------------------------------------------------------------- close-ups
    static void CloseUps()
    {
        int i = 0;
        foreach (var hp in Object.FindObjectsByType<HeadsetPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var p = hp.transform.position; var tp = NearestTP(p);
            Eye(ClearSpot(p, (tp ? tp.position : p - Vector3.forward) - p, 0.9f, 0.35f), p, 55f, "headset_" + (++i));
        }
        var lamp = Object.FindFirstObjectByType<LampBubbles>();
        if (lamp)
        {
            var tp = NearestTP(lamp.lampHead.position);
            var toward = lamp.lampHead.position - tp.position; toward.y = 0; toward.Normalize();
            if (lamp.readout) { var r = lamp.readout.transform; Eye(r.position - r.forward * 0.55f + Vector3.up * 0.25f, r.position, 50f, "clipboard"); }
            var rulerMid = lamp.rulerZero && lamp.rulerFifty ? (lamp.rulerZero.position + lamp.rulerFifty.position) * 0.5f : lamp.lampHead.position;
            Eye(rulerMid - toward * 0.7f + Vector3.up * 0.55f, (rulerMid + lamp.lampHead.position) * 0.5f, 55f, "lamp_rail");
        }
        var valve = Object.FindFirstObjectByType<ValveControl>(FindObjectsInactive.Include);
        if (valve)
        {
            var p = valve.transform.position; var tp = NearestTP(p);
            var flat = p - tp.position; flat.y = 0;
            Eye(p - flat.normalized * 0.8f + Vector3.up * 0.2f, p, 55f, "valve");
        }
    }
}
#endif
