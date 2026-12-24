using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Step 7 of Level 3: shows the real sizes of the sunflower, roots and seeds in the Scene tab too.
/// The sizes themselves are in NurseryTank and NurserySeed. Safe to run again. Does not save the scene.</summary>
public static class NurserySizes
{
    const string Menu = "Chlorova/Wing C/7 Apply Sizes To Scene";

    [MenuItem(Menu, true)] static bool CanApply() => !Application.isPlaying;
    [MenuItem(Menu)]
    static void ApplyMenu()
    {
        var wing = WingCPhotos.FindWing(); var root = wing ? wing.Find(BuildNurseryObjects.RootName) : null;
        if (!root) { Debug.LogError("[Wing C] Open WingC_Level3 first."); return; }
        Apply(root); AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(NurseryKit.MeshFile)); EditorSceneManager.MarkSceneDirty(root.gameObject.scene); SceneView.RepaintAll();
        Debug.Log("[Wing C] Sizes applied to the scene. Press Ctrl+S to keep them.");
    }

    public static void Apply(Transform root)
    {
        root.GetComponentInChildren<NurseryTank>(true).ApplySizes();
        NurseryKit.StartBuild();
        foreach (var seed in root.GetComponentsInChildren<NurserySeed>(true))
        {
            seed.ApplySize();
            var pile = root.Find("Station 1 Choose/" + seed.kind + " Seeds").GetComponent<MeshFilter>();
            pile.sharedMesh = NurseryKit.Save(NurseryDrawer.MakePile(seed.kind, seed.GetComponent<MeshFilter>().sharedMesh));      // refills the same mesh in the file
        }
        var pot = root.GetComponentInChildren<NurseryOrder>(true).SeedPot;
        if (pot && NurseryOrder.SeedIsTooBig(pot.sharedMesh)) { NurseryOrder.ShrinkSeed(pot.sharedMesh); EditorUtility.SetDirty(pot.sharedMesh); }
    }
}
