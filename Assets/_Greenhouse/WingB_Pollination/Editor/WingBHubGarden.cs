// Central hub - "garden" dressing like the reference picture (Editor only).
// Open the hub scene, click the FOUNTAIN in the Hierarchy, then: Tools > Wing B > Hub > Build Hub Garden (select the fountain).
// Adds: a flower ring bed around the fountain + stone path ring, potted plant clusters in the 4 corners
// and beside benches / map board, hanging baskets from the roof, and a planter in front of the welcome sign.
// Plants: if you put downloaded plant models (fbx/glb/prefab) in WingB_Pollination/Models/HubPlants,
// those are used. Otherwise it uses the Gogo plants + tulips already in the project.
// Everything goes under "HubGarden_Root". Ctrl+Z undoes it, or just delete HubGarden_Root.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class WingBHubGarden
{
    const string Root = "Assets/_Greenhouse/WingB_Pollination/";
    static System.Random rng;
    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // ---------- helpers ----------
    static bool GetBounds(GameObject go, out Bounds b)
    {
        b = new Bounds(); bool has = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return has;
    }

    static Mesh Save(Mesh m, string file)
    {
        if (!AssetDatabase.IsValidFolder(Root + "Models/Generated")) AssetDatabase.CreateFolder(Root + "Models", "Generated");
        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(Root + "Models/Generated/" + file + ".asset"));
        return m;
    }

    static Material Mat(string name, Color col, float smooth, string tex = null, string nrm = null, float tiling = 1f)
    {
        string path = Root + "Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (tex != null) { var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(tex); if (tx != null) m.SetTexture("_BaseMap", tx); }
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        if (nrm != null)
        {
            var imp = AssetImporter.GetAtPath(nrm) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(nrm);
            if (nt != null) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); }
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Flat ring (top face + outer and inner sides) with world-planar UVs.
    static Mesh Ring(float rIn, float rOut, float h, int segs, float uvScale, string name)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= segs; i++)
        {
            float a = 2 * Mathf.PI * i / segs; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 pi = d * rIn + Vector3.up * h, po = d * rOut + Vector3.up * h;
            v.Add(pi); uv.Add(new Vector2(pi.x, pi.z) / uvScale);
            v.Add(po); uv.Add(new Vector2(po.x, po.z) / uvScale);
        }
        for (int i = 0; i < segs; i++) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
        // outer and inner walls
        foreach (var (r, outward) in new[] { (rOut, true), (rIn, false) })
        {
            int s = v.Count;
            for (int i = 0; i <= segs; i++)
            {
                float a = 2 * Mathf.PI * i / segs; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * r + Vector3.up * h); uv.Add(new Vector2(i / (float)segs * r * 6.28f / uvScale, h / uvScale));
                v.Add(d * r); uv.Add(new Vector2(i / (float)segs * r * 6.28f / uvScale, 0));
            }
            for (int i = 0; i < segs; i++)
            {
                int k = s + i * 2;
                if (outward) t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                else t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
        // make sure the top faces up
        if (m.normals[0].y < 0) { var tr = m.triangles; for (int i = 0; i < tr.Length; i += 3) { int x = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = x; } m.triangles = tr; m.RecalculateNormals(); m.RecalculateTangents(); }
        return m;
    }

    static GameObject Part(string name, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos; go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Place a model so its bottom centre sits at 'at' and its height is 'height'.
    static GameObject PlaceModel(GameObject asset, Transform parent, Vector3 at, float height, float maxWidth, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        if (go == null) go = Object.Instantiate(asset, parent);
        go.name = name;
        go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0) * go.transform.rotation;
        if (GetBounds(go, out var b) && b.size.y > 1e-4f)
        {
            float k = height / b.size.y;
            float w = Mathf.Max(b.size.x, b.size.z) * k;
            if (maxWidth > 0 && w > maxWidth) k *= maxWidth / w;
            go.transform.localScale *= k;
            GetBounds(go, out b);
            go.transform.position += at - new Vector3(b.center.x, b.min.y, b.center.z);
        }
        else go.transform.position = at;
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return go;
    }

    static List<GameObject> LoadPlants()
    {
        var list = new List<GameObject>();
        string dir = Root + "Models/HubPlants";
        if (AssetDatabase.IsValidFolder(dir))
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { dir }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.GetComponentInChildren<Renderer>() != null) list.Add(go);
            }
        if (list.Count > 0) return list;
        foreach (var guid in AssetDatabase.FindAssets("Decoration_Plant t:Prefab"))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null) list.Add(go);
        }
        return list;
    }

    static GameObject PottedPlant(Transform parent, Vector3 at, float potH, List<GameObject> plants, GameObject potPrefab, Material clay, Material soil, Mesh potMesh, Mesh soilMesh, string name)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = at;
        float topY;
        if (potPrefab != null)
        {
            var p = PlaceModel(potPrefab, g.transform, at, potH, potH * 1.2f, "Pot");
            topY = GetBounds(p, out var pb) ? pb.max.y : at.y + potH;
        }
        else
        {
            var p = Part("Pot", g.transform, potMesh, clay); p.transform.localScale = Vector3.one * (potH / 0.45f);
            Part("Soil", p.transform, soilMesh, soil);
            topY = at.y + potH * 0.93f;
        }
        if (plants.Count > 0)
            PlaceModel(plants[rng.Next(plants.Count)], g.transform, new Vector3(at.x, topY - potH * 0.12f, at.z), potH * R(1.3f, 2.2f), potH * 2.4f, "Plant");
        return g;
    }

    static bool SpotIsFree(Vector3 p, float r, Transform ignore, float hubSize)
    {
        var box = new Bounds(p + Vector3.up * 0.5f, new Vector3(r * 2, 1f, r * 2));
        foreach (var rend in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (ignore != null && rend.transform.IsChildOf(ignore)) continue;
            var b = rend.bounds;
            if (Mathf.Max(b.size.x, b.size.z) > hubSize * 0.5f) continue;   // floor, frame, glass
            if (b.Intersects(box)) return false;
        }
        return true;
    }

    [MenuItem("Tools/Wing B/Hub/Build Hub Garden (select the fountain)")]
    static void Build()
    {
        var fountain = Selection.activeGameObject;
        if (fountain == null || !GetBounds(fountain, out var fb))
        { EditorUtility.DisplayDialog("Hub", "Click the fountain in the Hierarchy first.", "OK"); return; }
        rng = new System.Random();
        float floorY = fb.min.y;
        Vector3 c = new Vector3(fb.center.x, floorY, fb.center.z);
        float rf = Mathf.Max(fb.extents.x, fb.extents.z);

        // Hub floor area: the collider under the fountain, or 12 x 12 m.
        Bounds hub = new Bounds(c, new Vector3(12, 0, 12));
        foreach (var h in Physics.RaycastAll(c + Vector3.up * 0.3f, Vector3.down, 3f))
        {
            if (h.collider.transform.IsChildOf(fountain.transform)) continue;
            var hb = h.collider.bounds;
            if (Mathf.Max(hb.size.x, hb.size.z) < 4f) continue;   // not the floor
            hub = hb; floorY = h.point.y; c.y = floorY; break;
        }
        if (Mathf.Max(hub.size.x, hub.size.z) > 16f) hub = new Bounds(c, new Vector3(12, 0, 12));   // one big floor for the whole greenhouse
        float hubSize = Mathf.Max(hub.size.x, hub.size.z);

        var plants = LoadPlants();
        var tulip = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/Gardening/tulip_1_1.fbx");
        GameObject potPrefab = null;   // use the Wing B clay pot (same as the Bee Corner pots)
        var clay = AssetDatabase.LoadAssetAtPath<Material>(Root + "Textures/Clay/New Material.mat") ?? Mat("M_HubPot", new Color(0.72f, 0.42f, 0.3f), 0.3f);
        var soil = AssetDatabase.LoadAssetAtPath<Material>(Root + "Textures/Dirt/New Material.mat") ?? Mat("M_HubSoil", new Color(0.25f, 0.17f, 0.11f), 0.1f);
        var stone = Mat("M_HubStonePath", new Color(0.85f, 0.82f, 0.78f), 0.15f,
            Root + "Textures/Stone/Bricks108A_1K-PNG_Color.png", Root + "Textures/Stone/Bricks108A_1K-PNG_NormalGL.png", 1f);
        var wood = Mat("M_HubPlanterWood", new Color(0.7f, 0.55f, 0.4f), 0.2f,
            Root + "Textures/Bench Wood/Wood096_1K-JPG_Color.jpg", Root + "Textures/Bench Wood/Wood096_1K-JPG_NormalGL.jpg");
        var rope = Mat("M_HubBasketRope", new Color(0.35f, 0.3f, 0.25f), 0.3f);
        var basketMat = Mat("M_HubBasket", new Color(0.55f, 0.4f, 0.25f), 0.15f,
            Root + "Textures/Bench Wood/Wood096_1K-JPG_Color.jpg", null, 3f);

        Undo.SetCurrentGroupName("Hub garden"); int g = Undo.GetCurrentGroup();
        var root = new GameObject("HubGarden_Root");
        Undo.RegisterCreatedObjectUndo(root, "Hub garden");
        if (fountain.transform.parent != null) root.transform.SetParent(fountain.transform.parent, true);
        root.transform.position = c;
        var t = root.transform;
        var potMesh = Save(BuildPot(), "Hub_Pot");
        var soilMesh = Save(Ring(0.001f, 0.16f, 0.42f, 20, 1f, "Hub_PotSoil"), "Hub_PotSoil");
        int count = 0;

        // 1. Flower ring bed + stone path ring around the fountain
        float bedIn = rf + 0.05f, bedOut = rf + 0.95f, pathOut = rf + 1.45f;
        var bed = Part("Hub_FlowerRing_Soil", t, Save(Ring(bedIn, bedOut, 0.12f, 64, 1f, "Hub_FlowerRing"), "Hub_FlowerRing"), soil);
        var edge = Part("Hub_FlowerRing_Edge", t, Save(Ring(bedOut, bedOut + 0.1f, 0.18f, 64, 0.6f, "Hub_FlowerRingEdge"), "Hub_FlowerRingEdge"), stone);
        Part("Hub_StonePath_Ring", t, Save(Ring(bedOut + 0.1f, pathOut, 0.012f, 64, 1.2f, "Hub_StonePath"), "Hub_StonePath"), stone);
        var ringPlants = new GameObject("Hub_FlowerRing_Plants"); ringPlants.transform.SetParent(t, false);
        int n = Mathf.RoundToInt(2 * Mathf.PI * (bedIn + bedOut) * 0.5f / 0.32f);
        for (int i = 0; i < n; i++)
        {
            float a = (i + R(-0.3f, 0.3f)) / n * Mathf.PI * 2;
            float r = R(bedIn + 0.18f, bedOut - 0.15f);
            Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0.12f, Mathf.Sin(a) * r);
            bool useTulip = tulip != null && (plants.Count == 0 || rng.NextDouble() < 0.45);
            var src = useTulip ? tulip : plants[rng.Next(plants.Count)];
            PlaceModel(src, ringPlants.transform, p, useTulip ? R(0.35f, 0.5f) : R(0.35f, 0.7f), 0.45f, (useTulip ? "Tulip_" : "Plant_") + (i + 1));
            count++;
        }
        // a few terracotta pots on the outer edge
        for (int i = 0; i < 6; i++)
        {
            float a = (i + 0.5f) / 6f * Mathf.PI * 2 + R(-0.2f, 0.2f);
            Vector3 p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (bedOut - 0.12f) + Vector3.up * 0.12f;
            PottedPlant(ringPlants.transform, p, R(0.28f, 0.38f), plants, potPrefab, clay, soil, potMesh, soilMesh, "RingPot_" + (i + 1));
            count++;
        }

        // 2. Potted plant clusters in the 4 corners and next to benches / map board
        var pots = new GameObject("Hub_PottedPlants"); pots.transform.SetParent(t, false);
        float inset = 0.6f;
        Vector3[] corners = {
            new Vector3(hub.min.x + inset, floorY, hub.min.z + inset), new Vector3(hub.max.x - inset, floorY, hub.min.z + inset),
            new Vector3(hub.min.x + inset, floorY, hub.max.z - inset), new Vector3(hub.max.x - inset, floorY, hub.max.z - inset) };
        var spots = new List<Vector3>();
        foreach (var k in corners)
        {
            Vector3 toC = (c - k); toC.y = 0; toC.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toC);
            spots.Add(k); spots.Add(k + side * 0.55f + toC * 0.15f); spots.Add(k - side * 0.55f + toC * 0.15f);
        }
        foreach (var r in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string nm = r.name.ToLower();
            if (r.parent != null && (r.parent.name.ToLower().Contains("bench") || r.parent.name.ToLower().Contains("map"))) continue;
            if (!(nm.Contains("bench") || nm.Contains("mapboard") || nm.Contains("map board") || nm.Contains("visitor map"))) continue;
            if (!GetBounds(r.gameObject, out var ob) || !hub.Contains(new Vector3(ob.center.x, hub.center.y, ob.center.z))) continue;
            Vector3 along = ob.size.x > ob.size.z ? Vector3.right : Vector3.forward;
            float half = Mathf.Max(ob.extents.x, ob.extents.z) + 0.35f;
            spots.Add(new Vector3(ob.center.x, floorY, ob.center.z) + along * half);
            spots.Add(new Vector3(ob.center.x, floorY, ob.center.z) - along * half);
        }
        int pi2 = 0;
        foreach (var s in spots)
        {
            if (!SpotIsFree(s, 0.25f, root.transform, hubSize)) continue;
            PottedPlant(pots.transform, s, R(0.35f, 0.55f), plants, potPrefab, clay, soil, potMesh, soilMesh, "HubPot_" + (++pi2));
            count++;
        }

        // 3. Hanging baskets: 6 around the fountain, hung from whatever is above (roof beam / glass)
        var baskets = new GameObject("Hub_HangingBaskets"); baskets.transform.SetParent(t, false);
        var basketMesh = Save(BuildBasket(), "Hub_Basket");
        var basketSoilMesh = Save(Lathe(new[] { new Vector2(0.185f, 0.172f), new Vector2(0.001f, 0.172f) }, 20, "Hub_BasketSoil"), "Hub_BasketSoil");
        int nb = 0;
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2 + 0.5f;
            Vector3 p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Mathf.Min(hubSize * 0.33f, rf + 3f);
            if (!Physics.Raycast(p + Vector3.up * 1.5f, Vector3.up, out var up, 10f)) continue;
            float basketY = Mathf.Max(floorY + 2.3f, up.point.y - 1.1f);
            var b = new GameObject("HangingBasket_" + (++nb)); b.transform.SetParent(baskets.transform, false);
            b.transform.position = new Vector3(p.x, basketY, p.z);
            Part("Basket", b.transform, basketMesh, basketMat);
            Part("Basket_Soil", b.transform, basketSoilMesh, soil);
            float ropeLen = up.point.y - (basketY + 0.18f);
            for (int k = 0; k < 3; k++)
            {
                float ra = k * 2.094f; Vector3 bottom = new Vector3(Mathf.Cos(ra) * 0.2f, 0.18f, Mathf.Sin(ra) * 0.2f);
                Vector3 topP = new Vector3(0, 0.18f + ropeLen, 0);
                var rp = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(rp.GetComponent<Collider>());
                rp.name = "Rope_" + (k + 1); rp.transform.SetParent(b.transform, false);
                rp.transform.localPosition = (bottom + topP) * 0.5f;
                rp.transform.localRotation = Quaternion.FromToRotation(Vector3.up, topP - bottom);
                rp.transform.localScale = new Vector3(0.008f, (topP - bottom).magnitude * 0.5f, 0.008f);
                rp.GetComponent<MeshRenderer>().sharedMaterial = rope;
                rp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (plants.Count > 0)
            {
                var pl = PlaceModel(plants[rng.Next(plants.Count)], b.transform, b.transform.position + Vector3.up * 0.1f, R(0.4f, 0.6f), 0.7f, "Plant");
                // let it droop a bit over the edge
                pl.transform.position += Vector3.down * 0.05f;
            }
            count++;
        }

        // 4. Wooden planter with flowers in front of the welcome sign
        GameObject welcome = null;
        foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (tr.name.ToLower().Replace("_", " ").StartsWith("welcome sign")) { welcome = tr.gameObject; break; }
        if (welcome != null && GetBounds(welcome, out var wb))
        {
            Vector3 toC = c - wb.center; toC.y = 0; toC.Normalize();
            var pl = new GameObject("Hub_WelcomePlanter"); pl.transform.SetParent(t, false);
            pl.transform.position = new Vector3(wb.center.x, floorY, wb.center.z) + toC * (Mathf.Min(wb.extents.x, wb.extents.z) + 0.35f);
            pl.transform.rotation = Quaternion.LookRotation(toC);
            float W = Mathf.Clamp(Mathf.Max(wb.size.x, wb.size.z), 0.9f, 1.6f);
            Box("Planter_Front", pl.transform, new Vector3(0, 0.2f, 0.2f), new Vector3(W, 0.4f, 0.04f), wood);
            Box("Planter_Back", pl.transform, new Vector3(0, 0.2f, -0.2f), new Vector3(W, 0.4f, 0.04f), wood);
            Box("Planter_Left", pl.transform, new Vector3(-W * 0.5f, 0.2f, 0), new Vector3(0.04f, 0.4f, 0.44f), wood);
            Box("Planter_Right", pl.transform, new Vector3(W * 0.5f, 0.2f, 0), new Vector3(0.04f, 0.4f, 0.44f), wood);
            Box("Planter_Soil", pl.transform, new Vector3(0, 0.33f, 0), new Vector3(W - 0.04f, 0.04f, 0.36f), soil);
            int m = Mathf.RoundToInt(W / 0.22f);
            for (int i = 0; i < m; i++)
            {
                Vector3 lp = new Vector3(-W * 0.5f + 0.12f + i * (W - 0.24f) / Mathf.Max(1, m - 1), 0.35f, R(-0.1f, 0.1f));
                bool useTulip = tulip != null && (plants.Count == 0 || i % 2 == 0);
                PlaceModel(useTulip ? tulip : plants[rng.Next(plants.Count)], pl.transform, pl.transform.TransformPoint(lp), useTulip ? R(0.3f, 0.42f) : R(0.3f, 0.5f), 0.3f, "Flower_" + (i + 1));
                count++;
            }
        }

        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        EditorUtility.DisplayDialog("Hub",
            "Hub garden built (" + count + " items):\n- flower ring + stone path around the fountain\n- " + pi2 + " potted plants (corners, benches, map)\n- " + nb + " hanging baskets" +
            (nb == 0 ? " (none: nothing with a collider found above. Add a Mesh Collider to the roof/frame and run again)" : "") +
            "\n- " + (welcome != null ? "welcome planter" : "no welcome sign found") +
            "\n\nPlants used: " + (AssetDatabase.IsValidFolder(Root + "Models/HubPlants") ? "your Models/HubPlants models" : "Gogo plants + tulips (put realistic models in WingB_Pollination/Models/HubPlants for a more realistic look)") +
            "\n\nDelete HubGarden_Root and run again for a new random layout. Ctrl+S to save.", "OK");
    }

    // Clay pot profile, 0.45 m tall (scaled per pot)
    static Mesh BuildPot()
    {
        Vector2[] prof = { new Vector2(0.001f, 0f), new Vector2(0.13f, 0f), new Vector2(0.17f, 0.36f), new Vector2(0.19f, 0.37f), new Vector2(0.19f, 0.45f), new Vector2(0.165f, 0.45f), new Vector2(0.16f, 0.42f), new Vector2(0.001f, 0.42f) };
        return Lathe(prof, 24, "Hub_Pot");
    }

    // Half-sphere basket, 0.4 m wide
    static Mesh BuildBasket()
    {
        var prof = new List<Vector2>();
        for (int i = 0; i <= 6; i++) { float a = Mathf.PI * 0.5f * i / 6f; prof.Add(new Vector2(0.001f + Mathf.Sin(a) * 0.2f, 0.18f - Mathf.Cos(a) * 0.18f)); }
        prof.Add(new Vector2(0.18f, 0.18f)); prof.Add(new Vector2(0.001f, 0.16f));
        return Lathe(prof.ToArray(), 20, "Hub_Basket");
    }

    static Mesh Lathe(Vector2[] prof, int segs, string name)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float acc = 0;
        for (int p = 0; p < prof.Length - 1; p++)
        {
            Vector2 a = prof[p], b = prof[p + 1], d = (b - a).normalized, pn = new Vector2(d.y, -d.x);
            float len = (b - a).magnitude; int s = v.Count;
            for (int i = 0; i <= segs; i++)
            {
                float ang = 2 * Mathf.PI * i / segs, cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                var nn = new Vector3(pn.x * cs, pn.y, pn.x * sn).normalized;
                v.Add(new Vector3(a.x * cs, a.y, a.x * sn)); n.Add(nn); uv.Add(new Vector2(i / (float)segs * 2f, acc * 3f));
                v.Add(new Vector3(b.x * cs, b.y, b.x * sn)); n.Add(nn); uv.Add(new Vector2(i / (float)segs * 2f, (acc + len) * 3f));
            }
            for (int i = 0; i < segs; i++) { int k = s + i * 2; t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
            acc += len;
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }

    // Fix an already-built garden: Wing B clay pots instead of the shared terracotta ones, and soil in the baskets.
    [MenuItem("Tools/Wing B/Hub/Update Pots and Basket Soil (select HubGarden_Root)")]
    static void UpdateExisting()
    {
        var sel = Selection.activeTransform;
        if (sel == null || !sel.name.StartsWith("HubGarden_Root")) { EditorUtility.DisplayDialog("Hub", "Click HubGarden_Root in the Hierarchy first.", "OK"); return; }
        var clay = AssetDatabase.LoadAssetAtPath<Material>(Root + "Textures/Clay/New Material.mat") ?? Mat("M_HubPot", new Color(0.72f, 0.42f, 0.3f), 0.3f);
        var soil = AssetDatabase.LoadAssetAtPath<Material>(Root + "Textures/Dirt/New Material.mat") ?? Mat("M_HubSoil", new Color(0.25f, 0.17f, 0.11f), 0.1f);
        Mesh potMesh = null, potSoil = null, basketSoil = null;
        Undo.SetCurrentGroupName("Update hub pots"); int g = Undo.GetCurrentGroup();
        int pots = 0, bask = 0;
        var all = sel.GetComponentsInChildren<Transform>(true);
        foreach (var t in all)
        {
            if (t == null) continue;
            if (t.name == "Pot" && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && GetBounds(t.gameObject, out var b))
            {
                if (potMesh == null) { potMesh = Save(BuildPot(), "Hub_Pot"); potSoil = Save(Ring(0.001f, 0.16f, 0.42f, 20, 1f, "Hub_PotSoil"), "Hub_PotSoil"); }
                var np = new GameObject("Pot", typeof(MeshFilter), typeof(MeshRenderer));
                Undo.RegisterCreatedObjectUndo(np, "Update hub pots");
                np.transform.SetParent(t.parent, false);
                np.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                np.transform.rotation = Quaternion.identity;
                float k = b.size.y / 0.45f;
                np.transform.localScale = Vector3.one;
                np.transform.localScale = new Vector3(k / np.transform.lossyScale.x, k / np.transform.lossyScale.y, k / np.transform.lossyScale.z);
                np.GetComponent<MeshFilter>().sharedMesh = potMesh; np.GetComponent<MeshRenderer>().sharedMaterial = clay;
                Part("Soil", np.transform, potSoil, soil);
                np.transform.SetSiblingIndex(t.GetSiblingIndex());
                Undo.DestroyObjectImmediate(t.gameObject);
                pots++;
            }
            else if (t.name.StartsWith("HangingBasket_") && t.Find("Basket_Soil") == null)
            {
                if (basketSoil == null) basketSoil = Save(Lathe(new[] { new Vector2(0.185f, 0.172f), new Vector2(0.001f, 0.172f) }, 20, "Hub_BasketSoil"), "Hub_BasketSoil");
                var bs = Part("Basket_Soil", t, basketSoil, soil);
                var basket = t.Find("Basket");
                if (basket != null) { bs.transform.localPosition = basket.localPosition; bs.transform.localRotation = basket.localRotation; bs.transform.localScale = basket.localScale; }
                Undo.RegisterCreatedObjectUndo(bs, "Update hub pots");
                bask++;
            }
        }
        Undo.CollapseUndoOperations(g);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sel.gameObject.scene);
        EditorUtility.DisplayDialog("Hub", "Swapped " + pots + " pots to the Wing B clay pot, added soil to " + bask + " hanging baskets. Ctrl+Z undoes it.", "OK");
    }

    // Click the plants that look cartoony (Ctrl+click several), then run this: each one is swapped for a random
    // model from Models/HubPlants (or a tulip if that folder is empty), same spot and same height.
    [MenuItem("Tools/Wing B/Hub/Replace Selected Plants (realistic)")]
    static void ReplaceSelected()
    {
        rng = new System.Random();
        var pool = new List<GameObject>();
        string dir = Root + "Models/HubPlants";
        if (AssetDatabase.IsValidFolder(dir))
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { dir }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.GetComponentInChildren<Renderer>() != null) pool.Add(go);
            }
        var tulip = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/Gardening/tulip_1_1.fbx");
        if (pool.Count == 0 && tulip != null) pool.Add(tulip);
        if (pool.Count == 0) { EditorUtility.DisplayDialog("Hub", "No models in " + dir + " and no tulip found.", "OK"); return; }

        // use the outermost prefab of each clicked thing (clicking a leaf selects the whole plant)
        var targets = new HashSet<GameObject>();
        foreach (var go in Selection.gameObjects)
        {
            var top = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            targets.Add(top != null ? top : go);
        }
        if (targets.Count == 0) { EditorUtility.DisplayDialog("Hub", "Click the plants you want to swap first.", "OK"); return; }
        Undo.SetCurrentGroupName("Replace plants"); int g = Undo.GetCurrentGroup();
        int n = 0;
        foreach (var old in targets)
        {
            if (!GetBounds(old, out var b)) continue;
            var src = pool[rng.Next(pool.Count)];
            bool isTulip = src == tulip;
            var nw = PlaceModel(src, old.transform.parent, new Vector3(b.center.x, b.min.y, b.center.z),
                isTulip ? Mathf.Min(b.size.y, 0.5f) : b.size.y, Mathf.Max(b.size.x, b.size.z) * 1.1f, isTulip ? "Tulip" : "Plant");
            Undo.RegisterCreatedObjectUndo(nw, "Replace plants");
            nw.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
            Undo.DestroyObjectImmediate(old);
            n++;
        }
        Undo.CollapseUndoOperations(g);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Hub", "Replaced " + n + " plants" + (pool.Count == 1 && pool[0] == tulip ? " with tulips (add realistic models to Models/HubPlants for more variety)." : "."), "OK");
    }
}
