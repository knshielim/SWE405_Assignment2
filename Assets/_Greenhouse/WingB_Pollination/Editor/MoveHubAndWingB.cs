using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Greenhouse > 1 puts the new hub and Wing B into the main scene. It doesn't save, so you can look first.
// Greenhouse > 2 shrinks and saves the main scene, and checks that GitHub will accept its size.
// Greenhouse > 3 makes one connected floor: Wing C's tiles run on through the hub into Wings A and B. It doesn't save.
// Hub.unity and WingB_Pollination.unity are only read, never saved.
public static class MoveHubAndWingB
{
    const string MainScene = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";
    const string HubScene = "Assets/_Greenhouse/WingB_Pollination/Scenes/Hub.unity";
    const string WingScene = "Assets/_Greenhouse/WingB_Pollination/Scenes/WingB_Pollination.unity";
    const string Backup = "Logs/SWE405_Greenhouse_before_move.unity";
    const string FloorA = "Assets/_Greenhouse/WingB_Pollination/Materials/M_Floor_WingA.mat";
    const long GitHubLimit = 100L * 1024 * 1024;

    // The wing fronts (Frame, Frame (1), Frame (2)) stay behind, because the wings in the main scene have their own.
    // Only Wing B's door comes along: Wings A and C keep their own doors and gates. Player and simulator stay behind too.
    static readonly string[] FromHub = { "Hub", "Hub_LowPoly", "Entrance_Sign", "Frame (3)", "Hub_TeleportFloor", "Hub_LevelSystem" };

    [MenuItem("Greenhouse/1. Move Hub And Wing B Into Main Scene")]
    static void Move()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var main = SceneManager.GetActiveScene();
        if (main.path != MainScene || SceneManager.sceneCount != 1) { Say("Open only SWE405_Greenhouse first."); return; }
        if (main.isDirty) { Say("The main scene has unsaved changes. Save it with Ctrl+S, or open it again."); return; }
        if (Root(main, "HubArea")) { Say("The new hub is already in the main scene.\n\nNothing was changed."); return; }
        foreach (var name in new[] { "Hub", "WingA", "WingB", "WingC", "WingB_Root" })
            if (!Root(main, name)) { Say("I can't find " + name + " in the main scene.\n\nNothing was changed."); return; }

        string problem;
        try
        {
            Directory.CreateDirectory("Logs");
            File.Copy(main.path, Backup, true);
            problem = Run(main);
        }
        catch (System.Exception e) { Debug.LogException(e); problem = "Something went wrong: " + e.Message; }
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            if (SceneManager.GetSceneAt(i) != main) EditorSceneManager.CloseScene(SceneManager.GetSceneAt(i), true);

