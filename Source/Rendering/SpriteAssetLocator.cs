using System;
using System.Collections.Generic;
using System.IO;

namespace AIGame.Rendering;

/// <summary>
/// Finds sprite files by base name in one folder under a given base directory (never the working directory). Names
/// and extensions match case-insensitively, and the extensions are tried in the given order, so "lethora" finds
/// Lethora.jpeg and "mage_arcane" finds mage_arcane.png.
/// </summary>
public sealed class SpriteAssetLocator
{
    private readonly Dictionary<string, string> _pathsByName = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Lists <paramref name="folder"/> under <paramref name="baseDirectory"/> once.</summary>
    public SpriteAssetLocator(string baseDirectory, string folder, IReadOnlyList<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(extensions);

        FolderPath = Path.GetFullPath(Path.Combine(baseDirectory, folder));
        FolderExists = Directory.Exists(FolderPath);
        if (!FolderExists)
        {
            return;
        }

        string[] files = Directory.GetFiles(FolderPath);
        for (int e = 0; e < extensions.Count; e++)
        {
            foreach (string path in files)
            {
                if (string.Equals(Path.GetExtension(path), extensions[e], StringComparison.OrdinalIgnoreCase))
                {
                    _pathsByName.TryAdd(Path.GetFileNameWithoutExtension(path), path);
                }
            }
        }
    }

    /// <summary>Absolute path of the searched folder.</summary>
    public string FolderPath { get; }

    public bool FolderExists { get; }

    /// <summary>Full path of the file for <paramref name="name"/> (no extension), or false if there is none.</summary>
    public bool TryFind(string name, out string path)
    {
        if (_pathsByName.TryGetValue(name, out string? found))
        {
            path = found;
            return true;
        }

        path = string.Empty;
        return false;
    }
}
