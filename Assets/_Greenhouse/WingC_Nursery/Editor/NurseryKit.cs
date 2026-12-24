using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>Colours of the Level 3 palette texture. One material and one small texture are shared by every new object.</summary>
public enum Col
{
    Ivory, Frame, Wood, WoodDark, Pale, Terra, TerraDark, Brass, Leaf, LeafDark, Stem, Soil, Sub, Gravel, GravelLight, GravelDark,
    Sand, Clay, Water, Blue, Petal, PetalDeep, Disc, Pink, Root, Dark, Teal, Sage, SeedDark, SeedLight, Red, Green,
    Ochre, Lavender, Coral, White, Metal, Pea, Tomato, Glaze
}

/// <summary>
/// Builds low poly meshes from code. Every shape ends up in ONE mesh with flat shading and one shared material,
/// so a whole prop costs one draw call. Front of every prop is -Z, right is +X, up is +Y.
/// </summary>
public class LowPoly
{
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
    Matrix4x4 m = Matrix4x4.identity;
    System.Random rng;

    public LowPoly(int seed = 7) { rng = new System.Random(seed); }
    public float Rnd() => (float)rng.NextDouble();
    public float Rnd(float a, float b) => a + (b - a) * Rnd();

    public LowPoly Push(Vector3 p, Vector3 euler = default, float scale = 1f) => Push(p, Quaternion.Euler(euler), Vector3.one * scale);
    public LowPoly Push(Vector3 p, Quaternion r, Vector3 s) { stack.Push(m); m *= Matrix4x4.TRS(p, r, s); return this; }
    public LowPoly Pop() { m = stack.Pop(); return this; }

