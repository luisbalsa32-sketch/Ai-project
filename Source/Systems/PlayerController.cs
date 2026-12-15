using AIGame.Core;
using AIGame.Entities;
using AIGame.Input;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>Turns input into player movement and aim. Holds no state of its own.</summary>
public sealed class PlayerController
{
    /// <summary>Raw WASD direction: each axis is -1, 0 or 1 (not normalized). Y points down.</summary>
    public Vector2 ReadMoveInput(InputManager input)
    {
        Vector2 direction = Vector2.Zero;

        if (input.IsKeyDown(GameConfig.Controls.MoveLeft))
        {
            direction.X -= 1f;
        }

        if (input.IsKeyDown(GameConfig.Controls.MoveRight))
        {
            direction.X += 1f;
        }

        if (input.IsKeyDown(GameConfig.Controls.MoveUp))
        {
            direction.Y -= 1f;
        }

        if (input.IsKeyDown(GameConfig.Controls.MoveDown))
        {
            direction.Y += 1f;
        }

        return direction;
    }

    /// <summary>Moves the player at the configured speed. The input is normalized so diagonals are not faster.</summary>
    public void Move(Player player, Vector2 moveInput, float deltaTime)
    {
        if (moveInput == Vector2.Zero)
        {
            return;
        }

        Vector2 direction = Vector2.Normalize(moveInput);
        player.Position += direction * (GameConfig.Player.MoveSpeed * deltaTime);
    }

    /// <summary>
    /// Points the player at <paramref name="aimTargetWorld"/>. If the target is closer than the configured minimum,
    /// the previous direction is kept so the result is never NaN.
    /// </summary>
    public void UpdateAim(Player player, Vector2 aimTargetWorld)
    {
        Vector2 offset = aimTargetWorld - player.Position;
        float distanceSquared = offset.LengthSquared();
        float minDistance = GameConfig.Player.MinAimDistance;

        if (distanceSquared < minDistance * minDistance)
        {
            return;
        }

        player.AimDirection = offset / System.MathF.Sqrt(distanceSquared);
        player.FacingLeft = FacingRules.ResolveFacingLeft(
            player.FacingLeft, player.AimDirection.X, GameConfig.Sprites.PlayerFacingDeadZone);
    }
}
