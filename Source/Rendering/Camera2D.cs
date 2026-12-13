using Microsoft.Xna.Framework;

namespace AIGame.Rendering;

/// <summary>2D camera centred on <see cref="Position"/> in world space. Follow logic comes later.</summary>
public sealed class Camera2D
{
    private readonly Vector2 _viewCenter;

    /// <summary>Creates a camera for a view of the given virtual size.</summary>
    public Camera2D(int viewWidth, int viewHeight)
    {
        _viewCenter = new Vector2(viewWidth / 2f, viewHeight / 2f);
    }

    /// <summary>World position shown at the centre of the view.</summary>
    public Vector2 Position { get; set; }

    /// <summary>World -> virtual-screen transform, for SpriteBatch.Begin.</summary>
    public Matrix Transform => Matrix.CreateTranslation(_viewCenter.X - Position.X, _viewCenter.Y - Position.Y, 0f);
}
