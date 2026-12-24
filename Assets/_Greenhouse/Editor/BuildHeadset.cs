#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Menus: Chlorova > Create Headset > Leaf / Palisade Cell / Chloroplast
// Builds a small VR headset on a stand, 2 m in front of the Scene view camera, with
// Rigidbody (kinematic), Box Collider, XR Grab Interactable and HeadsetPortal already set up,
// and links it to the matching assembly room (Room Spawn + the room's AssemblyChecker > Portal).
public static class BuildHeadset
{
    const string MatFolder = "Assets/_Greenhouse/WingA_Photosynthesis/Materials/Assembly";

    [MenuItem("Chlorova/Create Headset/Leaf")]        static void Leaf() => Build("Leaf", "Put on to build the leaf!");
    [MenuItem("Chlorova/Create Headset/Palisade Cell")] static void Cell() => Build("PalisadeCell", "Put on to build the palisade cell!");
    [MenuItem("Chlorova/Create Headset/Chloroplast")]  static void Chloro() => Build("Chloroplast", "Put on to build the chloroplast!");

    static void Build(string key, string signText)
    {
        var room = GameObject.Find("AssemblyRoom_" + key);
        if (!room)
        {
            EditorUtility.DisplayDialog("Create headset", "Build the room first: Chlorova > Assembly Room > " + key, "OK");
            return;
        }

        var body = Mat("Headset_Body", new Color(0.93f, 0.93f, 0.95f));
        var visor = Mat("Headset_Visor", new Color(0.08f, 0.1f, 0.12f), 0.85f);
        var strap = Mat("Headset_Strap", new Color(0.2f, 0.2f, 0.22f));
        var accent = Mat("Headset_Accent", new Color(0.23f, 0.43f, 0.07f));   // Wing A green
        var standMat = Mat("Headset_Stand", new Color(0.45f, 0.33f, 0.22f));

        // Group: stand + headset, placed in front of the Scene view
        var group = new GameObject("HeadsetStation_" + key);
        Undo.RegisterCreatedObjectUndo(group, "Create headset");
        var sv = SceneView.lastActiveSceneView;
        if (sv)
        {
            var cam = sv.camera.transform;
            var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var pos = cam.position + fwd * 2f; pos.y = 0f;
            group.transform.position = pos;
            group.transform.rotation = Quaternion.LookRotation(-fwd);   // faces the camera
        }

        // Stand (not grabbable)
        Prim(PrimitiveType.Cylinder, "Stand_Base", group.transform, new Vector3(0, 0.02f, 0), new Vector3(0.35f, 0.02f, 0.35f), standMat, true);
        Prim(PrimitiveType.Cylinder, "Stand_Pole", group.transform, new Vector3(0, 0.5f, 0), new Vector3(0.05f, 0.48f, 0.05f), standMat, false);
        Prim(PrimitiveType.Cube, "Stand_Top", group.transform, new Vector3(0, 0.99f, 0), new Vector3(0.26f, 0.02f, 0.2f), standMat, true);

        // Sign
        var sign = new GameObject("Sign", typeof(RectTransform), typeof(TextMeshPro));
        sign.transform.SetParent(group.transform, false);
        sign.transform.localPosition = new Vector3(0, 1.32f, 0);
        var t = sign.GetComponent<TextMeshPro>();
        t.text = signText; t.fontSize = 0.7f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.23f, 0.43f, 0.07f);
        ((RectTransform)sign.transform).sizeDelta = new Vector2(0.9f, 0.2f);
        sign.transform.localRotation = Quaternion.Euler(0, 180, 0);   // readable from the front

        // Headset (grabbable), resting on the stand. Its forward (blue Z) is the lens side.
        var headset = new GameObject("Headset_" + key);
        headset.transform.SetParent(group.transform, false);
        headset.transform.localPosition = new Vector3(0, 1.06f, 0);
        headset.transform.localRotation = Quaternion.Euler(0, 180, 0);   // lenses face the player

