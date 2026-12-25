using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A card that covers a fact on a poster. With answers on it: the right one opens the card, the wrong one turns grey.
// Its pivot is the top edge, so it swings up and away.
public class PosterFlap : MonoBehaviour
{
    public PosterGame game;
    public XRBaseInteractable right, wrong;      // empty on a card without a question
    public Renderer wrongButton;
    public Material usedMaterial;
    public float openTime = 0.7f;
    public bool IsOpen { get; private set; }
    Coroutine shake;

    void Awake()
    {
        if (right) right.selectEntered.AddListener(_ => Right());
        if (wrong) wrong.selectEntered.AddListener(_ => Wrong());
    }

    public void Right()
    {
        if (IsOpen) return;
        Open();
        if (game) game.StepDone();
    }

    public void Wrong()
    {
        if (IsOpen || !wrong || !wrong.enabled) return;
        wrong.enabled = false;
        if (wrongButton && usedMaterial) wrongButton.sharedMaterial = usedMaterial;
        if (game) game.Wrong();
        if (isActiveAndEnabled) shake = StartCoroutine(Shake());
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (shake != null) StopCoroutine(shake);
        if (right) right.enabled = false;
        if (wrong) wrong.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        StartCoroutine(Swing());
    }

    IEnumerator Swing()
    {
        var turn = transform.localRotation; var size = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            float k = t * t;
            transform.localRotation = turn * Quaternion.Euler(k * 95f, 0f, 0f);      // the bottom edge comes towards the player
            transform.localScale = size * (1f - 0.6f * k);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    IEnumerator Shake()
    {
        var home = transform.localPosition;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            transform.localPosition = home + Vector3.right * (Mathf.Sin(t * 55f) * 0.012f * (1f - t / 0.35f));
            yield return null;
        }
        transform.localPosition = home;
        shake = null;
    }
}
