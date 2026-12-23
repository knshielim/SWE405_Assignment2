using System.Collections;
using TMPro;
using UnityEngine;

// Press the button (XR Simple Interactable / poke button -> PlayTimelapse) to fast-forward 7 "days".
// Sun bed plants grow fully, shade bed plants only a little.
public class SunShadeTimelapse : MonoBehaviour
{
    public PlantGrowth[] sunPlants, shadePlants;
    public float shadeGrowthFactor = 0.3f;
    public float duration = 6f;
    public TMP_Text dayCounter;
    public Light growLight;
    public AudioSource tickSound;
    bool running;

    public void PlayTimelapse() { if (!running) StartCoroutine(Run()); }

    IEnumerator Run()
    {
        running = true;
        foreach (var p in sunPlants) p.ResetGrowth();
        foreach (var p in shadePlants) p.ResetGrowth();
        if (growLight) growLight.enabled = true;
        float t = 0; int lastDay = -1;
        while (t < duration)
        {
            float step = Time.deltaTime / duration;
            foreach (var p in sunPlants) p.Grow(step);
            foreach (var p in shadePlants) p.Grow(step * shadeGrowthFactor);
            int day = Mathf.FloorToInt(t / duration * 7) + 1;
            if (day != lastDay) { lastDay = day; if (dayCounter) dayCounter.text = "Day " + day; if (tickSound) tickSound.Play(); }
            t += Time.deltaTime;
            yield return null;
        }
        if (dayCounter) dayCounter.text = "Day 7\n<size=55%>Compare the plants</size>";
        if (TaskTracker.Instance) TaskTracker.Instance.Complete("sunshade");
        running = false;
    }
}
