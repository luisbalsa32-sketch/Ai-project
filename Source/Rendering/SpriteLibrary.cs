using System;
using System.Collections.Generic;
using System.IO;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering.Animation;
using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Loads the sprite art once (from <see cref="GameConfig.Sprites.Folder"/> next to the executable), processes it,
/// generates every animation frame, silhouette and dissolve stage, and keeps the results. Lookups are array indexing by
/// enum; a null result means the file is missing and the caller draws the placeholder. Also owns the pre-generated
/// shadow ellipses (one per hover height) and Lethora's aura.
/// </summary>
public sealed class SpriteLibrary : IDisposable
{
    private const int CharacterTypeCount = 4; // Orc, Demon, Dragon, Lethora
    private const int ElementCount = 3;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly Dictionary<string, string> _filesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly CharacterFrames?[] _players = new CharacterFrames?[ElementCount];
    private readonly CharacterFrames?[] _clones = new CharacterFrames?[ElementCount];
    private readonly CharacterFrames?[] _enemies = new CharacterFrames?[CharacterTypeCount * ElementCount];
    private readonly Texture2D?[] _groundTiles;
    private readonly Texture2D[][] _enemyShadows = new Texture2D[CharacterTypeCount][];
    private CharacterFrames? _boss;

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

        PlayerShadow = CreateShadows(GameConfig.Sprites.Player, GameConfig.Animation.Mage)[0];
        CloneShadow = CreateShadows(GameConfig.Sprites.Clone, GameConfig.Animation.Mage)[0];
        for (int type = 0; type < CharacterTypeCount; type++)
        {
            var enemyType = (EnemyType)type;
            _enemyShadows[type] = CreateShadows(GameConfig.Sprites.GetEnemy(enemyType), GameConfig.Animation.GetEnemy(enemyType));
        }

