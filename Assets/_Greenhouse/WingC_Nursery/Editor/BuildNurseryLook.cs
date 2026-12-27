using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LowPoly;

/// <summary>Step 3 of Level 3: warm evening light, pots that are not all the same, and warmer colours.
/// Shared materials are never edited: the wing gets its own copies in Materials/Level3.</summary>
public static class BuildNurseryLook
{
    const string P = "Nursery Props/";
    static Transform wing;

    [MenuItem("Chlorova/Wing C/3 Refresh Look and Light")]
    static void Run()
    {
        wing = WingCPhotos.FindWing(); Light(); Colours(); Pots(); BuildNurseryLayout.Done("Look refreshed");
    }

    static void Light()
    {
        var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
        sun.color = new Color(1f, .86f, .66f); sun.intensity = 1.35f; sun.transform.rotation = Quaternion.Euler(38, 222, 0); sun.shadowStrength = .75f; // low sun from the front right, long warm shadows

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.66f, .67f, .66f); RenderSettings.ambientEquatorColor = new Color(.60f, .55f, .47f); RenderSettings.ambientGroundColor = new Color(.42f, .36f, .28f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .012f; RenderSettings.fogColor = new Color(.93f, .84f, .70f);

        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Greenhouse/_Shared/Lighting/M_Greenhouse_Warm_Sky.mat");
        var mine = Copy(sky, "M_Nursery_Evening_Sky"); foreach (var n in new[] { "_Tint", "_SkyTint" }) if (mine.HasProperty(n)) mine.SetColor(n, new Color(.60f, .53f, .45f)); if (mine.HasProperty("_Exposure")) mine.SetFloat("_Exposure", 1.3f); RenderSettings.skybox = mine; DynamicGI.UpdateEnvironment();

        // the scene was copied from the main scene together with its old blue bake: only this scene lets go of it
        int baked = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r => r.lightmapIndex >= 0 && r.lightmapIndex < 65000); Debug.Log("[Wing C] renderers with the old bake: " + baked + ", data " + (Lightmapping.lightingDataAsset ? Lightmapping.lightingDataAsset.name : "none")); Lightmapping.lightingDataAsset = null;
        var ground = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Plane"); if (ground) ground.GetComponent<Renderer>().sharedMaterial = NurseryKit.Mat("M_Nursery_Lawn", m => { m.SetColor("_BaseColor", new Color(.50f, .62f, .36f)); m.SetColor("_SpecColor", Color.black); });
        // indoor lamps: warm instead of pure white
        foreach (var l in wing.GetComponentsInChildren<Light>(true)) if (l.type != LightType.Directional && !Under(l.transform, "Level 3")) l.color = Under(l.transform, "Linear Grow Light") ? new Color(1f, .84f, .62f) : new Color(1f, .80f, .55f);
        // one key light on the tank, the centre of the room
        var root = wing.Find("Level 3"); var old = root.Find("Tank Key Light"); if (old) Object.DestroyImmediate(old.gameObject);
        var k = NurseryKit.Group(root, "Tank Key Light", V(-.6f, 4.3f, -2.8f)).gameObject.AddComponent<Light>(); k.type = LightType.Spot; k.color = new Color(1f, .87f, .68f); k.intensity = 14; k.range = 7; k.spotAngle = 62; k.innerSpotAngle = 30; k.shadows = LightShadows.None;
        k.transform.localRotation = Quaternion.LookRotation(V(0, 1.5f, .3f) - V(-.6f, 4.3f, -2.8f));
    }

    // Swap a material on Wing C only.
    static void Colours()
    {
        var map = new Dictionary<string, Color> { { "M_Frame", new Color(.80f, .82f, .74f) }, { "M_Frame_SageTrim", new Color(.55f, .65f, .54f) }, { "M_PanelFrameWood", new Color(.62f, .42f, .28f) }, { "Wood 1", new Color(.76f, .55f, .38f) }, { "Wood", new Color(.90f, .72f, .52f) }, { "M_Wood_End", new Color(.76f, .62f, .47f) }, { "M_HivePaintedWood 1", new Color(.78f, .55f, .35f) } };
        foreach (var r in wing.GetComponentsInChildren<Renderer>(true))
        {
            if (Under(r.transform, "Level 3")) continue; var ms = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < ms.Length; i++) if (ms[i] && map.TryGetValue(ms[i].name, out var c)) { ms[i] = Copy(ms[i], "M_Nursery_" + ms[i].name.Replace("M_", "").Replace(" ", ""), c); changed = true; }
            if (changed) r.sharedMaterials = ms;
        }
    }

    // Every terracotta pot gets one of four new shapes, its own colour, size and turn. The plants keep their models with new petal colours.
    static void Pots()
    {
        var level = wing.Find("Level 3"); var cols = new[] { Col.Terra, Col.Ivory, Col.TerraDark, Col.Glaze, Col.Terra, Col.Ochre, Col.Sage, Col.Coral }; int n = 0;
        var meshes = new Dictionary<string, Mesh>(); Mesh PotMesh(int shape, Col c, bool soil) { string k = $"Pot {shape} {c} {soil}"; if (!meshes.TryGetValue(k, out var m)) meshes[k] = m = new LowPoly(shape + 3).Pot(shape, c, soil).Bake(k); return m; }
        foreach (var t in wing.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Terracotta Pot" || x.name == "Pot").ToArray())
        {
            if (Under(t, "Level 3") || Under(t, "Greenery") || Under(t, "Exterior") || t.name == "Pot" && t.parent.name == "Terracotta Pot") continue;
            var parts = t.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial && (r.sharedMaterial.name.Contains("Terracotta") || r.sharedMaterial.name.Contains("Soil"))).ToList(); if (parts.Count == 0) continue;
            var owner = t.parent; if (t.name == "Pot") { var s = owner.Find("Soil"); if (s) parts.Add(s.GetComponent<Renderer>()); }
            var old = owner.Find("New Pot"); foreach (var r in parts) r.enabled = true; if (old) Object.DestroyImmediate(old.gameObject);
            var b = Bounds(parts); int shape = (n * 3 + 1) % 4; float size = b.size.x / new[] { .32f, .30f, .30f, .26f }[shape] * (.92f + .06f * (n % 3)); float top = PotTop[shape] * size;
            float sy = Mathf.Clamp((b.max.y - .015f - b.min.y) / top, .7f, 1.25f); // the soil stays where the plant's stem starts
            var g = NurseryKit.Part(wing, "New Pot", PotMesh(shape, cols[n * 5 % cols.Length], true), V(b.center.x, b.min.y, b.center.z), n * 47); g.transform.localScale = V(size, size * sy, size); g.transform.SetParent(owner, true);
            foreach (var r in parts) r.enabled = false; n++;
        }
        // petals: the same model in different colours
        var petals = new[] { new Color(.95f, .55f, .62f), new Color(.98f, .76f, .25f), new Color(.70f, .58f, .86f), new Color(.95f, .50f, .32f), new Color(.97f, .93f, .82f) }; int p = 0;
        foreach (var r in wing.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; int i = System.Array.FindIndex(ms, m => m && (m.name == "Cyan" || m.name.StartsWith("M_Nursery_Petal"))); if (i < 0) continue; int k = p++ % 5; ms[i] = NurseryKit.Mat("M_Nursery_Petal" + k, m => { m.SetColor("_BaseColor", petals[k]); m.SetColor("_SpecColor", Color.black); }); r.sharedMaterials = ms; r.transform.localRotation *= Quaternion.identity; }
        foreach (var r in wing.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; bool c = false; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name == "DarkGreen2") { ms[i] = NurseryKit.Plain("M_Nursery_StemGreen", Col.LeafDark); c = true; } if (c) r.sharedMaterials = ms; }
        Debug.Log("[Wing C] pots replaced: " + n + ", petals recoloured: " + p);
    }

    static Bounds Bounds(List<Renderer> rs) { var b = new Bounds(wing.InverseTransformPoint(rs[0].bounds.center), Vector3.zero); foreach (var r in rs) { b.Encapsulate(wing.InverseTransformPoint(r.bounds.min)); b.Encapsulate(wing.InverseTransformPoint(r.bounds.max)); } return b; }
    static bool Under(Transform t, string name) { for (; t; t = t.parent) if (t.name == name || (name == "Exterior" && t.name.Contains("Exterior"))) return true; return false; }
    static Material Copy(Material src, string name, Color? c = null)
    {
        Directory.CreateDirectory(NurseryKit.MatDir); string path = NurseryKit.MatDir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        if (c.HasValue) m.SetColor("_BaseColor", c.Value); EditorUtility.SetDirty(m); return m;
    }
}
