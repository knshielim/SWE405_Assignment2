using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// The clipboard of the pondweed experiment. Click it and a large sheet with the live readings and the expected
// results opens above the table. Click the clipboard again, press Close or walk away and the sheet closes.
[RequireComponent(typeof(XRSimpleInteractable))]
public class ClipboardView : MonoBehaviour
{
    public LampBubbles experiment;
    public GameObject sheet;
    public Button close;
    public TMP_Text lamp, distance, valve, bubbles;
    public Image[] rows;                         // one per distance in the table; the nearest one is highlighted
    public Color rowColour = new Color(0.62f, 0.78f, 0.45f, 0.6f);
    public float closesBeyond = 2.6f;            // metres
    public AudioSource sfx;
    public AudioClip paper;

    float size = 1f, shown;
    bool open;

    void Awake()
    {
        size = sheet.transform.localScale.x;
        sheet.SetActive(false);
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => Show(!open));
        if (close) close.onClick.AddListener(() => Show(false));
    }

    public void Show(bool on)
    {
        if (on == open) return;
        open = on;
        if (sfx && paper) sfx.PlayOneShot(paper);
        if (!on) return;
        sheet.SetActive(true);
        if (!Camera.main) return;
        var look = sheet.transform.position - Camera.main.transform.position; look.y = 0f;
        if (look.sqrMagnitude > 0.01f) sheet.transform.rotation = Quaternion.LookRotation(look);
    }

    void Update()
    {
        if (open && Camera.main)
        {
            var away = Camera.main.transform.position - transform.position; away.y = 0f;
            if (away.magnitude > closesBeyond) Show(false);
        }
        if (!sheet.activeSelf) return;

        shown = Mathf.MoveTowards(shown, open ? 1f : 0f, Time.deltaTime / 0.18f);
        sheet.transform.localScale = Vector3.one * (size * Mathf.SmoothStep(0.05f, 1f, shown));
        if (!open && shown <= 0f) { sheet.SetActive(false); return; }

        float cm = experiment.DistanceCm;
        lamp.text = experiment.lampOn ? "On, " + experiment.LightName.ToLower() + " light" : "Off";
        distance.text = Mathf.RoundToInt(cm) + " cm";
        valve.text = Mathf.RoundToInt(experiment.co2Level * 100f) + "% open";
        bubbles.text = Mathf.RoundToInt(experiment.BubblesPerMinute).ToString();

        int nearest = 0;
        for (int i = 1; i < rows.Length; i++)
            if (Mathf.Abs(experiment.distancesCm[i] - cm) < Mathf.Abs(experiment.distancesCm[nearest] - cm)) nearest = i;
        for (int i = 0; i < rows.Length; i++) rows[i].color = i == nearest ? rowColour : Color.clear;
    }
}
