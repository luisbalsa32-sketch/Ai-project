using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>A clone of the mage: only a position to draw and shoot from. No HP, no collider, cannot be damaged.</summary>
public sealed class Clone
{
    public Vector2 Position { get; set; }

    /// <summary>False until the clone has been placed once; a new clone starts at the player.</summary>
    public bool IsPlaced { get; set; }

    /// <summary>Smoothed world angle (radians) of the clone's place around the player. Visual only: shots use the exact slot direction.</summary>
    public float PlacementAngle { get; set; }

    /// <summary>Drawn flipped: follows the horizontal part of the clone's own fire direction.</summary>
    public bool FacingLeft { get; set; }
}
