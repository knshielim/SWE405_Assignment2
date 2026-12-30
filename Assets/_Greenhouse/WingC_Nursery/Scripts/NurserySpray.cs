using System.Collections.Generic;
using UnityEngine;

// The spray bottle: makes mist while it is held over the plants.
// ini botol semprot buat naikin kelembapan
public class NurserySpray : NurseryTool
{
    public Bounds[] beds;                    // the plants, seen from the Level 3 object
    public ParticleSystem mist;
    public AudioSource hiss;

    public bool Misting { get; private set; }

    // tempat semprotnya kepake, yaitu di atas tanaman
    public override void Places(List<Vector3> list)
    {
        if (!level.IsNow(task)) return;
        var room = level.transform.parent; var here = room.InverseTransformPoint(tip.position);
        foreach (var b in beds) list.Add(room.TransformPoint(new Vector3(b.center.x, b.min.y + 0.45f, Mathf.Clamp(here.z, b.min.z + 0.2f, b.max.z - 0.2f))));
    }

    // nyemprot sendiri kalo dipegang di atas tanaman
    void Update()
    {
        bool on = Held && level.IsNow(task) && OverPlants();
        if (on == Misting) return;
        Misting = on;
        if (on) { mist.Play(); hiss.Play(); } else { mist.Stop(); hiss.Stop(); }
    }
    // buat ngecek botolnya di atas tanaman apa engga
    bool OverPlants()
    {
        var p = level.transform.parent.InverseTransformPoint(tip.position);
        foreach (var b in beds) if (b.Contains(p)) return true;
        return false;
    }
}
