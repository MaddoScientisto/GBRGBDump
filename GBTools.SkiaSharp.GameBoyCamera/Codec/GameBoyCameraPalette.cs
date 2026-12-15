using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Codec;

public sealed class GameBoyCameraPalette
{
    public static GameBoyCameraPalette Default { get; } = new(
        new SKColor(255, 255, 255, 255),
        new SKColor(170, 170, 170, 255),
        new SKColor(85, 85, 85, 255),
        new SKColor(0, 0, 0, 255));

    public GameBoyCameraPalette(SKColor color0, SKColor color1, SKColor color2, SKColor color3)
    {
        Colors = [color0, color1, color2, color3];
    }

    public IReadOnlyList<SKColor> Colors { get; }

    public SKColor this[int index] => Colors[index];
}