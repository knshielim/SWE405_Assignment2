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
    public AudioSource fillSound;            // optional, plays while filling
    public AudioClip fullClip;               // optional "ding" when full

    [Header("Pouring")]
    public Transform spout;                  // tip of the spout
    public float pourAngle = 45f;            // tilt needed to pour
    public ParticleSystem pourParticles;
    public AudioSource pourSound;            // looping
    public float reach = 1.5f, radius = 0.12f;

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

    void Update()
    {
        // Fill sound while the hose is over the opening
        if (fillSound)
        {
            bool filling = Time.time - lastFillTime < 0.15f && !IsFull;
            if (filling && !fillSound.isPlaying) fillSound.Play();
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
                var plant = hit.collider.GetComponentInParent<PlantGrowth>();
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
