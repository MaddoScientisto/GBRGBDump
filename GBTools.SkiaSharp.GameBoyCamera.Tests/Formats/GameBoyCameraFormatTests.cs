using GBTools.SkiaSharp.GameBoyCamera;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.Formats;

public class GameBoyCameraFormatTests
{
    [Fact]
    public void Format_exposes_expected_identity_values()
    {
        GameBoyCameraFormat format = GameBoyCameraFormat.Instance;

        Assert.Equal(GameBoyCameraConstants.FormatName, format.Name);
        Assert.Equal(GameBoyCameraConstants.DefaultMimeType, format.DefaultMimeType);
        Assert.Contains(GameBoyCameraConstants.DefaultMimeType, format.MimeTypes);
        Assert.Contains(GameBoyCameraConstants.DefaultFileExtension, format.FileExtensions);
    }

    [Fact]
    public void Detector_matches_canonical_header()
    {
        GameBoyCameraFormatDetector detector = new();
        byte[] header = GameBoyCameraConstants.CanonicalMagicHeader.ToArray();

        Assert.True(detector.TryDetectFormat(header));
        Assert.False(detector.TryDetectFormat("GB-BIN01"u8));
    }
}