using UnityEngine;

// Remembers how Wing B looked before "Bloom Lab > 1f. Match Items To Wing C", so "1g" can put it back.
// Does nothing while the game runs.
public class BloomOldLook : MonoBehaviour
{
    [System.Serializable] public class Swap { public Renderer renderer; public Material[] materials; }

    public Swap[] swaps;                    // things that only got new materials
    public Renderer[] hidden;               // old items that were switched off
    public GameObject[] added;              // the new low poly items

    public LabelSocketChecker labels;
    public Renderer[] indicators;
    public Color emptyColor;
    public PollenCarrier bee;
    public Renderer[] beeGlow;

    public Light sun;
    public Color sunColor;
    public float sunIntensity, sunShadow;
    public Quaternion sunTurn;
    public Material sky;
    public UnityEngine.Rendering.AmbientMode ambientMode;
    public Color ambientSky, ambientEquator, ambientGround, fogColor;
    public float ambientIntensity, fogDensity;
    public bool fog;
    public FogMode fogMode;
}
