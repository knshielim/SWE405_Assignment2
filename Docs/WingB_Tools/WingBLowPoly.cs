using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Low poly shapes for Wing B, in the same style as Wing C: hard edges, few faces, one shared palette material.
// The basic shapes (Tri, Slab, Lathe, Tube, Rock, Leaf, SunSeed, Pot) are adapted from Wing C's NurseryKit.cs, so both wings look alike.
// The flowers, bee, butterfly, bird, ant and dandelion are Wing B's own.
// This file only makes shapes. WingBItemStyleTool puts them in the scene.
namespace WingBLook
{
    // Same order as in Wing C's NurseryKit: a colour's place in the list is its place in the palette picture.
    public enum BloomCol
    {
        Ivory, Frame, Wood, WoodDark, Pale, Terra, TerraDark, Brass, Leaf, LeafDark, Stem, Soil, Sub, Gravel, GravelLight, GravelDark,
        Sand, Clay, Water, Blue, Petal, PetalDeep, Disc, Pink, Root, Dark, Teal, Sage, SeedDark, SeedLight, Red, Green,
        Ochre, Lavender, Coral, White, Metal, Pea, Tomato, Glaze
    }

    public class BloomShape
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        Matrix4x4 m = Matrix4x4.identity;
        readonly System.Random rng;

        public BloomShape(int seed = 7) { rng = new System.Random(seed); }
        public int Triangles => verts.Count / 3;
        public float Rnd(float a, float b) => a + (b - a) * (float)rng.NextDouble();

