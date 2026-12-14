using TMPro;
using UnityEngine;

// One floating world-space panel that moves next to whatever the player selects.
public class InfoPanel : MonoBehaviour
{
    public static InfoPanel Instance { get; private set; }
    public TMP_Text titleText, bodyText;
    public Transform playerHead;            // Main Camera
    public float heightOffset = 0.35f;

    void Awake() { Instance = this; gameObject.SetActive(false); }

    public void Show(string title, string body, Transform anchor)
    {
        titleText.text = title;
        bodyText.text = body;
        transform.position = anchor.position + Vector3.up * heightOffset;
        if (playerHead)
        {
            Vector3 look = transform.position - playerHead.position; look.y = 0;
            if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);
        }
        gameObject.SetActive(true);
    }

    public void Hide() { gameObject.SetActive(false); }
}
