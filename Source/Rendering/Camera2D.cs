using System;
using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering;

/// <summary>
/// 2D camera over an infinite world, centred on <see cref="Position"/>. The matrices use the position rounded to
/// whole pixels to avoid shimmer; the logical position stays a float.
/// </summary>
public sealed class Camera2D
{
    private readonly int _viewWidth;
    private readonly int _viewHeight;
    private readonly Vector2 _viewCenter;

    private Vector2 _position;
    private Point _snappedPosition;
    private Matrix _transform;
    private Matrix _inverseTransform;

    /// <summary>Creates a camera for a view of the given virtual size, positioned at the world origin.</summary>
    public Camera2D(int viewWidth, int viewHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(viewWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(viewHeight);

        _viewWidth = viewWidth;
        _viewHeight = viewHeight;
        _viewCenter = new Vector2(viewWidth / 2, viewHeight / 2);
        SnapTo(Vector2.Zero);
    }

    /// <summary>Logical world position shown at the centre of the view.</summary>
    public Vector2 Position => _position;

    /// <summary>World -> virtual-screen transform, for SpriteBatch.Begin.</summary>
    public Matrix Transform => _transform;

    /// <summary>Virtual-screen -> world transform.</summary>
    public Matrix InverseTransform => _inverseTransform;

    /// <summary>World rectangle currently visible, for culling and off-screen spawning.</summary>
    public Rectangle VisibleWorldBounds => new(
        _snappedPosition.X - (int)_viewCenter.X,
        _snappedPosition.Y - (int)_viewCenter.Y,
        _viewWidth,
        _viewHeight);

    /// <summary>Moves the camera instantly, e.g. when a run starts.</summary>
    public void SnapTo(Vector2 position) => SetPosition(position);

    /// <summary>Moves toward <paramref name="target"/> with frame-rate independent exponential smoothing.</summary>
    public void Follow(Vector2 target, float deltaTime)
    {
        float t = 1f - MathF.Exp(-GameConfig.Camera.FollowSharpness * deltaTime);
        SetPosition(Vector2.Lerp(_position, target, t));
    }

    /// <summary>Converts a virtual-resolution position (e.g. the mouse) to world space.</summary>
    public Vector2 VirtualToWorld(Vector2 virtualPosition) => Vector2.Transform(virtualPosition, _inverseTransform);

    private void SetPosition(Vector2 position)
    {
        _position = position;
        _snappedPosition = new Point((int)MathF.Round(position.X), (int)MathF.Round(position.Y));
        _transform = Matrix.CreateTranslation(_viewCenter.X - _snappedPosition.X, _viewCenter.Y - _snappedPosition.Y, 0f);
        _inverseTransform = Matrix.Invert(_transform);
    }
}
