using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// The level system for the whole greenhouse. Put ONE in the hub.
// Wings are unlocked in list order: completing a wing opens the next one.
// Wing A: add GreenhouseProgress.CompleteWing("A") to its quiz's On Passed event (Inspector, no code change).
public class GreenhouseProgress : MonoBehaviour
{
    public enum State { Locked, Open, Complete }

    [System.Serializable]
    public class Wing
    {
        public string id = "A";
        public string displayName = "Photosynthesis Lab";
        public State state = State.Locked;
        public int score = -1;      // -1 = no score reported
        public int maxScore = 5;
    }

    public static GreenhouseProgress Instance { get; private set; }

    public List<Wing> wings = new List<Wing>
    {
        new Wing { id = "A", displayName = "Photosynthesis Lab",    state = State.Open },
        new Wing { id = "B", displayName = "Flower & Pollination" },
        new Wing { id = "C", displayName = "Seed & Growth Nursery" },
    };

    public UnityEvent<string> onWingUnlocked;    // wing id
    public UnityEvent<string> onWingCompleted;   // wing id
    public UnityEvent onAllComplete;

    public event System.Action Changed;          // for scripts (gates, map board, certificate)

    void Awake()
    {
        if (Instance && Instance != this) { Debug.LogWarning("Two GreenhouseProgress in the scene; keeping the first.", this); Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public Wing Get(string id) => wings.Find(w => w.id == id);
    public State StateOf(string id) { var w = Get(id); return w == null ? State.Locked : w.state; }
    public bool AllComplete => wings.TrueForAll(w => w.state == State.Complete);

    // Static helpers so UnityEvents and other wings can call it safely even if the hub isn't loaded.
    public static void Complete(string id) { if (Instance) Instance.CompleteWing(id); }

    public void CompleteWing(string id) => CompleteWing(id, -1);

    public void CompleteWing(string id, int score)
    {
        int i = wings.FindIndex(w => w.id == id);
        if (i < 0) { Debug.LogWarning("Unknown wing id: " + id, this); return; }
        var wing = wings[i];
        if (wing.state == State.Complete) return;

        wing.state = State.Complete;
        if (score >= 0) wing.score = score;
        onWingCompleted.Invoke(id);

        if (i + 1 < wings.Count && wings[i + 1].state == State.Locked)
        {
            wings[i + 1].state = State.Open;
            onWingUnlocked.Invoke(wings[i + 1].id);
        }

        Changed?.Invoke();
        if (AllComplete) onAllComplete.Invoke();
    }

    // Testing in the Editor: right-click the component header.
    [ContextMenu("Test: Complete next open wing")]
    void TestCompleteNext()
    {
        var w = wings.Find(x => x.state == State.Open);
        if (w != null) CompleteWing(w.id, w.maxScore);
    }
}
