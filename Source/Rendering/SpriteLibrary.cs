using System;
using System.Collections.Generic;
using System.IO;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Loads the sprite art once (from <see cref="GameConfig.Sprites.Folder"/> next to the executable), processes it and
/// keeps the results. Lookups are array indexing by enum; a null result means the file is missing and the caller draws
/// the placeholder. Also owns the pre-generated shadow ellipses.
/// </summary>
public sealed class SpriteLibrary : IDisposable
{
    private const int CharacterTypeCount = 4; // Orc, Demon, Dragon, Lethora
    private const int ElementCount = 3;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly Dictionary<string, string> _filesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Sprite?[] _players = new Sprite?[ElementCount];
    private readonly Sprite?[] _clones = new Sprite?[ElementCount];
    private readonly Sprite?[] _enemies = new Sprite?[CharacterTypeCount * ElementCount];
    private readonly Texture2D?[] _groundTiles;
    private readonly Texture2D[] _enemyShadows = new Texture2D[CharacterTypeCount];
    private Sprite? _boss;

    /// <summary>Loads and processes every file. Missing files are logged and left as placeholders.</summary>
    public SpriteLibrary(GraphicsDevice graphicsDevice)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        _graphicsDevice = graphicsDevice;
        _groundTiles = new Texture2D?[GameConfig.Sprites.GroundFiles.Length];

        IndexFiles();
        LoadPlayers();
        LoadEnemies();
        LoadGround();