        public BloomShape Push(Vector3 p, Quaternion r, float scale = 1f) { stack.Push(m); m = m * Matrix4x4.TRS(p, r, Vector3.one * scale); return this; }
        public BloomShape Push(Vector3 p, float yaw = 0f, float scale = 1f) => Push(p, Quaternion.Euler(0f, yaw, 0f), scale);
        public BloomShape Pop() { m = stack.Pop(); return this; }

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------------------------------------------------------- basic shapes
        // "outward" says which side is the front, so no face is ever inside out
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, BloomCol col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
            verts.Add(m.MultiplyPoint3x4(a)); verts.Add(m.MultiplyPoint3x4(b)); verts.Add(m.MultiplyPoint3x4(c));
            var uv = new Vector2(((int)col % 8 + 0.5f) / 8f, ((int)col / 8 + 0.5f) / 8f);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 o, BloomCol col) { Tri(a, b, c, o, col); Tri(a, c, d, o, col); }
        void Both(Vector3 a, Vector3 b, Vector3 c, BloomCol col)          // a face that can be seen from both sides
        {
            var n = Vector3.Cross(b - a, c - a);
            Tri(a, b, c, n, col); Tri(a, b, c, -n, col);
        }

        /// <summary>Block with cut edges. The base is at y = 0.</summary>
        public BloomShape Slab(float w, float h, float d, BloomCol col, float b = 0.02f, Vector3 at = default)
        {
            b = Mathf.Min(b, h * 0.45f, Mathf.Min(w, d) * 0.3f);
            float X = w / 2, Z = d / 2;
            Vector3[] Ring(float x, float z, float y) => new[] { at + V(-x, y, -z), at + V(x, y, -z), at + V(x, y, z), at + V(-x, y, z) };
            var r = new[] { Ring(X - b, Z - b, 0), Ring(X, Z, b), Ring(X, Z, h - b), Ring(X - b, Z - b, h) };
            Vector3 mid = at + V(0, h / 2, 0);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; Quad(r[i][k], r[i][n], r[i + 1][n], r[i + 1][k], (r[i][k] + r[i + 1][n]) / 2 - mid, col); }
            Quad(r[0][0], r[0][1], r[0][2], r[0][3], Vector3.down, col); Quad(r[3][0], r[3][1], r[3][2], r[3][3], Vector3.up, col);
            return this;
        }

        /// <summary>Turned shape. The profile is radius, height, radius, height... from the bottom outside to the inside.</summary>
        public BloomShape Lathe(float[] profile, BloomCol col, int seg = 8, Vector3 at = default) => Lathe(profile, _ => col, seg, at);
        public BloomShape Lathe(float[] profile, System.Func<int, BloomCol> colOfRow, int seg = 8, Vector3 at = default)
        {
            int n = profile.Length / 2;
            Vector3 P(int i, int k) { float a = k * Mathf.PI * 2 / seg; return at + V(Mathf.Cos(a) * profile[i * 2], profile[i * 2 + 1], Mathf.Sin(a) * profile[i * 2]); }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < seg; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2 / seg, dr = profile[i * 2 + 2] - profile[i * 2], dy = profile[i * 2 + 3] - profile[i * 2 + 1];
                Vector3 o = V(Mathf.Cos(a) * dy, -dr, Mathf.Sin(a) * dy);
                if (profile[i * 2] > 0) Tri(P(i, k), P(i, k + 1), P(i + 1, k + 1), o, colOfRow(i));
                if (profile[i * 2 + 2] > 0) Tri(P(i, k), P(i + 1, k + 1), P(i + 1, k), o, colOfRow(i));
            }
            return this;
        }

        /// <summary>Round bar that follows a smooth curve through the points.</summary>
        public BloomShape Tube(Vector3[] pts, float r0, float r1, BloomCol col, int sides = 5, int steps = 8)
        {
            var p = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++) p[i] = Curve(pts, i / (float)steps);
            Vector3 n = Vector3.zero; Vector3[] prev = null;
            for (int i = 0; i <= steps; i++)
            {
                Vector3 t = (p[Mathf.Min(i + 1, steps)] - p[Mathf.Max(i - 1, 0)]).normalized;
                n = Vector3.ProjectOnPlane(i == 0 ? (Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up) : n, t).normalized;
                Vector3 bi = Vector3.Cross(t, n); float r = Mathf.Lerp(r0, r1, i / (float)steps);
                var ring = new Vector3[sides];
                for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2 / sides; ring[k] = p[i] + (n * Mathf.Cos(a) + bi * Mathf.Sin(a)) * r; }
                if (prev != null) for (int k = 0; k < sides; k++) { int j = (k + 1) % sides; Quad(prev[k], prev[j], ring[j], ring[k], (prev[k] + ring[j] - p[i] - p[i - 1]) / 2, col); }
                for (int k = 1; k < sides - 1 && (i == 0 || i == steps); k++) Tri(ring[0], ring[k], ring[k + 1], i == 0 ? -t : t, col);
                prev = ring;
            }
            return this;
        }
        public BloomShape Bar(Vector3 a, Vector3 b, float r0, float r1, BloomCol col, int sides = 5) => Tube(new[] { a, b }, r0, r1, col, sides, 1);

        /// <summary>Faceted stone, fruit or clod.</summary>
        public BloomShape Rock(Vector3 radius, BloomCol col, float jitter = 0.12f, Vector3 at = default)
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var p = new[] { V(-1, t, 0), V(1, t, 0), V(-1, -t, 0), V(1, -t, 0), V(0, -1, t), V(0, 1, t), V(0, -1, -t), V(0, 1, -t), V(t, 0, -1), V(t, 0, 1), V(-t, 0, -1), V(-t, 0, 1) }
                .Select(v => Vector3.Scale(v.normalized * (1 + Rnd(-1, 1) * jitter * 1.6f), radius)).ToArray();
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < f.Length; i += 3) Tri(at + p[f[i]], at + p[f[i + 1]], at + p[f[i + 2]], p[f[i]] + p[f[i + 1]] + p[f[i + 2]], col);
            return this;
        }
        public BloomShape Rock(float r, BloomCol col, float jitter = 0.12f, Vector3 at = default) => Rock(Vector3.one * r, col, jitter, at);

        /// <summary>One folded leaf or petal from its base to its tip, seen from both sides. "cup" lifts the edges, "arch" lifts the middle.</summary>
        public BloomShape Blade(Vector3 root, Vector3 tip, float width, BloomCol col, BloomCol inner, float cup = 0.18f, float arch = 0.1f, float blunt = 0f)
        {
            Vector3 along = tip - root; float len = along.magnitude; along /= len;
            Vector3 side = Vector3.Cross(Vector3.up, along); side = side.sqrMagnitude < 0.001f ? Vector3.right : side.normalized;
            Vector3 up = Vector3.Cross(along, side);
            float[] at = { 0.32f, 0.68f, 0.9f }, wide = { 0.36f, 0.5f, 0.2f + blunt * 0.14f };
            Vector3 Mid(float t) => root + along * (t * len) + up * (Mathf.Sin(t * Mathf.PI) * arch * len);
            foreach (int s in new[] { -1, 1 })
            {
                var e = new Vector3[3]; var c = new Vector3[3];
                for (int i = 0; i < 3; i++) { c[i] = Mid(at[i]); e[i] = c[i] + side * (s * wide[i] * width) + up * (cup * width * (i == 2 ? 0.6f : 1f)); }
                Both(root, e[0], c[0], inner);
                for (int i = 0; i < 2; i++) { Both(c[i], e[i], e[i + 1], col); Both(c[i], e[i + 1], c[i + 1], col); }
                Both(c[2], e[2], tip, col);
            }
            return this;
        }

        /// <summary>A leaf on a stem: position, direction and tilt in degrees, length and width.</summary>
        public BloomShape LeafAt(Vector3 p, float yaw, float tilt, float len, float width, BloomCol col, BloomCol inner)
        {
            Vector3 d = Quaternion.Euler(0f, yaw, 0f) * V(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad), 0f);
            return Blade(p, p + d * len, width, col, inner);
        }

        /// <summary>Striped seed standing on its point.</summary>
        public BloomShape SunSeed(float r, Vector3 at, Quaternion turn, BloomCol dark = BloomCol.SeedDark, BloomCol light = BloomCol.SeedLight)
        {
            float[] p = { 0, -1, 0.38f, -0.62f, 0.55f, -0.1f, 0.42f, 0.45f, 0, 1 }; const int seg = 8;
            Push(at, turn, r);
            for (int i = 0; i < 4; i++) for (int k = 0; k < seg; k++)
            {
                float a = k * Mathf.PI * 2 / seg, b = (k + 1) * Mathf.PI * 2 / seg;
                Vector3 P(int j, float g) => V(Mathf.Cos(g) * p[j * 2], p[j * 2 + 1], Mathf.Sin(g) * p[j * 2] * 0.6f);
                Vector3 o = V(Mathf.Cos((a + b) / 2), 0, Mathf.Sin((a + b) / 2)); var c = k % 2 == 0 ? dark : light;
                if (i > 0) Tri(P(i, a), P(i, b), P(i + 1, b), o, c);
                if (i < 3) Tri(P(i, a), P(i + 1, b), P(i + 1, a), o, c);
            }
            return Pop();
        }

        // ---------------------------------------------------------------- pots (the four shapes of Wing C)
        static readonly float[][] Pots =
        {
            new[] { 0, 0, .09f, 0, .13f, .19f, .155f, .19f, .16f, .25f, .13f, .25f, .12f, .2f, 0, .2f },
            new[] { 0, 0, .1f, 0, .145f, .07f, .13f, .17f, .15f, .22f, .125f, .22f, .11f, .18f, 0, .18f },
            new[] { 0, 0, .12f, 0, .12f, .025f, .085f, .05f, .14f, .23f, .15f, .26f, .125f, .26f, .115f, .21f, 0, .21f },
            new[] { 0, 0, .075f, 0, .105f, .24f, .13f, .25f, .13f, .3f, .1f, .3f, .095f, .25f, 0, .25f }
        };
        public static readonly float[] PotSoil = { .2f, .18f, .21f, .25f }, PotWidth = { .32f, .30f, .30f, .26f }, PotHeight = { .25f, .22f, .26f, .3f };
        public BloomShape Pot(int shape, BloomCol col, BloomCol rim, bool soil = true)
        {
            int rows = Pots[shape].Length / 2 - 1;
            Lathe(Pots[shape], i => i >= rows - 4 && i < rows - 1 ? rim : col, new[] { 8, 9, 8, 6 }[shape]);
            if (soil) Lathe(new[] { shape == 3 ? .092f : .112f, 0, .06f, .012f, 0, .025f }, BloomCol.Soil, 7, V(0, PotSoil[shape], 0));
            return this;
        }

        // ---------------------------------------------------------------- flowers for the beds and pots, standing at the origin
        void Stalk(float h, float r, out Vector3 top)
        {
            float bend = Rnd(-0.06f, 0.06f) * h; top = V(bend, h, bend * 0.5f);
            Tube(new[] { Vector3.zero, V(-bend * 0.6f, h * 0.5f, 0), top }, r, r * 0.75f, BloomCol.Stem, 5, 4);
        }
        public BloomShape Daisy(float h, float r, BloomCol petal, BloomCol inner, BloomCol disc, int petals = 9)
        {
            Stalk(h, 0.006f + h * 0.012f, out var top);
            float turn = Rnd(0, 360);
            LeafAt(top * 0.3f, turn, 25, h * 0.38f, h * 0.17f, BloomCol.Leaf, BloomCol.LeafDark); LeafAt(top * 0.45f, turn + 160, 30, h * 0.32f, h * 0.15f, BloomCol.LeafDark, BloomCol.Leaf);
            Push(top, Quaternion.Euler(Rnd(-28, -12), Rnd(-50, 50), 0));
            Lathe(new[] { 0, -r * .14f, r * .3f, -r * .06f, r * .32f, r * .08f, r * .18f, r * .2f, 0, r * .23f }, disc, 7);
            for (int i = 0; i < petals; i++)
            {
                float a = i * Mathf.PI * 2 / petals; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                Blade(d * r * 0.24f, d * r + Vector3.up * r * 0.12f, r * 4.6f / petals, petal, inner, 0.1f, 0.05f, 1f);
            }
            return Pop();
        }
        public BloomShape Tulip(float h, BloomCol petal, BloomCol inner)
        {
            Stalk(h, 0.006f + h * 0.012f, out var top); float r = h * 0.16f, turn = Rnd(0, 360);
            LeafAt(V(0, 0.01f, 0), turn, 62, h * 0.72f, h * 0.14f, BloomCol.Leaf, BloomCol.LeafDark); LeafAt(V(0, 0.01f, 0), turn + 170, 56, h * 0.6f, h * 0.14f, BloomCol.LeafDark, BloomCol.Leaf);
            Push(top, turn);
            Lathe(new[] { 0, 0, r * .55f, r * .25f, r * .78f, r * .95f, r * .6f, r * 1.6f, 0, r * 1.35f }, i => i == 3 ? inner : petal, 6);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(d * r * .5f + Vector3.up * r * .2f, d * r * (i % 2 == 0 ? .85f : .62f) + Vector3.up * r * 2.15f, r * .95f, petal, inner, 0.05f, 0.12f); }
            return Pop();
        }
        public BloomShape Sunflower(float h)
        {
            Stalk(h, 0.008f + h * 0.012f, out var top);
            for (int i = 0; i < 6; i++) LeafAt(top * (0.18f + 0.12f * i), i * 137.5f, 20, h * (0.3f - 0.02f * i), h * 0.18f, i % 3 == 0 ? BloomCol.LeafDark : BloomCol.Leaf, BloomCol.LeafDark);
            Push(top, Quaternion.Euler(-62, 0, 0), h);
            Lathe(new[] { 0, -.03f, .1f, -.02f, .13f, .01f, .1f, .045f, 0, .055f }, BloomCol.Disc, 9);
            for (int i = 0; i < 22; i++) { bool front = i % 2 == 1; float a = i * Mathf.PI / 11; Vector3 d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(d * .1f + Vector3.up * (front ? .014f : 0), d * (front ? .24f : .27f) + Vector3.up * (front ? .03f : 0), .07f, front ? BloomCol.Petal : BloomCol.PetalDeep, BloomCol.PetalDeep, 0.12f, 0.05f); }
            return Pop();
        }
        /// <summary>Round tuft of leaves.</summary>
        public BloomShape Tuft(float h, int leaves = 7)
        {
            float turn = Rnd(0, 360);
            for (int i = 0; i < leaves; i++) LeafAt(V(0, 0.005f, 0), turn + i * 360f / leaves, Rnd(35, 65), h * Rnd(0.8f, 1.1f), h * 0.3f, i % 2 == 0 ? BloomCol.Leaf : BloomCol.LeafDark, BloomCol.LeafDark);
            return this;
        }
        public BloomShape Trowel(float L)
        {
            Bar(Vector3.zero, V(0, L * .42f, 0), L * .055f, L * .045f, BloomCol.Wood, 6); Bar(V(0, L * -.12f, 0), Vector3.zero, L * .022f, L * .022f, BloomCol.Metal, 5);
            return Blade(V(0, L * -.1f, 0), V(0, L * -.55f, 0), L * .24f, BloomCol.Metal, BloomCol.Metal, 0.12f, 0f, 1f);
        }

        // ---------------------------------------------------------------- animals, looking along +Z, "size" is the length of the body
        public BloomShape Bee(float size)
        {
            Push(Vector3.zero, Quaternion.Euler(90, 0, 0), size);        // the turned body lies down: its top becomes the head
            float[] p = { 0, -.62f, .06f, -.5f, .24f, -.36f, .33f, -.14f, .35f, .06f, .3f, .24f, .2f, .32f, .26f, .42f, .22f, .58f, 0, .66f };
            Lathe(p, i => i == 0 || i == 2 || i == 4 || i >= 6 ? BloomCol.SeedDark : BloomCol.Petal, 8);
            Pop();
            Push(Vector3.zero, Quaternion.identity, size);
            foreach (int s in new[] { -1, 1 })
            {
                Blade(V(s * .1f, .3f, .08f), V(s * .62f, .62f, -.12f), .34f, BloomCol.Ivory, BloomCol.Ivory, 0.02f, 0.05f, 1f);
                Blade(V(s * .1f, .28f, -.04f), V(s * .46f, .46f, -.4f), .24f, BloomCol.Ivory, BloomCol.Ivory, 0.02f, 0.05f, 1f);
                Rock(.07f, BloomCol.Ivory, 0f, V(s * .16f, .08f, .54f));
                Tube(new[] { V(s * .07f, .16f, .56f), V(s * .12f, .34f, .68f), V(s * .2f, .36f, .84f) }, .018f, .018f, BloomCol.SeedDark, 4, 3);
                for (int i = 0; i < 3; i++) Bar(V(s * .16f, -.24f, .16f - i * .16f), V(s * .28f, -.42f, .12f - i * .18f), .025f, .015f, BloomCol.SeedDark, 4);
            }
            return Pop();
        }
        public BloomShape Butterfly(float size, BloomCol wing, BloomCol spot, float open)
        {
            Push(Vector3.zero, Quaternion.identity, size);
            Push(Vector3.zero, Quaternion.Euler(90, 0, 0)); Lathe(new[] { 0, -.42f, .05f, -.25f, .06f, .1f, .07f, .2f, .05f, .34f, 0, .4f }, BloomCol.SeedDark, 6); Pop();
            foreach (int s in new[] { -1, 1 })
            {
                Tube(new[] { V(s * .02f, .03f, .36f), V(s * .1f, .12f, .55f), V(s * .2f, .14f, .66f) }, .01f, .01f, BloomCol.SeedDark, 4, 3);
                Push(Vector3.zero, Quaternion.Euler(0, 0, s * open));
                Wing(new[] { V(s * .04f, 0, .16f), V(s * .5f, 0, .56f), V(s * .8f, 0, .5f), V(s * .74f, 0, .18f), V(s * .42f, 0, -.02f), V(s * .04f, 0, -.02f) }, wing, spot);
                Wing(new[] { V(s * .04f, 0, -.02f), V(s * .42f, 0, -.04f), V(s * .62f, 0, -.22f), V(s * .5f, 0, -.52f), V(s * .28f, 0, -.5f), V(s * .04f, 0, -.16f) }, wing, spot);
                Pop();
            }
            return Pop();
        }
        // A flat wing: dark edge, coloured inside, one light spot
        void Wing(Vector3[] o, BloomCol col, BloomCol spot)
        {
            Vector3 c = Vector3.zero; foreach (var p in o) c += p / o.Length;
            Vector3[] Ring(float k, float y) => o.Select(p => Vector3.Lerp(c, p, k) + Vector3.up * y).ToArray();
            void Fan(float k, float y, BloomCol a) { foreach (int s in new[] { -1, 1 }) { var r = Ring(k, y * s); for (int i = 0; i < r.Length; i++) Tri(c + Vector3.up * (y * s), r[i], r[(i + 1) % r.Length], Vector3.up * s, a); } }
            Fan(1f, 0.004f, BloomCol.SeedDark); Fan(0.8f, 0.012f, col); Fan(0.3f, 0.02f, spot);
        }
        /// <summary>A robin with a twig of berries in its beak, standing on y = 0. The size is its height.</summary>
        public BloomShape Robin(float size)
        {
            Push(Vector3.zero, Quaternion.identity, size);
            foreach (int s in new[] { -1, 1 })
            {
                Bar(V(s * .09f, 0, .02f), V(s * .1f, .26f, 0), .016f, .02f, BloomCol.Ochre, 4);
                for (int i = -1; i <= 1; i++) Bar(V(s * .09f, .012f, .02f), V(s * .09f + i * .05f, .01f, .12f), .014f, .008f, BloomCol.Ochre, 4);
                Bar(V(s * .09f, .012f, .02f), V(s * .09f, .01f, -.06f), .014f, .008f, BloomCol.Ochre, 4);
            }
            Push(V(0, .45f, 0), Quaternion.Euler(-28, 0, 0)); Rock(V(.22f, .22f, .32f), BloomCol.Sub, .03f); Pop();
            Rock(V(.17f, .19f, .16f), BloomCol.Terra, .03f, V(0, .5f, .17f));
            Rock(V(.16f, .16f, .17f), BloomCol.Sub, .03f, V(0, .8f, .2f)); Rock(V(.12f, .11f, .1f), BloomCol.Terra, .03f, V(0, .75f, .28f));
            Push(V(0, .78f, .33f), Quaternion.Euler(90, 0, 0)); Lathe(new[] { 0, 0, .045f, 0, 0, .15f }, BloomCol.Ochre, 5); Pop();
            foreach (int s in new[] { -1, 1 })
            {
                Rock(.026f, BloomCol.SeedDark, 0f, V(s * .115f, .84f, .29f));
                Push(V(s * .2f, .52f, .06f), Quaternion.Euler(-28, s * -4, s * 12)); Rock(V(.05f, .13f, .26f), BloomCol.WoodDark, .04f, V(0, 0, -.1f)); Pop();
            }
            Blade(V(0, .36f, -.2f), V(0, .22f, -.62f), .24f, BloomCol.WoodDark, BloomCol.WoodDark, 0.03f, 0f, 1f);
            Bar(V(-.3f, .74f, .46f), V(.34f, .82f, .44f), .014f, .01f, BloomCol.WoodDark, 4);
            for (int i = 0; i < 6; i++) { float x = -.26f + i * .1f, y = .75f + i * .012f, drop = i % 2 == 0 ? .1f : .15f; Bar(V(x, y, .455f), V(x, y - drop, .47f), .006f, .006f, BloomCol.WoodDark, 3); Rock(.052f, BloomCol.Red, .03f, V(x, y - drop - .03f, .47f)); }
            Blade(V(.3f, .82f, .44f), V(.52f, .93f, .44f), .11f, BloomCol.Leaf, BloomCol.LeafDark); Blade(V(-.27f, .74f, .46f), V(-.46f, .82f, .46f), .1f, BloomCol.LeafDark, BloomCol.Leaf);
            return Pop();
        }
        public BloomShape Ant(float size)
        {
            Push(Vector3.zero, Quaternion.identity, size);
            Rock(V(.13f, .12f, .2f), BloomCol.WoodDark, .03f, V(0, .2f, -.3f)); Rock(V(.08f, .08f, .13f), BloomCol.WoodDark, .03f, V(0, .2f, 0)); Rock(V(.12f, .11f, .13f), BloomCol.WoodDark, .03f, V(0, .23f, .25f));
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) Tube(new[] { V(s * .05f, .18f, .06f - i * .06f), V(s * .2f, .28f, .14f - i * .14f), V(s * .32f, 0, .24f - i * .24f) }, .018f, .012f, BloomCol.WoodDark, 4, 4);
                Tube(new[] { V(s * .05f, .3f, .33f), V(s * .1f, .42f, .42f), V(s * .15f, .38f, .56f) }, .012f, .01f, BloomCol.WoodDark, 4, 3); Rock(.025f, BloomCol.Ivory, 0f, V(s * .09f, .28f, .33f));
            }
            return Pop();
        }

        /// <summary>One dandelion seed with its parachute, growing from "at" towards "dir".</summary>
        public BloomShape Parachute(Vector3 at, Vector3 dir, float len)
        {
            Push(at, Quaternion.FromToRotation(Vector3.up, dir)); Vector3 top = V(0, len * .72f, 0);
            Lathe(new[] { 0, 0, len * .045f, len * .1f, 0, len * .24f }, BloomCol.Sub, 4); Bar(V(0, len * .2f, 0), top, len * .012f, len * .012f, BloomCol.Ivory, 3);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5, b = a + 0.5f; Both(top, top + V(Mathf.Cos(a) * .34f, .26f, Mathf.Sin(a) * .34f) * len, top + V(Mathf.Cos(b) * .34f, .26f, Mathf.Sin(b) * .34f) * len, BloomCol.White); }
            return Pop();
        }
        public BloomShape Dandelion(float h)
        {
            float r = h * .26f; var top = V(h * .06f, h - r, 0);
            Tube(new[] { Vector3.zero, V(-h * .03f, h * .4f, 0), top }, h * .018f, h * .013f, BloomCol.Stem, 5, 6); Rock(h * .035f, BloomCol.Leaf, .05f, top);
            for (int i = 0; i < 6; i++) LeafAt(V(0, .004f, 0), i * 60 + 15, 14, h * .36f, h * .11f, i % 2 == 0 ? BloomCol.Leaf : BloomCol.LeafDark, BloomCol.LeafDark);
            for (int i = 0; i < 44; i++) { float y = 1 - 2 * (i + .5f) / 44, q = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); Parachute(top + d * h * .03f, d, r); }
            return this;
        }

        // ---------------------------------------------------------------- result
        /// <summary>The finished mesh. Every face has its own corners, which gives the hard low poly edges.</summary>
        public Mesh Bake(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(Enumerable.Range(0, verts.Count).ToArray(), 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Curve(Vector3[] p, float t)
        {
            if (p.Length == 2) return Vector3.Lerp(p[0], p[1], t);
            float f = t * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i;
            Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : 2 * b - c, d = i + 2 < p.Length ? p[i + 2] : 2 * c - b;
            return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
        }
    }
}
