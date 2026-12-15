using GBTools.SkiaSharp.GameBoyCamera.Codec;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.Codec;

public class GameBoyCameraTileGridRendererTests
{
    [Fact]
    public void Render_creates_expected_dimensions_and_palette_colors()
    {
        var tile = GameBoyCameraTileCodec.EncodeFromColorIndexes([
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
            0, 1, 2, 3, 0, 1, 2, 3,
        ]);
        var grid = new Model.GbcTileGrid(1, 1, [tile]);

        using var image = GameBoyCameraTileGridRenderer.Render(grid);

        Assert.Equal(8, image.Width);
        Assert.Equal(8, image.Height);
        Assert.Equal(GameBoyCameraPalette.Default[0], image.GetPixel(0, 0));
        Assert.Equal(GameBoyCameraPalette.Default[1], image.GetPixel(1, 0));
        Assert.Equal(GameBoyCameraPalette.Default[2], image.GetPixel(2, 0));
        Assert.Equal(GameBoyCameraPalette.Default[3], image.GetPixel(3, 0));
    }

    [Fact]
    public void ResizeNearestNeighbor_preserves_pixel_art_blocks()
    {
        using SKBitmap image = new(2, 2);
        image.SetPixel(0, 0, SKColors.Red);
        image.SetPixel(1, 0, SKColors.Green);
        image.SetPixel(0, 1, SKColors.Blue);
        image.SetPixel(1, 1, SKColors.White);

        using SKBitmap scaled = GameBoyCameraImageCodec.ResizeNearestNeighbor(image, 4, 4);

        Assert.Equal(SKColors.Red, scaled.GetPixel(1, 1));
        Assert.Equal(SKColors.Green, scaled.GetPixel(2, 1));
        Assert.Equal(SKColors.Blue, scaled.GetPixel(1, 2));
        Assert.Equal(SKColors.White, scaled.GetPixel(2, 2));
    }
}