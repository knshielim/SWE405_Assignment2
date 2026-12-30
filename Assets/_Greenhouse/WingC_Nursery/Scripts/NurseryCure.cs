using System.Collections.Generic;
using UnityEngine;

// One of the three things a sick plant can need. NurseryDoctor decides if it helps.
// ini obat buat tanaman sakit: air, cahaya, atau tanah
public class NurseryCure : NurseryTool
{
    public string kind = "Water";            // Water, Light or Soil
    public NurseryDoctor doctor;

    // obatnya bisa dipake di mana, yaitu tanaman yang belum sembuh
    public override void Places(List<Vector3> list)
    {
        if (!level.IsNow(task)) return;
        foreach (var p in doctor.patients) if (!p.cured) list.Add(p.top.position);
    }
    // It stays with the plant, so it must not fly back to the table.
    // lampunya ditinggal di tanaman, jadi ilang dari tangan
    public void PutAway() { GetComponent<ReturnHome>().enabled = false; gameObject.SetActive(false); }
}
