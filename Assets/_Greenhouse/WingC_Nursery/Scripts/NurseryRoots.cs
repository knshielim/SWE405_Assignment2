using UnityEngine;
using UnityEngine.Rendering;

// The roots in the soil tank. The whole root system is one mesh, sorted from the first root to the last,
// so growing is only drawing more of it: one draw call and no new objects while it grows.
// ini akar di dalem tangki
public class NurseryRoots : MonoBehaviour
{
    public float[] times;              // when each piece appears (0..1), sorted
    public int indicesPerPiece = 24;
    public float speed = 0.12f;        // growth per second

    Mesh mesh;
    float shown, goal;

    // awalnya akarnya belum keliatan
    void Awake() { mesh = GetComponent<MeshFilter>().mesh; Show(0f); }

    // buat nentuin akarnya mau tumbuh sampe mana
    public void GrowTo(float amount) { goal = amount; }

    // akarnya manjang pelan-pelan
    void Update()
    {
        if (Mathf.Approximately(shown, goal)) return;
        Show(Mathf.MoveTowards(shown, goal, speed * Time.deltaTime));
    }

    // buat nampilin akar sebanyak amount
    void Show(float amount)
    {
        shown = amount;
        int n = System.Array.BinarySearch(times, amount);
        if (n < 0) n = ~n;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * indicesPerPiece), MeshUpdateFlags.DontRecalculateBounds);
    }
}
