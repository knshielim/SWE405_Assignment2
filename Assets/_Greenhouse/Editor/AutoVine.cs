using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tools > Greenhouse > Auto Vine (v3)
// Select frame pieces and click Generate. Each piece gets ONE low-poly vine mesh (saved as an asset),
// placed on the face that points OUT of the building. Behaviour depends on the piece:
//   Horizontal beam on a wall  -> stem along the beam + hanging strands, leaves hang down
//   Vertical / diagonal wall piece -> wandering vine that can go any direction, no hanging
//   Roof piece (outer face points up) -> stem along it, branches spread sideways, leaves lie flat, no hanging
// "Force type" overrides the automatic choice (e.g. select the 4 gable diagonals and force Hanging).
public class AutoVine : EditorWindow
{
    enum Kind { Auto, Hanging, Wander, RoofSideways }

    Material stemMat, leafLightMat, leafDarkMat, leafExtraMat;
    bool texturedLeaves = false;
    enum Axis { PlusX, MinusX, PlusY, MinusY, PlusZ, MinusZ }
    GameObject[] customLeaves = new GameObject[3];
    Axis leafAlong = Axis.PlusY;      // which local axis points from stalk to tip in YOUR leaf model
    Axis leafFace = Axis.PlusZ;       // which local axis the top of the leaf faces
    bool pivotIsStalk = true;
    Transform container;
    string saveFolder = "Assets/_Greenhouse/WingA_Photosynthesis/Models/Vines";
    Kind forceKind = Kind.Auto;

    float minHeight = 0.5f, maxHeight = 0.95f;
    float stemRadius = 0.014f;
    float surfaceGap = 0.02f;
    float leavesPerMetre = 12f;
    int leavesPerCluster = 1;
    float leafSize = 0.14f;
    float leafSpacing = 0.9f;
    int branchesPerMetre = 2;
    float branchLength = 0.7f;
    float hangPerMetre = 2f;
    float hangLength = 0.9f;
    float floorY = 0.05f;
    float glassReach = 0.6f;          // how much vines creep onto the glass
    float tendrilLength = 1.2f;
    bool hugSurfaces = true;          // snap vines onto glass/frame using colliders

    Transform buildingCentre;
    float coverage = 0.75f;
    float bareness = 0.35f;
    Transform focus;
    float focusRadius = 3f, focusFalloff = 8f;
    int seed = 1;

    // working state
    System.Random rng;
    List<Vector3> verts, leafCentres;
    List<Vector2> uvs;
    List<int> extraTris;
    Dictionary<Material, List<int>> customTris;
    List<int> stemTris, lightTris, darkTris;
    Vector3 origin;
    Vector3? insidePoint;
    float density = 1f, noiseOffset;
    PhysicsScene physics;
    int leafMode; // 0 random-in-plane, 1 hang down, 2 flat sideways

