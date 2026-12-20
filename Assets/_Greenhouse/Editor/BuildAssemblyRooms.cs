#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Menus: Chlorova > Assembly Room > Leaf / Palisade Cell / Chloroplast
// Builds a "VR inside VR" room far away from Wing A: floor, backdrop, light, spawn point,
// a long table with one labelled socket + indicator per part, a parts area, an exit button,
// and an AssemblyChecker with every slot filled in (ids and narration clips found automatically).
public static class BuildAssemblyRooms
{
    const string MatFolder = "Assets/_Greenhouse/WingA_Photosynthesis/Materials/Assembly";

    [MenuItem("Chlorova/Assembly Room/Leaf")]
    static void Leaf() => Build("Leaf", "Build the leaf", 0, "build_leaf", new[]
    {
        ("cuticle", "Cuticle"), ("upper_epidermis", "Upper epidermis"), ("palisade", "Palisade layer"),
        ("spongy", "Spongy mesophyll"), ("vascular", "Vascular bundle"), ("lower_epidermis", "Lower epidermis"),
        ("guard_cells", "Guard cells"),
    });

    [MenuItem("Chlorova/Assembly Room/Palisade Cell")]
    static void Palisade() => Build("PalisadeCell", "Build the palisade cell", 1, "build_cell", new[]
    {
        ("cell_wall", "Cell wall"), ("cell_membrane", "Cell membrane"), ("nucleus", "Nucleus"), ("nucleolus", "Nucleolus"),
        ("vacuole", "Vacuole"), ("chloroplast", "Chloroplast"), ("mitochondria", "Mitochondria"), ("cytoplasm", "Cytoplasm"),
    });

    [MenuItem("Chlorova/Assembly Room/Chloroplast")]
    static void Chloroplast() => Build("Chloroplast", "Build the chloroplast", 2, "build_chloroplast", new[]
    {
        ("outer_membrane", "Outer membrane"), ("inner_membrane", "Inner membrane"), ("stroma", "Stroma"),
        ("granum", "Granum and thylakoids"), ("lamellae", "Lamellae"), ("starch", "Starch grain"),
    });

    static void Build(string key, string title, int index, string taskId, (string id, string label)[] parts)
    {
        string rootName = "AssemblyRoom_" + key;
        var old = GameObject.Find(rootName);
        if (old && !EditorUtility.DisplayDialog("Assembly room", rootName + " already exists. Replace it?", "Replace", "Cancel")) return;
        if (old) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, "Create assembly room");
        root.transform.position = new Vector3(300f + index * 40f, 0f, 0f);   // far away from Wing A

        var floorMat = Mat("Assembly_Floor", new Color(0.86f, 0.9f, 0.82f));
        var wallMat = Mat("Assembly_Backdrop", new Color(0.12f, 0.2f, 0.16f));
        var tableMat = Mat("Assembly_Table", new Color(0.55f, 0.4f, 0.28f));
        var padMat = Mat("Assembly_Indicator", new Color(0.5f, 0.5f, 0.5f), true);
        var btnMat = Mat("Assembly_ExitButton", new Color(0.85f, 0.25f, 0.2f));

        // Room
        Box("Floor", root.transform, new Vector3(0, -0.05f, 0), new Vector3(10, 0.1f, 10), floorMat, true);
        Box("Backdrop", root.transform, new Vector3(0, 2.5f, 4f), new Vector3(10, 5, 0.1f), wallMat, false);
        var lightGO = new GameObject("RoomLight", typeof(Light));
        lightGO.transform.SetParent(root.transform, false);
        lightGO.transform.localPosition = new Vector3(0, 3.5f, -0.5f);
        var l = lightGO.GetComponent<Light>(); l.type = LightType.Point; l.range = 10; l.intensity = 3; l.color = new Color(1f, 0.96f, 0.88f);

        var spawn = new GameObject("RoomSpawn").transform;
        spawn.SetParent(root.transform, false);
        spawn.localPosition = new Vector3(0, 0, -1.6f);    // facing +Z (the table and backdrop)