        Aura = CreateTexture(SpriteProcessor.BuildRadialGradient(GameConfig.Animation.AuraDiameter, GameConfig.Animation.AuraColor));
    }

    public Texture2D PlayerShadow { get; }

    public Texture2D CloneShadow { get; }

    /// <summary>Lethora's soft radial aura (premultiplied, white-tinted by the draw colour's alpha).</summary>
    public Texture2D Aura { get; }

    /// <summary>Number of ground variants (some may be missing).</summary>
    public int GroundTileCount => _groundTiles.Length;

    /// <summary>The mage frames of an element, or null if missing.</summary>
    public CharacterFrames? GetPlayer(Element element) => _players[(int)element];

    /// <summary>The smaller mage frames drawn for clones, or null if missing.</summary>
    public CharacterFrames? GetClone(Element element) => _clones[(int)element];

    /// <summary>The frames of an enemy type and element (Lethora is always her single set), or null if missing.</summary>
    public CharacterFrames? GetEnemy(EnemyType type, Element element) =>
        type == EnemyType.Lethora ? _boss : _enemies[((int)type * ElementCount) + (int)element];

    public CharacterFrames? GetBoss() => _boss;

    /// <summary>A ground tile, or null if that variant is missing.</summary>
    public Texture2D? GetGroundTile(int variant) => _groundTiles[variant];

    /// <summary>
    /// Shadow ellipse of an enemy type at a hover height (pixels above the ground): higher means smaller. Heights past
    /// the profile's hover amplitude use the smallest shadow.
    /// </summary>
    public Texture2D GetEnemyShadow(EnemyType type, int hoverHeight)
    {
        Texture2D[] shadows = _enemyShadows[(int)type];
        return shadows[Math.Clamp(hoverHeight, 0, shadows.Length - 1)];
    }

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

        foreach (Texture2D[] shadows in _enemyShadows)
        {
            foreach (Texture2D shadow in shadows)
            {
                shadow.Dispose();
            }
        }

        PlayerShadow.Dispose();
        CloneShadow.Dispose();
        Aura.Dispose();
    }

    private static void DisposeAll(CharacterFrames?[] sets)
    {
        foreach (CharacterFrames? set in sets)
        {
            set?.Dispose();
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
            string name = GameConfig.Sprites.PlayerFiles[element];
            PixelImage? prepared = LoadPreparedCharacter(name);
            if (prepared is null)
            {
                continue;
            }

            _players[element] = CreateFrames(prepared, GameConfig.Sprites.Player, GameConfig.Animation.Mage, name);
            _clones[element] = CreateFrames(prepared, GameConfig.Sprites.Clone, GameConfig.Animation.Mage, name + " (clone)");
        }
    }

    private void LoadEnemies()
    {
        for (int type = 0; type < GameConfig.Sprites.EnemyFiles.Length; type++)
        {
            var enemyType = (EnemyType)type;
            SpriteSettings settings = GameConfig.Sprites.GetEnemy(enemyType);
            AnimationProfile profile = GameConfig.Animation.GetEnemy(enemyType);
            for (int element = 0; element < ElementCount; element++)
            {
                string name = GameConfig.Sprites.EnemyFiles[type][element];
                PixelImage? prepared = LoadPreparedCharacter(name);
                if (prepared is not null)
                {
                    _enemies[(type * ElementCount) + element] = CreateFrames(prepared, settings, profile, name);
                }
            }
        }

        PixelImage? boss = LoadPreparedCharacter(GameConfig.Sprites.BossFile);
        if (boss is not null)
        {
            _boss = CreateFrames(boss, GameConfig.Sprites.Lethora, GameConfig.Animation.Lethora, GameConfig.Sprites.BossFile);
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

    private CharacterFrames CreateFrames(PixelImage prepared, SpriteSettings settings, AnimationProfile profile, string label)
    {
        PixelImage scaled = SpritePipeline.ScaleCharacter(prepared, settings.Height);
        FrameImageSet images = ProceduralFrameGenerator.Generate(scaled, profile, settings.OffsetY);
        PixelImage[] dissolve = DissolveGenerator.Generate(
            images.Idle[0], GameConfig.Animation.DissolveStages, GameConfig.Animation.DissolveTopBias);
        DebugLog.Write($"[Sprites]   {label} -> {scaled.Width}x{scaled.Height}, frames on a {images.CanvasWidth}x{images.CanvasHeight} canvas");

        return new CharacterFrames(
            CreateSprites(images.Idle, images.Origin, withSilhouettes: true),
            CreateSprites(images.Move, images.Origin, withSilhouettes: true),
            CreateSprites(images.Attack, images.Origin, withSilhouettes: true),
            images.Cast is null ? null : CreateSprites(images.Cast, images.Origin, withSilhouettes: true),
            CreateSprites(dissolve, images.Origin, withSilhouettes: false),
            images.BodyTopOffset);
    }

    private Sprite[] CreateSprites(PixelImage[] images, Point origin, bool withSilhouettes)
    {
        var sprites = new Sprite[images.Length];
        for (int i = 0; i < images.Length; i++)
        {
            Texture2D? silhouette = withSilhouettes ? CreateTexture(SpriteProcessor.BuildSilhouette(images[i])) : null;
            sprites[i] = new Sprite(CreateTexture(images[i]), silhouette, origin);
        }

        return sprites;
    }

    // One ellipse per hover height: each pixel of height narrows it on both sides (its fade is applied when drawn).
    private Texture2D[] CreateShadows(SpriteSettings settings, AnimationProfile profile)
    {
        int heights = Math.Max(0, profile.HoverAmplitude) + 1;
        var shadows = new Texture2D[heights];
        for (int h = 0; h < heights; h++)
        {
            int width = Math.Max(2, settings.ShadowWidth - (2 * h * GameConfig.Animation.ShadowShrinkPerHeightPixel));
            shadows[h] = CreateTexture(SpriteProcessor.BuildEllipse(width, settings.ShadowHeight));
        }

        return shadows;
    }

    private Texture2D CreateTexture(PixelImage image)
    {
        var texture = new Texture2D(_graphicsDevice, image.Width, image.Height);
        texture.SetData(image.Pixels);
        return texture;
    }
}
