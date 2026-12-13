using System;
using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>Elemental damage rules. Applies to player attacks only; enemy attacks deal flat damage.</summary>
public static class ElementRules
{
    /// <summary>Damage multiplier when <paramref name="attacker"/> hits <paramref name="target"/>.</summary>
    public static float GetMultiplier(Element attacker, Element target)
    {
        ThrowIfUndefined(attacker, nameof(attacker));
        ThrowIfUndefined(target, nameof(target));
        return GameConfig.Elements.GetTableValue(attacker, target);
    }

    private static void ThrowIfUndefined(Element element, string paramName)
    {
        if ((uint)element >= GameConfig.Elements.Count)
        {
            throw new ArgumentOutOfRangeException(paramName, element, "Unknown element.");
        }
    }
}