        // Title
        var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshPro));
        titleGO.transform.SetParent(root.transform, false);
        titleGO.transform.localPosition = new Vector3(0, 2.4f, 3.9f);
        var tmp = titleGO.GetComponent<TextMeshPro>();
        tmp.text = title; tmp.fontSize = 3; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        ((RectTransform)titleGO.transform).sizeDelta = new Vector2(6, 1);

        // Table with slots
        float width = Mathf.Max(2.4f, parts.Length * 0.45f);
        Box("Table", root.transform, new Vector3(0, 0.45f, 0.4f), new Vector3(width, 0.9f, 0.7f), tableMat, true);

        var checker = root.AddComponent<AssemblyChecker>();
        checker.taskId = taskId;
        checker.slots = new AssemblyChecker.Slot[parts.Length];
        checker.sfx = root.AddComponent<AudioSource>();
        checker.sfx.playOnAwake = false;

        for (int i = 0; i < parts.Length; i++)
        {
            float x = -width / 2f + width * (i + 0.5f) / parts.Length;

            var slotRoot = new GameObject("Slot_" + parts[i].id).transform;
            slotRoot.SetParent(root.transform, false);
            slotRoot.localPosition = new Vector3(x, 0.9f, 0.4f);

            var pad = Box("Indicator", slotRoot, new Vector3(0, 0.01f, 0), new Vector3(0.22f, 0.02f, 0.22f), padMat, false);

            var socketGO = new GameObject("Socket");
            socketGO.transform.SetParent(slotRoot, false);
            socketGO.transform.localPosition = new Vector3(0, 0.15f, 0);
            var sc = socketGO.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.12f;
            var socket = socketGO.AddComponent<XRSocketInteractor>();

            var labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshPro));
            labelGO.transform.SetParent(slotRoot, false);
            labelGO.transform.localPosition = new Vector3(0, 0.02f, -0.2f);
            labelGO.transform.localRotation = Quaternion.Euler(60, 0, 0);
            var lt = labelGO.GetComponent<TextMeshPro>();
            lt.text = parts[i].label; lt.fontSize = 0.6f; lt.alignment = TextAlignmentOptions.Center; lt.color = new Color(0.1f, 0.1f, 0.1f);
            ((RectTransform)labelGO.transform).sizeDelta = new Vector2(0.42f, 0.15f);

            checker.slots[i] = new AssemblyChecker.Slot
            {
                socket = socket,
                expectedId = parts[i].id,
                indicator = pad.GetComponent<Renderer>(),
                narration = FindClip(parts[i].label),
            };
        }

        // Where to put the scattered parts (copies of the model's pieces)
        var partsArea = new GameObject("PartsArea").transform;
        partsArea.SetParent(root.transform, false);
        partsArea.localPosition = new Vector3(0, 0, -0.4f);

        // Exit button ("Take off headset")
        var btn = Box("ExitButton", root.transform, new Vector3(width / 2f + 0.4f, 0.95f, 0.1f), new Vector3(0.15f, 0.05f, 0.15f), btnMat, true);
        var simple = btn.AddComponent<XRSimpleInteractable>();
        UnityEventTools.AddVoidPersistentListener(simple.selectEntered, checker.ExitRoom);
        var btnLabel = new GameObject("Label", typeof(RectTransform), typeof(TextMeshPro));
        btnLabel.transform.SetParent(root.transform, false);
        btnLabel.transform.localPosition = new Vector3(width / 2f + 0.4f, 1.15f, 0.1f);
        var bl = btnLabel.GetComponent<TextMeshPro>();
        bl.text = "Take off headset"; bl.fontSize = 0.6f; bl.alignment = TextAlignmentOptions.Center; bl.color = Color.white;
        ((RectTransform)btnLabel.transform).sizeDelta = new Vector2(0.6f, 0.2f);

        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.Frame(new Bounds(root.transform.position + Vector3.up, Vector3.one * 6), false);
        Debug.Log($"{rootName} built. Put the part copies in PartsArea, give each a Molecule id, and point the headset's Room Spawn at {rootName}/RoomSpawn.");
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material Mat(string name, Color c, bool emissive = false)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder))
        {
            Directory.CreateDirectory(MatFolder);
            AssetDatabase.Refresh();
        }
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.3f); }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Finds a narration clip whose name matches the part label (spaces and case ignored)
    static AudioClip FindClip(string label)
    {
        string want = Norm(label);
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string n = Norm(Path.GetFileNameWithoutExtension(p));
            if (n == want || n.StartsWith(want) || (want.StartsWith(n) && n.Length >= 6))
                return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        return null;
    }

    static string Norm(string s) => s.ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
}
#endif
