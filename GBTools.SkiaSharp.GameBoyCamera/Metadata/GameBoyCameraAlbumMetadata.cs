namespace GBTools.SkiaSharp.GameBoyCamera.Metadata;

public sealed record GameBoyCameraAlbumMetadata(
    GameBoyCameraSourceKind SourceKind,
    string? SourceRomType,
    int FrameCount,
    string? ImportOrdering,
    int? JsonCompatibilityVersion);