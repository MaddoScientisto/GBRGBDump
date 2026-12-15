using System.IO.Compression;
using System.Text;
using GBRGBDump.Web.Static.Models;
using GBTools.SkiaSharp.GameBoyCamera;
using GBTools.SkiaSharp.GameBoyCamera.Codec;
using GBTools.SkiaSharp.GameBoyCamera.Compatibility;
using GBTools.SkiaSharp.GameBoyCamera.Metadata;
using GBTools.SkiaSharp.GameBoyCamera.Model;
using SkiaSharp;

namespace GBRGBDump.Web.Static.Services;

public sealed class GameBoyCameraWebCodec
{
    public IReadOnlyList<string> SupportedImportExtensions { get; } =
    [
        ".sav",
        ".srm",
        ".gb",
        ".gbc",
        ".rom",
        ".bin",
        ".json",
        ".gbci",
    ];

    public IReadOnlyList<ImportedPhoto> Import(string fileName, byte[] data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(data);

        (GameBoyCameraSourceKind sourceKind, GbcAlbum album) = LoadImport(fileName, data);

        List<ImportedPhoto> photos = new(album.Photos.Count);
        for (int index = 0; index < album.Photos.Count; index++)
        {
            GbcPhoto photo = album.Photos[index];
            using SKBitmap rendered = GameBoyCameraImageCodec.RenderPhoto(photo);
            using MemoryStream previewStream = new();
            previewStream.Write(GameBoyCameraImageCodec.EncodePng(rendered));

            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string displayName = album.Photos.Count == 1
                ? baseName
                : $"{baseName}-{index + 1:D2}";

            photos.Add(new ImportedPhoto(
                fileName,
                index,
                displayName,
                sourceKind,
                photo,
                $"data:image/png;base64,{Convert.ToBase64String(previewStream.ToArray())}",
                rendered.Width,
                rendered.Height));
        }

        return photos;
    }

    public async Task<ExportDownload> ExportAsync(IReadOnlyList<ImportedPhoto> photos, ExportFormat format, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photos);

        if (photos.Count == 0)
        {
            throw new InvalidOperationException("Import at least one photo before exporting.");
        }

        if (format != ExportFormat.Json && photos.Count == 1)
        {
            return ExportSinglePhoto(photos[0], format);
        }

