namespace GBTools.SkiaSharp.GameBoyCamera;

public sealed class GameBoyCameraFormatDetector
{
    public int HeaderSize => GameBoyCameraConstants.CanonicalMagicHeader.Length;

    public bool TryDetectFormat(ReadOnlySpan<byte> header)
        => header.Length >= HeaderSize && header[..HeaderSize].SequenceEqual(GameBoyCameraConstants.CanonicalMagicHeader);
}