        PlayerShadow = CreateShadow(GameConfig.Sprites.Player);
        CloneShadow = CreateShadow(GameConfig.Sprites.Clone);
        for (int type = 0; type < CharacterTypeCount; type++)
        {
            _enemyShadows[type] = CreateShadow(GameConfig.Sprites.GetEnemy((EnemyType)type));
        }
    }

    public Texture2D PlayerShadow { get; }

    public Texture2D CloneShadow { get; }

    /// <summary>Number of ground variants (some may be missing).</summary>
    public int GroundTileCount => _groundTiles.Length;

    /// <summary>The mage sprite of an element, or null if missing.</summary>
    public Sprite? GetPlayer(Element element) => _players[(int)element];

    /// <summary>The smaller mage sprite drawn for clones, or null if missing.</summary>
    public Sprite? GetClone(Element element) => _clones[(int)element];

    /// <summary>The sprite of an enemy type and element (Lethora is always her single sprite), or null if missing.</summary>
    public Sprite? GetEnemy(EnemyType type, Element element) =>
        type == EnemyType.Lethora ? _boss : _enemies[((int)type * ElementCount) + (int)element];

    public Sprite? GetBoss() => _boss;

    /// <summary>A ground tile, or null if that variant is missing.</summary>
    public Texture2D? GetGroundTile(int variant) => _groundTiles[variant];

    /// <summary>Shadow ellipse of an enemy type (Lethora included).</summary>
    public Texture2D GetEnemyShadow(EnemyType type) => _enemyShadows[(int)type];

    public void Dispose()
    {
        DisposeAll(_players);
        DisposeAll(_clones);
        DisposeAll(_enemies);
        _boss?.Dispose();
        foreach (Texture2D? tile in _groundTiles)
        {
            tile?.Dispose();
        }

        foreach (Texture2D shadow in _enemyShadows)
        {
            shadow.Dispose();
        }

        PlayerShadow.Dispose();
        CloneShadow.Dispose();
    }

    private static void DisposeAll(Sprite?[] sprites)
    {
        foreach (Sprite? sprite in sprites)
        {
            sprite?.Dispose();
        }
    }

    // One directory listing, so the file names are matched case-insensitively and by any configured extension.
    private void IndexFiles()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, GameConfig.Sprites.Folder);
        if (!Directory.Exists(folder))
        {
            DebugLog.Write($"[Sprites] WARNING: folder not found: {folder}. Every sprite uses its placeholder.");
            return;
        }

        foreach (string extension in GameConfig.Sprites.Extensions)
        {
            foreach (string path in Directory.EnumerateFiles(folder))
            {
                if (string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase))
                {
                    _filesByName.TryAdd(Path.GetFileNameWithoutExtension(path), path);
                }
            }
        }
    }

    private void LoadPlayers()
    {
        for (int element = 0; element < ElementCount; element++)
        {
            PixelImage? prepared = LoadPreparedCharacter(GameConfig.Sprites.PlayerFiles[element]);
            if (prepared is null)
            {
                continue;
            }

            _players[element] = CreateSprite(prepared, GameConfig.Sprites.Player, GameConfig.Sprites.PlayerFiles[element]);
            _clones[element] = CreateSprite(prepared, GameConfig.Sprites.Clone, GameConfig.Sprites.PlayerFiles[element] + " (clone)");
        }
    }

    private void LoadEnemies()
    {
        for (int type = 0; type < GameConfig.Sprites.EnemyFiles.Length; type++)
        {
            SpriteSettings settings = GameConfig.Sprites.GetEnemy((EnemyType)type);
            for (int element = 0; element < ElementCount; element++)
            {
                string name = GameConfig.Sprites.EnemyFiles[type][element];
                PixelImage? prepared = LoadPreparedCharacter(name);
                if (prepared is not null)
                {
                    _enemies[(type * ElementCount) + element] = CreateSprite(prepared, settings, name);
                }
            }
        }

        PixelImage? boss = LoadPreparedCharacter(GameConfig.Sprites.BossFile);
        if (boss is not null)
        {
            _boss = CreateSprite(boss, GameConfig.Sprites.Lethora, GameConfig.Sprites.BossFile);
        }
    }

    private void LoadGround()
    {
        for (int variant = 0; variant < _groundTiles.Length; variant++)
        {
            string name = GameConfig.Sprites.GroundFiles[variant];
            PixelImage? source = LoadFile(name);
            if (source is null)
            {
                continue;
            }

            PixelImage tile = SpritePipeline.ScaleGround(source);
            _groundTiles[variant] = CreateTexture(tile);
            DebugLog.Write($"[Sprites] {name}: {source.Width}x{source.Height} -> tile {tile.Width}x{tile.Height}");
        }
    }

    private PixelImage? LoadPreparedCharacter(string name)
    {
        PixelImage? source = LoadFile(name);
        if (source is null)
        {
            return null;
        }

        int sourceWidth = source.Width;
        int sourceHeight = source.Height;
        PixelImage prepared = SpritePipeline.PrepareCharacter(source, out CharacterArtReport report);
        DebugLog.Write(
            $"[Sprites] {name}: {sourceWidth}x{sourceHeight}, background "
            + (report.HadTransparency
                ? "skipped (file has alpha)"
                : $"removed {report.BackgroundRemoved} px + {report.EnclosedRemoved} enclosed + {report.FringeRemoved} fringe")
            + $", crop {report.CroppedWidth}x{report.CroppedHeight}");
        return prepared;
    }

    private PixelImage? LoadFile(string name)
    {
        if (!_filesByName.TryGetValue(name, out string? path))
        {
            DebugLog.Write($"[Sprites] WARNING: {name} not found in {GameConfig.Sprites.Folder}. Using the placeholder.");
            return null;
        }

        using FileStream stream = File.OpenRead(path);
        using Texture2D decoded = Texture2D.FromStream(_graphicsDevice, stream);
        var pixels = new Color[decoded.Width * decoded.Height];
        decoded.GetData(pixels);
        return new PixelImage(decoded.Width, decoded.Height, pixels);
    }

    private Sprite CreateSprite(PixelImage prepared, SpriteSettings settings, string label)
    {
        PixelImage scaled = SpritePipeline.ScaleCharacter(prepared, settings.Height);
        DebugLog.Write($"[Sprites]   {label} -> {scaled.Width}x{scaled.Height}");
        return new Sprite(CreateTexture(scaled), CreateTexture(SpriteProcessor.BuildSilhouette(scaled)), settings.OffsetY);
    }

    private Texture2D CreateShadow(SpriteSettings settings) =>
        CreateTexture(SpriteProcessor.BuildEllipse(settings.ShadowWidth, settings.ShadowHeight));

    private Texture2D CreateTexture(PixelImage image)
    {
        var texture = new Texture2D(_graphicsDevice, image.Width, image.Height);
        texture.SetData(image.Pixels);
        return texture;
    }
}
