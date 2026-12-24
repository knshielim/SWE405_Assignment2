using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Step 10 of Level 3: the start in the hub. Puts a copy of the shared hub in Wing C's own scene (same place as in the main scene) and the yellow star at the nursery door.
/// The shared hub itself is only read. The copy and its fence stand outside WingC, so they do not come along when the wing goes to the main scene.</summary>
public static class BuildNurseryEntrance
{
    const string HubPrefab = "Assets/_Greenhouse/_Shared/Prefabs/Hub/Hub.prefab", HubName = "Hub (start only)", FenceName = "Hub Fence", Name = "Entrance";

    [MenuItem("Chlorova/Wing C/10 Build Entrance", true)] static bool Can() => !Application.isPlaying;
    [MenuItem("Chlorova/Wing C/10 Build Entrance")]
    static void Build()
    {
        var wing = WingCPhotos.FindWing(); var root = wing ? wing.Find(BuildNurseryObjects.RootName) : null; if (!root) { Debug.LogError("[Wing C] Open WingC_Level3 first."); return; }
        var all = wing.gameObject.scene.GetRootGameObjects(); var hub = all.FirstOrDefault(g => g.name == HubName || g.name == "Hub (opening only)");
        if (!hub) hub = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HubPrefab), wing.gameObject.scene);
        hub.name = HubName; hub.transform.SetPositionAndRotation(new Vector3(.095f, -.1f, -.044f), Quaternion.identity);

        foreach (var n in new[] { "Opening", Name }) { var old = root.Find(n); if (old) Object.DestroyImmediate(old.gameObject); }      // "Opening" was the ride with the moving camera
        var o = NurseryKit.Group(root, Name); var e = o.gameObject.AddComponent<NurseryEntrance>(); e.hub = hub; e.marker = root.GetComponentInChildren<NurseryMarker>(true); e.tracker = root.GetComponentInChildren<NurseryLevel>(true).tracker;
        e.from = NurseryKit.Group(o, "Start in the Hub", new Vector3(0, .01f, -13.4f));
        e.door = NurseryKit.Group(o, "Star at the Door", new Vector3(.05f, 1.98f, -11.45f)); Big(e.door, NurseryKit.Group(e.door, "Stand Here", default), 1.9f, root.TransformPoint(new Vector3(.05f, .025f, -10.95f)));
        var start = e.marker.spots[0]; Big(start, start.GetChild(0), 1.4f, start.GetChild(0).position);

        void Big(Transform spot, Transform stand, float scale, Vector3 at) { spot.localScale = Vector3.one * scale; stand.position = at; EditorUtility.SetDirty(spot); }

        // the hub is open to the garden here, because the other wings are not in this scene
        var gone = all.FirstOrDefault(g => g.name == FenceName); if (gone) Object.DestroyImmediate(gone);
        var fence = new GameObject(FenceName); fence.transform.SetPositionAndRotation(root.position, root.rotation); fence.layer = 2;
        void Wall(float x, float z, float w, float d) { var b = fence.AddComponent<BoxCollider>(); b.center = new Vector3(x, 1.5f, z); b.size = new Vector3(w, 4, d); }
        Wall(-6.4f, -16, .3f, 13); Wall(8.2f, -16, .3f, 13); Wall(.9f, -22.1f, 15, .3f);
        EditorUtility.SetDirty(e); BuildNurseryLayout.Done("Entrance built");
    }
}