    // ---- triangles: "outward" says which side is the front, so no face is ever inside out
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Col col)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
        verts.Add(m.MultiplyPoint3x4(a)); verts.Add(m.MultiplyPoint3x4(b)); verts.Add(m.MultiplyPoint3x4(c));
        var uv = NurseryKit.Uv(col); uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 o, Col col) { Tri(a, b, c, o, col); Tri(a, c, d, o, col); }

    // ---- solid shapes, all with their base at y = 0
    /// <summary>Block with chamfered edges.</summary>
    public LowPoly Slab(float w, float h, float d, Col col, float b = 0.02f, Vector3 at = default)
    {
        b = Mathf.Min(b, h * 0.45f, Mathf.Min(w, d) * 0.3f);
        Vector3[] Ring(float x, float z, float y) => new[] { V(-x, y, -z), V(x, y, -z), V(x, y, z), V(-x, y, z) };
        float X = w / 2, Z = d / 2;
        var r = new[] { Ring(X - b, Z - b, 0), Ring(X, Z, b), Ring(X, Z, h - b), Ring(X - b, Z - b, h) };
        Vector3 mid = V(0, h / 2, 0);
        Push(at);
        for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; Quad(r[i][k], r[i][n], r[i + 1][n], r[i + 1][k], (r[i][k] + r[i + 1][n]) / 2 - mid, col); }
        Quad(r[0][0], r[0][1], r[0][2], r[0][3], Vector3.down, col); Quad(r[3][0], r[3][1], r[3][2], r[3][3], Vector3.up, col);
        return Pop();
    }

    /// <summary>Block that gets narrower (or wider) towards the top and can lean.</summary>
    public LowPoly Taper(float w, float h, float d, float top, Col col, Vector3 at = default, float leanX = 0, float leanZ = 0)
    {
        float x = w / 2, z = d / 2; Vector3 l = V(leanX, h, leanZ), mid = V(leanX / 2, h / 2, leanZ / 2);
        var a = new[] { V(-x, 0, -z), V(x, 0, -z), V(x, 0, z), V(-x, 0, z) };
        var b = a.Select(p => p * top + l).ToArray();
        Push(at);
        for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; Quad(a[k], a[n], b[n], b[k], (a[k] + b[n]) / 2 - mid, col); }
        Quad(a[0], a[1], a[2], a[3], Vector3.down, col); Quad(b[0], b[1], b[2], b[3], Vector3.up, col);
        return Pop();
    }

    /// <summary>Turned shape (pots, bowls, bins): profile points are radius, height, from the bottom outside to the inside.</summary>
    public LowPoly Lathe(float[] profile, Col col, int seg = 8, float jitter = 0, Vector3 at = default, Vector3 euler = default, float scale = 1, float flat = 1)
    {
        Push(at, Quaternion.Euler(euler), new Vector3(scale, scale, scale * flat));
        int n = profile.Length / 2; var ring = new Vector3[n, seg];
        for (int i = 0; i < n; i++) for (int k = 0; k < seg; k++)
        {
            float a = k * Mathf.PI * 2 / seg, r = profile[i * 2];
            ring[i, k] = V(Mathf.Cos(a) * r, profile[i * 2 + 1], Mathf.Sin(a) * r) + (jitter > 0 && r > 0 ? V(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * jitter : Vector3.zero);
        }
        for (int i = 0; i < n - 1; i++) for (int k = 0; k < seg; k++)
        {
            int j = (k + 1) % seg; float a = (k + 0.5f) * Mathf.PI * 2 / seg;
            float dr = profile[i * 2 + 2] - profile[i * 2], dy = profile[i * 2 + 3] - profile[i * 2 + 1];
            Vector3 o = V(Mathf.Cos(a) * dy, -dr, Mathf.Sin(a) * dy);
            if (profile[i * 2] > 0) Tri(ring[i, k], ring[i, j], ring[i + 1, j], o, col);
            if (profile[i * 2 + 2] > 0) Tri(ring[i, k], ring[i + 1, j], ring[i + 1, k], o, col);
            else if (profile[i * 2] > 0) { }
        }
        return Pop();
    }

    /// <summary>Round bar that follows a smooth curve through the points.</summary>
    public LowPoly Tube(Vector3[] pts, float r0, float r1, Col col, int sides = 5, int steps = 10)
    {
        var p = new Vector3[steps + 1]; for (int i = 0; i <= steps; i++) p[i] = Curve(pts, i / (float)steps);
        Vector3 n = Vector3.zero; Vector3[] prev = null;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 t = (p[Mathf.Min(i + 1, steps)] - p[Mathf.Max(i - 1, 0)]).normalized;
            n = Vector3.ProjectOnPlane(i == 0 ? (Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up) : n, t).normalized;
            Vector3 bi = Vector3.Cross(t, n); float r = Mathf.Lerp(r0, r1, i / (float)steps);
            var ring = new Vector3[sides]; for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2 / sides; ring[k] = p[i] + (n * Mathf.Cos(a) + bi * Mathf.Sin(a)) * r; }
            if (prev != null) for (int k = 0; k < sides; k++) { int j = (k + 1) % sides; Quad(prev[k], prev[j], ring[j], ring[k], (prev[k] + ring[j] - p[i] - p[i - 1]) / 2, col); }
            for (int k = 1; k < sides - 1 && (i == 0 || i == steps); k++) Tri(ring[0], ring[k], ring[k + 1], i == 0 ? -t : t, col);
            prev = ring;
        }
        return this;
    }
    public LowPoly Bar(Vector3 a, Vector3 b, float r0, float r1, Col col, int sides = 5) => Tube(new[] { a, b }, r0, r1, col, sides, 1);

    /// <summary>Faceted stone, fruit or clod.</summary>
    public LowPoly Rock(float r, Col col, float jitter = 0.12f, Vector3 at = default, float squash = 1)
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        var p = new[] { V(-1, t, 0), V(1, t, 0), V(-1, -t, 0), V(1, -t, 0), V(0, -1, t), V(0, 1, t), V(0, -1, -t), V(0, 1, -t), V(t, 0, -1), V(t, 0, 1), V(-t, 0, -1), V(-t, 0, 1) }
            .Select(v => v.normalized * r * (1 + Rnd(-1, 1) * jitter * 1.6f)).Select(v => V(v.x, v.y * squash, v.z)).ToArray();
        int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        Push(at); for (int i = 0; i < f.Length; i += 3) Tri(p[f[i]], p[f[i + 1]], p[f[i + 2]], p[f[i]] + p[f[i + 1]] + p[f[i + 2]], col); return Pop();
    }

    /// <summary>One folded leaf pointing along +X, visible from both sides.</summary>
    public LowPoly Leaf(float L, float W, Col col, float fold = 0.25f, float droop = 0.2f)
    {
        Vector3 z = Vector3.zero, mid = V(L * 0.42f, 0.06f * L, 0), q = V(L * 0.75f, -droop * L * 0.3f, 0), tip = V(L, -droop * L, 0);
        foreach (int s in new[] { 1, -1 })
        {
            Vector3 a = V(L * 0.3f, fold * W, s * W / 2), b = V(L * 0.68f, fold * W * 0.6f - droop * L * 0.25f, s * W * 0.4f);
            foreach (var o in new[] { Vector3.up, Vector3.down }) { Tri(z, a, mid, o, col); Tri(a, b, mid, o, col); Tri(b, q, mid, o, col); Tri(b, tip, q, o, col); }
        }
        return this;
    }
    public LowPoly LeafAt(Vector3 p, float yaw, float tilt, float L, float W, Col col, float fold = 0.25f, float droop = 0.2f)
    { Push(p, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, tilt), Vector3.one); Leaf(L, W, col, fold, droop); return Pop(); }

    /// <summary>Open box with a floor.</summary>
    public LowPoly Tray(float w, float h, float d, float t, Col col, Vector3 at = default)
    {
        Push(at); Slab(w, t, d, col, 0.004f);
        foreach (int s in new[] { -1, 1 }) { Slab(w, h, t, col, 0.006f, V(0, 0, s * (d - t) / 2)); Slab(t, h, d - t * 2, col, 0.006f, V(s * (w - t) / 2, 0, 0)); }
        return Pop();
    }

    /// <summary>Block of soil with a wavy top edge.</summary>
    public LowPoly Layer(float w, float d, float y0, float y1, float wave, Col col)
    {
        const int n = 14; float z = d / 2; float Y(int i) => y1 + Mathf.Sin(i * 1.7f) * wave; float X(int i) => -w / 2 + w * i / n;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = V(X(i), y0, 0), b = V(X(i + 1), y0, 0), c = V(X(i + 1), Y(i + 1), 0), e = V(X(i), Y(i), 0), f = V(0, 0, -z), k = V(0, 0, z);
            Quad(a + f, b + f, c + f, e + f, Vector3.back, col); Quad(a + k, b + k, c + k, e + k, Vector3.forward, col); Quad(e + f, c + f, c + k, e + k, Vector3.up, col);
        }
        foreach (int i in new[] { 0, n }) Quad(V(X(i), y0, -z), V(X(i), y0, z), V(X(i), Y(i), z), V(X(i), Y(i), -z), i == 0 ? Vector3.left : Vector3.right, col);
        return this;
    }

    // ---- plants, shared by every pot, bed and the giant flower
    public static readonly string[] StageNames = { "", "Seed", "Sprout", "Seedling", "Young plant", "Flowering plant" };

    /// <summary>Striped sunflower seed standing on its point.</summary>
    public LowPoly SunSeed(float r, Vector3 at = default, Vector3 euler = default)
    {
        float[] p = { 0, -1, 0.38f, -0.62f, 0.55f, -0.1f, 0.42f, 0.45f, 0, 1 }; const int seg = 10;
        Push(at, euler, r);
        for (int i = 0; i < 4; i++) for (int k = 0; k < seg; k++)
        {
            float a = k * Mathf.PI * 2 / seg, b = (k + 1) * Mathf.PI * 2 / seg; Vector3 P(int j, float g) => V(Mathf.Cos(g) * p[j * 2], p[j * 2 + 1], Mathf.Sin(g) * p[j * 2] * 0.6f);
            Vector3 o = V(Mathf.Cos((a + b) / 2), 0, Mathf.Sin((a + b) / 2)); var c = k % 2 == 0 ? Col.SeedDark : Col.SeedLight;
            if (i > 0) Tri(P(i, a), P(i, b), P(i + 1, b), o, c); if (i < 3) Tri(P(i, a), P(i + 1, b), P(i + 1, a), o, c);
        }
        return Pop();
    }

    /// <summary>Sunflower at stage 1 (seed) to 5 (flowering). About 1 unit tall at stage 5.</summary>
    public LowPoly Sunflower(int stage, Col petal = Col.Petal, Col petalDeep = Col.PetalDeep)
    {
        if (stage <= 1) return SunSeed(0.09f, V(0, 0.05f, 0), V(0, 0, 40));
        float h = new[] { 0, 0, 0.17f, 0.36f, 0.66f, 0.92f }[stage], r = 0.009f + stage * 0.0035f, bend = 0.05f * h;
        var pts = new[] { Vector3.zero, V(bend, h * 0.4f, 0), V(-bend * 0.4f, h * 0.75f, 0), V(0, h, 0) };
        Tube(pts, r, r * 0.8f, Col.Stem, 5, 8);
        int n = new[] { 0, 0, 2, 4, 7, 9 }[stage];
        for (int i = 0; i < n; i++)
        {
            bool first = i < 2; float k = stage == 2 ? 0.97f : 0.2f + 0.68f * i / n, L = first ? 0.1f : (0.16f + stage * 0.022f) * (1 - 0.35f * i / n);
            LeafAt(Curve(pts, k), i * 137.5f + (first ? i * 42.5f : 0), first ? 26 : 14, L, L * (first ? 0.5f : 0.72f), i % 3 == 0 ? Col.LeafDark : Col.Leaf, 0.22f, first ? 0 : 0.35f);
        }
        if (stage == 4) Lathe(new[] { 0, 0, 0.06f, 0.02f, 0.075f, 0.07f, 0.03f, 0.13f, 0, 0.14f }, Col.LeafDark, 7, 0, V(0, h - 0.01f, 0), V(-23, 0, 0));
        if (stage == 5) { Push(V(0, h, -0.01f), V(-64, 0, 0)); FlowerHead(petal, petalDeep); Pop(); }
        return this;
    }
    public LowPoly FlowerHead(Col petal, Col petalDeep)
    {
        Lathe(new[] { 0, -0.03f, 0.1f, -0.02f, 0.13f, 0.01f, 0.1f, 0.045f, 0, 0.055f }, Col.Disc, 10, 0.004f);
        for (int i = 0; i < 26; i++)
        {
            bool inner = i % 2 == 1; float a = i * Mathf.PI / 13;
            LeafAt(V(Mathf.Cos(a) * 0.1f, inner ? 0.012f : 0, -Mathf.Sin(a) * 0.1f), a * Mathf.Rad2Deg, 0, inner ? 0.14f : 0.17f, 0.065f, inner ? petal : petalDeep, 0.12f, inner ? -0.12f : 0.05f);
        }
        return this;
    }

    static readonly float[][] Pots = {
        new[]{0,0,.09f,0,.13f,.19f,.155f,.19f,.16f,.25f,.13f,.25f,.12f,.2f,0,.2f}, new[]{0,0,.1f,0,.145f,.07f,.13f,.17f,.15f,.22f,.125f,.22f,.11f,.18f,0,.18f},
        new[]{0,0,.12f,0,.12f,.025f,.085f,.05f,.14f,.23f,.15f,.26f,.125f,.26f,.115f,.21f,0,.21f}, new[]{0,0,.075f,0,.105f,.24f,.13f,.25f,.13f,.3f,.1f,.3f,.095f,.25f,0,.25f} };
    public static readonly float[] PotTop = { 0.2f, 0.18f, 0.21f, 0.25f };
    /// <summary>One of four pot shapes, filled with soil. Soil height is PotTop[shape].</summary>
    public LowPoly Pot(int shape, Col col, bool soil = true)
    {
        shape %= 4; Lathe(Pots[shape], col, new[] { 8, 9, 7, 6 }[shape]);
        if (soil) Lathe(new[] { shape == 3 ? .092f : .112f, 0, .06f, .012f, 0, .025f }, Col.Soil, 7, 0.004f, V(0, PotTop[shape], 0));
        return this;
    }
    public LowPoly WateringCan(Col c)
    {
        Lathe(new[] { 0, 0, .15f, 0, .175f, .05f, .15f, .27f, .125f, .3f, .1f, .3f, .125f, .26f, .15f, .06f, 0, .03f }, c, 8);
        Bar(V(.13f, .08f, 0), V(.38f, .34f, 0), .045f, .02f, c, 6);
        Lathe(new[] { 0, 0, .02f, 0, .06f, .05f, 0, .06f }, c, 7, 0, V(.37f, .33f, 0), V(0, 0, -46));
        return Tube(new[] { V(-.13f, .06f, 0), V(-.29f, .14f, 0), V(-.27f, .32f, 0), V(-.05f, .42f, 0), V(.08f, .29f, 0) }, .017f, .017f, Col.WoodDark, 5, 9);
    }

    // ---- result
    public Mesh Bake(string name)
    {
        var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(Enumerable.Range(0, verts.Count).ToArray(), 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return NurseryKit.Save(mesh);
    }

    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Vector3 Curve(Vector3[] p, float t)
    {
        if (p.Length == 2) return Vector3.Lerp(p[0], p[1], t);
        float f = t * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i;
        Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : 2 * b - c, d = i + 2 < p.Length ? p[i + 2] : 2 * c - b;
        return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
    }
}

