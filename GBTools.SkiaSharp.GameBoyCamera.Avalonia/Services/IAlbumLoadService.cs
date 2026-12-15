using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Services;

public interface IAlbumLoadService
{
    Task<LoadedAlbumResult> LoadAsync(string path, CancellationToken cancellationToken = default);

    Task<LoadedAlbumResult> LoadPicoGbPrinterCaptureAsync(
        byte[] captureData,
        string captureName,
        CancellationToken cancellationToken = default);
}