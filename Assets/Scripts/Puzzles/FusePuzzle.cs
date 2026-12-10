using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The basement fuse box: three slots that must be filled in the right order (the order is on the
/// reset card in the security office). Wrong order trips the breaker: On Wrong (buzz, sparks),
/// every fuse pops out again after Reset Delay seconds. Right order: On Solved (power returns,
/// the cell door unlocks), remembered as a story flag. On Load Solved runs at scene start if it was
/// solved before (lights on at once, no sound). Wire the events in the Inspector.
/// </summary>
public class FusePuzzle : MonoBehaviour
{
    public const string SolvedFlag = "basement_power";

    public FuseSlot[] correctOrder;
    public float resetDelay = 3f;
    public UnityEvent onInserted;
    public UnityEvent onWrong;
    public UnityEvent onReset;
    public UnityEvent onSolved;
    public UnityEvent onLoadSolved;

    public static bool IsSolved => StoryFlag.IsSet(SolvedFlag);
    public bool Tripped { get; private set; }

    readonly List<FuseSlot> inserted = new List<FuseSlot>();

    void Start()
    {
        if (IsSolved)
        {
            foreach (var s in correctOrder) s.SetFilled(true);
            onLoadSolved?.Invoke();
        }
        else foreach (var s in correctOrder) s.SetFilled(false);
    }

    public void Insert(FuseSlot slot)
    {
        if (Tripped || IsSolved) return;
        slot.SetFilled(true);
        inserted.Add(slot);
        int i = inserted.Count - 1;
        if (correctOrder[i] != slot)
        {
            StartCoroutine(Trip());
            return;
        }
        onInserted?.Invoke();
        if (inserted.Count == correctOrder.Length)
        {
            if (GameState.Instance != null) GameState.Instance.MarkCollected(SolvedFlag);
            onSolved?.Invoke();
        }
    }

    IEnumerator Trip()
    {
        Tripped = true;
        onWrong?.Invoke();
        yield return new WaitForSeconds(resetDelay);
        foreach (var s in inserted) s.SetFilled(false);   // the fuses stay with the player
        inserted.Clear();
        Tripped = false;
        onReset?.Invoke();
    }
}
