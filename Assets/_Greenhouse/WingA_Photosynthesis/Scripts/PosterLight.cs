using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A colour on the rainbow of the "Why are leaves green?" poster. Press it: a beam of that colour runs to the leaf.
// Red and blue stop there (absorbed), green bounces on to the eye (reflected). Can be pressed again to watch it again.
public class PosterLight : MonoBehaviour
{
    public PosterGame game;
    public XRBaseInteractable button;
    public Transform[] beams;                // one after the other; each starts at its pivot and grows along its X axis
    public GameObject arrowHead;
    public GameObject[] results;             // the label (and for green the eye), shown when the light has arrived
    public float secondsPerBeam = 0.55f;
    bool seen, running;

    void Awake()
    {
        if (button) button.selectEntered.AddListener(_ => Press());
        Hide(true);
    }

    void Hide(bool all)
    {
        foreach (var b in beams) b.gameObject.SetActive(false);
        if (arrowHead) arrowHead.SetActive(false);
        if (all) foreach (var r in results) r.SetActive(false);
    }

    public void Press()
    {
        if (running) return;
        if (game) game.Press();
        StartCoroutine(Shine());
    }

    IEnumerator Shine()
    {
        running = true;
        Hide(false);
        foreach (var b in beams)
        {
            b.localScale = new Vector3(0f, 1f, 1f);
            b.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / secondsPerBeam) { b.localScale = new Vector3(t, 1f, 1f); yield return null; }
            b.localScale = Vector3.one;
        }
        if (arrowHead) arrowHead.SetActive(true);
        if (!seen)
        {
            seen = true;
            foreach (var r in results) StartCoroutine(Pop(r.transform));
            if (game) game.StepDone();
        }
        running = false;
    }

    static IEnumerator Pop(Transform r)
    {
        var size = r.localScale;
        r.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f) { float b = t - 1f; r.localScale = size * Mathf.Max(0.01f, 1f + 2.7f * b * b * b + 1.7f * b * b); yield return null; }
        r.localScale = size;
    }
}
