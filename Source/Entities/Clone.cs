using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>A clone of the mage: only a position to draw and shoot from. No HP, no collider, cannot be damaged.</summary>
public sealed class Clone
{
    public Vector2 Position { get; set; }

    /// <summary>False until the clone has been placed once; a new clone starts at the player.</summary>
    public bool IsPlaced { get; set; }
}
