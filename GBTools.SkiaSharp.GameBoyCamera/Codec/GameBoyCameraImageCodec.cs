using System.Globalization;
using GBTools.SkiaSharp.GameBoyCamera.Model;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Codec;

public static class GameBoyCameraImageCodec
{
    public static SKBitmap RenderPhoto(GbcPhoto photo, GameBoyCameraPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(photo);

        if (photo.HasRenderedImage)
        {
            return FromRgbaPixels(photo.RenderedRgbaPixels!.Value.Span, photo.RenderedWidth, photo.RenderedHeight);
        }

        return GameBoyCameraTileGridRenderer.Render(photo.TileGrid, palette);
    }

    public static GbcTileGrid EncodeToTileGrid(SKBitmap image, GameBoyCameraPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(image);

        palette ??= GameBoyCameraPalette.Default;

        int widthInTiles = image.Width / GameBoyCameraConstants.TilePixelWidth;
        int heightInTiles = image.Height / GameBoyCameraConstants.TilePixelHeight;

        if (image.Width % GameBoyCameraConstants.TilePixelWidth != 0 || image.Height % GameBoyCameraConstants.TilePixelHeight != 0)
        {
            throw new ArgumentException("Image dimensions must be multiples of 8 pixels.", nameof(image));
        }

        bool validRaw = widthInTiles == GameBoyCameraConstants.RawPhotoTileWidth && heightInTiles == GameBoyCameraConstants.RawPhotoTileHeight;
        bool validFramed = widthInTiles == GameBoyCameraConstants.FramedPhotoTileWidth && heightInTiles == GameBoyCameraConstants.FramedPhotoTileHeight;
        if (!validRaw && !validFramed)
        {
            throw new ArgumentException("Game Boy Camera images must be either 128x112 or 160x144 pixels.", nameof(image));
        }

        List<GbcTile2Bpp> tiles = new(widthInTiles * heightInTiles);
        byte[] tilePixels = new byte[GameBoyCameraConstants.TilePixelWidth * GameBoyCameraConstants.TilePixelHeight];

        for (int tileY = 0; tileY < heightInTiles; tileY++)
        {
            for (int tileX = 0; tileX < widthInTiles; tileX++)
            {
                int pixelIndex = 0;
                for (int y = 0; y < GameBoyCameraConstants.TilePixelHeight; y++)
                {
                    for (int x = 0; x < GameBoyCameraConstants.TilePixelWidth; x++)
                    {
                        tilePixels[pixelIndex++] = (byte)GetClosestPaletteIndex(image.GetPixel((tileX * GameBoyCameraConstants.TilePixelWidth) + x, (tileY * GameBoyCameraConstants.TilePixelHeight) + y), palette);
                    }
                }

                tiles.Add(GameBoyCameraTileCodec.EncodeFromColorIndexes(tilePixels));
            }
        }

        return new GbcTileGrid(widthInTiles, heightInTiles, tiles);
    }

    public static byte[] CreateThumbnailBytes(SKBitmap image, GameBoyCameraPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        palette ??= GameBoyCameraPalette.Default;

        const int thumbnailWidth = 32;
        const int thumbnailHeight = 32;
        using SKBitmap resized = new(thumbnailWidth, thumbnailHeight);
        for (int y = 0; y < thumbnailHeight; y++)
        {
            int sourceY = (int)Math.Round(y * (image.Height - 1d) / Math.Max(1, thumbnailHeight - 1));
            for (int x = 0; x < thumbnailWidth; x++)
            {
                int sourceX = (int)Math.Round(x * (image.Width - 1d) / Math.Max(1, thumbnailWidth - 1));
                resized.SetPixel(x, y, image.GetPixel(sourceX, sourceY));
            }
        }

        GbcTileGrid grid = EncodeToArbitraryTileGrid(resized, palette);
        byte[] result = new byte[GbcThumbnail.ByteLength];
        for (int index = 0; index < grid.Tiles.Count; index++)
        {
            grid.Tiles[index].Bytes.Span.CopyTo(result.AsSpan(index * GameBoyCameraConstants.TileByteCount, GameBoyCameraConstants.TileByteCount));
        }

        return result;
    }

    public static IReadOnlyList<SKBitmap> RenderFrames(IReadOnlyList<GbcTileGrid> grids, GameBoyCameraPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(grids);

        if (grids.Count == 0)
        {
            throw new ArgumentException("At least one frame is required.", nameof(grids));
        }

        return grids.Select(grid => GameBoyCameraTileGridRenderer.Render(grid, palette)).ToArray();
    }

    public static IReadOnlyList<SKBitmap> RenderAlbum(GbcAlbum album, GameBoyCameraPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(album);

        if (album.Photos.Count == 0)
        {
            throw new ArgumentException("Album must contain at least one photo.", nameof(album));
        }

        return album.Photos.Select(photo => RenderPhoto(photo, palette)).ToArray();
    }

