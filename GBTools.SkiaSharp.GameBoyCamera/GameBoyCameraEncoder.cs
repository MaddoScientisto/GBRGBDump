using GBTools.SkiaSharp.GameBoyCamera.Codec;
using GBTools.SkiaSharp.GameBoyCamera.Model;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera;

public static class GameBoyCameraEncoder
{
    public static void Encode(SKBitmap image, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(stream);

        GbcTileGrid grid = GameBoyCameraImageCodec.EncodeToTileGrid(image, GameBoyCameraPalette.Default);
        byte[] thumbnail = GameBoyCameraImageCodec.CreateThumbnailBytes(image, GameBoyCameraPalette.Default);

        using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(GameBoyCameraConstants.CanonicalMagicHeader);
        writer.Write((byte)1);
        writer.Write((byte)1);
        writer.Write((byte)grid.WidthInTiles);
        writer.Write((byte)grid.HeightInTiles);
        writer.Write(grid.Tiles.Count * GameBoyCameraConstants.TileByteCount);
        writer.Write(thumbnail.Length);
        writer.Write((short)0);

        foreach (GbcTile2Bpp tile in grid.Tiles)
        {
            writer.Write(tile.Bytes.Span);
        }

        writer.Write(thumbnail);
    }
}