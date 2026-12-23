using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Watches the world state and announces objective changes (the HUD shows the banner).
/// Hints: if the objective has not changed for HintAfter seconds of play, the journal shows its hint.
/// </summary>
public class ObjectiveTracker : MonoBehaviour
{
    public static ObjectiveTracker Instance { get; private set; }
    public const float HintAfter = 240f;

    /// <summary>(objective, completedPrevious). Fired when the current objective changes, and once on entering a wing.</summary>
    public static event Action<Objective, bool> Changed;

    public int CurrentIndex { get; private set; } = -1;
    public Objective Current => CurrentIndex >= 0 ? Objectives.All[CurrentIndex] : null;
    float since;
    float poll;
    bool announceOnEnter;

    /// <summary>Seconds of play since the current objective became current.</summary>
    public float SinceChange => GameSession.PlayTime - since;

    public bool HintDue => GameSession.PlayTime - since > HintAfter && SubjectZeroSettings.Hints;

    void Awake() { Instance = this; SceneManager.sceneLoaded += (s, m) => { if (m == LoadSceneMode.Single) announceOnEnter = true; }; }

    void Update()
    {
        if (!GameSession.InGameplay) return;
        poll -= Time.unscaledDeltaTime;
        if (poll > 0f && !announceOnEnter) return;
        poll = 0.4f;
        var w = WorldState.Capture();
        int idx = Objectives.CurrentIndex(w);
        if (idx != CurrentIndex)
        {
            bool advanced = CurrentIndex >= 0 && idx > CurrentIndex;
            CurrentIndex = idx;
            since = GameSession.PlayTime;
            announceOnEnter = false;
            Changed?.Invoke(Current, advanced);
        }
        else if (announceOnEnter)
        {
            announceOnEnter = false;
            Changed?.Invoke(Current, false);
        }
    }

    /// <summary>The map marker for the current objective in the open wing, if one of its named objects is here.</summary>
    public static Transform MarkerInScene()
    {
        var o = Instance != null ? Instance.Current : null;
        if (o == null) return null;
        foreach (var n in o.markers)
        {
            var go = GameObject.Find(n);
            if (go != null) return go.transform;
        }
        return null;
    }
}