    public static byte[] CopyPixelData(SKBitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        byte[] result = new byte[image.Width * image.Height * 4];
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                SKColor pixel = image.GetPixel(x, y);
                int offset = ((y * image.Width) + x) * 4;
                result[offset] = pixel.Red;
                result[offset + 1] = pixel.Green;
                result[offset + 2] = pixel.Blue;
                result[offset + 3] = pixel.Alpha;
            }
        }

        return result;
    }

    public static byte[] EncodePng(SKBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("SkiaSharp could not encode the bitmap as PNG.");
        return data.ToArray();
    }

    public static SKBitmap ResizeNearestNeighbor(SKBitmap image, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        SKBitmap resized = new(width, height);
        try
        {
            for (int y = 0; y < height; y++)
            {
                int sourceY = (int)(((2L * y + 1) * image.Height) / (2L * height));
                for (int x = 0; x < width; x++)
                {
                    int sourceX = (int)(((2L * x + 1) * image.Width) / (2L * width));
                    resized.SetPixel(x, y, image.GetPixel(sourceX, sourceY));
                }
            }

            return resized;
        }
        catch
        {
            resized.Dispose();
            throw;
        }
    }

    private static SKBitmap FromRgbaPixels(ReadOnlySpan<byte> pixels, int width, int height)
    {
        if (pixels.Length != width * height * 4)
        {
            throw new InvalidDataException("Rendered pixel data length does not match the image dimensions.");
        }

        SKBitmap bitmap = new(width, height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = ((y * width) + x) * 4;
                bitmap.SetPixel(x, y, new SKColor(pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]));
            }
        }

        return bitmap;
    }

    public static IReadOnlyList<string> FormatTiles(GbcTileGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return grid.Tiles.Select(GameBoyCameraTileTextCodec.FormatTile).ToArray();
    }

    public static GbcTileGrid ParseBinaryTilePayload(ReadOnlySpan<byte> data, int? preferredWidthInTiles = null)
    {
        if (data.Length % GameBoyCameraConstants.TileByteCount != 0)
        {
            throw new ArgumentException("Binary tile payload length must be divisible by 16.", nameof(data));
        }

        int tileCount = data.Length / GameBoyCameraConstants.TileByteCount;
        int widthInTiles = preferredWidthInTiles ?? GuessWidthInTiles(tileCount);
        return GameBoyCameraTileGridFactory.CreateFromBinary(data, widthInTiles);
    }

    private static GbcTileGrid EncodeToArbitraryTileGrid(SKBitmap image, GameBoyCameraPalette palette)
    {
        int widthInTiles = image.Width / GameBoyCameraConstants.TilePixelWidth;
        int heightInTiles = image.Height / GameBoyCameraConstants.TilePixelHeight;
        List<GbcTile2Bpp> tiles = new(widthInTiles * heightInTiles);
        byte[] tilePixels = new byte[GameBoyCameraConstants.TilePixelWidth * GameBoyCameraConstants.TilePixelHeight];

        for (int tileY = 0; tileY < heightInTiles; tileY++)
        {
            for (int tileX = 0; tileX < widthInTiles; tileX++)
            {
                int pixelIndex = 0;
                for (int y = 0; y < GameBoyCameraConstants.TilePixelHeight; y++)
                {
                    for (int x = 0; x < GameBoyCameraConstants.TilePixelWidth; x++)
                    {
                        tilePixels[pixelIndex++] = (byte)GetClosestPaletteIndex(image.GetPixel((tileX * GameBoyCameraConstants.TilePixelWidth) + x, (tileY * GameBoyCameraConstants.TilePixelHeight) + y), palette);
                    }
                }

                tiles.Add(GameBoyCameraTileCodec.EncodeFromColorIndexes(tilePixels));
            }
        }

        return new GbcTileGrid(widthInTiles, heightInTiles, tiles);
    }

    private static int GetClosestPaletteIndex(SKColor color, GameBoyCameraPalette palette)
    {
        int bestIndex = 0;
        int bestDistance = int.MaxValue;
        for (int index = 0; index < palette.Colors.Count; index++)
        {
            SKColor paletteColor = palette[index];
            int red = color.Red - paletteColor.Red;
            int green = color.Green - paletteColor.Green;
            int blue = color.Blue - paletteColor.Blue;
            int alpha = color.Alpha - paletteColor.Alpha;
            int distance = (red * red) + (green * green) + (blue * blue) + (alpha * alpha);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = index;
            }
        }

        return bestIndex;
    }

    private static int GuessWidthInTiles(int tileCount)
    {
        if (tileCount == GameBoyCameraConstants.RawPhotoTileWidth * GameBoyCameraConstants.RawPhotoTileHeight)
        {
            return GameBoyCameraConstants.RawPhotoTileWidth;
        }

        if (tileCount == GameBoyCameraConstants.FramedPhotoTileWidth * GameBoyCameraConstants.FramedPhotoTileHeight)
        {
            return GameBoyCameraConstants.FramedPhotoTileWidth;
        }

        if (tileCount % GameBoyCameraConstants.RawPhotoTileWidth == 0)
        {
            return GameBoyCameraConstants.RawPhotoTileWidth;
        }

        if (tileCount % GameBoyCameraConstants.FramedPhotoTileWidth == 0)
        {
            return GameBoyCameraConstants.FramedPhotoTileWidth;
        }

        throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"Unable to infer a tile grid width for {tileCount} tiles."));
    }
}