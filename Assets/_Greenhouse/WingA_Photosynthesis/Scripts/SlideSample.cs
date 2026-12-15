using UnityEngine;

// Put on each microscope slide (next to its XR Grab Interactable).
// Holds what the microscope shows when this slide is placed on the stage.
public class SlideSample : MonoBehaviour
{
    public string sampleName = "Leaf surface";
    [TextArea(3, 6)] public string description = "Tiny pores called stomata, each between two guard cells.";
    public Texture2D view;          // the magnified image (round "eyepiece" picture)
    public AudioClip narration;     // optional voice clip
}
