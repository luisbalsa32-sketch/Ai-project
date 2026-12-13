using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Textures generated in code while there is no art.</summary>
public sealed class PlaceholderTextures : IDisposable
{
    /// <summary>Creates the textures on the given device.</summary>
    public PlaceholderTextures(GraphicsDevice graphicsDevice)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);

        Pixel = new Texture2D(graphicsDevice, 1, 1);
        Pixel.SetData(new[] { Color.White });
    }

    /// <summary>1x1 white texture; tint and stretch it to draw rectangles.</summary>
    public Texture2D Pixel { get; }

    /// <summary>Placeholder color of an element.</summary>
    public static Color GetElementColor(Element element) => element switch
    {
        Element.Arcane => GameConfig.Elements.ArcaneColor,
        Element.Fire => GameConfig.Elements.FireColor,
        Element.Lightning => GameConfig.Elements.LightningColor,
        _ => throw new ArgumentOutOfRangeException(nameof(element), element, "Unknown element."),
    };

    public void Dispose() => Pixel.Dispose();
}
