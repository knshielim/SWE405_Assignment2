using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Watering can that must be filled first (from the WaterTap's hose), then carried and tilted to pour.
// Pouring uses up the water; water hitting a PlantGrowth plant makes it grow.
public class WateringCan : MonoBehaviour
{
    public static readonly List<WateringCan> All = new List<WateringCan>();

    [Header("Filling")]
    public Transform fillPoint;              // the can's top opening
    public float capacity = 6f;              // seconds of pouring when full
    public float fillRate = 1.5f;            // capacity filled per second under the hose (6 / 1.5 = 4 s to fill)
    public Transform waterLevel;             // optional: a flat disc/cylinder inside the can that rises as it fills
    public float levelEmptyY = 0.02f, levelFullY = 0.15f;   // local Y of that disc when empty / full
    public AudioSource fillSound;            // optional, plays while water runs into the can
    public float fillSoundFrom = 0f;         // skips a quiet beginning of that sound (seconds)
    public AudioClip fullClip;               // optional "ding" when full

    [Header("Pouring")]
    public Transform spout;                  // tip of the spout
    public float pourAngle = 45f;            // tilt needed to pour
    public ParticleSystem pourParticles;
    public AudioSource pourSound;            // looping
    public float reach = 1.5f, radius = 0.12f;
    public float splash = 0.25f;             // a seedling this close to where the water lands is watered

    [Header("Events (e.g. for VoiceHints.MarkDone)")]
    public UnityEvent onFull;
    public UnityEvent onFirstPour;

    float water;
    float lastFillTime = -1f;
    bool saidFull, saidPour;

    public float Fill01 => capacity <= 0 ? 0 : water / capacity;
    public bool IsFull => water >= capacity - 0.001f;

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // water from a hose runs into the can (it also sounds when the can is already full)
    public void Hit() => lastHitTime = Time.time;
    float lastHitTime = -1f;

    public void AddWater(float dt)
    {
        if (IsFull) return;
        water = Mathf.Min(capacity, water + dt * fillRate);
        lastFillTime = Time.time;
        if (IsFull && !saidFull)
        {
            saidFull = true;
            if (fillSound && fullClip) fillSound.PlayOneShot(fullClip);
            onFull.Invoke();
        }
    }

    // The water does not have to hit the small seedling exactly: pouring on the soil next to it counts too.
    static readonly Collider[] around = new Collider[32];
    PlantGrowth Nearest(RaycastHit hit)
    {
        PlantGrowth best = null; float nearest = float.MaxValue;
        int n = Physics.OverlapSphereNonAlloc(hit.point, splash, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var p = around[i].GetComponentInParent<PlantGrowth>();
            if (!p || p.Grown) continue;
            var off = p.transform.position - hit.point; off.y = 0f;
            if (off.sqrMagnitude < nearest) { nearest = off.sqrMagnitude; best = p; }
        }
        return best ? best : hit.collider.GetComponentInParent<PlantGrowth>();
    }

    void Update()
    {
        // Fill sound while the hose is over the opening
        if (fillSound)
        {
            bool filling = Time.time - lastFillTime < 0.15f && !IsFull || lastHitTime >= 0f && Time.time - lastHitTime < 0.15f;
            if (filling && !fillSound.isPlaying) { fillSound.time = fillSoundFrom; fillSound.Play(); }
            else if (!filling && fillSound.isPlaying && fillSound.loop) fillSound.Stop();
        }

        // Pour when tilted and not empty
        bool pouring = Vector3.Angle(transform.up, Vector3.up) > pourAngle && water > 0f;
        if (pourParticles) { if (pouring && !pourParticles.isPlaying) pourParticles.Play(); else if (!pouring && pourParticles.isPlaying) pourParticles.Stop(); }
        if (pourSound) { if (pouring && !pourSound.isPlaying) pourSound.Play(); else if (!pouring) pourSound.Stop(); }

        if (pouring)
        {
            water = Mathf.Max(0f, water - Time.deltaTime);
            if (!saidPour) { saidPour = true; onFirstPour.Invoke(); }

            Vector3 from = spout ? spout.position : transform.position;
            if (Physics.SphereCast(from, radius, Vector3.down, out var hit, reach))
            {
                var plant = Nearest(hit);
                if (plant) plant.Water(Time.deltaTime);
            }
        }

        if (waterLevel)
        {
            var p = waterLevel.localPosition;
            p.y = Mathf.Lerp(levelEmptyY, levelFullY, Fill01);
            waterLevel.localPosition = p;
            waterLevel.gameObject.SetActive(water > 0.01f);
        }
    }
}
