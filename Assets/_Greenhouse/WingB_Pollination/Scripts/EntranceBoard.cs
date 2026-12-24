using System.Collections;
using UnityEngine;

// Put on an empty object on the floor of the wing's doorway, blue arrow (Z) pointing INTO the wing.
// When the player's head comes inside, the task board pops up in front of them and stays there.
// It keeps turning to face the player, so it can be read from anywhere in the wing.
public class EntranceBoard : MonoBehaviour
{
    public GameObject board;                 // hidden at start
    [Tooltip("Width and depth of the wing in metres, measured from the doorway.")]
    public Vector2 wingSize = new Vector2(12f, 20f);
    public float popTime = 0.4f;

    [Tooltip("Stops turning when the player is closer than this, so it doesn't spin as they walk past.")]
    public float minTurnDistance = 1f;

    Transform head;
    bool shown;

    void Awake() { if (board) board.SetActive(false); }

    void Update()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        if (!head || !board) return;

        if (shown) { FacePlayer(5f * Time.deltaTime); return; }

        var p = transform.InverseTransformPoint(head.position);
        if (Mathf.Abs(p.x) > wingSize.x * 0.5f || p.z < 0.2f || p.z > wingSize.y) return;

        shown = true;
        board.SetActive(true);
        FacePlayer(1f);
        StartCoroutine(Pop());
    }

    void FacePlayer(float amount)
    {
        var look = board.transform.position - head.position;
        look.y = 0f;
        if (look.magnitude < minTurnDistance) return;
        board.transform.rotation = Quaternion.Slerp(board.transform.rotation, Quaternion.LookRotation(look), amount);
    }

    IEnumerator Pop()
    {
        var t = board.transform;
        var full = t.localScale;
        for (float k = 0f; k < 1f; k += Time.deltaTime / Mathf.Max(0.01f, popTime))
        {
            t.localScale = full * Mathf.SmoothStep(0.2f, 1f, k);
            yield return null;
        }
        t.localScale = full;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, 1.5f, wingSize.y * 0.5f), new Vector3(wingSize.x, 3f, wingSize.y));
    }
}
