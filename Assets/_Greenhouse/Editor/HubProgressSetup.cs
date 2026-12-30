#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Chlorova > Hub > Test: finish or enter a wing by hand in Play mode.
// The gates, the wing complete screen and the congratulations are already in the main scene, under "Greenhouse_Progress".
public static class HubProgressSetup
{
    // Play mode: finish a wing by hand, to see the screens (and for report screenshots)
    [MenuItem("Chlorova/Hub/Test/Finish Wing A (Play mode)")] static void TA() => Finish("A", 9);
    [MenuItem("Chlorova/Hub/Test/Finish Wing B (Play mode)")] static void TB() => Finish("B", 7);
    [MenuItem("Chlorova/Hub/Test/Finish Wing C (Play mode)")] static void TC() => Finish("C", 8);
    [MenuItem("Chlorova/Hub/Test/Enter Wing A (Play mode)")] static void EA() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.EnterWing("A"); }
    static void Finish(string id, int score)
    {
        if (!Application.isPlaying || !GreenhouseProgress.Instance) { Debug.LogWarning("Enter Play mode first."); return; }
        GreenhouseProgress.Instance.CompleteWing(id, score);
    }
}
#endif