    [MenuItem("Tools/Greenhouse/Auto Vine")]
    static void Open() => GetWindow<AutoVine>("Auto Vine");
    void OnSelectionChange() => Repaint();

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Select frame pieces and click Generate. Set Building centre to an object in the MIDDLE of the wing " +
                                "(e.g. the floor) so vines stay outside. Ctrl+Z undoes; change Seed for new shapes.", MessageType.Info);
        stemMat = (Material)EditorGUILayout.ObjectField("Stem material", stemMat, typeof(Material), false);
        leafLightMat = (Material)EditorGUILayout.ObjectField("Leaf material (light)", leafLightMat, typeof(Material), false);
        leafDarkMat = (Material)EditorGUILayout.ObjectField("Leaf material (dark)", leafDarkMat, typeof(Material), false);
        leafExtraMat = (Material)EditorGUILayout.ObjectField("Leaf material (extra)", leafExtraMat, typeof(Material), false);
        texturedLeaves = EditorGUILayout.Toggle("Textured leaves (use leaf PNG)", texturedLeaves);

        EditorGUILayout.LabelField("Your own leaf models (optional – overrides the leaves above)", EditorStyles.boldLabel);
        for (int i = 0; i < customLeaves.Length; i++)
            customLeaves[i] = (GameObject)EditorGUILayout.ObjectField($"Leaf model {i + 1}", customLeaves[i], typeof(GameObject), false);
        leafAlong = (Axis)EditorGUILayout.EnumPopup("  Stalk → tip axis", leafAlong);
        leafFace = (Axis)EditorGUILayout.EnumPopup("  Leaf top faces axis", leafFace);
        pivotIsStalk = EditorGUILayout.Toggle("  Pivot is at the stalk", pivotIsStalk);
        container = (Transform)EditorGUILayout.ObjectField("Put vines under", container, typeof(Transform), true);
        saveFolder = EditorGUILayout.TextField("Save meshes in", saveFolder);
        buildingCentre = (Transform)EditorGUILayout.ObjectField("Building centre", buildingCentre, typeof(Transform), true);
        forceKind = (Kind)EditorGUILayout.EnumPopup("Force type", forceKind);

        EditorGUILayout.LabelField("Stem", EditorStyles.boldLabel);
        EditorGUILayout.MinMaxSlider("Length (fraction)", ref minHeight, ref maxHeight, 0.1f, 1f);
        stemRadius = EditorGUILayout.Slider("Stem radius (m)", stemRadius, 0.004f, 0.04f);
        surfaceGap = EditorGUILayout.Slider("Gap from surface (m)", surfaceGap, 0f, 0.1f);

        EditorGUILayout.LabelField("Leaves", EditorStyles.boldLabel);
        leavesPerMetre = EditorGUILayout.Slider("Leaf clusters per metre", leavesPerMetre, 2f, 40f);
        leavesPerCluster = EditorGUILayout.IntSlider("Leaves per cluster", leavesPerCluster, 1, 4);
        leafSize = EditorGUILayout.Slider("Leaf size (m)", leafSize, 0.05f, 0.35f);
        leafSpacing = EditorGUILayout.Slider("Leaf spacing", leafSpacing, 0.2f, 2f);

        EditorGUILayout.LabelField("Spread", EditorStyles.boldLabel);
        branchesPerMetre = EditorGUILayout.IntSlider("Branches per metre", branchesPerMetre, 0, 6);
        branchLength = EditorGUILayout.Slider("Branch length (m)", branchLength, 0.2f, 2f);
        hangPerMetre = EditorGUILayout.Slider("Hanging strands / m", hangPerMetre, 0f, 8f);
        hangLength = EditorGUILayout.Slider("Hanging length (m)", hangLength, 0.2f, 2.5f);
        floorY = EditorGUILayout.FloatField("Floor height (Y)", floorY);

        EditorGUILayout.LabelField("Glass", EditorStyles.boldLabel);
        glassReach = EditorGUILayout.Slider("Creep onto glass", glassReach, 0f, 2f);
        tendrilLength = EditorGUILayout.Slider("Tendril length (m)", tendrilLength, 0.3f, 3f);
        hugSurfaces = EditorGUILayout.Toggle("Hug glass & frame (needs colliders)", hugSurfaces);

        EditorGUILayout.LabelField("Variety", EditorStyles.boldLabel);
        coverage = EditorGUILayout.Slider("Coverage", coverage, 0.1f, 1f);
        bareness = EditorGUILayout.Slider("Bare gaps", bareness, 0f, 0.8f);
        focus = (Transform)EditorGUILayout.ObjectField("Lush around (e.g. Door)", focus, typeof(Transform), true);
        focusRadius = EditorGUILayout.FloatField("  Full within (m)", focusRadius);
        focusFalloff = EditorGUILayout.FloatField("  Thin out over (m)", focusFalloff);
        seed = EditorGUILayout.IntField("Seed", seed);

        int n = Selection.gameObjects.Length;
        using (new EditorGUI.DisabledScope(n == 0 || stemMat == null || leafLightMat == null))
            if (GUILayout.Button($"Generate vines on {n} selected object(s)", GUILayout.Height(32))) GenerateAll();
    }

    float R() => (float)rng.NextDouble();
    Vector3 RV() => new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f);

    static Vector3 CentreOf(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return t.position;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    void GenerateAll()
    {
        if (!AssetDatabase.IsValidFolder(saveFolder)) CreateFolder(saveFolder);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Auto Vine");
        rng = new System.Random(seed);
        Physics.SyncTransforms();
        Vector3 camPos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera.transform.position : Vector3.up * 10f;

        // inside point: middle of the building (horizontally from Building centre, vertically from the selection)
        Bounds all = new Bounds(); bool first = true;
        foreach (var g in Selection.gameObjects)
            foreach (var rr in g.GetComponentsInChildren<Renderer>())
            { if (first) { all = rr.bounds; first = false; } else all.Encapsulate(rr.bounds); }
        insidePoint = null;
        if (buildingCentre != null) { Vector3 c = CentreOf(buildingCentre); c.y += 1f; insidePoint = c; }
        else if (!first && Selection.gameObjects.Length > 1) insidePoint = all.center;

        int made = 0;
        foreach (var go in Selection.gameObjects)
        {
            var rend = go.GetComponentInChildren<Renderer>();
            if (rend == null) continue;
            float far = 0f;
            if (focus != null)
            {
                Vector3 a = rend.bounds.center, f = focus.position; a.y = f.y = 0f;
                far = Mathf.Clamp01((Vector3.Distance(a, f) - focusRadius) / Mathf.Max(0.01f, focusFalloff));
            }
            if (R() > coverage * Mathf.Lerp(1f, 0.4f, far)) continue;
            density = Mathf.Lerp(0.55f, 1.25f, R()) * Mathf.Lerp(1f, 0.35f, far);
            noiseOffset = R() * 100f;
            try { if (BuildVine(go, camPos)) made++; }
            catch (System.Exception e) { Debug.LogWarning($"Auto Vine: skipped {go.name} ({e.Message})", go); }
        }
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        Debug.Log($"Auto Vine: made {made} vine(s).");
    }

    bool BuildVine(GameObject target, Vector3 camPos)
    {
        var mf = target.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        Transform tr = mf.transform;
        Bounds lb = mf.sharedMesh.bounds;
        Vector3 ls = tr.lossyScale;
        Vector3 size = Vector3.Scale(lb.size, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
        Vector3 center = tr.TransformPoint(lb.center);
        Vector3[] dirs = { tr.right.normalized, tr.up.normalized, tr.forward.normalized };

        int ax = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
        Vector3 axis = dirs[ax];
        float length = size[ax];
        if (length < 0.2f) return false;

        // Outer face: of the 4 long faces, the one pointing most away from the building centre (or toward the camera).
        Vector3 away = insidePoint.HasValue ? (center - insidePoint.Value) : (camPos - center);
        if (away.sqrMagnitude < 1e-4f) away = camPos - center;
        int o1 = (ax + 1) % 3, o2 = (ax + 2) % 3;
        Vector3[] cands = { dirs[o1], -dirs[o1], dirs[o2], -dirs[o2] };
        float[] half = { size[o1] / 2, size[o1] / 2, size[o2] / 2, size[o2] / 2 };
        int best = 0; float bestDot = -1e9f;
        for (int i = 0; i < 4; i++) { float d = Vector3.Dot(cands[i], away.normalized); if (d > bestDot) { bestDot = d; best = i; } }
        if (forceKind == Kind.RoofSideways)
        {   // always use the most upward-facing face
            best = 0; float bestUp = -2f;
            for (int i = 0; i < 4; i++) if (cands[i].y > bestUp) { bestUp = cands[i].y; best = i; }
        }
        Vector3 normal = cands[best];
        float halfFace = half[best];

        // Decide behaviour
        float ay = Mathf.Abs(axis.y);
        Kind kind = forceKind;
        if (kind == Kind.Auto)
        {
            if (normal.y > 0.5f) kind = Kind.RoofSideways;          // outer face points up = roof
            else if (ay < 0.2f) kind = Kind.Hanging;                // horizontal beam on a wall
            else kind = Kind.Wander;                                // vertical or diagonal wall piece
        }

        if (ay > 0.2f && axis.y < 0) axis = -axis;                  // climb upward on vertical/diagonal pieces
        else if (ay <= 0.2f && Vector3.Dot(camPos - center, axis) > 0) axis = -axis;
        Vector3 side = Vector3.Cross(axis, normal).normalized;
        Vector3 start = center - axis * length * 0.5f + normal * (halfFace + surfaceGap + stemRadius);
        float vineLen = length * Mathf.Lerp(minHeight, maxHeight, R());

        physics = target.scene.GetPhysicsScene();
        leafCentres = new List<Vector3>();
        verts = new List<Vector3>(); uvs = new List<Vector2>(); stemTris = new List<int>(); lightTris = new List<int>(); darkTris = new List<int>(); extraTris = new List<int>(); customTris = new Dictionary<Material, List<int>>();
        origin = start;

        // ---- main stem
        List<Vector3> main;
        if (kind == Kind.Wander) main = Grow(start, axis, normal, vineLen, 0f, 0.55f, axis);
        else
        {
            main = new List<Vector3>();
            int segs = Mathf.Max(6, Mathf.CeilToInt(vineLen / 0.07f));
            float phase = R() * 6.28f, amp = 0.04f;
            for (int i = 0; i <= segs; i++)
            {
                float d = i / (float)segs * vineLen;
                float w = Mathf.Sin(phase + d * 5.5f) * amp;
                Vector3 off = kind == Kind.Hanging ? Vector3.down * Mathf.Abs(w) : side * w;
                main.Add(start + axis * d + off);
            }
        }
        leafMode = kind == Kind.Hanging ? 1 : kind == Kind.RoofSideways ? 2 : 0;
        if (main.Count < 4) return false;
        Strand(main, normal, stemRadius, 1f);

        // ---- branches
        int nb = Mathf.RoundToInt(vineLen * branchesPerMetre * density * (0.4f + R()));
        for (int k = 0; k < nb; k++)
        {
            int i0 = Mathf.Clamp((int)(main.Count * (0.1f + 0.85f * R())), 1, main.Count - 2);
            float sign = R() < 0.5f ? -1f : 1f;
            Vector3 dir; float turn;
            if (kind == Kind.RoofSideways) { dir = side * sign + axis * (R() - 0.5f) * 0.5f; turn = 0.4f; }                       // sideways across the roof
            else if (kind == Kind.Hanging) { dir = axis * sign + side * 0.3f; turn = 0.25f; }        // along the beam
            else { dir = Quaternion.AngleAxis(R() * 360f, normal) * axis; turn = 0.6f; }             // anywhere
            Strand(Grow(main[i0], dir.normalized, normal, branchLength * (0.5f + R() * 0.7f), 0f, turn, Vector3.zero), normal, stemRadius * 0.6f, 0.9f);
        }

        // ---- tendrils creeping across the glass (walls and roof)
        if (glassReach > 0f)
        {
            int nt = Mathf.RoundToInt(vineLen * glassReach * density * (0.5f + R()));
            float keepDensity = density;
            density *= 0.6f;                                   // sparser leaves out on the glass
            for (int k = 0; k < nt; k++)
            {
                int i0 = Mathf.Clamp((int)(main.Count * (0.1f + 0.85f * R())), 1, main.Count - 2);
                float sign = R() < 0.5f ? -1f : 1f;
                Vector3 dir;
                float grav = 0.05f, turn = 0.35f, lenMul = 1f;
                if (kind == Kind.Hanging) { dir = side * sign + Vector3.down * 0.6f; grav = 0.4f; }
                else if (kind == Kind.RoofSideways) { dir = side * sign + axis * (R() - 0.5f) * 0.9f; grav = 0f; turn = 0.45f; lenMul = 1.3f; }  // wander out over the roof glass
                else dir = side * sign + axis * (R() - 0.3f) * 0.8f;
                Strand(Grow(main[i0], dir.normalized, normal, tendrilLength * lenMul * (0.4f + R() * 0.8f), grav, turn, Vector3.zero),
                       normal, stemRadius * 0.45f, 0.8f);
            }
            density = keepDensity;
        }

        // ---- hanging strands (horizontal wall beams, or forced Hanging pieces)
        if (kind == Kind.Hanging && hangPerMetre > 0f)
        {
            int nh = Mathf.RoundToInt(vineLen * hangPerMetre * density * (0.4f + R()));
            leafMode = 1;
            for (int k = 0; k < nh; k++)
            {
                int i0 = Mathf.Clamp((int)(main.Count * (0.05f + 0.9f * Mathf.Pow(R(), R() < 0.5f ? 0.6f : 1.6f))), 1, main.Count - 2);
                Vector3 dir = Vector3.ProjectOnPlane(Vector3.down + RV() * 0.3f, normal).normalized;
                Strand(Grow(main[i0], dir, normal, hangLength * (0.15f + R() * R() * 1.3f), 1f, 0.1f, Vector3.zero), normal, stemRadius * 0.5f, 0.85f);
            }
        }

        if (verts.Count == 0) return false;
        var mesh = new Mesh { name = "Vine_" + target.name };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        var subs = new List<List<int>> { stemTris, lightTris };
        var mats = new List<Material> { stemMat, leafLightMat };
        if (leafDarkMat != null && darkTris.Count > 0) { subs.Add(darkTris); mats.Add(leafDarkMat); }
        if (leafExtraMat != null && extraTris.Count > 0) { subs.Add(extraTris); mats.Add(leafExtraMat); }
        foreach (var kv in customTris) if (kv.Value.Count > 0) { subs.Add(kv.Value); mats.Add(kv.Key); }
        mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path = AssetDatabase.GenerateUniqueAssetPath($"{saveFolder}/Vine_{Sanitize(target.name)}.asset");
        AssetDatabase.CreateAsset(mesh, path);
        var vine = new GameObject("Vine_" + target.name);
        Undo.RegisterCreatedObjectUndo(vine, "Auto Vine");
        vine.transform.position = origin;
        if (container != null) vine.transform.SetParent(container, true);
        vine.AddComponent<MeshFilter>().sharedMesh = mesh;
        vine.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
        return true;
    }

    // Wandering path in the plane of the outer face. pull = bias back toward a preferred direction.
    List<Vector3> Grow(Vector3 p, Vector3 dir, Vector3 normal, float len, float gravity, float turn, Vector3 pull)
    {
        var list = new List<Vector3> { p };
        float step = 0.06f;
        int n = Mathf.Max(3, Mathf.CeilToInt(len / step));
        for (int i = 0; i < n; i++)
        {
            dir = (dir + Vector3.down * gravity * 0.3f + RV() * turn + pull * 0.15f).normalized;
            dir = Vector3.ProjectOnPlane(dir, normal).normalized;
            if (dir.sqrMagnitude < 1e-4f) break;
            p += dir * step;
            if (hugSurfaces)
            {   // stick to whatever surface is behind (glass or frame)
                if (physics.Raycast(p + normal * 0.25f, -normal, out RaycastHit hit, 0.6f))
                    p = hit.point + hit.normal * (surfaceGap + stemRadius);
            }
            if (p.y < floorY + 0.1f && p.y < list[0].y - 0.01f) break;
            list.Add(p);
        }
        return list;
    }

    void Strand(List<Vector3> pts, Vector3 normal, float radius, float leafScale)
    {
        if (pts.Count < 2) return;
        const int sides = 5;
        var rings = new List<Vector3[]>();
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 tan = (i < pts.Count - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]).normalized;
            Vector3 bn = Vector3.Cross(tan, normal); if (bn.sqrMagnitude < 1e-4f) bn = Vector3.Cross(tan, Vector3.up);
            bn.Normalize();
            Vector3 nn = Vector3.Cross(bn, tan).normalized;
            float r = radius * Mathf.Lerp(1f, 0.3f, i / (float)(pts.Count - 1));
            var ring = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = k * Mathf.PI * 2f / sides;
                ring[k] = pts[i] + (nn * Mathf.Cos(a) + bn * Mathf.Sin(a)) * r - origin;
            }
            rings.Add(ring);
        }
        for (int i = 0; i < rings.Count - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int k2 = (k + 1) % sides;
                Tri(stemTris, rings[i][k], rings[i + 1][k], rings[i][k2]);
                Tri(stemTris, rings[i][k2], rings[i + 1][k], rings[i + 1][k2]);
            }

        float len = 0f;
        for (int i = 1; i < pts.Count; i++) len += Vector3.Distance(pts[i - 1], pts[i]);
        int clusters = Mathf.Max(1, Mathf.RoundToInt(len * leavesPerMetre * density));
        for (int c = 0; c < clusters; c++)
        {
            float t = (c + 0.2f + R() * 0.6f) / clusters;
            if (Mathf.PerlinNoise(noiseOffset + t * len * 1.2f, noiseOffset * 0.37f) < bareness) continue;
            float fi = t * (pts.Count - 1);
            int i0 = Mathf.Clamp(Mathf.FloorToInt(fi), 0, pts.Count - 2);
            Vector3 p = Vector3.Lerp(pts[i0], pts[i0 + 1], fi - i0);
            Vector3 tan = (pts[i0 + 1] - pts[i0]).normalized;
            Vector3 sd = Vector3.Cross(tan, normal).normalized;
            for (int l = 0; l < leavesPerCluster; l++)
            {
                float sign = ((c + l) % 2 == 0) ? 1f : -1f;
                Vector3 dir;
                if (leafMode == 1)        // hang down
                    dir = (Vector3.down + sd * sign * 0.25f + normal * (0.15f + R() * 0.2f) + RV() * 0.15f).normalized;
                else if (leafMode == 2)   // lie flat on the roof, pointing sideways
                    dir = (sd * sign + tan * (R() - 0.5f) * 0.6f + normal * 0.08f).normalized;
                else                      // any direction around the stem, in the wall plane
                    dir = (Quaternion.AngleAxis(R() * 360f, normal) * tan + normal * (0.15f + R() * 0.2f)).normalized;
                Vector3 face = Vector3.ProjectOnPlane(normal + RV() * 0.25f, dir).normalized;
                if (face.sqrMagnitude < 0.01f) face = normal;
                float L = leafSize * leafScale * Mathf.Lerp(1.15f, 0.55f, t) * (0.6f + R() * 0.8f);
                Vector3 lc = p + dir * L * 0.5f;
                float minD = leafSize * leafSpacing;
                bool tooClose = false;
                foreach (var q in leafCentres) if ((q - lc).sqrMagnitude < minD * minD) { tooClose = true; break; }
                if (tooClose) continue;
                leafCentres.Add(lc);
                Leaf(p + sd * sign * radius + dir * L * 0.15f, dir, face, L);
            }
        }
    }

    List<int> PickLeafTris()
    {
        float r = R();
        if (leafExtraMat != null && r < 0.2f) return extraTris;
        if (leafDarkMat != null && r < 0.55f) return darkTris;
        return lightTris;
    }

    static Vector3 AxisVec(Axis a)
    {
        switch (a)
        {
            case Axis.PlusX: return Vector3.right; case Axis.MinusX: return Vector3.left;
            case Axis.PlusY: return Vector3.up; case Axis.MinusY: return Vector3.down;
            case Axis.PlusZ: return Vector3.forward; default: return Vector3.back;
        }
    }

    // Copies one of the user's leaf models into the vine mesh.
    bool CustomLeaf(Vector3 b0w, Vector3 dir, Vector3 face, float L)
    {
        var pool = new List<GameObject>();
        foreach (var g in customLeaves) if (g != null) pool.Add(g);
        if (pool.Count == 0) return false;
        var go = pool[rng.Next(pool.Count)];
        var mf = go.GetComponentInChildren<MeshFilter>();
        var mr = go.GetComponentInChildren<MeshRenderer>();
        if (mf == null || mf.sharedMesh == null || mr == null) return false;
        Mesh m = mf.sharedMesh;

        Vector3 along = AxisVec(leafAlong), up = AxisVec(leafFace);
        if (Mathf.Abs(Vector3.Dot(along, up)) > 0.9f) up = Vector3.Cross(along, Vector3.right).sqrMagnitude > 0.1f ? Vector3.Cross(along, Vector3.right) : Vector3.forward;
        // rotation that maps the model's (along, up) onto the vine's (dir, face)
        Quaternion rot = Quaternion.LookRotation(dir, face) * Quaternion.Inverse(Quaternion.LookRotation(along, up));
        float mLen = Mathf.Abs(Vector3.Dot(m.bounds.size, new Vector3(Mathf.Abs(along.x), Mathf.Abs(along.y), Mathf.Abs(along.z))));
        float s = mLen > 1e-5f ? L / mLen : 1f;
        Vector3 pivot = pivotIsStalk ? Vector3.zero : m.bounds.center - along * (mLen * 0.5f);

        var mv = m.vertices; var muv = m.uv;
        bool hasUV = muv != null && muv.Length == mv.Length;
        Vector3 b0 = b0w - origin;
        var mats = mr.sharedMaterials;
        for (int sm = 0; sm < m.subMeshCount; sm++)
        {
            Material mat = mats.Length > 0 ? mats[Mathf.Min(sm, mats.Length - 1)] : leafLightMat;
            if (!customTris.TryGetValue(mat, out var list)) { list = new List<int>(); customTris[mat] = list; }
            int[] tr = m.GetTriangles(sm);
            for (int i = 0; i < tr.Length; i += 3)
            {
                Vector3 a = b0 + rot * ((mv[tr[i]] - pivot) * s);
                Vector3 b = b0 + rot * ((mv[tr[i + 1]] - pivot) * s);
                Vector3 c = b0 + rot * ((mv[tr[i + 2]] - pivot) * s);
                if (hasUV) Tri(list, a, b, c, muv[tr[i]], muv[tr[i + 1]], muv[tr[i + 2]]);
                else Tri(list, a, b, c);
            }
        }
        return true;
    }

    void Leaf(Vector3 b0w, Vector3 dir, Vector3 face, float L)
    {
        if (CustomLeaf(b0w, dir, face, L)) return;
        Vector3 b0 = b0w - origin;
        Vector3 across = Vector3.Cross(dir, face).normalized;
        var tris = PickLeafTris();
        float curl = 0.12f + R() * 0.12f;           // edges cup upward
        float droop = (R() - 0.3f) * 0.25f;         // tip bends a little

        if (texturedLeaves)
        {   // folded quad, UV-mapped to a leaf texture whose stalk is at the bottom centre
            float S = L * 1.6f;
            Vector3 Q(float u, float v)
            {
                float s = (u - 0.5f) * 2f;
                return b0 + dir * (S * v) + across * (S * (u - 0.5f))
                       + face * (S * (curl * 0.6f * s * s - 0.06f * (1f - Mathf.Abs(s)) + droop * 0.3f * v * v));
            }
            int nu = 4, nv = 4;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float u0 = i / (float)nu, u1 = (i + 1) / (float)nu, v0 = j / (float)nv, v1 = (j + 1) / (float)nv;
                    Vector3 p00 = Q(u0, v0), p10 = Q(u1, v0), p01 = Q(u0, v1), p11 = Q(u1, v1);
                    Vector2 t00 = new Vector2(u0, v0), t10 = new Vector2(u1, v0), t01 = new Vector2(u0, v1), t11 = new Vector2(u1, v1);
                    Tri(tris, p00, p01, p11, t00, t01, t11); Tri(tris, p00, p11, p10, t00, t11, t10);
                    Tri(tris, p00, p11, p01, t00, t11, t01); Tri(tris, p00, p10, p11, t00, t10, t11);  // back
                }
            return;
        }

        // Low-poly 5-lobed leaf with a heart-shaped base, cupped edges and a raised midrib.
        float W = L * 1.0f;
        Vector3 C = b0 + dir * L * 0.32f;                     // where the veins meet
        int N = 20;
        var ring = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            float th = -Mathf.PI / 2f + 2f * Mathf.PI * i / N;      // start pointing back toward the stalk
            float lobe = Mathf.Max(0f, Mathf.Cos(2.5f * (th - Mathf.PI / 2f)));
            float up = 0.75f + 0.25f * Mathf.Sin(th);
            float r = (0.72f + 0.28f * Mathf.Pow(lobe, 1.2f)) * up;
            float dd = Mathf.Abs(Mathf.Repeat(th + Mathf.PI / 2f + Mathf.PI, 2f * Mathf.PI) - Mathf.PI);
            if (dd < 0.35f) r *= 0.3f + 0.7f * Mathf.Pow(dd / 0.35f, 1.3f);
            float x = Mathf.Cos(th) * r, y = Mathf.Sin(th) * r;     // y = along the leaf
            ring[i] = C + dir * (y * L * 0.68f) + across * (x * W * 0.55f)
                      + face * (L * (curl * x * x + droop * Mathf.Max(0f, y) * y));
        }
        Vector3 mid = C + dir * L * 0.2f + face * L * 0.05f;      // raised centre
        Vector3 tipRib = C + dir * L * 0.5f + face * L * 0.03f;
        for (int i = 0; i < N; i++)
        {
            Vector3 a = ring[i], b = ring[(i + 1) % N];
            float ang = -90f + 360f * (i + 0.5f) / N;
            Vector3 hub = (ang > 30f && ang < 150f) ? tipRib : mid;   // two-point fan = folded look
            Vector2 ua = UVof(a, b0, dir, across, L), ub = UVof(b, b0, dir, across, L), uh = UVof(hub, b0, dir, across, L);
            Tri(tris, hub, a, b, uh, ua, ub);
            Tri(tris, hub, b, a, uh, ub, ua);
        }
        // stalk
        Tri(stemTris, b0, C + across * L * 0.02f, C - across * L * 0.02f);
        Tri(stemTris, b0, C - across * L * 0.02f, C + across * L * 0.02f);
    }

    static Vector2 UVof(Vector3 p, Vector3 b0, Vector3 dir, Vector3 across, float L)
    {
        Vector3 d = p - b0;
        return new Vector2(0.5f + Vector3.Dot(d, across) / (L * 1.6f), Vector3.Dot(d, dir) / (L * 1.6f));
    }

    void Tri(List<int> tris, Vector3 a, Vector3 b, Vector3 c) => Tri(tris, a, b, c, Vector2.zero, Vector2.zero, Vector2.zero);

    void Tri(List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
    {
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

    static string Sanitize(string s)
    {
        foreach (char ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
        return s.Replace(' ', '_').Replace('(', '_').Replace(')', '_');
    }

    static void CreateFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