        if (problem != null) { Say(problem + "\n\nDO NOT SAVE. Open SWE405_Greenhouse again and choose Don't Save."); return; }
        EditorSceneManager.MarkSceneDirty(main);
        Say("Done, but not saved yet.\n\nLook at the hub, the three doors and Wing B.\n\nRight: click Greenhouse > 2.\nWrong: open SWE405_Greenhouse again and choose Don't Save.");
    }

    [MenuItem("Greenhouse/2. Shrink And Save Main Scene")]
    static void Save()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var main = SceneManager.GetActiveScene();
        if (main.path != MainScene || SceneManager.sceneCount != 1 || !Root(main, "HubArea")) { Say("Open SWE405_Greenhouse and run step 1 first."); return; }
        // The group's own tool: it stores each mesh once and saves the scene
        if (!EditorApplication.ExecuteMenuItem("Chlorova/Shrink Main Scene (share identical meshes)")) { Say("I can't find Chlorova > Shrink Main Scene. Nothing was saved."); return; }
        long size = new FileInfo(MainScene).Length;
        string text = $"The main scene is saved. It is {size / 1024 / 1024} MB.\n\n";
        Say(text + (size < GitHubLimit ? "GitHub's limit is 100 MB, so you can push it." : "That is over GitHub's 100 MB limit. DON'T COMMIT it. Tell Claude the size."));
    }

    [MenuItem("Greenhouse/3. Connect All Floors")]
    static void Floors()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var main = SceneManager.GetActiveScene();
        if (main.path != MainScene || SceneManager.sceneCount != 1 || !Root(main, "HubArea")) { Say("Open SWE405_Greenhouse and run step 1 first."); return; }
        string problem;
        try { problem = Connect(main); }
        catch (System.Exception e) { Debug.LogException(e); problem = "Something went wrong: " + e.Message; }
        if (problem != null) { Say(problem + "\n\nDO NOT SAVE. Open SWE405_Greenhouse again and choose Don't Save."); return; }
        EditorSceneManager.MarkSceneDirty(main);
        Say("The floors are connected, but not saved yet.\n\nLook at the three places where the hub meets a wing.\n\nRight: click Greenhouse > 2 to save.\nWrong: open SWE405_Greenhouse again and choose Don't Save.");
    }

    // One tile pattern for the whole greenhouse: Wing C's own pattern runs on through the hub into Wings A and B.
    // Wing C itself is only read. Null when it worked.
    static string Connect(Scene main)
    {
        var wingC = Root(main, "WingC");
        var c = wingC ? wingC.transform.Find("Floor") : null;
        var tile = c ? c.GetComponent<MeshRenderer>().sharedMaterial : null;
        if (!tile) return "I can't find Wing C's floor.";
        var b = Root(main, "WingB").transform.Find("Floor");
        if (!b) return "I can't find Wing B's floor.";
        // Where a point in the world is on Wing C's floor, from 0 to 1 over its 12 x 20 m
        Vector2 OnC(Vector3 world) { var p = c.InverseTransformPoint(world); return new Vector2(p.x + 0.5f, p.z + 0.5f); }

        // ---- Wing A: its floor is one part of a bigger model, so it gets its own copy of the material, moved to Wing C's pattern
        MeshRenderer rA = null; int slot = -1; var boxA = new Bounds();
        foreach (var r in Root(main, "WingA").GetComponentsInChildren<MeshRenderer>())
        {
            var mesh = r.enabled && r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
            for (int i = 0; mesh && i < mesh.subMeshCount && i < r.sharedMaterials.Length; i++)
            {
                var part = mesh.GetSubMesh(i).bounds; var size = Vector3.Scale(part.size, r.transform.lossyScale);
                if (Mathf.Abs(size.x - 12f) < 0.1f && Mathf.Abs(size.z - 20f) < 0.1f && size.y < 0.25f) { rA = r; slot = i; boxA = part; }
            }
        }
        if (!rA) return "I can't find Wing A's floor.";
        Vector2 a00 = OnC(rA.transform.TransformPoint(new Vector3(boxA.min.x, boxA.max.y, boxA.min.z)));
        Vector2 a10 = OnC(rA.transform.TransformPoint(new Vector3(boxA.max.x, boxA.max.y, boxA.min.z))) - a00;
        Vector2 a01 = OnC(rA.transform.TransformPoint(new Vector3(boxA.min.x, boxA.max.y, boxA.max.z))) - a00;
        if (Mathf.Abs(a10.y) > 0.001f || Mathf.Abs(a01.x) > 0.001f) return "Wing A's floor is turned in a way I didn't expect.";
        var matA = AssetDatabase.LoadAssetAtPath<Material>(FloorA);
        if (!matA) { matA = new Material(tile); AssetDatabase.CreateAsset(matA, FloorA); }
        matA.CopyPropertiesFromMaterial(tile);
        var scale = tile.GetTextureScale("_BaseMap");
        foreach (var map in new[] { "_BaseMap", "_BumpMap" })
        {
            matA.SetTextureScale(map, new Vector2(a10.x, a01.y) * scale);
            matA.SetTextureOffset(map, a00 * scale + tile.GetTextureOffset("_BaseMap"));
        }
        // A pattern turned by 180 degrees also needs its bumps turned
        if (a10.x < 0f && a01.y < 0f) matA.SetFloat("_BumpScale", -tile.GetFloat("_BumpScale"));
        EditorUtility.SetDirty(matA);
        AssetDatabase.SaveAssetIfDirty(matA);
        Undo.RecordObject(rA, "Connect floors");
        var mats = rA.sharedMaterials; mats[slot] = matA; rA.sharedMaterials = mats;
        PrefabUtility.RecordPrefabInstancePropertyModifications(rA);

        // ---- the hub and Wing B: new floor pieces with Wing C's pattern. The old pieces are only hidden, so players still stand on them.
        var area = Root(main, "HubArea").transform;
        var before = area.Find("Floor_Connected");
        if (before) Undo.DestroyObjectImmediate(before.gameObject);
        var parent = new GameObject("Floor_Connected").transform;
        SceneManager.MoveGameObjectToScene(parent.gameObject, main);
        parent.SetParent(area, false);
        parent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Undo.RegisterCreatedObjectUndo(parent.gameObject, "Connect floors");

        var old = area.Find("Hub_LowPoly").GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Floor ")).ToList();
        if (!old.Any(r => Box(r).size.x > 11f && Box(r).size.z > 11f)) return "I can't find the hub's floor.";
        old.Add(b.GetComponent<MeshRenderer>());
        foreach (var r in old)
        {
            var box = Box(r);
            Vector3 lo = box.min, hi = box.max;
            if (r.transform != b && box.size.x > 11f)
            {
                // The middle of the hub reaches 10 cm into each wing and lies 2 mm higher. That covers the white beams and the floors that overlapped.
                float edgeB = Box(b.GetComponent<MeshRenderer>()).min.x + 0.1f;
                float edgeC = c.TransformPoint(new Vector3(0f, 0f, -0.5f)).z - 0.1f;
                float edgeA = rA.transform.TransformPoint(boxA.min).z + 0.1f;
                if (Mathf.Abs(edgeA - hi.z) > 0.3f || Mathf.Abs(edgeC - lo.z) > 0.3f || Mathf.Abs(edgeB - hi.x) > 0.3f) return "The wings are not where I expected them.";
                hi = new Vector3(edgeB, hi.y + 0.002f, edgeA);
                lo.z = edgeC;
            }
            var g = new GameObject(r.transform == b ? "Wing B floor" : "Hub " + r.name);
            g.layer = r.gameObject.layer;
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = Slab(lo, hi, OnC);
            g.AddComponent<MeshRenderer>().sharedMaterial = tile;
            Undo.RecordObject(r, "Connect floors");
            r.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        return null;
    }

    // A flat box without a bottom. The pattern bends down over the sides.
    static Mesh Slab(Vector3 lo, Vector3 hi, System.Func<Vector3, Vector2> pattern)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Side(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            int k = v.Count;
            foreach (var p in new[] { p0, p1, p2, p3 }) { v.Add(p); float d = hi.y - p.y; uv.Add(pattern(new Vector3(p.x + d, p.y, p.z + d))); }
            t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        Vector3 a0 = new Vector3(lo.x, hi.y, lo.z), a1 = new Vector3(lo.x, hi.y, hi.z), a2 = hi, a3 = new Vector3(hi.x, hi.y, lo.z), down = Vector3.up * (lo.y - hi.y);
        Side(a0, a1, a2, a3); Side(a1, a0, a0 + down, a1 + down); Side(a2, a1, a1 + down, a2 + down); Side(a3, a2, a2 + down, a3 + down); Side(a0, a3, a3 + down, a0 + down);
        var m = new Mesh { name = "Floor" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    // Null when it worked
    static string Run(Scene main)
    {
        // ---- the hub, where the older hub stands
        var oldHub = Root(main, "Hub");
        var hub = EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(main);
        var area = new GameObject("HubArea").transform;
        foreach (var name in FromHub)
        {
            var g = Root(hub, name);
            if (!g) return "I can't find " + name + " in the hub scene.";
            Take(g, main, area);
        }
        var system = area.Find("Hub_LevelSystem");
        var gates = system.GetComponentsInChildren<WingGate>(true);
        if (gates.Length != 3 || gates.Any(g => !g.door || !g.door.porch)) return "The hub should have 3 gates with swinging doors.";

        // The high wall above the entrance is part of Wing B's front in the hub scene
        var entrance = area.Find("Frame (3)");
        foreach (var r in Root(hub, "Frame (2)").GetComponentsInChildren<MeshRenderer>(true).Where(r => Box(r).center.x < -5.5f && Mathf.Abs(Box(r).center.z) < 6f).ToList())
            Take(r.gameObject, main, entrance);

        // The main scene keeps its own progress and final message, because only one of each can work
        foreach (var popup in system.GetComponentsInChildren<CompletionPopup>(true)) Object.DestroyImmediate(popup.gameObject);
        foreach (var progress in system.GetComponentsInChildren<GreenhouseProgress>(true)) Object.DestroyImmediate(progress);

        system.SetParent(null, true);       // the gate and door follow the wing, not the hub
        var at = oldHub.transform.position;
        area.position = new Vector3(at.x, 0f, at.z);

        // The sun in the fountain lights every wing, so it keeps the main scene's settings. Fel's hub had it brighter.
        var oldSun = Sun(oldHub.transform);
        var newSun = Sun(area);
        if (!oldSun || !newSun) return "I could not find the sun inside the fountain.";
        newSun.intensity = oldSun.intensity;
        newSun.color = oldSun.color;
        newSun.shadowStrength = oldSun.shadowStrength;
        newSun.transform.rotation = oldSun.transform.rotation;
        PrefabUtility.RecordPrefabInstancePropertyModifications(newSun);
        PrefabUtility.RecordPrefabInstancePropertyModifications(newSun.transform);

        // ---- the hub's floor stops at the wings. Wings A and C also have their own floor in the doorway.
        var gateB = gates.First(g => g.wingId == "B");
        foreach (var gate in gates)
            foreach (var r in area.Find("Hub_LowPoly").GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Floor ")))
            {
                var p = gate.transform.InverseTransformPoint(Box(r).center);
                if (p.z < (gate == gateB ? -0.32f : 0.5f) && Mathf.Abs(p.x) < 6.3f) SwitchOff(r.transform);
            }

        // ---- Wings A and C keep their own doors and gates. Wing B gets the hub's, exactly where its older door is.
        foreach (var gate in gates) if (gate != gateB) Object.DestroyImmediate(gate.gameObject);
        var oldDoor = Root(main, "WingB").transform.Find("Door");
        if (!oldDoor) return "Wing B has no Door in the main scene.";
        var porch = gateB.door.porch;
        var leaf = gateB.door.parts.Where(p => p).Select(p => p.name).ToList();
        var shift = DoorFrame(oldDoor, leaf).center - DoorFrame(porch, leaf).center;
        if (new Vector2(shift.x, shift.z).magnitude > 0.5f || Mathf.Abs(shift.y) > 0.05f) return $"The door of Wing B is not where I expected it ({shift}).";
        Take(porch.gameObject, main, null);
        porch.name = "Door Wing B";
        porch.position += shift;
        porch.SetParent(system, true);
        gateB.transform.position += shift;
        SwitchOff(oldDoor);
        foreach (var old in main.GetRootGameObjects().Where(g => g != system.gameObject).SelectMany(g => g.GetComponentsInChildren<WingGate>(true)).Where(g => g.wingId == "B").ToList())
            Object.DestroyImmediate(old.gameObject);
        EditorSceneManager.CloseScene(hub, true);

        // ---- Wing B, turned so that its door lands on the hub's flower door
        var wing = EditorSceneManager.OpenScene(WingScene, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(main);
        var newFrame = Root(wing, "Frame");
        var content = Root(wing, "WingB_Root");
        var floor = Root(wing, "WingB_TeleportFloor");
        if (!newFrame || !content || !floor) return "Wing B's scene has different objects than I expected.";
        var hubGlass = Glass(gateB.door.porch);
        var wingGlass = Glass(newFrame.transform.Find("Door"));
        if (!hubGlass || !wingGlass) return "I could not find the glass door of Wing B.";

        var parent = new GameObject("WingB_New").transform;
        SceneManager.MoveGameObjectToScene(parent.gameObject, wing);
        foreach (var g in new[] { newFrame, content, floor }) g.transform.SetParent(parent, true);
        var turn = hubGlass.rotation * Quaternion.Inverse(wingGlass.rotation);
        parent.SetPositionAndRotation(hubGlass.position - turn * wingGlass.position, turn);
        if (Vector3.Angle(parent.up, Vector3.up) > 0.5f || Mathf.Abs(parent.position.y) > 0.05f) return "Wing B's door doesn't have the same height or tilt.";
        var steps = content.GetComponentsInChildren<BloomSteps>(true).FirstOrDefault();
        if (!steps || !steps.doorway) return "Wing B has no guide (BloomSteps).";
        if (Vector3.Angle(steps.doorway.forward, -gateB.transform.forward) > 2f) return "Wing B would face the wrong way.";

        // The building is the same model as in the main scene, so only its colours are needed
        var building = Root(main, "WingB").transform;
        int missed = Repaint(newFrame.transform, building);
        if (missed > 5) return missed + " pieces of Wing B's building don't match the main scene.";

        // Wing B's rock garden outside its door would stand inside the hub
        foreach (var r in content.GetComponentsInChildren<MeshRenderer>(true))
            if (steps.doorway.InverseTransformPoint(Box(r).center).z < -0.1f && !r.GetComponentInParent<BloomTracker>(true)) SwitchOff(r.transform);

        // The older hub and Wing B are deleted, or the scene would be too big for GitHub. The backup and GitHub still have them.
        Object.DestroyImmediate(Root(main, "WingB_Root"));
        Object.DestroyImmediate(oldHub);
        Take(content, main, null);
        Take(floor, main, null);
        EditorSceneManager.CloseScene(wing, true);
        return null;
    }

    // Gives each building piece the materials of the same piece in Wing B's own scene. Returns how many had no twin.
    static int Repaint(Transform from, Transform to)
    {
        var free = to.GetComponentsInChildren<MeshRenderer>(true).ToList();
        int missed = 0;
        foreach (var r in from.GetComponentsInChildren<MeshRenderer>(true))
        {
            // Some windows and the door are open in one scene and shut in the other, so a twin can be a bit away
            var twin = free.Where(t => t.name == r.name && t.sharedMaterials.Length == r.sharedMaterials.Length)
                .OrderBy(t => (Box(t).center - Box(r).center).sqrMagnitude).FirstOrDefault();
            if (!twin || Vector3.Distance(Box(twin).center, Box(r).center) > 2f) { missed++; continue; }
            free.Remove(twin);
            twin.sharedMaterials = r.sharedMaterials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(twin);
        }
        return missed;
    }

    // The still part of a doorway, without the door that swings
    static Bounds DoorFrame(Transform porch, List<string> leaf)
    {
        var parts = porch.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.transform.parent == porch && !leaf.Contains(r.name)).ToList();
        var b = Box(parts[0]);
        foreach (var r in parts) b.Encapsulate(Box(r));
        return b;
    }

    // Unity's own Renderer.bounds can't be trusted for objects that are switched off
    static Bounds Box(MeshRenderer r)
    {
        var filter = r.GetComponent<MeshFilter>();
        var mesh = filter ? filter.sharedMesh : null;
        if (!mesh) return new Bounds(r.transform.position, Vector3.zero);
        var m = mesh.bounds;
        var box = new Bounds(r.transform.TransformPoint(m.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            box.Encapsulate(r.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
        return box;
    }

    static void SwitchOff(Transform t)
    {
        t.gameObject.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
    }

    static void Take(GameObject g, Scene main, Transform parent)
    {
        g.transform.SetParent(null, true);
        SceneManager.MoveGameObjectToScene(g, main);
        if (parent) g.transform.SetParent(parent, true);
    }

    static GameObject Root(Scene s, string name) => s.GetRootGameObjects().FirstOrDefault(g => g.name == name);
    static Light Sun(Transform hub) => hub.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.type == LightType.Directional);
    static Transform Glass(Transform porch) => porch ? porch.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Glass Door") : null;
    static void Say(string text) { Debug.Log("[Greenhouse] " + text); EditorUtility.DisplayDialog("Greenhouse", text, "OK"); }
}
