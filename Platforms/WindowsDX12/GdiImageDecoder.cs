using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AIGame.Rendering.ImageProcessing;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace AIGame.WindowsDX12;

/// <summary>
/// Windows image decoder (GDI+ through System.Drawing): PNG and JPEG to non-premultiplied RGBA on the CPU. Used instead
/// of Texture2D.FromStream + GetData, whose read-back could return before the upload finished and give empty pixels.
/// </summary>
public sealed class GdiImageDecoder : IImageDecoder
{
    private const int BytesPerPixel = 4;

    /// <inheritdoc />
    public PixelImage Decode(string path)
    {
        using var bitmap = new Bitmap(path);
        int width = bitmap.Width;
        int height = bitmap.Height;
        var bounds = new Rectangle(0, 0, width, height);
        BitmapData data = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int rowBytes = width * BytesPerPixel;
            var row = new byte[rowBytes];
            var pixels = new XnaColor[width * height];
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, rowBytes);
                for (int x = 0; x < width; x++)
                {
                    int i = x * BytesPerPixel;
                    // Format32bppArgb is stored B, G, R, A in memory.
                    pixels[(y * width) + x] = new XnaColor(row[i + 2], row[i + 1], row[i], row[i + 3]);
                }
            }

            return new PixelImage(width, height, pixels);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
