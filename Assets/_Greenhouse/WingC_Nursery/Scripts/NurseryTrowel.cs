using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Part 2, task 2: lift three seedlings out of the crowded tray and give each one its own pot.
// Hold the blade still on a seedling for a moment to lift it, then hold it on the soil of an empty pot to plant it.
// Only passing by does nothing: the seedling under the blade rises a little first, so the player sees which one it will be.
// ini sekop buat mindahin bibit ke pot
public class NurseryTrowel : NurseryTool
{
    public List<Transform> seedlings = new List<Transform>();
    public Transform[] pots;                 // the middle of the soil in every pot

    public int Planted { get; private set; }
    // bibit yang lagi dibawa sekop
    public Transform Carried { get; private set; }

    const float TouchSeedling = 0.065f, TouchPot = 0.11f, LiftTime = 0.6f, PlantTime = 0.4f, Rise = 0.035f, Rest = 0.8f;
    readonly Dictionary<Transform, bool> full = new Dictionary<Transform, bool>();
    Transform tray; Vector3 cameFrom; Quaternion cameTurn;
    readonly Dictionary<Transform, Vector3> rest = new Dictionary<Transform, Vector3>();
    Transform at; float held, ready; bool wasHeld;
    float nextWarning;

    // in mouse mode the trowel jumps to a place when the player points this close to it
    public override float SnapRange => Carried ? 0.15f : 0.06f;

    // semua pot masih kosong, posisi bibit disimpen
    protected override void Awake() { base.Awake(); foreach (var p in pots) full[p] = false; foreach (var s in seedlings) rest[s] = s.localPosition; }
    // pot ini udah keisi belum
    public bool IsFull(Transform pot) => full[pot];

    // kalo bawa bibit ke pot kosong, kalo belum ya ke bibit
    public override void Places(List<Vector3> list)
    {
        if (!level.IsNow(task)) return;
        if (Carried) { foreach (var p in pots) if (!full[p]) list.Add(p.position); }
        else foreach (var s in seedlings) list.Add(Where(s));
    }

    // buat ngecek sekop lagi di bibit atau di pot
    void Update()
    {
        if (Held && !wasHeld) ready = Time.time + Rest;                    // just picked up: do not grab something at once
        wasHeld = Held;
        if (!Held) { Leave(); if (Carried) PutBack(); return; }
        if (!level.IsNow(task) || Time.time < ready) { Leave(); return; }
        if (!Carried)
        {
            var s = Stay(seedlings, TouchSeedling, LiftTime);
            if (at) at.localPosition = rest[at] + Vector3.up * (Rise * Mathf.SmoothStep(0f, 1f, held / LiftTime));
            if (s) Lift(s);
            return;
        }
        var pot = Stay(pots, TouchPot, PlantTime);
        if (!pot) return;
        if (!full[pot]) { Plant(pot); return; }
        if (Time.time > nextWarning) { nextWarning = Time.time + 5f; level.Wrong("Wrong_PotFull", LastHand); }
    }
    // The place under the tip, once the tip has stayed there long enough. It lets go a little later than it takes hold, so it does not jump between neighbours.
    // sekop harus diem bentar dulu baru jalan
    Transform Stay(IEnumerable<Transform> all, float touch, float time)
    {
        if (at && Vector3.Distance(Where(at), tip.position) > touch * 1.5f) Leave();
        if (!at)
        {
            float near = touch;
            foreach (var t in all) { float d = Vector3.Distance(Where(t), tip.position); if (d < near) { near = d; at = t; } }
            held = 0f;
            return null;
        }
        held += Time.deltaTime;
        return held >= time ? at : null;
    }
    // posisi asli bibit atau pot
    Vector3 Where(Transform t) => rest.TryGetValue(t, out var p) && !Carried ? t.parent.TransformPoint(p) : t.position;      // not where it has risen to
    // sekop pergi, bibitnya turun lagi
    void Leave()
    {
        if (at && !Carried && rest.TryGetValue(at, out var p)) at.localPosition = p;
        at = null; held = 0f;
    }

    // bibit keangkat, jadi child-nya ujung sekop
    void Lift(Transform s)
    {
        at = null; held = 0f; Carried = s; tray = s.parent; cameFrom = rest[s]; cameTurn = s.localRotation;
        seedlings.Remove(s);
        s.SetParent(tip, true);
        Haptics.Tick(LastHand);
        if (level.sfx) level.sfx.PlayOneShot(level.clickClip);
        StartCoroutine(Glide(s, Vector3.up * 0.015f, 0.2f));
    }
    // sekop dilepas, bibitnya balik ke tray
    void PutBack()
    {
        var s = Carried; Carried = null;
        s.SetParent(tray, true); s.localRotation = cameTurn; seedlings.Add(s);
        StartCoroutine(Glide(s, cameFrom, 0.4f));
    }
    // buat nanem bibit ke pot, 3 pot selesai
    void Plant(Transform pot)
    {
        var s = Carried; at = null; held = 0f; Carried = null; full[pot] = true; Planted++; ready = Time.time + Rest;
        s.SetParent(pot, true); s.rotation = pot.rotation;
        StartCoroutine(Settle(s));
        level.Right(LastHand);
        if (Planted == 1) NurseryVoice.Say("Repot_One"); else if (Planted == 2) NurseryVoice.Say("Repot_Two");
        else { StartCoroutine(Thrive()); level.TaskDone(task, "Right_Repot", "Intro_Doctor"); }
    }

    // buat geser bibit pelan-pelan
    static IEnumerator Glide(Transform s, Vector3 to, float time)
    {
        var parent = s.parent; var from = s.localPosition;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { if (s.parent != parent) yield break; s.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        if (s.parent == parent) s.localPosition = to;
    }
    // bibit masuk pot terus tumbuh dikit
    IEnumerator Settle(Transform s) { yield return Glide(s, Vector3.zero, 0.25f); yield return Grow(s, 1.35f, 1.5f); }      // room to grow
    // sisa bibit di tray ikut tumbuh karena udah lega
    IEnumerator Thrive() { yield return new WaitForSeconds(0.8f); foreach (var s in seedlings) StartCoroutine(Grow(s, 1.18f, 2f)); }
    // buat animasi bibit jadi gede
    static IEnumerator Grow(Transform s, float by, float time)
    {
        var from = s.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { s.localScale = from * Mathf.Lerp(1f, by, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        s.localScale = from * by;
    }
}
