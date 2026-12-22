using UnityEngine;

/// <summary>
/// Small shared facts about the player that enemies and menus need to read. Static, so it needs no object.
/// HidingSpot writes the hiding values. Enemies read them.
/// </summary>
public static class PlayerState
{
    /// <summary>True while the player is inside a locker or other hiding spot.</summary>
    public static bool IsHidden;

    /// <summary>The hiding spot the player is in (null when not hiding).</summary>
    public static HidingSpot CurrentSpot;

    /// <summary>Time.time when the player last went into a hiding spot.</summary>
    public static float HideTime = -100f;

    /// <summary>True while the document reader or the inventory is open (the pause menu ignores Esc then).</summary>
    public static bool UIOpen
    {
        get
        {
            if (ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen) return true;
            if (InventoryPanel.Instance != null && InventoryPanel.Instance.IsOpen) return true;
            if (GameMenu.Instance != null && (GameMenu.Instance.IsOpen || GameMenu.Instance.ClosedFrame == Time.frameCount)) return true;
            if (CodePanel.Instance != null && (CodePanel.Instance.IsOpen || CodePanel.Instance.ClosedFrame == Time.frameCount)) return true;
            return false;
        }
    }

    /// <summary>Called when hiding ends, or when a scene restarts after being caught.</summary>
    public static void ClearHiding()
    {
        IsHidden = false;
        CurrentSpot = null;
    }
}
