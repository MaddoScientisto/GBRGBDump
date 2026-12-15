using Avalonia.Media.Imaging;
using GBTools.SkiaSharp.GameBoyCamera.Model;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Services;

public interface IBitmapFactory
{
    Bitmap CreateThumbnailBitmap(GbcPhoto photo);

    Bitmap CreatePreviewBitmap(GbcPhoto photo);
}