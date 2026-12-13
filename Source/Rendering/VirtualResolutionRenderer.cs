using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Renders the game into a fixed virtual-resolution target, then scales it to the window with
/// integer (pixel-perfect) scaling, point sampling and letterboxing.
/// </summary>
public sealed class VirtualResolutionRenderer : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly RenderTarget2D _target;
    private Rectangle _destination;
    private float _scale = 1f;

    /// <summary>Creates the render target. Call <see cref="UpdateDestination"/> whenever the back buffer changes size.</summary>
    public VirtualResolutionRenderer(GraphicsDevice graphicsDevice, int virtualWidth, int virtualHeight)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(virtualWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(virtualHeight);

        _graphicsDevice = graphicsDevice;
        _target = new RenderTarget2D(graphicsDevice, virtualWidth, virtualHeight);
        UpdateDestination(virtualWidth, virtualHeight);
    }

    public int VirtualWidth => _target.Width;

    public int VirtualHeight => _target.Height;

    /// <summary>Where the virtual image is drawn on the back buffer.</summary>
    public Rectangle Destination => _destination;

    /// <summary>
    /// Recomputes the scale and letterbox. Uses the largest integer scale that fits; if the window is smaller than the
    /// virtual resolution, falls back to a fractional scale so the whole image stays visible.
    /// </summary>
    public void UpdateDestination(int backBufferWidth, int backBufferHeight)
    {
        int width = Math.Max(1, backBufferWidth);
        int height = Math.Max(1, backBufferHeight);

        float fitScale = Math.Min((float)width / VirtualWidth, (float)height / VirtualHeight);
        _scale = fitScale >= 1f ? MathF.Floor(fitScale) : fitScale;

        int scaledWidth = (int)(VirtualWidth * _scale);
        int scaledHeight = (int)(VirtualHeight * _scale);
        _destination = new Rectangle((width - scaledWidth) / 2, (height - scaledHeight) / 2, scaledWidth, scaledHeight);
    }

    /// <summary>Redirects drawing to the virtual-resolution target.</summary>
    public void BeginVirtual() => _graphicsDevice.SetRenderTarget(_target);

    /// <summary>Draws the virtual target to the back buffer, scaled and letterboxed.</summary>
    public void EndVirtual(SpriteBatch spriteBatch, Color letterboxColor)
    {
        _graphicsDevice.SetRenderTarget(null);
        _graphicsDevice.Clear(letterboxColor);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_target, _destination, Color.White);
        spriteBatch.End();
    }

    /// <summary>
    /// Converts a window position (e.g. the mouse) to virtual-resolution coordinates.
    /// Positions on the letterbox bars map outside 0..VirtualWidth / 0..VirtualHeight.
    /// </summary>
    public Vector2 WindowToVirtual(Point windowPosition) =>
        new((windowPosition.X - _destination.X) / _scale, (windowPosition.Y - _destination.Y) / _scale);

    public void Dispose() => _target.Dispose();
}