        return format == ExportFormat.Json
            ? await ExportJsonAsync(photos, cancellationToken)
            : ExportArchive(photos, format);
    }

    private static async Task<ExportDownload> ExportJsonAsync(IReadOnlyList<ImportedPhoto> photos, CancellationToken cancellationToken)
    {
        GbcAlbum album = new(
            new GameBoyCameraAlbumMetadata(GameBoyCameraSourceKind.GbPrinterWebJson, null, 0, "album", null),
            photos.Select(static photo => photo.Photo).ToArray());

        string[] names = photos.Select(static photo => photo.DisplayName).ToArray();
        using MemoryStream stream = new();
        await GameBoyCameraCompatibility.ExportGbPrinterWebJsonAsync(
            album,
            stream,
            new GameBoyCameraJsonExportOptions
            {
                TitleFactory = (index, _) => names[index],
            },
            cancellationToken);

        return new ExportDownload("gbrgbdump-export.json", "application/json", stream.ToArray());
    }

    private static ExportDownload ExportArchive(IReadOnlyList<ImportedPhoto> photos, ExportFormat format)
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            for (int index = 0; index < photos.Count; index++)
            {
                ImportedPhoto photo = photos[index];
                string entryName = $"{index + 1:D3}-{SanitizeFileName(photo.DisplayName)}.{GetFileExtension(format)}";
                ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                using Stream entryStream = entry.Open();
                WritePhoto(entryStream, photo.Photo, format);
            }
        }

        return new ExportDownload(
            $"gbrgbdump-{format.ToString().ToLowerInvariant()}.zip",
            "application/zip",
            stream.ToArray());
    }

    private static ExportDownload ExportSinglePhoto(ImportedPhoto photo, ExportFormat format)
    {
        using MemoryStream stream = new();
        WritePhoto(stream, photo.Photo, format);

        return new ExportDownload(
            $"{SanitizeFileName(photo.DisplayName)}.{GetFileExtension(format)}",
            GetContentType(format),
            stream.ToArray());
    }

    private static void WritePhoto(Stream stream, GbcPhoto photo, ExportFormat format)
    {
        switch (format)
        {
            case ExportFormat.Png:
            case ExportFormat.Gif:
            case ExportFormat.Jpeg:
            case ExportFormat.Bmp:
                WriteRenderedImage(stream, photo, format);
                break;
            case ExportFormat.GbBin:
                WriteGbBin(stream, photo);
                break;
            case ExportFormat.GbBinBase64:
                WriteGbBinBase64(stream, photo);
                break;
            case ExportFormat.Gbci:
                WriteCanonical(stream, photo);
                break;
            case ExportFormat.Txt:
                WriteTxt(stream, photo);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported export format.");
        }
    }

    private static void WriteRenderedImage(Stream stream, GbcPhoto photo, ExportFormat format)
    {
        using SKBitmap rendered = GameBoyCameraImageCodec.RenderPhoto(photo);

        switch (format)
        {
            case ExportFormat.Png:
                WriteEncodedImage(rendered, stream, SKEncodedImageFormat.Png);
                break;
            case ExportFormat.Gif:
                WriteEncodedImage(rendered, stream, SKEncodedImageFormat.Gif);
                break;
            case ExportFormat.Jpeg:
                WriteEncodedImage(rendered, stream, SKEncodedImageFormat.Jpeg);
                break;
            case ExportFormat.Bmp:
                WriteEncodedImage(rendered, stream, SKEncodedImageFormat.Bmp);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported rendered export format.");
        }
    }

    private static void WriteGbBin(Stream stream, GbcPhoto photo)
    {
        stream.Write("GB-BIN01"u8);
        foreach (GbcTile2Bpp tile in photo.TileGrid.Tiles)
        {
            stream.Write(tile.Bytes.Span);
        }
    }

    private static void WriteGbBinBase64(Stream stream, GbcPhoto photo)
    {
        using MemoryStream binaryStream = new();
        WriteGbBin(binaryStream, photo);

        using StreamWriter writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        writer.Write(Convert.ToBase64String(binaryStream.ToArray()));
        writer.Flush();
    }

    private static void WriteTxt(Stream stream, GbcPhoto photo)
    {
        string payload = string.Join(
            "\n",
            GameBoyCameraImageCodec.FormatTiles(photo.TileGrid)
                .Select(static tile => tile.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant()));

        using StreamWriter writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        writer.Write(payload);
        writer.Flush();
    }

    private static void WriteCanonical(Stream stream, GbcPhoto photo)
    {
        if (!IsCanonicalGrid(photo.TileGrid))
        {
            throw new InvalidOperationException("GBCI export only supports 128x112 or 160x144 tile grids. Choose JSON, PNG, GIF, JPEG, BMP, or GB-BIN01 for this import.");
        }

        using SKBitmap rendered = GameBoyCameraImageCodec.RenderPhoto(photo);
        GameBoyCameraEncoder.Encode(rendered, stream);
    }

    private static bool IsCanonicalGrid(GbcTileGrid grid) =>
        (grid.WidthInTiles == GameBoyCameraConstants.RawPhotoTileWidth && grid.HeightInTiles == GameBoyCameraConstants.RawPhotoTileHeight)
        || (grid.WidthInTiles == GameBoyCameraConstants.FramedPhotoTileWidth && grid.HeightInTiles == GameBoyCameraConstants.FramedPhotoTileHeight);

    private static GbcAlbum LoadAlbum(GameBoyCameraSourceKind sourceKind, byte[] data)
    {
        using MemoryStream stream = new(data, writable: false);
        GameBoyCameraLoadOptions options = new()
        {
            SourceKind = sourceKind,
            FrameMode = GameBoyCameraFrameMode.Keep,
        };

        return sourceKind switch
        {
            GameBoyCameraSourceKind.SaveDump => GameBoyCameraCompatibility.LoadSaveAlbum(stream, options),
            GameBoyCameraSourceKind.RomDump => GameBoyCameraCompatibility.LoadRomAlbum(stream, options),
            GameBoyCameraSourceKind.GbBin => GameBoyCameraCompatibility.LoadGbBinAlbum(stream, options),
            GameBoyCameraSourceKind.GbPrinterWebJson => GameBoyCameraCompatibility.LoadGbPrinterWebAlbum(stream, options),
            GameBoyCameraSourceKind.Canonical => LoadCanonicalAlbum(stream),
            _ => throw new ArgumentOutOfRangeException(nameof(sourceKind), sourceKind, "Unsupported source kind."),
        };
    }

    private static GbcAlbum LoadCanonicalAlbum(Stream stream)
    {
        using SKBitmap image = GameBoyCameraDecoder.DecodeCanonical(stream);
        GbcTileGrid grid = GameBoyCameraImageCodec.EncodeToTileGrid(image);
        return new GbcAlbum(
            new GameBoyCameraAlbumMetadata(GameBoyCameraSourceKind.Canonical, null, 0, null, null),
            [new GbcPhoto(grid, null, null, null)]);
    }

    private static (GameBoyCameraSourceKind SourceKind, GbcAlbum Album) LoadImport(string fileName, byte[] data)
    {
        string extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (data.StartsWith(GameBoyCameraConstants.CanonicalMagicHeader))
        {
            return (GameBoyCameraSourceKind.Canonical, LoadCanonicalAlbum(new MemoryStream(data, writable: false)));
        }

        if (data.StartsWith("GB-BIN01"u8))
        {
            return (GameBoyCameraSourceKind.GbBin, LoadAlbum(GameBoyCameraSourceKind.GbBin, data));
        }

        return extension switch
        {
            ".json" => (GameBoyCameraSourceKind.GbPrinterWebJson, LoadAlbum(GameBoyCameraSourceKind.GbPrinterWebJson, data)),
            ".gbci" => (GameBoyCameraSourceKind.Canonical, LoadCanonicalAlbum(new MemoryStream(data, writable: false))),
            ".gb" or ".gbc" or ".rom" => (GameBoyCameraSourceKind.RomDump, LoadAlbum(GameBoyCameraSourceKind.RomDump, data)),
            ".sav" or ".srm" => (GameBoyCameraSourceKind.SaveDump, LoadAlbum(GameBoyCameraSourceKind.SaveDump, data)),
            ".bin" => (GameBoyCameraSourceKind.GbBin, LoadRawBinaryTileAlbum(data)),
            _ when LooksLikeJson(data) => (GameBoyCameraSourceKind.GbPrinterWebJson, LoadAlbum(GameBoyCameraSourceKind.GbPrinterWebJson, data)),
            _ => throw new InvalidDataException($"Unsupported file type for '{fileName}'.")
        };
    }

    private static GbcAlbum LoadRawBinaryTileAlbum(byte[] data)
    {
        if (data.Length == 0)
        {
            throw new InvalidDataException("Binary tile payload is empty.");
        }

        byte[] tileBytes = data.ToArray();
        if (tileBytes.Length % GameBoyCameraConstants.TileByteCount != 0)
        {
            int paddedLength = ((tileBytes.Length / GameBoyCameraConstants.TileByteCount) + 1) * GameBoyCameraConstants.TileByteCount;
            Array.Resize(ref tileBytes, paddedLength);
            tileBytes.AsSpan(data.Length).Fill(0xFF);
        }

        GbcTileGrid grid = GameBoyCameraImageCodec.ParseBinaryTilePayload(tileBytes);
        return new GbcAlbum(
            new GameBoyCameraAlbumMetadata(GameBoyCameraSourceKind.GbBin, null, 0, null, null),
            [new GbcPhoto(grid, null, null, null)]);
    }

    private static bool LooksLikeJson(ReadOnlySpan<byte> data)
    {
        for (int index = 0; index < data.Length; index++)
        {
            byte value = data[index];
            if (value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
            {
                continue;
            }

            return value is (byte)'{' or (byte)'[';
        }

        return false;
    }

    private static string GetFileExtension(ExportFormat format) => format switch
    {
        ExportFormat.Png => "png",
        ExportFormat.Gif => "gif",
        ExportFormat.Jpeg => "jpg",
        ExportFormat.Bmp => "bmp",
        ExportFormat.GbBin => "bin",
        ExportFormat.GbBinBase64 => "b64",
        ExportFormat.Gbci => GameBoyCameraConstants.DefaultFileExtension,
        ExportFormat.Txt => "txt",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported export format."),
    };

    private static string GetContentType(ExportFormat format) => format switch
    {
        ExportFormat.Json => "application/json",
        ExportFormat.Png => "image/png",
        ExportFormat.Gif => "image/gif",
        ExportFormat.Jpeg => "image/jpeg",
        ExportFormat.Bmp => "image/bmp",
        ExportFormat.GbBin => "application/octet-stream",
        ExportFormat.GbBinBase64 => "text/plain",
        ExportFormat.Gbci => GameBoyCameraConstants.DefaultMimeType,
        ExportFormat.Txt => "text/plain",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported export format."),
    };

    private static string SanitizeFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "photo";
        }

        HashSet<char> invalidChars = Path.GetInvalidFileNameChars().ToHashSet();
        char[] chars = value
            .Trim()
            .Select(character => invalidChars.Contains(character) || char.IsWhiteSpace(character) ? '-' : char.ToLowerInvariant(character))
            .ToArray();

        string sanitized = new string(chars).Trim('-');
        return string.IsNullOrWhiteSpace(sanitized) ? "photo" : sanitized;
    }

    private static void WriteEncodedImage(SKBitmap bitmap, Stream stream, SKEncodedImageFormat format)
    {
        if (format == SKEncodedImageFormat.Bmp)
        {
            WriteBitmapAsBmp(bitmap, stream);
            return;
        }

        if (format == SKEncodedImageFormat.Gif)
        {
            WriteBitmapAsGif(bitmap, stream);
            return;
        }

        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(format, 100)
            ?? throw new InvalidOperationException($"SkiaSharp could not encode the image as {format}.");
        data.SaveTo(stream);
    }

    private static void WriteBitmapAsBmp(SKBitmap bitmap, Stream stream)
    {
        int rowSize = checked((bitmap.Width * 3 + 3) & ~3);
        int imageSize = checked(rowSize * bitmap.Height);

        using BinaryWriter writer = new(stream, Encoding.ASCII, leaveOpen: true);
        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(checked(54 + imageSize));
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(bitmap.Width);
        writer.Write(bitmap.Height);
        writer.Write((short)1);
        writer.Write((short)24);
        writer.Write(0);
        writer.Write(imageSize);
        writer.Write(2835);
        writer.Write(2835);
        writer.Write(0);
        writer.Write(0);

        byte[] row = new byte[rowSize];
        for (int y = bitmap.Height - 1; y >= 0; y--)
        {
            Array.Clear(row);
            for (int x = 0; x < bitmap.Width; x++)
            {
                SKColor pixel = bitmap.GetPixel(x, y);
                int offset = x * 3;
                row[offset] = pixel.Blue;
                row[offset + 1] = pixel.Green;
                row[offset + 2] = pixel.Red;
            }

            writer.Write(row);
        }
    }

    private static void WriteBitmapAsGif(SKBitmap bitmap, Stream stream)
    {
        if (bitmap.Width > ushort.MaxValue || bitmap.Height > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(bitmap), "GIF dimensions cannot exceed 65535 pixels.");
        }

        using BinaryWriter writer = new(stream, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("GIF89a"));
        writer.Write((ushort)bitmap.Width);
        writer.Write((ushort)bitmap.Height);
        writer.Write((byte)0xF7);
        writer.Write((byte)0);
        writer.Write((byte)0);

        for (int index = 0; index < 256; index++)
        {
            byte red = (byte)(((index >> 5) & 0x07) * 255 / 7);
            byte green = (byte)(((index >> 2) & 0x07) * 255 / 7);
            byte blue = (byte)((index & 0x03) * 255 / 3);
            writer.Write(red);
            writer.Write(green);
            writer.Write(blue);
        }

        writer.Write(new byte[] { 0x21, 0xF9, 0x04, 0x00, 0x00, 0x00, 0x00, 0x00 });
        writer.Write((byte)0x2C);
        writer.Write((ushort)0);
        writer.Write((ushort)0);
        writer.Write((ushort)bitmap.Width);
        writer.Write((ushort)bitmap.Height);
        writer.Write((byte)0);
        writer.Write((byte)8);

        using MemoryStream compressed = new();
        GifCodeBitWriter bitWriter = new(compressed);
        bitWriter.Write(256);
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                SKColor pixel = bitmap.GetPixel(x, y);
                int index = (pixel.Red & 0xE0)
                    | ((pixel.Green & 0xE0) >> 3)
                    | ((pixel.Blue & 0xC0) >> 6);
                bitWriter.Write(index);
                bitWriter.Write(256);
            }
        }

        bitWriter.Write(257);
        bitWriter.Flush();
        byte[] data = compressed.ToArray();
        for (int offset = 0; offset < data.Length; offset += 255)
        {
            int count = Math.Min(255, data.Length - offset);
            writer.Write((byte)count);
            writer.Write(data, offset, count);
        }

        writer.Write((byte)0);
        writer.Write((byte)0x3B);
    }

    private sealed class GifCodeBitWriter(Stream stream)
    {
        private int _buffer;
        private int _bitCount;

        public void Write(int code)
        {
            _buffer |= code << _bitCount;
            _bitCount += 9;
            while (_bitCount >= 8)
            {
                stream.WriteByte((byte)_buffer);
                _buffer >>= 8;
                _bitCount -= 8;
            }
        }

        public void Flush()
        {
            if (_bitCount > 0)
            {
                stream.WriteByte((byte)_buffer);
                _buffer = 0;
                _bitCount = 0;
            }
        }
    }
}