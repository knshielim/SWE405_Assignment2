using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Every spoken line of Level 3: the text for the caption and the voice clip.
// A line without a clip still shows its caption, so the level works before the narration is recorded.
// Clips are found by name (Chlorova > Wing C > 5 Link Voice Clips). Uses Wing A's Narration, so two voices never overlap.
public class NurseryVoice : MonoBehaviour
{
    [System.Serializable]
    public class Line { public string id; [TextArea] public string text; public AudioClip clip; }

    public static NurseryVoice Instance { get; private set; }

    public List<Line> lines = new List<Line>();
    public AudioSource source;

    [Header("Caption that follows the player")]
    public Transform caption;
    public CanvasGroup captionGroup;
    public TMP_Text captionText;
    public UnityEngine.UI.Image captionBar;
    public Color normalColor = new Color32(0x7C, 0xC2, 0x5E, 0xFF), wrongColor = new Color32(0xE8, 0x8A, 0x3C, 0xFF);
    public float distance = 1.6f, below = 0.42f;

    readonly Queue<Line> queue = new Queue<Line>();
    Coroutine talking;
    Transform head;
    bool placed;

    public string LastId { get; private set; }
    public bool IsTalking => talking != null;

    void Awake() { Instance = this; captionGroup.alpha = 0f; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Says a line now and forgets anything that was waiting. More ids are said after it.
    public static void Say(params string[] ids) { if (Instance) Instance.SayNow(ids); }

    void SayNow(string[] ids)
    {
        queue.Clear();
        foreach (var id in ids)
        {
            var line = lines.Find(l => l.id == id);
            if (line == null) Debug.LogWarning("Voice line not found: " + id, this); else queue.Enqueue(line);
        }
        if (talking != null) StopCoroutine(talking);
        talking = StartCoroutine(Talk());
    }

    public static float Length(Line l) => l.clip ? l.clip.length : Mathf.Max(2.5f, l.text.Length * 0.055f);

    IEnumerator Talk()
    {
        while (queue.Count > 0)
        {
            var line = queue.Dequeue();
            LastId = line.id;
            captionText.text = line.text;
            captionBar.color = line.id.StartsWith("Wrong") ? wrongColor : normalColor;
            captionGroup.alpha = 1f;
            if (line.clip) Narration.Play(source, line.clip);
            yield return new WaitForSeconds(Length(line) + 0.4f);
        }
        for (float t = 1f; t > 0f; t -= Time.deltaTime * 3f) { captionGroup.alpha = t; yield return null; }
        captionGroup.alpha = 0f;
        talking = null;
    }

    // The caption stays in the room and only slides back in front when the player has clearly turned or walked away.
    void LateUpdate()
    {
        if (!head) { if (!Camera.main) return; head = Camera.main.transform; }
        if (captionGroup.alpha <= 0f) { placed = false; return; }

        Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (flat == Vector3.zero) return;
        Vector3 goal = head.position + flat * distance + Vector3.down * below;
        Vector3 toCaption = Vector3.ProjectOnPlane(caption.position - head.position, Vector3.up);
        bool lost = Vector3.Angle(flat, toCaption) > 22f || Mathf.Abs(toCaption.magnitude - distance) > 0.35f;

        if (!placed) { caption.position = goal; placed = true; }
        else if (lost || moving) { caption.position = Vector3.Lerp(caption.position, goal, 1f - Mathf.Exp(-4f * Time.deltaTime)); moving = Vector3.Distance(caption.position, goal) > 0.05f; }
        caption.rotation = Quaternion.LookRotation(caption.position - head.position);
    }
    bool moving;
}
