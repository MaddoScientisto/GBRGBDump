using GBTools.GBxCart.Serial;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Services;

public interface IGBxCartImportService
{
    IReadOnlyList<GbxCartPortInfo> GetAvailablePorts();

    Task<GbxCartImportResult> ImportAsync(
        GbxCartImportRequest request,
        IProgress<GbxCartImportProgress>? progress = null,
        CancellationToken cancellationToken = default);
}