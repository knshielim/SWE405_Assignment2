using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Tools > Greenhouse > Vine Copier
// 1. Grow a few vines on ONE pillar with Real Ivy and "Save as prefab".
// 2. Make those vine objects children of that pillar (drag them onto it in the Hierarchy).
// 3. Set that pillar as "Reference pillar", select all the other pillars, click Copy.
// Every selected pillar gets a random one of the reference vines, placed in the same
// spot relative to the pillar (optionally turned 90/180/270 degrees and mirrored).
public class VineCopier : EditorWindow
{
    Transform referencePillar;
    Transform container;
    bool randomTurns = true;
    bool randomMirror = true;
    float skipChance = 0f;

    [MenuItem("Tools/Greenhouse/Vine Copier")]
    static void Open() => GetWindow<VineCopier>("Vine Copier");

    void OnSelectionChange() => Repaint();

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "1. Grow 3-4 vines on ONE pillar and save each as a prefab.\n" +
            "2. Drag those vines onto that pillar in the Hierarchy so they are its children.\n" +
            "3. Set that pillar below, select all the other pillars, then click Copy.",
            MessageType.Info);

        referencePillar = (Transform)EditorGUILayout.ObjectField("Reference pillar", referencePillar, typeof(Transform), true);
        container = (Transform)EditorGUILayout.ObjectField("Put copies under", container, typeof(Transform), true);
        randomTurns = EditorGUILayout.Toggle("Random 90° turns", randomTurns);
        randomMirror = EditorGUILayout.Toggle("Random mirror", randomMirror);
        skipChance = EditorGUILayout.Slider("Leave some pillars bare", skipChance, 0f, 0.8f);

        var vines = GetVines();
        EditorGUILayout.LabelField("Vines found on reference pillar", vines.Count.ToString());

        int targets = CountTargets();
        using (new EditorGUI.DisabledScope(referencePillar == null || vines.Count == 0 || targets == 0))
        {
            if (GUILayout.Button($"Copy vines onto {targets} selected pillar(s)", GUILayout.Height(30)))
                Copy(vines);
        }
    }

    List<Transform> GetVines()
    {
        var list = new List<Transform>();
        if (referencePillar == null) return list;
        foreach (Transform child in referencePillar) list.Add(child);
        return list;
    }

    int CountTargets()
    {
        int n = 0;
        foreach (var t in Selection.transforms)
            if (t != referencePillar) n++;
        return n;
    }

    void Copy(List<Transform> vines)
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Copy vines onto pillars");

        var rng = new System.Random();
        int made = 0;

        foreach (var target in Selection.transforms)
        {
            if (target == referencePillar) continue;
            if (rng.NextDouble() < skipChance) continue;

            Transform src = vines[rng.Next(vines.Count)];
            GameObject copy;
            var asset = PrefabUtility.GetCorrespondingObjectFromSource(src.gameObject);
            if (asset != null && PrefabUtility.IsAnyPrefabInstanceRoot(src.gameObject))
                copy = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            else
                copy = Instantiate(src.gameObject);
            Undo.RegisterCreatedObjectUndo(copy, "Copy vine");

            copy.name = src.name + "_" + target.name;

            // Same spot relative to this pillar as on the reference pillar.
            copy.transform.SetParent(target, false);
            copy.transform.localPosition = src.localPosition;
            copy.transform.localRotation = src.localRotation;
            copy.transform.localScale = src.localScale;

            if (randomTurns)
                copy.transform.RotateAround(target.position, target.up, 90f * rng.Next(4));

            if (randomMirror && rng.Next(2) == 0)
            {
                // Mirror across the pillar's own X axis.
                var mirror = new GameObject("_mirror");
                mirror.transform.SetPositionAndRotation(target.position, target.rotation);
                copy.transform.SetParent(mirror.transform, true);
                mirror.transform.localScale = new Vector3(-1f, 1f, 1f);
                copy.transform.SetParent(target, true);
                DestroyImmediate(mirror);
            }

            // Move it out of the pillar (keeps the Frame prefab free of overrides).
            Undo.SetTransformParent(copy.transform, container, "Copy vine");
            made++;
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log($"Vine Copier: placed {made} vine(s).");
    }
}
