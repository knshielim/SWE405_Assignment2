using UnityEditor;
using UnityEngine;

// Tools > Greenhouse > Vine Variety
// Makes a set of vines look less uniform: vines near a focus point (e.g. the door) stay
// full; vines further away are more likely to be hidden or shrunk. Everything is undoable
// (Ctrl+Z), and hidden vines are only deactivated, never deleted.
public class VineVariety : EditorWindow
{
    Transform focus;
    float keepRadius = 3f;
    float falloff = 10f;
    float hideChance = 0.35f;
    float minScale = 0.6f;
    int seed = 1;

    [MenuItem("Tools/Greenhouse/Vine Variety")]
    static void Open() => GetWindow<VineVariety>("Vine Variety");

    void OnSelectionChange() => Repaint();

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "1. Set Focus to the door (or anything that should stay lush).\n" +
            "2. Select all the vine objects in the Hierarchy.\n" +
            "3. Click Apply. Ctrl+Z undoes it; change Seed for a different mix.",
            MessageType.Info);

        focus = (Transform)EditorGUILayout.ObjectField("Focus (stays full)", focus, typeof(Transform), true);
        keepRadius = EditorGUILayout.FloatField("Keep full within (m)", keepRadius);
        falloff = EditorGUILayout.FloatField("Thin out over (m)", falloff);
        hideChance = EditorGUILayout.Slider("Max hide chance", hideChance, 0f, 0.9f);
        minScale = EditorGUILayout.Slider("Smallest size", minScale, 0.3f, 1f);
        seed = EditorGUILayout.IntField("Seed", seed);

        int count = Selection.gameObjects.Length;
        using (new EditorGUI.DisabledScope(count == 0))
        {
            if (GUILayout.Button($"Apply to {count} selected vine(s)", GUILayout.Height(30)))
                Apply();
            if (GUILayout.Button("Show all selected again (scale 1)"))
                ResetSelected();
        }
    }

    void Apply()
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Vine Variety");

        var rng = new System.Random(seed);
        Vector3 centre = focus != null ? focus.position : Vector3.zero;
        int hidden = 0, shrunk = 0;

        foreach (var go in Selection.gameObjects)
        {
            float d = Vector3.Distance(new Vector3(go.transform.position.x, 0f, go.transform.position.z),
                                       new Vector3(centre.x, 0f, centre.z));
            float far = focus == null ? 1f : Mathf.Clamp01((d - keepRadius) / Mathf.Max(0.01f, falloff));
            if (far <= 0f) continue; // near the focus: leave untouched

            Undo.RecordObject(go.transform, "Vine Variety");
            Undo.RecordObject(go, "Vine Variety");

            if (rng.NextDouble() < hideChance * far)
            {
                go.SetActive(false);
                hidden++;
                continue;
            }

            // Uniform shrink about the vine's own pivot (its base), stronger further away.
            float s = Mathf.Lerp(1f, minScale, far * (float)rng.NextDouble());
            go.transform.localScale = go.transform.localScale * s;
            shrunk++;
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log($"Vine Variety: hid {hidden}, resized {shrunk}.");
    }

    void ResetSelected()
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        foreach (var go in Selection.gameObjects)
        {
            Undo.RecordObject(go.transform, "Reset vines");
            Undo.RecordObject(go, "Reset vines");
            go.SetActive(true);
            go.transform.localScale = Vector3.one;
        }
        Undo.CollapseUndoOperations(group);
    }
}
