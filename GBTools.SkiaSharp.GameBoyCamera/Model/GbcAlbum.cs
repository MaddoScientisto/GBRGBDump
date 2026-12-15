using GBTools.SkiaSharp.GameBoyCamera.Metadata;

namespace GBTools.SkiaSharp.GameBoyCamera.Model;

public sealed record GbcAlbum(
    GameBoyCameraAlbumMetadata? Metadata,
    IReadOnlyList<GbcPhoto> Photos);