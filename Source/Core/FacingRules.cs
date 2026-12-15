namespace AIGame.Core;

/// <summary>
/// Which way a character faces (the art faces right; facing left means drawn flipped). A dead zone around zero keeps
/// the current facing, so a target almost straight above or below does not make the sprite flicker.
/// </summary>
public static class FacingRules
{
    /// <summary>New facing from a horizontal offset or direction toward what the character looks at.</summary>
    /// <param name="currentlyFacingLeft">Facing kept while <paramref name="horizontal"/> is inside the dead zone.</param>
    /// <param name="horizontal">Signed X of the aim direction or of the offset to the target.</param>
    /// <param name="deadZone">Half-width of the zone around zero (non-negative).</param>
    public static bool ResolveFacingLeft(bool currentlyFacingLeft, float horizontal, float deadZone)
    {
        if (horizontal < -deadZone)
        {
            return true;
        }

        if (horizontal > deadZone)
        {
            return false;
        }

        return currentlyFacingLeft;
    }
}
