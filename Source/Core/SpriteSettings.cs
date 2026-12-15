namespace AIGame.Core;

/// <summary>Visual settings of one character sprite (virtual pixels). Visual only: no gameplay effect.</summary>
/// <param name="Height">Target height of the processed sprite; the width follows the art's aspect ratio.</param>
/// <param name="OffsetY">Added to the sprite's centre origin (positive draws the sprite higher).</param>
/// <param name="ShadowWidth">Width of the shadow ellipse.</param>
/// <param name="ShadowHeight">Height of the shadow ellipse.</param>
/// <param name="ShadowOffsetY">Shadow centre below the entity's position.</param>
/// <param name="ShadowAlpha">Shadow opacity (0..1).</param>
public readonly record struct SpriteSettings(
    int Height,
    int OffsetY,
    int ShadowWidth,
    int ShadowHeight,
    int ShadowOffsetY,
    float ShadowAlpha);
