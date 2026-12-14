using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// Four XR Socket Interactors on the equation wall posts, in equation order.
// Each socket's "Select Entered" and "Select Exited" events -> EquationChecker.Check().
public class EquationChecker : MonoBehaviour
{
    [System.Serializable] public class Slot
    {
        public UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socket;
        public string expectedId;
        public Renderer indicator;          // small light under the post
    }
    public Slot[] slots;
    public Color correct = Color.green, wrong = Color.red, empty = Color.gray;
    public ParticleSystem celebrateVfx;
    public AudioSource sfx; public AudioClip successClip, wrongClip;
    bool solved;

    public void Check()
    {
        int right = 0;
        foreach (var s in slots)
        {
            string id = null;
            if (s.socket.hasSelection)
            {
                var m = s.socket.interactablesSelected[0].transform.GetComponent<Molecule>();
                id = m ? m.moleculeId : "?";
            }
            Color c = id == null ? empty : (id == s.expectedId ? correct : wrong);
            if (id == s.expectedId) right++;
            if (s.indicator) s.indicator.material.SetColor("_BaseColor", c);
            if (id != null && id != s.expectedId && sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        }
        if (!solved && right == slots.Length)
        {
            solved = true;
            if (celebrateVfx) celebrateVfx.Play();
            if (sfx && successClip) sfx.PlayOneShot(successClip);
            if (TaskTracker.Instance) TaskTracker.Instance.Complete("equation");
        }
    }
}
