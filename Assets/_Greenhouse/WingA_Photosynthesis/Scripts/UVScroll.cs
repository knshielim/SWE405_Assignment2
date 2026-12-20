using UnityEngine;

// Scrolls a material's texture to fake flowing water in a pipe.
// Only moves while this component is enabled, and continues from where it stopped
// (the factory switches it on at the "Water in" step).
// Works on the object itself or, if it has no Renderer, on the first child that has one.
public class UVScroll : MonoBehaviour
{
    public Vector2 speed = new Vector2(0, 0.5f);
    Material mat;
    Vector2 offset;

    void Awake()
    {
        var r = GetComponent<Renderer>();
        if (!r) r = GetComponentInChildren<Renderer>();
        if (r) mat = r.material;
        else Debug.LogWarning($"UVScroll on \"{name}\" has no Renderer on it or its children.", this);
    }

    void Update()
    {
        if (!mat) return;
        offset += speed * Time.deltaTime;
        mat.SetTextureOffset("_BaseMap", offset);
    }
}
