using System.Collections;
using TMPro;
using UnityEngine;

// The big demonstration model in front of the player in an assembly room.
// Starts as see-through "ghost" layers (spread apart, labelled). Each time the right part goes into
// its slot, that layer turns solid with a little pop and its label turns green.
// When every slot is right, the layers slide together into the finished model.
// Built by Chlorova > Assembly Room > Build Layer Demo.
public class LayerDemo : MonoBehaviour
{
    public AssemblyChecker checker;
    public Transform[] pieces;              // one per slot, same order as the checker's slots (can be empty)
    public TMP_Text[] labels;               // one per slot (optional)
    public Vector3[] assembledPositions;    // local positions when everything is put together
    public Renderer[] alwaysGhost;          // bits of the model that aren't a slot (stay see-through)
    public Material ghostMaterial;
    public float spinSpeed = 8f;            // degrees per second, 0 = no spin
    public float popTime = 0.35f;
    public float closeTime = 1.5f;
    public AudioSource sfx;
    public AudioClip popClip;

    static readonly Color LabelOff = new Color(0.55f, 0.6f, 0.55f), LabelOn = new Color(0.55f, 0.95f, 0.45f);

    Material[][][] originals;               // [piece][renderer][materials]
    Renderer[][] rends;
    Vector3[] explodedPositions, baseScales;
    bool[] solid;
    Transform spinner;

    void Awake()
    {
        int n = pieces.Length;
        originals = new Material[n][][];
        rends = new Renderer[n][];
        explodedPositions = new Vector3[n];
        baseScales = new Vector3[n];
        solid = new bool[n];
        for (int i = 0; i < n; i++)
        {
            if (!pieces[i]) continue;
            rends[i] = pieces[i].GetComponentsInChildren<Renderer>(true);
            originals[i] = new Material[rends[i].Length][];
            for (int r = 0; r < rends[i].Length; r++) originals[i][r] = rends[i][r].sharedMaterials;
            explodedPositions[i] = pieces[i].localPosition;
            baseScales[i] = pieces[i].localScale;
            SetGhost(i, true);
            if (labels != null && i < labels.Length && labels[i]) labels[i].color = LabelOff;
        }
        spinner = transform.Find("Spinner");
        if (ghostMaterial && alwaysGhost != null)
            foreach (var r in alwaysGhost)
            {
                if (!r) continue;
                var m = new Material[r.sharedMaterials.Length];
                for (int k = 0; k < m.Length; k++) m[k] = ghostMaterial;
                r.sharedMaterials = m;
            }
    }

    void OnEnable() { if (checker) { checker.SlotChanged += OnSlot; checker.onComplete.AddListener(OnComplete); } }
    void OnDisable() { if (checker) { checker.SlotChanged -= OnSlot; checker.onComplete.RemoveListener(OnComplete); } }

    void Update()
    {
        if (spinner && spinSpeed != 0) spinner.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.Self);
    }

    void OnSlot(int i, bool right)
    {
        if (i < 0 || i >= pieces.Length || !pieces[i] || solid[i] == right) return;
        solid[i] = right;
        SetGhost(i, !right);
        if (labels != null && i < labels.Length && labels[i])
        {
            labels[i].color = right ? LabelOn : LabelOff;
            labels[i].fontStyle = right ? FontStyles.Bold : FontStyles.Normal;
        }
        if (right)
        {
            StartCoroutine(Pop(pieces[i], baseScales[i]));
            if (sfx && popClip) sfx.PlayOneShot(popClip);
        }
    }

    void OnComplete() { StartCoroutine(Close()); }

    IEnumerator Close()
    {
        if (assembledPositions == null || assembledPositions.Length != pieces.Length) yield break;
        for (float t = 0; t < 1; t += Time.deltaTime / closeTime)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i]) pieces[i].localPosition = Vector3.Lerp(explodedPositions[i], assembledPositions[i], k);
            yield return null;
        }
        // Labels fade away once the model is whole
        if (labels != null) foreach (var l in labels) if (l) l.gameObject.SetActive(false);
    }

    IEnumerator Pop(Transform p, Vector3 s)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / popTime)
        {
            float k = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;   // grows a little then settles
            p.localScale = s * k;
            yield return null;
        }
        p.localScale = s;
    }

    void SetGhost(int i, bool ghost)
    {
        for (int r = 0; r < rends[i].Length; r++)
        {
            if (ghost && ghostMaterial)
            {
                var m = new Material[originals[i][r].Length];
                for (int k = 0; k < m.Length; k++) m[k] = ghostMaterial;
                rends[i][r].sharedMaterials = m;
            }
            else rends[i][r].sharedMaterials = originals[i][r];
        }
    }
}
