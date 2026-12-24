using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// The progress system for the whole greenhouse. Put ONE in the hub.
// Rules:
//  - Every wing is open from the start; the player picks any wing.
//  - Once the player walks into a wing (see WingGate), they must finish it before they can leave.
//  - When all wings are complete, On All Complete fires (CompletionPopup shows the congratulations).
// Each wing calls GreenhouseProgress.Complete("A"/"B"/"C") when its final task/quiz is done.
public class GreenhouseProgress : MonoBehaviour
{
    [System.Serializable]
    public class Wing
    {
        public string id = "A";
        public string displayName = "Photosynthesis Lab";
        public bool complete;
        public int score = -1;      // -1 = no score reported
    }

    public static GreenhouseProgress Instance { get; private set; }

    public List<Wing> wings = new List<Wing>
    {
        new Wing { id = "A", displayName = "Photosynthesis Lab" },
        new Wing { id = "B", displayName = "Flower & Pollination" },
        new Wing { id = "C", displayName = "Seed & Growth Nursery" },
    };

    public UnityEvent<string> onWingEntered;     // wing id
    public UnityEvent<string> onWingCompleted;   // wing id
    public UnityEvent onAllComplete;

    public event System.Action Changed;          // for scripts (gates, popup)

    // The wing the player is inside and still has to finish (null = free to move).
    public string ActiveWing { get; private set; }

    void Awake()
    {
        if (Instance && Instance != this) { Debug.LogWarning("Two GreenhouseProgress in the scene; keeping the first.", this); Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public Wing Get(string id) => wings.Find(w => w.id == id);
    public bool IsComplete(string id) { var w = Get(id); return w != null && w.complete; }
    public bool AllComplete => wings.TrueForAll(w => w.complete);

    // Safe to call from any wing's UnityEvent, even if the hub isn't loaded.
    public static void Complete(string id) { if (Instance) Instance.CompleteWing(id); }

    public void EnterWing(string id)
    {
        if (IsComplete(id) || ActiveWing == id || Get(id) == null) return;
        if (ActiveWing != null) return;   // already in an unfinished wing: sneaking into another one doesn't switch wings
        ActiveWing = id;
        onWingEntered.Invoke(id);
        Changed?.Invoke();
    }

    public void CompleteWing(string id) => CompleteWing(id, -1);

    public void CompleteWing(string id, int score)
    {
        var wing = Get(id);
        if (wing == null) { Debug.LogWarning("Unknown wing id: " + id, this); return; }
        if (wing.complete) return;

        wing.complete = true;
        if (score >= 0) wing.score = score;
        if (ActiveWing == id) ActiveWing = null;
        onWingCompleted.Invoke(id);
        Changed?.Invoke();
        if (AllComplete) onAllComplete.Invoke();
    }

    // Testing in the Editor (Play mode): right-click the component header.
    [ContextMenu("Test: Enter Wing A")] void TestEnterA() => EnterWing("A");
    [ContextMenu("Test: Enter Wing B")] void TestEnterB() => EnterWing("B");
    [ContextMenu("Test: Enter Wing C")] void TestEnterC() => EnterWing("C");
    [ContextMenu("Test: Complete the wing I'm in (or the next one)")]
    void TestComplete()
    {
        string id = ActiveWing ?? wings.Find(w => !w.complete)?.id;
        if (id != null) CompleteWing(id, 8);
    }
}
