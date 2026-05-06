using UnityEngine;

/// <summary>
/// Routes "where is the player?" queries from enemy AI through a single point
/// so skills like "Phantom Dodge" can spoof the answer (returning the
/// last-seen position) while invis is active.
///
/// Enemy code that previously read <c>playerTransform.position</c> directly
/// should call <see cref="ResolvePosition"/> instead, passing the actual
/// player transform as a fallback. When no spoof is active (the common case),
/// this returns <c>fallback.position</c> with zero overhead.
///
/// Spoof state is global static — there's only ever one player in this game.
/// </summary>
public static class PlayerTargetProvider
{
    private static bool    spoofActive;
    private static Vector3 spoofedPosition;

    /// <summary>
    /// Replaces the reported player position with <paramref name="position"/>
    /// until <see cref="ClearSpoof"/> is called.
    /// </summary>
    public static void SetSpoof(Vector3 position)
    {
        spoofActive     = true;
        spoofedPosition = position;
    }

    /// <summary>Restores live player tracking.</summary>
    public static void ClearSpoof()
    {
        spoofActive = false;
    }

    /// <summary>True if a spoofed position is currently being reported.</summary>
    public static bool IsSpoofing => spoofActive;

    /// <summary>
    /// Returns the spoofed position when active, otherwise falls back to the
    /// real player transform. Safe with null fallback (returns Vector3.zero).
    /// </summary>
    public static Vector3 ResolvePosition(Transform fallback)
    {
        if (spoofActive) return spoofedPosition;
        return fallback != null ? fallback.position : Vector3.zero;
    }

    /// <summary>
    /// Convenience overload for code paths that already have a Vector3 fallback.
    /// </summary>
    public static Vector3 ResolvePosition(Vector3 fallback)
    {
        return spoofActive ? spoofedPosition : fallback;
    }
}
