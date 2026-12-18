using System.Collections;
using UnityEngine;

// A black fade in front of the player's eyes (for time travel).
// Setup: a Quad as a child of Main Camera at (0, 0, 0.15), scale (1, 1, 1),
// material URP/Unlit, Surface Type Transparent, colour black. Collider removed. Add this script to the Quad.
[RequireComponent(typeof(Renderer))]
public class ScreenFade : MonoBehaviour
{
    public static ScreenFade Instance { get; private set; }
    public Color color = Color.black;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Renderer rend;
    MaterialPropertyBlock block;

    void Awake()
    {
        Instance = this;
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        Set(0f);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public IEnumerator FadeTo(float alpha, float time)
    {
        rend.GetPropertyBlock(block);
        float start = block.isEmpty ? 0f : block.GetColor(BaseColor).a;
        for (float t = 0; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, time))
        {
            Set(Mathf.Lerp(start, alpha, t));
            yield return null;
        }
        Set(alpha);
    }

    void Set(float a)
    {
        rend.enabled = a > 0.001f;
        var c = color; c.a = a;
        rend.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        rend.SetPropertyBlock(block);
    }
}
