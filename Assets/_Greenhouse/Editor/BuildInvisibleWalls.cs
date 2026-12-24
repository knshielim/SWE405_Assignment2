#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Chlorova > Invisible Walls > Add Around Selected
// Select a floor (e.g. AssemblyRoom_Leaf/Floor, or the greenhouse floor) and click.
// Adds 4 invisible Box Collider walls (3 m tall) around its edges, in a child "InvisibleWalls".
// The player can't walk off; the walls have no renderer so nothing shows.
public static class BuildInvisibleWalls
{
    const float Height = 3f, Thickness = 0.3f;

    [MenuItem("Chlorova/Invisible Walls/Add Around Selected")]
    static void Add()
    {
        var picks = Selection.gameObjects;
        if (picks.Length == 0) { EditorUtility.DisplayDialog("Invisible walls", "Select the floor first (e.g. AssemblyRoom_Leaf > Floor).", "OK"); return; }

        foreach (var go in picks)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) { Debug.LogWarning(go.name + " has no renderer, skipped."); continue; }
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);

            var old = go.transform.Find("InvisibleWalls");
            if (old) Undo.DestroyObjectImmediate(old.gameObject);

            // Parent with no rotation/scale so the walls are exactly sized in world space
            var parent = new GameObject("InvisibleWalls");
            Undo.RegisterCreatedObjectUndo(parent, "Invisible walls");
            parent.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);
            Wall(parent.transform, "Wall_North", new Vector3(0, Height / 2, b.extents.z + Thickness / 2), new Vector3(b.size.x + Thickness * 2, Height, Thickness));
            Wall(parent.transform, "Wall_South", new Vector3(0, Height / 2, -b.extents.z - Thickness / 2), new Vector3(b.size.x + Thickness * 2, Height, Thickness));
            Wall(parent.transform, "Wall_East", new Vector3(b.extents.x + Thickness / 2, Height / 2, 0), new Vector3(Thickness, Height, b.size.z));
            Wall(parent.transform, "Wall_West", new Vector3(-b.extents.x - Thickness / 2, Height / 2, 0), new Vector3(Thickness, Height, b.size.z));
            parent.transform.SetParent(go.transform, true);   // keeps world size even if the floor is scaled
            Debug.Log($"Invisible walls added around {go.name} ({b.size.x:0.0} x {b.size.z:0.0} m).");
        }
    }

    static void Wall(Transform parent, string name, Vector3 localPos, Vector3 size)
    {
        var w = new GameObject(name, typeof(BoxCollider));
        w.transform.SetParent(parent, false);
        w.transform.localPosition = localPos;
        w.GetComponent<BoxCollider>().size = size;
    }
}
#endif