/// <summary>Assets shared by the Level 3 builders: palette, materials, saved meshes, signs and text.</summary>
public static class NurseryKit
{
    public const string Root = "Assets/_Greenhouse/WingC_Nursery/";
    public const string MatDir = Root + "Materials/Level3/", MeshFile = Root + "Models/NurseryLevel3Meshes.asset", PalettePng = Root + "Textures/Nursery_Palette.png";
    const int Grid = 8, Cell = 8;

    static readonly Dictionary<Col, string> Hex = new Dictionary<Col, string> {
        {Col.Ivory,"F3EEDD"},{Col.Frame,"A9BFB4"},{Col.Wood,"A9744A"},{Col.WoodDark,"7C5034"},{Col.Pale,"DDC3A0"},{Col.Terra,"C4633C"},{Col.TerraDark,"9E4A2B"},{Col.Brass,"D9A036"},
        {Col.Leaf,"7CC25E"},{Col.LeafDark,"4F9E57"},{Col.Stem,"69AE58"},{Col.Soil,"5A3B2B"},{Col.Sub,"8A5F41"},{Col.Gravel,"A8A08F"},{Col.GravelLight,"C9C1B0"},{Col.GravelDark,"8E887A"},
        {Col.Sand,"E0C489"},{Col.Clay,"B5654A"},{Col.Water,"49A9CF"},{Col.Blue,"2F6A86"},{Col.Petal,"F6B91F"},{Col.PetalDeep,"EDA10F"},{Col.Disc,"5B3822"},{Col.Pink,"E77A8D"},
        {Col.Root,"F4E8CF"},{Col.Dark,"2C3F3A"},{Col.Teal,"7FA3A0"},{Col.Sage,"93B5A6"},{Col.SeedDark,"2B2624"},{Col.SeedLight,"F0E6CF"},{Col.Red,"D2452E"},{Col.Green,"5FA36A"},
        {Col.Ochre,"B0761A"},{Col.Lavender,"A48AD0"},{Col.Coral,"F08A5D"},{Col.White,"FFFFFF"},{Col.Metal,"9FB0AC"},{Col.Pea,"9CC85A"},{Col.Tomato,"F0DDAA"},{Col.Glaze,"3F8F94"} };

