using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using WingBLook;
using static WingBLook.BloomShape;

// Menu: Bloom Lab > 1j. Adds the "Match the seeds" task between the fruit and the last quiz: a cart with a dandelion seed,
// a berry and a coconut, and a "?" plate on the Wind, Animal and Water stands. The stands and posters stay where they are.
// Run 1d and 1f first. Safe to run again: it replaces its own pieces.
public static class WingBSeedGameTool
{
    const string WingC = "Assets/_Greenhouse/WingC_Nursery/";
    const string WingB = "Assets/_Greenhouse/WingB_Pollination/";
    const string MeshFile = WingB + "Models/WingB_SeedGameMeshes.asset";
    const string RootName = "SeedGame";
    static readonly string[] Ids = { "Wind", "Animal", "Water" };

    static Material palette, white;
    static TMP_FontAsset font;
    static readonly List<Mesh> meshes = new List<Mesh>();

    [MenuItem("Bloom Lab/1j. Add The Seed Matching Task")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var wing = EditorSceneManager.GetActiveScene().name == "WingB_Pollination" ? GameObject.Find("WingB_Root") : null;
        if (!wing) { Say("Open the WingB_Pollination scene first."); return; }
        var level = Object.FindFirstObjectByType<BloomLevel>(FindObjectsInactive.Include);
        var steps = Object.FindFirstObjectByType<BloomSteps>(FindObjectsInactive.Include);
        var voice = Object.FindFirstObjectByType<BloomVoice>(FindObjectsInactive.Include);
        if (!level || !steps || !voice) { Say("Run Bloom Lab > 1d first. Nothing was changed."); return; }
        var shelves = Ids.Select(id => Shelf(wing.transform, id)).ToArray();
        for (int i = 0; i < Ids.Length; i++) if (!shelves[i]) { Say("The " + Ids[i] + " stand was not found. Nothing was changed."); return; }
        palette = AssetDatabase.LoadAssetAtPath<Material>(WingC + "Materials/Level3/M_Nursery_Palette.mat");
        white = AssetDatabase.LoadAssetAtPath<Material>(WingB + "Materials/WingCLook/M_B_White.mat");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(WingC + "UI/Sage/Fonts/Sage Display SDF.asset");
        if (!palette || !white || !font) { Say("Run Bloom Lab > 1f first. Nothing was changed."); return; }

        var tracker = level.tracker; var door = steps.doorway;
        var old = tracker.transform.Find(RootName); if (old) Object.DestroyImmediate(old.gameObject);
        meshes.Clear();
        var root = Group(tracker.transform, RootName);
        root.SetPositionAndRotation(door.position, door.rotation);
        var game = root.gameObject.AddComponent<BloomSeedGame>();
        game.tracker = tracker; game.sfx = tracker.sfx;
        game.rightClip = level.quiz.correctClip; game.wrongClip = level.quiz.wrongClip;
        game.cart = Cart(root);
        var seeds = new[] { DandelionSeed(game.cart), Berry(game.cart), Coconut(game.cart) };
        var plates = new[] { V(0.25f, 0f, -0.14f), V(-0.64f, 0f, -0.16f), V(-0.52f, 0.12f, -0.14f) };        // free places on the shelves, the last one on the water
        game.stands = Ids.Select((id, i) => MakeStand(root, id, shelves[i].bounds, plates[i], seeds[i])).ToArray();
        game.cart.SetPositionAndRotation(game.stands[1].cartStop.position, game.stands[1].cartStop.rotation);

        game.droppedSeed = Model(root, "Dropped Seed", new BloomShape().SunSeed(0.022f, Vector3.zero, Quaternion.Euler(90f, 0f, 0f)));
        var leaves = new BloomShape(3).Bar(Vector3.zero, V(0f, 0.12f, 0f), 0.009f, 0.007f, BloomCol.Stem);
        for (int i = 0; i < 4; i++) leaves.LeafAt(V(0f, 0.07f + 0.015f * i, 0f), i * 95f, 48f - 5f * i, 0.19f, 0.06f, i % 2 == 0 ? BloomCol.Leaf : BloomCol.LeafDark, BloomCol.LeafDark);
        game.sprout = Model(game.stands[2].place, "Coconut Sprout", leaves);
        game.sprout.localPosition = V(0.42f, 0.27f, -0.08f);          // on top of the coconut, where it lands
        game.droppedSeed.gameObject.SetActive(false); game.sprout.gameObject.SetActive(false);         // they appear in the game
        SaveMeshes();
        Link(wing.transform);

        // The task comes right before the last quiz, so the quiz and the door wait for it
        tracker.tasks.RemoveAll(t => t.id == BloomSeedGame.TaskId);
        int last = tracker.tasks.FindIndex(t => t.id == BloomTracker.QuizId);
        tracker.tasks.Insert(last < 0 ? tracker.tasks.Count : last, new BloomTracker.Task { id = BloomSeedGame.TaskId, label = "Match the seeds" });
        int boards = WingBHudStyleTool.RefreshBoards(tracker, door, level.transform);
        foreach (var t in level.quizSign.transform.parent.GetComponentsInChildren<TMP_Text>(true))
            if (t.text.StartsWith("Come back")) { t.text = WingBHudStyleTool.LastSignBack; EditorUtility.SetDirty(t); }
        int clips = WingBHudStyleTool.LinkVoice(voice);

        foreach (var o in new Object[] { game, tracker, voice }) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(wing.scene);
        Selection.activeGameObject = root.gameObject;
        Say($"Done. Wing B now has {tracker.tasks.Count} tasks, and \"Match the seeds\" comes before the last quiz.\n\n{boards} task boards updated.\nVoice clips found: {clips} of {voice.lines.Count}."
            + (clips < voice.lines.Count ? "\nTo make the missing ones: double-click make_voice.bat in Docs/WingB_Voice, then run 1e." : "")
            + "\n\nPress Ctrl+S, then Play to test.");
    }

