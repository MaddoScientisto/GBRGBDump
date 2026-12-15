using GBTools.SkiaSharp.GameBoyCamera.Lite;
using GBTools.SkiaSharp.GameBoyCamera.Codec;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.Compatibility;

public class GameBoyCameraLiteIntegrationTests
{
    [Fact]
    public async Task Decode_raw_bin_fixture_and_write_png_to_temp_folder()
    {
        string artifactPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "TestArtifacts", "photo-01.gbci-01_test.bin"));
        Assert.True(File.Exists(artifactPath), $"Expected test artifact at '{artifactPath}'.");

        byte[] binBytes = await File.ReadAllBytesAsync(artifactPath);

        using SKBitmap image = GameBoyCameraBinDecoder.Decode(binBytes);

        string outputDirectory = Path.Combine(Path.GetTempPath(), "GBTools.SkiaSharp.GameBoyCamera.Lite.Tests");
        Directory.CreateDirectory(outputDirectory);

        string outputPath = Path.Combine(outputDirectory, $"{Path.GetFileNameWithoutExtension(artifactPath)}.png");
        await File.WriteAllBytesAsync(outputPath, GameBoyCameraImageCodec.EncodePng(image));

        Assert.Equal(160, image.Width);
        Assert.Equal(144, image.Height);
        Assert.True(File.Exists(outputPath), $"Expected PNG output at '{outputPath}'.");

        FileInfo fileInfo = new(outputPath);
        Assert.True(fileInfo.Length > 0, $"Expected non-empty PNG output at '{outputPath}'.");
    }
}