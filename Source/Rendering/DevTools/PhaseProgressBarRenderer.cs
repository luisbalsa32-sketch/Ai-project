#if DEBUG
using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering.DevTools;

/// <summary>Debug-only thin bar at the top centre showing the phase timer, colored by phase state.</summary>
public sealed class PhaseProgressBarRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public PhaseProgressBarRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the bar. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch, PhaseManager phases)
    {
        int width = GameConfig.DebugPhaseInfo.ProgressBarWidth;
        int height = GameConfig.DebugPhaseInfo.ProgressBarHeight;
        int x = (GameConfig.Display.VirtualWidth - width) / 2;
        int y = GameConfig.DebugPhaseInfo.ProgressBarTop;

        float progress = phases.PhaseDuration > 0f ? Math.Clamp(phases.PhaseElapsed / phases.PhaseDuration, 0f, 1f) : 1f;
        Color fill = phases.State switch
        {
            PhaseState.Running => GameConfig.DebugPhaseInfo.ProgressBarRunningColor,
            PhaseState.WaitingForClear => GameConfig.DebugPhaseInfo.ProgressBarWaitingColor,
            _ => GameConfig.DebugPhaseInfo.ProgressBarBossColor,
        };

        spriteBatch.Draw(_pixel, new Rectangle(x, y, width, height), GameConfig.DebugPhaseInfo.ProgressBarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, (int)MathF.Round(width * progress), height), fill);
    }
}
#endif
