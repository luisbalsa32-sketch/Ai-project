using AIGame.Core.Enums;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>One screen of the game. Update changes state; Draw must not.</summary>
public interface IGameState
{
    /// <summary>Which state this object implements.</summary>
    GameState Id { get; }

    /// <summary>Called when the state becomes current.</summary>
    void Enter();

    /// <summary>Called when the state stops being current.</summary>
    void Exit();

    /// <summary>Advances the state. <paramref name="deltaTime"/> is already clamped.</summary>
    void Update(float deltaTime);

    /// <summary>Draws into the virtual-resolution target. Owns its SpriteBatch Begin/End.</summary>
    void Draw(SpriteBatch spriteBatch);
}
