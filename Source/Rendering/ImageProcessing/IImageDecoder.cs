namespace AIGame.Rendering.ImageProcessing;

/// <summary>
/// Decodes an image file into plain, non-premultiplied RGBA pixels on the CPU. Implemented per platform, so the
/// sprite loading never needs a GPU round trip (upload, then read back) to get at the pixels.
/// </summary>
public interface IImageDecoder
{
    /// <summary>Decodes the file at <paramref name="path"/>. Throws if the file cannot be read or decoded.</summary>
    PixelImage Decode(string path);
}
