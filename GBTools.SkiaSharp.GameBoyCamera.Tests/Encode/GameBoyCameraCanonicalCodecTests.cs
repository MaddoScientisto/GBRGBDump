using GBTools.SkiaSharp.GameBoyCamera.Codec;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.Encode;

public class GameBoyCameraCanonicalCodecTests
{
    [Fact]
    public void Encoder_and_decoder_round_trip_canonical_photo()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using MemoryStream stream = new();

        GameBoyCameraEncoder.Encode(image, stream);
        stream.Position = 0;
        using SKBitmap decoded = GameBoyCameraDecoder.Decode(stream);

        Assert.Equal(image.Width, decoded.Width);
        Assert.Equal(image.Height, decoded.Height);
        Assert.Equal(image.GetPixel(0, 0), decoded.GetPixel(0, 0));
    }

    [Fact]
    public void Encoder_supports_framed_images()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.FramedPhotoTileWidth, GameBoyCameraConstants.FramedPhotoTileHeight);
        using MemoryStream stream = new();

        GameBoyCameraEncoder.Encode(image, stream);
        stream.Position = 0;
        using SKBitmap decoded = GameBoyCameraDecoder.Decode(stream);

        Assert.Equal(160, decoded.Width);
        Assert.Equal(144, decoded.Height);
    }

    private static SKBitmap CreateRenderedImage(int widthInTiles, int heightInTiles)
    {
        string[] rawTiles = Enumerable.Range(0, widthInTiles * heightInTiles)
            .Select(index => string.Join(" ", Enumerable.Repeat((index % 256).ToString("X2"), 16)))
            .ToArray();
        return GameBoyCameraTileGridRenderer.Render(GameBoyCameraTileGridFactory.CreateFromTextTiles(rawTiles, widthInTiles));
    }
}