    // The robin, the seedling, the flying seeds and the floating coconut are made by 1f. Also called by 1f, which makes new ones.
    public static void Link(Transform wing)
    {
        var game = wing.GetComponentInChildren<BloomSeedGame>(true); if (!game) return;
        var items = wing.Find("WingB_LowPoly");
        Transform Item(string name) => items ? items.Find(name) : null;
        game.robin = Item("Robin"); game.seedling = Item("Seedling");
        var nut = Item("Coconut"); game.oldCoconut = nut ? nut.gameObject : null;
        game.flyingSeeds = items ? items.Cast<Transform>().Where(t => t.name == "Flying Seed").ToArray() : new Transform[0];
        EditorUtility.SetDirty(game);
    }

    // ------------------------------------------------------------------ stands
    // The shelf behind the sign with this word on it
    static Renderer Shelf(Transform wing, string word)
    {
        var sign = wing.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.text.Trim() == word); if (!sign) return null;
        Vector3 p = sign.transform.position;
        float Away(Renderer r) { var d = r.bounds.center - p; d.y = 0f; return d.magnitude; }
        return wing.Cast<Transform>().Where(t => t.name.StartsWith("Board")).Select(t => t.GetComponent<Renderer>())
            .Where(r => r && r.bounds.size.y < 0.1f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 1f && Away(r) < 0.8f).OrderBy(Away).FirstOrDefault();
    }

    static BloomSeedGame.Stand MakeStand(Transform root, string id, Bounds shelf, Vector3 plateAt, XRGrabInteractable seed)
    {
        var place = Group(root, id + " Stand");
        place.position = new Vector3(shelf.center.x, shelf.max.y, shelf.center.z);
        float floor = root.position.y - place.position.y;

        // A small round plate that leans towards the player, with the same look as the tag holders
        var plate = Group(place, "Plate"); plate.localPosition = plateAt;
        Model(plate, "Foot", new BloomShape().Bar(Vector3.zero, V(0f, 0.07f, 0f), 0.03f, 0.018f, BloomCol.WoodDark, 6));
        var top = Group(plate, "Top"); top.localPosition = V(0f, 0.075f, 0f); top.localRotation = Quaternion.Euler(-45f, 0f, 0f);
        Model(top, "Dish", new BloomShape().Lathe(new[] { 0f, 0f, 0.088f, 0f, 0.088f, 0.012f, 0f, 0.012f }, BloomCol.Ivory, 12));
        var edge = Model(top, "Rim", new BloomShape().Lathe(new[] { 0.08f, -0.004f, 0.104f, -0.004f, 0.104f, 0.02f, 0.084f, 0.02f, 0.084f, 0.01f }, BloomCol.White, 12), white);
        Text(top, "Question", "?", V(0f, 0.016f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.13f, 0.13f, 1.4f);

        var stop = Group(place, "Cart Stop"); stop.localPosition = V(0.6f, floor, -0.78f); stop.localRotation = Quaternion.Euler(0f, 50f, 0f);
        var star = Group(place, "Star"); star.localPosition = V(0.6f, 0.3f, -0.78f);
        Group(star, "Stand Here").position = place.TransformPoint(V(0f, floor, -1.25f));
        return new BloomSeedGame.Stand { id = id, place = place, seed = seed, plate = plate.gameObject, edge = edge.GetComponent<Renderer>(), cartStop = stop, star = star };
    }

    // ------------------------------------------------------------------ the cart and its seeds. The player stands on its -Z side.
    const float Top = 0.9f;
    static readonly float[] Seats = { -0.25f, 0f, 0.25f };

    static Transform Cart(Transform root)
    {
        var s = new BloomShape(2);
        s.Slab(0.78f, 0.035f, 0.32f, BloomCol.Wood, 0.008f, V(0f, Top - 0.035f, 0f)).Slab(0.68f, 0.03f, 0.26f, BloomCol.Pale, 0.008f, V(0f, 0.3f, 0f));
        foreach (int z in new[] { -1, 1 }) s.Slab(0.8f, 0.03f, 0.02f, BloomCol.WoodDark, 0.004f, V(0f, Top - 0.01f, z * 0.16f));
        foreach (int x in new[] { -1, 1 })
        {
            s.Slab(0.02f, 0.03f, 0.32f, BloomCol.WoodDark, 0.004f, V(x * 0.39f, Top - 0.01f, 0f));
            foreach (int z in new[] { -1, 1 })
            {
                s.Bar(V(x * 0.33f, 0.09f, z * 0.12f), V(x * 0.33f, Top - 0.03f, z * 0.12f), 0.02f, 0.02f, BloomCol.WoodDark, 6);
                s.Push(V(x * 0.36f, 0.09f, z * 0.12f), Quaternion.Euler(0f, 0f, 90f)).Lathe(new[] { 0f, -0.018f, 0.09f, -0.018f, 0.09f, 0.018f, 0f, 0.018f }, i => i == 1 ? BloomCol.Dark : BloomCol.Sage, 10).Pop();
            }
        }
        foreach (float x in Seats) s.Lathe(new[] { 0.05f, 0f, 0.065f, 0.022f, 0.052f, 0.022f, 0.045f, 0.004f, 0f, 0.004f }, BloomCol.Terra, 9, V(x, Top, 0f));       // a little dish for each seed
        var cart = Model(root, "Seed Cart", s);

        var names = Model(cart, "Names", new BloomShape().Slab(0.76f, 0.075f, 0.012f, BloomCol.Ivory, 0.003f, V(0f, -0.0375f, 0f)));
        names.localPosition = V(0f, Top - 0.05f, -0.2f); names.localRotation = Quaternion.Euler(35f, 0f, 0f);
        var words = new[] { "Dandelion seed", "Berry", "Coconut" };
        for (int i = 0; i < 3; i++) Text(names, "Name", words[i], V(Seats[i], 0f, -0.009f), Quaternion.identity, 0.235f, 0.06f, 0.42f);
        return cart;
    }

    static XRGrabInteractable DandelionSeed(Transform cart)
    {
        var seed = Seed(cart, "Dandelion Seed", 0, 0.115f, new BloomShape().Parachute(V(0f, -0.105f, 0f), Vector3.up, 0.24f));
        var box = seed.gameObject.AddComponent<BoxCollider>(); box.size = V(0.15f, 0.24f, 0.15f);
        return Grabbable(seed);
    }

    static XRGrabInteractable Berry(Transform cart)
    {
        var s = new BloomShape(5).Rock(0.055f, BloomCol.Red, 0.03f).Bar(V(0f, 0.045f, 0f), V(0.012f, 0.1f, 0f), 0.006f, 0.005f, BloomCol.WoodDark, 5);
        s.LeafAt(V(0f, 0.052f, 0f), 20f, 25f, 0.08f, 0.04f, BloomCol.Leaf, BloomCol.LeafDark).LeafAt(V(0f, 0.052f, 0f), 200f, 25f, 0.07f, 0.036f, BloomCol.LeafDark, BloomCol.Leaf);
        var seed = Seed(cart, "Berry", 1, 0.06f, s);
        var ball = seed.gameObject.AddComponent<SphereCollider>(); ball.radius = 0.075f; ball.center = V(0f, 0.015f, 0f);
        return Grabbable(seed);
    }

    static XRGrabInteractable Coconut(Transform cart)
    {
        const float r = 0.085f;           // the same shape as the coconut of 1f, a bit smaller
        var s = new BloomShape(9).Lathe(new[] { 0f, -r * 1.12f, r * 0.5f, -r, r * 0.9f, -r * 0.5f, r, 0f, r * 0.86f, r * 0.55f, r * 0.42f, r, 0f, r * 1.16f }, i => i % 2 == 0 ? BloomCol.WoodDark : BloomCol.Sub, 9);
        for (int i = 0; i < 3; i++) { float a = i * 2.094f + 0.5f; s.Rock(0.011f, BloomCol.SeedDark, 0f, V(Mathf.Cos(a) * 0.024f, r * 1.07f, Mathf.Sin(a) * 0.024f)); }
        var seed = Seed(cart, "Coconut", 2, r * 1.12f + 0.004f, s);
        var ball = seed.gameObject.AddComponent<SphereCollider>(); ball.radius = 0.095f;
        return Grabbable(seed);
    }

    static Transform Seed(Transform cart, string name, int seat, float up, BloomShape shape)
    {
        var t = Model(cart, name, shape); t.localPosition = V(Seats[seat], Top + up, 0f); return t;
    }

    // The same settings as the name tags and the bee
    static XRGrabInteractable Grabbable(Transform seed)
    {
        var rb = seed.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var grab = seed.gameObject.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false; grab.movementType = XRBaseInteractable.MovementType.Instantaneous; grab.useDynamicAttach = true;
        seed.gameObject.AddComponent<ReturnHome>();
        seed.gameObject.AddComponent<BloomGlow>();
        return grab;
    }

    // ------------------------------------------------------------------ helpers
    static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.gameObject.layer = parent.gameObject.layer; return t;
    }

    static Transform Model(Transform parent, string name, BloomShape shape, Material mat = null)
    {
        var t = Group(parent, name); var mesh = shape.Bake("Seed Game " + parent.name + " " + name); meshes.Add(mesh);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat ? mat : palette;
        return t;
    }

    static void Text(Transform parent, string name, string text, Vector3 at, Quaternion turn, float w, float h, float size)
    {
        var t = Group(parent, name).gameObject.AddComponent<TextMeshPro>();
        t.transform.localPosition = at; t.transform.localRotation = turn;
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.text = text; t.font = font; t.color = new Color(0.25f, 0.38f, 0.28f); t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 0.1f; t.fontSizeMax = size;
        t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void SaveMeshes()
    {
        AssetDatabase.DeleteAsset(MeshFile);
        AssetDatabase.CreateAsset(meshes[0], MeshFile);
        foreach (var m in meshes.Skip(1)) AssetDatabase.AddObjectToAsset(m, MeshFile);
        meshes.Clear();
    }

    static void Say(string text) => EditorUtility.DisplayDialog("Bloom Lab", text, "OK");
}
