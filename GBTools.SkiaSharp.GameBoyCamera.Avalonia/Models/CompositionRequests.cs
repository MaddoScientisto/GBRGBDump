using GBTools.SkiaSharp.GameBoyCamera.Composition;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;

public sealed record RgbCompositionRequest(
    GameBoyCameraCompositionChannelOrder ChannelOrder);

public sealed record DirectAverageCompositionRequest();

public sealed record SmartAverageCompositionRequest(
    GameBoyCameraCompositionChannelOrder ChannelOrder,
    GameBoyCameraAverageCompositionMode Mode);