        Prim(PrimitiveType.Cube, "Body", headset.transform, Vector3.zero, new Vector3(0.19f, 0.1f, 0.09f), body, false);
        Prim(PrimitiveType.Cube, "Visor", headset.transform, new Vector3(0, 0, -0.047f), new Vector3(0.17f, 0.08f, 0.01f), visor, false);
        Prim(PrimitiveType.Cube, "Stripe", headset.transform, new Vector3(0, 0.052f, 0), new Vector3(0.19f, 0.006f, 0.09f), accent, false);
        // Lenses on the inside (face side)
        Prim(PrimitiveType.Cylinder, "Lens_L", headset.transform, new Vector3(-0.035f, 0, 0.047f), new Vector3(0.04f, 0.003f, 0.04f), visor, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
        Prim(PrimitiveType.Cylinder, "Lens_R", headset.transform, new Vector3(0.035f, 0, 0.047f), new Vector3(0.04f, 0.003f, 0.04f), visor, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
        // Strap loop behind
        Prim(PrimitiveType.Cube, "Strap_L", headset.transform, new Vector3(-0.1f, 0, 0.09f), new Vector3(0.012f, 0.03f, 0.18f), strap, false);
        Prim(PrimitiveType.Cube, "Strap_R", headset.transform, new Vector3(0.1f, 0, 0.09f), new Vector3(0.012f, 0.03f, 0.18f), strap, false);
        Prim(PrimitiveType.Cube, "Strap_Back", headset.transform, new Vector3(0, 0, 0.18f), new Vector3(0.21f, 0.03f, 0.012f), strap, false);

        // Components
        var rb = headset.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var bc = headset.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0, 0.04f);
        bc.size = new Vector3(0.23f, 0.12f, 0.2f);
        var grab = headset.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.useDynamicAttach = true;
        grab.throwOnDetach = false;

        var portal = headset.AddComponent<HeadsetPortal>();
        var spawn = room.transform.Find("RoomSpawn");
        portal.roomSpawn = spawn;
        portal.wearDistance = 0.25f;
        portal.sfx = headset.AddComponent<AudioSource>();
        portal.sfx.playOnAwake = false;

        MakeReturnSpot(group.transform, portal);

        // Link the room back to this headset
        var checker = room.GetComponent<AssemblyChecker>();
        if (checker) { Undo.RecordObject(checker, "Link portal"); checker.portal = portal; EditorUtility.SetDirty(checker); }

        Selection.activeGameObject = group;
        Debug.Log($"Headset_{key} created and linked to {room.name}. Move HeadsetStation_{key} next to the giant model.");
    }

    // Chlorova > Create Headset > Add Return Spots: gives every existing HeadsetStation_ a ReturnSpot
    [MenuItem("Chlorova/Create Headset/Add Return Spots")]
    static void AddReturnSpots()
    {
        int n = 0;
        foreach (var p in Object.FindObjectsByType<HeadsetPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var station = p.transform.parent ? p.transform.parent : p.transform;
            MakeReturnSpot(station, p); n++;
        }
        Debug.Log($"[Headset] Return spots set for {n} headset(s). Move/rotate each ReturnSpot (blue arrow = facing) if you like.");
    }

    // 1.2 m in front of the stand, facing the stand
    static void MakeReturnSpot(Transform station, HeadsetPortal portal)
    {
        var spot = station.Find("ReturnSpot");
        if (!spot)
        {
            spot = new GameObject("ReturnSpot").transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, "Return spot");
            spot.SetParent(station, false);
            spot.localPosition = new Vector3(0, 0, 1.2f);
            spot.localRotation = Quaternion.Euler(0, 180, 0);
        }
        Undo.RecordObject(portal, "Return spot");
        portal.returnSpot = spot;
        EditorUtility.SetDirty(portal);
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material Mat(string name, Color c, float smoothness = 0.4f)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) { Directory.CreateDirectory(MatFolder); AssetDatabase.Refresh(); }
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
