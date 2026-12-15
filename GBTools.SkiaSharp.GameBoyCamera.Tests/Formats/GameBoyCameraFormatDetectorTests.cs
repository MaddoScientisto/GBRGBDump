using GBTools.SkiaSharp.GameBoyCamera;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.ConfigurationTests;

public class GameBoyCameraFormatDetectorTests
{
    [Fact]
    public void TryDetectFormat_matches_the_canonical_header()
    {
        GameBoyCameraFormatDetector detector = new();
        Assert.True(detector.TryDetectFormat(GameBoyCameraConstants.CanonicalMagicHeader));
        Assert.False(detector.TryDetectFormat("not-gbci"u8));
    }
}