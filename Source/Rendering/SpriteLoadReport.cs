using System;
using System.Collections.Generic;
using System.Text;

namespace AIGame.Rendering;

/// <summary>
/// Outcome of loading the expected sprite assets: which loaded, which are missing or failed and why. Produces the
/// single summary line printed after loading, so no loading problem is ever silent.
/// </summary>
public sealed class SpriteLoadReport
{
    private readonly List<string> _loaded = new();
    private readonly List<(string Name, string Reason)> _problems = new();

    /// <summary>Creates a report over the expected asset names.</summary>
    public SpriteLoadReport(IReadOnlyList<string> expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        Expected = expected;
    }

    public IReadOnlyList<string> Expected { get; }

    public int LoadedCount => _loaded.Count;

    /// <summary>Missing or failed assets with their reason, in the order they were reported.</summary>
    public IReadOnlyList<(string Name, string Reason)> Problems => _problems;

    public bool HasProblems => _problems.Count > 0;

    public void MarkLoaded(string name) => _loaded.Add(name);

    public void MarkMissing(string name, string reason) => _problems.Add((name, reason));

    /// <summary>
    /// Expected names that were neither loaded nor reported (for example never requested) are added as missing, so
    /// the summary always accounts for every expected asset.
    /// </summary>
    public void Complete()
    {
        foreach (string name in Expected)
        {
            if (!Contains(_loaded, name) && !ContainsProblem(name))
            {
                _problems.Add((name, "not loaded"));
            }
        }
    }

    /// <summary>One line: how many loaded, then each missing or failed name with its reason.</summary>
    public string FormatSummary()
    {
        var text = new StringBuilder();
        text.Append("[Sprites] loaded ").Append(_loaded.Count).Append('/').Append(Expected.Count);
        if (_problems.Count == 0)
        {
            return text.Append(", none missing").ToString();
        }

        text.Append(", missing or failed: ");
        for (int i = 0; i < _problems.Count; i++)
        {
            if (i > 0)
            {
                text.Append("; ");
            }

            text.Append(_problems[i].Name).Append(" (").Append(_problems[i].Reason).Append(')');
        }

        return text.ToString();
    }

    private static bool Contains(List<string> names, string name)
    {
        foreach (string entry in names)
        {
            if (string.Equals(entry, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private bool ContainsProblem(string name)
    {
        foreach ((string entry, _) in _problems)
        {
            if (string.Equals(entry, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
