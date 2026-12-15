using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Rendering;

/// <summary>
/// One entry per Element, looked up by array index every time it is needed (no allocation). Renderers keep the table,
/// never an entry, so whatever is stored when loading finishes is what the next draw uses.
/// </summary>
public sealed class ElementTable<T>
    where T : class
{
    private readonly T?[] _entries = new T?[GameConfig.Elements.Count];

    /// <summary>The entry for <paramref name="element"/>, or null if none was stored (missing asset).</summary>
    public T? Get(Element element) => _entries[(int)element];

    public void Set(Element element, T? entry) => _entries[(int)element] = entry;

    /// <summary>Every stored entry (for disposal).</summary>
    public T?[] Entries => _entries;
}
