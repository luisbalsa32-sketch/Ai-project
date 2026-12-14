using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>What a pickup gives: a timed power-up stack or an element change.</summary>
/// <param name="Kind">Timed power-up or element change.</param>
/// <param name="PowerUp">The power-up type (used when <paramref name="Kind"/> is TimedPowerUp).</param>
/// <param name="Element">The new element (used when <paramref name="Kind"/> is ElementChange).</param>
public readonly record struct PickupContent(PickupKind Kind, PowerUpType PowerUp, Element Element)
{
    /// <summary>A timed power-up pickup.</summary>
    public static PickupContent ForPowerUp(PowerUpType type) => new(PickupKind.TimedPowerUp, type, default);

    /// <summary>A type-change pickup.</summary>
    public static PickupContent ForElement(Element element) => new(PickupKind.ElementChange, default, element);
}
