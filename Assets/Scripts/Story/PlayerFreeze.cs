using UnityEngine;

/// <summary>Turns the player's walking and looking off and on (flashes, endings). Logic only.</summary>
public static class PlayerFreeze
{
    public static void Set(bool frozen)
    {
        var m = Object.FindFirstObjectByType<PlayerMove>(); if (m != null) m.moveEnabled = !frozen;
        var l = Object.FindFirstObjectByType<PlayerLook>(); if (l != null) l.lookEnabled = !frozen;
    }
}
