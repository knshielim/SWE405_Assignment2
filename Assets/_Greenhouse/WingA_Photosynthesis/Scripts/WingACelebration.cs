using System.Collections;
using UnityEngine;

// A small celebration when a Wing A level check is passed: a burst of leaves and petals above the quiz board and a
// happy sound. After the final quiz it is bigger, and every seedling and plant in the wing gives a little bounce.
public class WingACelebration : MonoBehaviour
{
    public ParticleSystem leaves;
    public AudioSource sfx;
    public AudioClip clip;
    public Transform[] plants;          // optional: bounce at the end

    public void Play(int level)
    {
        bool final = level >= 3;
        if (leaves)
        {
            var main = leaves.main;
            main.startSpeed = final ? new ParticleSystem.MinMaxCurve(2f, 4.5f) : new ParticleSystem.MinMaxCurve(1.5f, 3f);
            leaves.Emit(final ? 420 : 160);
        }
        if (sfx && clip) sfx.PlayOneShot(clip);
        if (final) foreach (var p in plants) if (p) StartCoroutine(Bounce(p));
    }

    IEnumerator Bounce(Transform p)
    {
        var s = p.localScale;
        yield return new WaitForSeconds(Random.Range(0f, 0.6f));
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            p.localScale = s * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        p.localScale = s;
    }

    [ContextMenu("Test: Level celebration")] void T1() => Play(1);
    [ContextMenu("Test: Final celebration")] void T3() => Play(3);
}
