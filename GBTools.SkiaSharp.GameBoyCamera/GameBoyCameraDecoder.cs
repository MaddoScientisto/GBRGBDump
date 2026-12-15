using GBTools.SkiaSharp.GameBoyCamera.Codec;
using GBTools.SkiaSharp.GameBoyCamera.Model;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera;

public static class GameBoyCameraDecoder
{
    public static SKBitmap Decode(Stream stream) => DecodeCanonical(stream);

    public static SKBitmap DecodeCanonical(Stream stream)
    {
        CanonicalHeader header = ReadHeader(stream);
        byte[] tileBytes = new byte[header.TileDataLength];
        int bytesRead = stream.Read(tileBytes, 0, tileBytes.Length);
        if (bytesRead != tileBytes.Length)
        {
            throw new EndOfStreamException("Unexpected end of stream while reading tile payload.");
        }

        if (header.ThumbnailLength > 0)
        {
            stream.Position += header.ThumbnailLength;
        }

        GbcTileGrid grid = GameBoyCameraTileGridFactory.CreateFromBinary(tileBytes, header.WidthInTiles);
        return GameBoyCameraTileGridRenderer.Render(grid);
    }

    internal static CanonicalHeader ReadHeader(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        Span<byte> prefix = stackalloc byte[GameBoyCameraConstants.CanonicalMagicHeader.Length];
        if (stream.Read(prefix) != prefix.Length || !prefix.SequenceEqual(GameBoyCameraConstants.CanonicalMagicHeader))
        {
            throw new InvalidDataException("Stream is not a Game Boy Camera canonical image.");
        }

        Span<byte> buffer = stackalloc byte[14];
        if (stream.Read(buffer) != buffer.Length)
        {
            throw new EndOfStreamException("Unexpected end of stream while reading canonical header.");
        }

        byte version = buffer[0];
        byte flags = buffer[1];
        int widthInTiles = buffer[2];
        int heightInTiles = buffer[3];
        int tileDataLength = BitConverter.ToInt32(buffer[4..8]);
        int thumbnailLength = BitConverter.ToInt32(buffer[8..12]);
        int metadataLength = BitConverter.ToInt16(buffer[12..14]);

        if (version != 1)
        {
            throw new InvalidDataException($"Unsupported canonical format version {version}.");
        }

        return new CanonicalHeader(version, flags, widthInTiles, heightInTiles, tileDataLength, thumbnailLength, metadataLength);
    }

    internal readonly record struct CanonicalHeader(
        byte Version,
        byte Flags,
        int WidthInTiles,
        int HeightInTiles,
        int TileDataLength,
        int ThumbnailLength,
        int MetadataLength);
}