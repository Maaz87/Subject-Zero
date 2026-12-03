using UnityEngine;

/// <summary>
/// A trigger zone that saves the game once when the player first walks into it.
/// Put it on an empty object with a Box Collider (Is Trigger ticked), at each area entrance.
/// Give every checkpoint a different id.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    public string id = "checkpoint-1";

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
        used = true;
        SaveSystem.Save(id);
        noticeTimer = 2.5f;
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
