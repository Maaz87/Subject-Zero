using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A trigger zone that saves the game once when the player first walks into it.
/// Put it on an empty object with a Box Collider (Is Trigger ticked), at each area entrance.
/// Give every checkpoint a different id.
/// It can also be saved from any UnityEvent (for example PowerEvent > On Restored > Checkpoint.SaveNow).
/// The "Checkpoint" notice is shown on the Canvas HUD (HUDPanel); On Saved lets you add more in the Inspector.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    public string id = "checkpoint-1";
    [Tooltip("Text shown on the HUD when this checkpoint saves.")]
    public string notice = "Checkpoint";
    [Tooltip("Anything else to do when this checkpoint saves (sound, light...).")]
    public UnityEvent onSaved;

    bool used;
    float noticeTimer;
    GUIStyle style;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        SaveNow();
    }

    /// <summary>Saves once (the first time only). Call it from a trigger or any UnityEvent.</summary>
    public void SaveNow()
    {
        if (used) return;
        used = true;
        SaveSystem.Save(id);
        if (HUDPanel.Instance != null) HUDPanel.Instance.ShowNotice(notice);
        else noticeTimer = 2.5f;   // fallback if the Canvas HUD is missing
        onSaved?.Invoke();
    }

    void Update()
    {
        if (noticeTimer > 0f) noticeTimer -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (noticeTimer <= 0f) return;
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 16 };
        GUI.Label(new Rect(Screen.width - 330f, 30f, 300f, 30f), "Checkpoint", style);
    }
}
