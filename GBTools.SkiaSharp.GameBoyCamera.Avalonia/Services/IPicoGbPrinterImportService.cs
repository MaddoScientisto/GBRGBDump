using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Services;

public interface IPicoGbPrinterImportService
{
    IReadOnlyList<string> GetAvailablePorts();

    Task<PicoGbPrinterImportResult> ImportAsync(
        PicoGbPrinterImportRequest request,
        IProgress<PicoGbPrinterImportProgress>? progress = null,
        Func<bool>? shouldStop = null,
        CancellationToken cancellationToken = default);
}