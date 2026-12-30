using UnityEngine;

// One stream of falling water, from an opening to the place where it lands. It never goes further than that place.
// It starts at the opening and falls down, and when the pouring stops the last water still falls.
// The old loose drops are reused as a small splash at the end.
// ini gambar aliran air yang jatuh
public class NurseryStream : MonoBehaviour
{
    const int Rings = 14, Sides = 6;

    readonly Vector3[] points = new Vector3[Rings * Sides], normals = new Vector3[Rings * Sides];
    Mesh mesh;
    MeshRenderer view;
    ParticleSystem splash;
    Vector3 from, to;
    float width, head = 1f, tail = 1f;          // which part of the fall has water in it: 0 = opening, 1 = landing place
    bool flowing;

    public bool IsVisible => view.enabled;
    public Vector3 End => to;

    // buat bikin aliran air baru, dipake can sama keran
    public static NurseryStream Make(string name, Transform parent, ParticleSystem drops, float width)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        var s = g.AddComponent<NurseryStream>();
        s.width = width;
        s.mesh = new Mesh { name = name };
        s.mesh.MarkDynamic();
        g.AddComponent<MeshFilter>().sharedMesh = s.mesh;
        s.view = g.AddComponent<MeshRenderer>();
        s.view.sharedMaterial = drops.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        s.view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.view.enabled = false;
        s.SetTriangles();
        s.SetSplash(drops);
        return s;
    }

    // buat bikin bentuk pipa buat airnya
    void SetTriangles()
    {
        var t = new int[(Rings - 1) * Sides * 6];
        int n = 0;
        for (int i = 0; i < Rings - 1; i++) for (int k = 0; k < Sides; k++)
        {
            int a = i * Sides + k, b = i * Sides + (k + 1) % Sides, c = a + Sides, d = b + Sides;
            t[n++] = a; t[n++] = b; t[n++] = c; t[n++] = b; t[n++] = d; t[n++] = c;
        }
        mesh.vertices = points; mesh.normals = normals; mesh.triangles = t;
    }

    // Short hops that stay inside the funnel or the can.
    // cipratan kecil di ujung air
    void SetSplash(ParticleSystem drops)
    {
        splash = drops;
        splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        splash.transform.SetParent(transform, false);
        var m = splash.main;
        m.startLifetime = 0.13f; m.startSpeed = 0.6f; m.gravityModifier = 1f; m.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.014f);
        var e = splash.emission; e.rateOverTime = 45f;
        var s = splash.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 40f; s.radius = 0.012f; s.scale = Vector3.one; s.rotation = new Vector3(-90f, 0f, 0f);
    }

    // Call once per frame. "start" and "end" are only used while the water is on.
    // dipanggil tiap frame, ngatur air mulai jatuh sampe abis
    public void Tick(bool on, Vector3 start, Vector3 end, float dt)
    {
        if (on)
        {
            if (!flowing) head = 0f;
            tail = 0f; from = start; to = end;
        }
        flowing = on;

        float fallTime = Mathf.Max(0.08f, Mathf.Sqrt(2f * Mathf.Max(0.01f, from.y - to.y) / 9.81f));
        head = Mathf.Min(1f, head + dt / fallTime);
        if (!on) tail = Mathf.Min(1f, tail + dt / fallTime);

        bool show = tail < 1f && head > tail;
        view.enabled = show;
        bool landing = show && head >= 1f;
        if (landing != splash.isEmitting) { if (landing) splash.Play(); else splash.Stop(); }
        if (!show) return;

        transform.SetPositionAndRotation(from, Quaternion.identity);
        splash.transform.position = to;
        Draw();
    }

    // buat gambar bentuk airnya, makin ke bawah makin tipis
    void Draw()
    {
        Vector3 d = to - from, flat = new Vector3(d.x, 0f, d.z);
        Vector3 side = flat.sqrMagnitude > 0.00001f ? Vector3.Cross(Vector3.up, flat).normalized : Vector3.right;
        for (int i = 0; i < Rings; i++)
        {
            float t = Mathf.Lerp(tail, head, i / (Rings - 1f));
            Vector3 middle = new Vector3(d.x * t, d.y * t * t, d.z * t);                       // the path of falling water
            Vector3 along = new Vector3(d.x, 2f * t * d.y, d.z);
            along = along.sqrMagnitude > 0.00001f ? along.normalized : Vector3.down;
            Vector3 other = Vector3.Cross(along, side).normalized;

            float r = width * Mathf.Lerp(1f, 0.65f, t) * (1f + 0.16f * Mathf.Sin(t * 20f - Time.time * 26f));    // thinner lower down, with waves running down
            if (head < 1f) r *= Mathf.Clamp01((head - t) / 0.12f + 0.1f);                      // pointed at the front
            if (tail > 0f) r *= Mathf.Clamp01((t - tail) / 0.12f + 0.1f);                      // and at the end
            for (int k = 0; k < Sides; k++)
            {
                float a = k * Mathf.PI * 2f / Sides;
                Vector3 o = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                points[i * Sides + k] = middle + o * r;
                normals[i * Sides + k] = o;
            }
        }
        mesh.vertices = points; mesh.normals = normals;
        mesh.RecalculateBounds();
    }

    // buat hapus mesh airnya
    void OnDestroy() { Destroy(mesh); }
}
