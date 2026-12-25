using UnityEngine;

// Keeps the wing gates safe while the wings are still being merged into one scene.
// A wing's gate only locks the player in if something in the scene can finish that wing
// (Wing A: QuizManager, Wing B: BloomQuiz, Wing C: NurseryLevel). Otherwise the gate stays open,
// so nobody gets stuck in a wing that can't be finished yet. Once a wing's level is in the scene,
// its gate works by itself.
[DefaultExecutionOrder(-50)]
public class WingProgressGuard : MonoBehaviour
{
    void Awake()
    {
        foreach (var gate in FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (CanFinish(gate.wingId)) continue;
            gate.enabled = false;
            Debug.Log("[Greenhouse] Wing " + gate.wingId + " has no level in this scene yet, so its gate stays open.", gate);
        }
    }

    public static bool CanFinish(string id)
    {
        switch (id)
        {
            case "A": return FindFirstObjectByType<QuizManager>(FindObjectsInactive.Include);
            case "B": return FindFirstObjectByType<BloomQuiz>(FindObjectsInactive.Include);
            case "C": return FindFirstObjectByType<NurseryLevel>(FindObjectsInactive.Include);
            default: return true;
        }
    }
}
