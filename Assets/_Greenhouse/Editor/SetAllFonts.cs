#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Chlorova > Set All Text To Selected Font
//   1. In the Project window, click a TextMeshPro font asset (the blue "F" icon, e.g. Nunito-Bold SDF).
//   2. Click this menu. Every TextMeshPro text in the open scene (including hidden ones like the quiz)
//      switches to that font, and it becomes TMP's default font, so anything built later uses it too.
// If nothing is selected it looks for "Nunito-Bold SDF".
public static class SetAllFonts
{
    [MenuItem("Chlorova/Set All Text To Selected Font")]
    static void Run()
    {
        var font = Selection.activeObject as TMP_FontAsset;
        if (!font)
        {
            foreach (var guid in AssetDatabase.FindAssets("Nunito-Bold SDF t:TMP_FontAsset"))
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font) break;
            }
        }
        if (!font) { EditorUtility.DisplayDialog("Set font", "Select a TextMeshPro font asset (blue F icon) in the Project window first.", "OK"); return; }

        int n = 0;
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (EditorUtility.IsPersistent(t)) continue;   // skip assets, scene objects only
            Undo.RecordObject(t, "Set font");
            t.font = font;
            t.fontSharedMaterial = font.material;
            EditorUtility.SetDirty(t);
            n++;
        }

        // Make it the default for new text
        var settings = TMP_Settings.instance;
        if (settings)
        {
            var so = new SerializedObject(settings);
            var p = so.FindProperty("m_defaultFontAsset");
            if (p != null) { p.objectReferenceValue = font; so.ApplyModifiedProperties(); }
        }

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[Font] {n} texts now use {font.name}. It's also the default for new text. Save with Ctrl+S.");
    }
}
#endif
