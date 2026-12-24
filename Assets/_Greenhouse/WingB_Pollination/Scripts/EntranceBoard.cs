using System.Collections;
using UnityEngine;

// Put on an empty object on the floor of the wing's doorway, blue arrow (Z) pointing INTO the wing.
// When the player comes inside, the task board pops up right in front of their eyes, as tall as a person.
// After a few seconds it glides to its place near the door and stays there, always turning to face the player.
public class EntranceBoard : MonoBehaviour
{
    public GameObject board;                 // hidden at start
    [Tooltip("Width and depth of the wing in metres, measured from the doorway.")]
    public Vector2 wingSize = new Vector2(12f, 20f);

    [Header("Size and place")]
    [Tooltip("Height of the board in metres (1.8 = as tall as a person).")]
    public float boardHeight = 1.8f;
    [Tooltip("Where the board stays, measured from the doorway: right, up, into the wing.")]
    public Vector3 stayPosition = new Vector3(0f, 1.3f, 3.2f);

    [Header("When the player enters")]
    [Tooltip("How far in front of the player's eyes it pops up.")]
    public float popDistance = 2.5f;
    public float popTime = 0.4f;
    [Tooltip("Seconds it waits in front of the player before it glides to its place.")]
    public float holdTime = 6f;
    public float glideTime = 1.2f;

    [Tooltip("Stops turning when the player is closer than this, so it doesn't spin as they walk past.")]
    public float minTurnDistance = 1f;

    Transform head;
    bool shown;

    void Awake()
    {
        if (!board) { Debug.LogWarning("EntranceBoard: no board assigned.", this); return; }
        board.SetActive(false);
        float parentScale = board.transform.parent ? board.transform.parent.lossyScale.y : 1f;
        board.transform.localScale = Vector3.one * (boardHeight / ((RectTransform)board.transform).rect.height / parentScale);
        board.transform.position = transform.TransformPoint(stayPosition);
    }

    void Update()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        if (!head || !board) return;

        if (shown) { FacePlayer(5f * Time.deltaTime); return; }

        var p = transform.InverseTransformPoint(head.position);
        if (Mathf.Abs(p.x) > wingSize.x * 0.5f || p.z < 0.2f || p.z > wingSize.y) return;

        shown = true;
        board.transform.position = InFrontOfPlayer();
        board.SetActive(true);
        FacePlayer(1f);
        StartCoroutine(PopThenGlide());
    }

    Vector3 InFrontOfPlayer()
    {
        var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : transform.forward;
        var p = transform.InverseTransformPoint(head.position + forward * popDistance);
        p.x = Mathf.Clamp(p.x, -wingSize.x * 0.5f + 1.2f, wingSize.x * 0.5f - 1.2f);    // keep it inside the walls
        p.z = Mathf.Clamp(p.z, 1f, wingSize.y - 1f);
        p.y = stayPosition.y;
        return transform.TransformPoint(p);
    }

    void FacePlayer(float amount)
    {
        var look = board.transform.position - head.position;
        look.y = 0f;
        if (look.magnitude < minTurnDistance) return;
        board.transform.rotation = Quaternion.Slerp(board.transform.rotation, Quaternion.LookRotation(look), amount);
    }

    IEnumerator PopThenGlide()
    {
        var t = board.transform;
        var full = t.localScale;
        for (float k = 0f; k < 1f; k += Time.deltaTime / Mathf.Max(0.01f, popTime))
        {
            t.localScale = full * Mathf.SmoothStep(0.2f, 1f, k);
            yield return null;
        }
        t.localScale = full;

        yield return new WaitForSeconds(holdTime);

        var from = t.position;
        var to = transform.TransformPoint(stayPosition);
        for (float k = 0f; k < 1f; k += Time.deltaTime / Mathf.Max(0.01f, glideTime))
        {
            t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
            yield return null;
        }
        t.position = to;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, 1.5f, wingSize.y * 0.5f), new Vector3(wingSize.x, 3f, wingSize.y));
        Gizmos.DrawWireCube(stayPosition, new Vector3(boardHeight * 1.2f, boardHeight, 0.05f));
    }
}
