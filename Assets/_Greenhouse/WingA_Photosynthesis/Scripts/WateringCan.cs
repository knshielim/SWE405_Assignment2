using UnityEngine;

// On the grabbable watering can. Tilt it to pour: water particles play and any PlantGrowth under the spout gets watered.
public class WateringCan : MonoBehaviour
{
    public Transform spout;
    public ParticleSystem water;
    public AudioSource pourSound;
    public float pourAngle = 45f;           // degrees from upright
    public float reach = 1.5f;

    void Update()
    {
        bool pouring = Vector3.Angle(transform.up, Vector3.up) > pourAngle;
        if (pouring && !water.isPlaying) { water.Play(); if (pourSound) pourSound.Play(); }
        if (!pouring && water.isPlaying) { water.Stop(); if (pourSound) pourSound.Stop(); }

        if (pouring && Physics.SphereCast(spout.position, 0.08f, Vector3.down, out var hit, reach))
        {
            var plant = hit.collider.GetComponentInParent<PlantGrowth>();
            if (plant) plant.Water(Time.deltaTime);
        }
    }
}
