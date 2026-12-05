// Wing B - realistic materials for the big tabletop flower (Editor only).
// Select the flower's top object (e.g. Flower_Root), then:
// Tools > Wing B > Make Flower Materials Realistic (select the flower). Ctrl+Z undoes it.
// Each part is sorted by its current colour and shape, so names don't matter:
//   pink/purple + flat = petal (veins), pink + thin = filament, yellow + small = anther (pollen),
//   yellow + big = ovary/stigma (waxy), green + thin = stem, green + flat = leaf.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class WingBFlowerMaterials
{
    const string Root = "Assets/_Greenhouse/WingB_Pollination/";
    const string Tex = Root + "Textures/Flower/";

    static Texture2D LoadTex(string file, bool normal)
    {
        string p = Tex + file;
        var imp = AssetImporter.GetAtPath(p) as TextureImporter;
        if (imp != null && normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static Material Make(string name, Color col, float smooth, string baseTex, string nrm, float tiling, float bump)
    {
        string path = Root + "Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (baseTex != null) { m.SetTexture("_BaseMap", LoadTex(baseTex, false)); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
        if (nrm != null)
        {
            m.SetTexture("_BumpMap", LoadTex(nrm, true)); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
            if (baseTex == null) m.SetTextureScale("_BaseMap", Vector2.one * tiling);   // URP uses _BaseMap tiling for all maps
        }
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    static Color BaseCol(Material m)
    {
        if (m == null) return Color.gray;
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("_Color")) return m.color;
        return Color.gray;
    }

    [MenuItem("Tools/Wing B/Make Flower Materials Realistic (select the flower)")]
    static void Apply()
    {
        var sel = Selection.activeTransform;
        if (sel == null) { EditorUtility.DisplayDialog("Wing B", "Select the big flower's top object first (e.g. Flower_Root).", "OK"); return; }
        if (LoadTex("PetalVeins.png", false) == null) { EditorUtility.DisplayDialog("Wing B", "Missing textures in " + Tex, "OK"); return; }

        // size of the whole flower, to tell small parts from big ones
        Bounds all = new Bounds(); bool has = false;
        foreach (var r in sel.GetComponentsInChildren<MeshRenderer>()) { if (!has) { all = r.bounds; has = true; } else all.Encapsulate(r.bounds); }
        float flowerSize = all.size.magnitude;

        var made = new Dictionary<string, Material>();
        int changed = 0; var counts = new Dictionary<string, int>();
        Undo.SetCurrentGroupName("Realistic flower materials"); int g = Undo.GetCurrentGroup();

        foreach (var r in sel.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            // shape from the mesh's own size (not tilted world box)
            Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, r.transform.lossyScale);
            float[] d = { Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z) }; System.Array.Sort(d);
            bool thin = d[1] < d[2] * 0.3f;          // long stick
            bool small = d[2] < flowerSize * 0.12f;

            var mats = r.sharedMaterials; bool any = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].name.StartsWith("MR_")) continue;   // already done
                Color c = BaseCol(mats[i]);
                Color.RGBToHSV(c, out float h, out float sat, out float val);
                h *= 360f;
                string kind = null;
                if (sat > 0.12f && (h >= 260f || h < 15f)) kind = thin ? "Filament" : "Petal";
                else if (sat > 0.25f && h >= 35f && h < 75f) kind = small ? "Anther" : "Ovary";
                else if (sat > 0.2f && h >= 75f && h < 170f) kind = thin ? "Stem" : "Leaf";
                if (kind == null) continue;

                string key = kind + "_" + ColorUtility.ToHtmlStringRGB(c);
                if (!made.TryGetValue(key, out var nm))
                {
                    switch (kind)
                    {
                        case "Petal":    nm = Make("MR_Petal_" + ColorUtility.ToHtmlStringRGB(c), c, 0.35f, "PetalVeins.png", "PetalVeins_Normal.png", 2f, 0.6f); break;
                        case "Filament": nm = Make("MR_Filament", new Color(1f, 0.82f, 0.88f), 0.45f, null, "Waxy_Normal.png", 1f, 0.2f); break;
                        case "Anther":   nm = Make("MR_Anther_Pollen", Color.white, 0.08f, "Pollen.png", "Pollen_Normal.png", 1f, 1.2f); break;
                        case "Ovary":    nm = Make("MR_Ovary", new Color(0.86f, 0.9f, 0.45f), 0.55f, null, "Waxy_Normal.png", 2f, 0.5f); break;
                        case "Stem":     nm = Make("MR_Stem", Color.white, 0.35f, "Stem.png", "Stem_Normal.png", 1f, 0.6f); break;
                        default:         nm = Make("MR_Leaf", new Color(0.75f, 0.95f, 0.75f), 0.4f, "Stem.png", "Stem_Normal.png", 2f, 0.4f); break;
                    }
                    made[key] = nm;
                }
                mats[i] = nm; any = true;
                counts[kind] = counts.TryGetValue(kind, out var n) ? n + 1 : 1;
            }
            if (any) { Undo.RecordObject(r, "Realistic flower materials"); r.sharedMaterials = mats; changed++; }
        }
        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sel.gameObject.scene);
        string sum = "";
        foreach (var kv in counts) sum += "\n- " + kv.Key + ": " + kv.Value;
        EditorUtility.DisplayDialog("Wing B", "Changed " + changed + " parts:" + sum +
            "\n\nNew materials start with MR_ in WingB_Pollination/Materials. If veins look too big or small, change Tiling on the MR_Petal material. Ctrl+Z undoes it.", "OK");
    }
}
