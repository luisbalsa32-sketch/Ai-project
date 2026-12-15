namespace AIGame.Rendering.ImageProcessing;

/// <summary>What <see cref="SpritePipeline.PrepareCharacter"/> found and did, for the load log.</summary>
/// <param name="HadTransparency">The file already had transparent pixels, so no background was removed.</param>
/// <param name="BackgroundRemoved">Pixels removed by the key-color flood fill.</param>
/// <param name="EnclosedRemoved">Pixels of large, near-pure key-color holes enclosed by the art that were removed.</param>
/// <param name="FringeRemoved">Magenta-tinted edge pixels removed by the cleanup pass.</param>
/// <param name="CroppedWidth">Width of the tight crop at full resolution.</param>
/// <param name="CroppedHeight">Height of the tight crop at full resolution.</param>
public readonly record struct CharacterArtReport(
    bool HadTransparency,
    int BackgroundRemoved,
    int EnclosedRemoved,
    int FringeRemoved,
    int CroppedWidth,
    int CroppedHeight);
