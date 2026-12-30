using UnityEngine;

// The petals that rain down after a quiz stay on the floor instead of sinking through it.
// A petal that reaches the floor is swapped for one that lies still. When there are very many, the oldest ones make room.
public class BloomFallenPetals : MonoBehaviour
{
    const int Most = 400;
    const float MeshBelow = 0.2f;            // how far the petal model reaches below its middle, for a petal of size 1

    ParticleSystem falling, lying;
    ParticleSystem.Particle[] petals;
    float floor;

    // Added by BloomLevel when the game starts
    public static void Add(ParticleSystem falling, float floor)
    {
        var lying = Instantiate(falling, falling.transform.parent);
        lying.name = "Petals On The Floor";
        lying.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var emission = lying.emission; emission.enabled = false;
        var shape = lying.shape; shape.enabled = false;
        var noise = lying.noise; noise.enabled = false;
        var turning = lying.rotationOverLifetime; turning.enabled = false;
        var main = lying.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f; main.startSpeed = 0f;
        main.maxParticles = Most;
        main.ringBufferMode = ParticleSystemRingBufferMode.PauseUntilReplaced;

        main = falling.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var me = falling.gameObject.AddComponent<BloomFallenPetals>();
        me.falling = falling; me.lying = lying; me.floor = floor;
        me.petals = new ParticleSystem.Particle[main.maxParticles];
    }

    void LateUpdate()
    {
        int n = falling.GetParticles(petals);
        bool landed = false;
        for (int i = 0; i < n; i++)
        {
            float size = petals[i].startSize, rest = floor + MeshBelow * size + 0.003f;
            var at = petals[i].position;
            if (at.y > rest) continue;
            at.y = rest;
            lying.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = Vector3.zero, startSize = size, startLifetime = 60f,
                rotation3D = new Vector3(0f, Random.Range(0f, 360f), 0f)
            }, 1);
            petals[i].remainingLifetime = -1f;
            landed = true;
        }
        if (landed) falling.SetParticles(petals, n);
    }
}