    public static Vector2 Uv(Col c) { int i = (int)c; return new Vector2((i % Grid + 0.5f) / Grid, (i / Grid + 0.5f) / Grid); }
    public static Color ColorOf(Col c) { ColorUtility.TryParseHtmlString("#" + Hex[c], out var k); return k; }

    static Texture2D Palette()
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePng); if (t) return t;
        var tex = new Texture2D(Grid * Cell, Grid * Cell, TextureFormat.RGB24, false);
        foreach (var kv in Hex) for (int x = 0; x < Cell; x++) for (int y = 0; y < Cell; y++) tex.SetPixel((int)kv.Key % Grid * Cell + x, (int)kv.Key / Grid * Cell + y, ColorOf(kv.Key));
        File.WriteAllBytes(PalettePng, tex.EncodeToPNG()); AssetDatabase.ImportAsset(PalettePng);
        var imp = (TextureImporter)AssetImporter.GetAtPath(PalettePng); imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePng);
    }

    public static Material Mat(string name, System.Action<Material> setup, string shader = "Universal Render Pipeline/Simple Lit")
    {
        Directory.CreateDirectory(MatDir); string path = MatDir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader); setup(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>The one material almost everything uses. Emission stays available so objects can glow when pointed at.</summary>
    public static Material Main => Mat("M_Nursery_Palette", m => { m.mainTexture = Palette(); m.SetColor("_BaseColor", Color.white); m.SetColor("_SpecColor", Color.black); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.001f, .001f, .001f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.enableInstancing = true; });
    /// <summary>For signs: the same palette with a little light of its own, so the text stays readable in the shade.</summary>
    public static Material Sign => Mat("M_Nursery_Sign", m => { m.mainTexture = Palette(); m.SetTexture("_EmissionMap", Palette()); m.SetColor("_BaseColor", new Color(.8f, .8f, .8f)); m.SetColor("_SpecColor", Color.black); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.24f, .24f, .24f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
    public static Material Plain(string name, Col c, float glow = 0) => Mat(name, m => { m.SetColor("_BaseColor", ColorOf(c)); m.SetColor("_SpecColor", Color.black); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", ColorOf(c) * Mathf.Max(glow, .001f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
    public static Material Clear(string name, Color c, bool unlit = false) => Mat(name, m =>
    {
        m.SetColor("_BaseColor", c); m.SetFloat("_Surface", 1); m.SetFloat("_ZWrite", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10);
        m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; if (!unlit) m.SetColor("_SpecColor", new Color(.25f, .25f, .25f));
    }, unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Simple Lit");

    // ---- meshes are kept in one asset file and refilled on every build, so nothing piles up
    static Object holder; static readonly HashSet<string> used = new HashSet<string>();
    public static Mesh Save(Mesh mesh)
    {
        string baseName = mesh.name; for (int i = 2; !used.Add(mesh.name); i++) mesh.name = baseName + " " + i;
        if (!File.Exists(MeshFile)) { holder = new Mesh { name = "NurseryLevel3Meshes" }; AssetDatabase.CreateAsset(holder, MeshFile); }
        var old = AssetDatabase.LoadAllAssetsAtPath(MeshFile).OfType<Mesh>().FirstOrDefault(x => x.name == mesh.name);
        if (old) { EditorUtility.CopySerialized(mesh, old); old.vertices = mesh.vertices; old.MarkModified(); old.UploadMeshData(false); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.AddObjectToAsset(mesh, MeshFile); return mesh;
    }
    public static void StartBuild() => used.Clear();

    // ---- scene objects
    public static Transform Group(Transform parent, string name, Vector3 p = default, float yaw = 0, float scale = 1)
    { var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = p; g.localRotation = Quaternion.Euler(0, yaw, 0); g.localScale = Vector3.one * scale; return g; }
    public static GameObject Part(Transform parent, string name, LowPoly lp, Vector3 p = default, float yaw = 0, float scale = 1, Material mat = null, bool shadows = true)
        => Part(parent, name, lp.Bake(name), p, yaw, scale, mat, shadows);
    public static GameObject Part(Transform parent, string name, Mesh mesh, Vector3 p = default, float yaw = 0, float scale = 1, Material mat = null, bool shadows = true)
    {
        var g = Group(parent, name, p, yaw, scale).gameObject; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat ? mat : Main;
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return g;
    }

    static TMP_FontAsset font;
    public static TMP_FontAsset Font => font ? font : font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Greenhouse/_Shared/UI/Fonts/Nunito-Bold SDF.asset");
    /// <summary>World text, readable from the -Z side. Shrinks to fit its box.</summary>
    /// <summary>Heavier Nunito for headings. Made once from the team's Nunito-ExtraBold.ttf and kept in the Wing C folder.</summary>
    public static TMP_FontAsset TitleFont
    {
        get
        {
            const string path = Root + "Materials/Level3/Nunito-ExtraBold Title SDF.asset"; if (titleFont) return titleFont;
            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if (titleFont) return titleFont;
            var f = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Assets/_Greenhouse/_Shared/UI/Fonts/Nunito-ExtraBold.ttf"), 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            f.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,?!&'-:/"); f.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(f, path); f.atlasTexture.name = "Atlas"; f.material.name = "Nunito-ExtraBold Title"; AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f); AssetDatabase.SaveAssets(); return titleFont = f;
        }
    }
    static TMP_FontAsset titleFont;
    /// <summary>A heading: heavier font, one fixed size, so headings match each other.</summary>
    public static TextMeshPro Title(Transform parent, string text, Vector3 p, float w, float h, Color c, float size)
    { var t = Text(parent, text, p, w, h, c, size); t.name = "Title"; t.font = TitleFont; t.enableAutoSizing = false; t.fontSize = size; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }

    public static TextMeshPro Text(Transform parent, string text, Vector3 p, float w, float h, Color c, float size = 1.2f, float yaw = 0, float pitch = 0)
    {
        var g = Group(parent, "Text", p); g.localRotation = Quaternion.Euler(pitch, yaw, 0); var t = g.gameObject.AddComponent<TextMeshPro>();
        t.font = Font; t.text = text; t.color = c; t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(w, h);
        t.enableAutoSizing = true; t.fontSizeMin = 0.1f; t.fontSizeMax = size; t.lineSpacing = -8; t.textWrappingMode = TextWrappingModes.Normal; return t;
    }
}
