using UnityEngine;
// Scrolls a material's texture to fake flowing water in the pipe / moving conveyor belt.
public class UVScroll : MonoBehaviour
{
    public Vector2 speed = new Vector2(0, 0.5f);
    Material mat;
    void Awake() { mat = GetComponent<Renderer>().material; }
    void Update() { mat.SetTextureOffset("_BaseMap", Time.time * speed); }
}
