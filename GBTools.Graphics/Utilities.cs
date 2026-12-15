using SkiaSharp;

namespace GBTools.Graphics;

public static class Utilities
{
    public static string CanvasToBase64(SKBitmap canvas)
    {
        using SKImage image = SKImage.FromBitmap(canvas);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("SkiaSharp could not encode the bitmap as PNG.");
        return Convert.ToBase64String(data.ToArray());
    }
}

