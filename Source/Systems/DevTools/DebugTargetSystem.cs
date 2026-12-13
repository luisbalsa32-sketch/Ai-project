#if DEBUG
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities.DevTools;
using Microsoft.Xna.Framework;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only test targets: one dummy per element around the start, plus a row to check pierce.
/// The dummies are created once and only repositioned on reset.
/// </summary>
public sealed class DebugTargetSystem
{
    private const int ElementDummyCount = 3;

    private readonly TargetDummy[] _dummies;

    /// <summary>Creates all dummies up front.</summary>
    public DebugTargetSystem()
    {
        _dummies = new TargetDummy[ElementDummyCount + GameConfig.DebugTargets.PierceRowCount];
        for (int i = 0; i < _dummies.Length; i++)
        {
            _dummies[i] = new TargetDummy();
        }
    }

    public int Count => _dummies.Length;

    /// <summary>Dummy at <paramref name="index"/>, for drawing.</summary>
    public TargetDummy Get(int index) => _dummies[index];

    /// <summary>Places every dummy around <paramref name="origin"/> at full HP.</summary>
    public void Reset(Vector2 origin)
    {
        float ring = GameConfig.DebugTargets.ElementRingDistance;
        _dummies[0].Place(origin + new Vector2(0f, -ring), Element.Arcane);
        _dummies[1].Place(origin + new Vector2(-ring, 0f), Element.Fire);
        _dummies[2].Place(origin + new Vector2(0f, ring), Element.Lightning);

        for (int i = 0; i < GameConfig.DebugTargets.PierceRowCount; i++)
        {
            float x = GameConfig.DebugTargets.PierceRowStartDistance + (i * GameConfig.DebugTargets.PierceRowSpacing);
            _dummies[ElementDummyCount + i].Place(origin + new Vector2(x, 0f), GameConfig.DebugTargets.PierceRowElement);
        }
    }

    /// <summary>Advances flash and respawn timers.</summary>
    public void Update(float deltaTime)
    {
        for (int i = 0; i < _dummies.Length; i++)
        {
            _dummies[i].Update(deltaTime);
        }
    }

    /// <summary>Inserts the living dummies into the broad-phase grid.</summary>
    public void RegisterColliders(SpatialHashGrid grid)
    {
        for (int i = 0; i < _dummies.Length; i++)
        {
            if (_dummies[i].IsAlive)
            {
                grid.Insert(_dummies[i]);
            }
        }
    }
}
#endif
