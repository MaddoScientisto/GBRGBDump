using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Services;

public interface IImageExportService
{
    Task ExportAsync(IReadOnlyList<PhotoExportRequest> photos, ExportRequest request, string destination, bool destinationIsDirectory, CancellationToken cancellationToken = default);
}