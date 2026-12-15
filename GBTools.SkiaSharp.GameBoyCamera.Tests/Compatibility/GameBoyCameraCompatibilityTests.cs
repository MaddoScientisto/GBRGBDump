using System.Text;
using System.Text.Json;
using GBTools.SkiaSharp.GameBoyCamera.Codec;
using GBTools.SkiaSharp.GameBoyCamera.Compatibility;
using GBTools.SkiaSharp.GameBoyCamera.Model;
using GBTools.SkiaSharp.GameBoyCamera.Tests.Fixtures;
using GBRGBDump.Web.Static.Models;
using GBRGBDump.Web.Static.Services;
using SkiaSharp;

namespace GBTools.SkiaSharp.GameBoyCamera.Tests.Compatibility;

public class GameBoyCameraCompatibilityTests
{
    [Fact]
    public void LoadGbBin_decodes_raw_tile_payload()
    {
        byte[] tileBytes = CreateTileBytes(224);
        using MemoryStream stream = new();
        stream.Write("GB-BIN01"u8);
        stream.Write(tileBytes);
        stream.Position = 0;

        using SKBitmap image = Assert.Single(GameBoyCameraCompatibility.LoadGbBin(stream));

        Assert.Equal(128, image.Width);
        Assert.Equal(112, image.Height);
    }

    [Fact]
    public void LoadSaveDump_decodes_last_seen_photo()
    {
        byte[] save = GameBoyCameraFixtureFactory.CreateSaveFixture();

        using MemoryStream stream = new(save);
        IReadOnlyList<SKBitmap> images = GameBoyCameraCompatibility.LoadSaveDump(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Strip,
        });

        SKBitmap image = images[0];
        Assert.Equal(128, image.Width);
        Assert.Equal(112, image.Height);
        Assert.Equal(3, images.Count);
        foreach (SKBitmap decoded in images)
        {
            decoded.Dispose();
        }
    }

    [Fact]
    public async Task ExportGbPrinterWebJsonAsync_round_trips_images()
    {
        using SKBitmap original = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using MemoryStream stream = new();

        await GameBoyCameraCompatibility.ExportGbPrinterWebJsonAsync(original, stream);
        stream.Position = 0;

        IReadOnlyList<SKBitmap> roundTrippedImages = GameBoyCameraCompatibility.LoadGbPrinterWebJson(stream);
        SKBitmap roundTripped = Assert.Single(roundTrippedImages);

        Assert.Equal(original.Width, roundTripped.Width);
        Assert.Equal(original.Height, roundTripped.Height);
        roundTripped.Dispose();
    }

    [Fact]
    public async Task ExportGbPrinterWebJsonAsync_preserves_a_list_of_images()
    {
        using SKBitmap first = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using SKBitmap second = CreateRenderedImage(GameBoyCameraConstants.FramedPhotoTileWidth, GameBoyCameraConstants.FramedPhotoTileHeight);
        using MemoryStream stream = new();

        await GameBoyCameraCompatibility.ExportGbPrinterWebJsonAsync([first, second], stream);
        stream.Position = 0;
        IReadOnlyList<SKBitmap> roundTripped = GameBoyCameraCompatibility.LoadGbPrinterWebJson(stream);

        Assert.Equal(2, roundTripped.Count);
        Assert.Equal(128, roundTripped[0].Width);
        Assert.Equal(160, roundTripped[1].Width);
        foreach (SKBitmap image in roundTripped)
        {
            image.Dispose();
        }
    }

    [Theory]
    [InlineData(ExportFormat.Bmp, "BM")]
    [InlineData(ExportFormat.Gif, "GIF")]
    public async Task Web_export_preserves_bitmap_formats(ExportFormat format, string signature)
    {
        GbcTileGrid tileGrid = GameBoyCameraTileGridFactory.CreateFromBinary(new byte[GameBoyCameraConstants.TileByteCount], 1);
        ImportedPhoto photo = new(
            "source.bin",
            0,
            "photo",
            GameBoyCameraSourceKind.GbBin,
            new GbcPhoto(tileGrid, null, null, null),
            string.Empty,
            8,
            8);

        ExportDownload download = await new GameBoyCameraWebCodec().ExportAsync([photo], format);

        Assert.StartsWith(signature, System.Text.Encoding.ASCII.GetString(download.Bytes));
        using SKBitmap decoded = SKBitmap.Decode(download.Bytes)
            ?? throw new InvalidDataException($"SkiaSharp could not decode the exported {format} image.");
        Assert.Equal(8, decoded.Width);
        Assert.Equal(8, decoded.Height);
    }

    [Fact]
    public void LoadRomDump_reuses_save_dump_loader()
    {
        byte[] rom = GameBoyCameraFixtureFactory.CreateSaveFixture();

        using MemoryStream stream = new(rom);
        IReadOnlyList<SKBitmap> images = GameBoyCameraCompatibility.LoadRomDump(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Strip,
        });

        try
        {
            Assert.Equal(128, images[0].Width);
            Assert.Equal(112, images[0].Height);
        }
        finally
        {
            foreach (SKBitmap image in images)
            {
                image.Dispose();
            }
        }
    }

    [Fact]
    public void LoadSaveAlbum_sorts_by_album_index_when_requested()
    {
        byte[] save = GameBoyCameraFixtureFactory.CreateSaveFixture(reverseAlbumOrder: true);

        using MemoryStream stream = new(save);
        var album = GameBoyCameraCompatibility.LoadSaveAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Strip,
            ImportOrdering = GameBoyCameraImportOrdering.Album,
        });

        Assert.Equal(new[] { -1, 2, 5 }, album.Photos.Select(static photo => photo.Metadata!.AlbumIndex).ToArray());
    }

    [Fact]
    public void LoadSaveAlbum_can_decode_japanese_metadata()
    {
        byte[] save = GameBoyCameraFixtureFactory.CreateSaveFixture(cartIsJapanese: true);

        using MemoryStream stream = new(save);
        var album = GameBoyCameraCompatibility.LoadSaveAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Strip,
            CartIsJapanese = true,
        });

        Assert.Equal("PC-12345678", album.Photos[0].Metadata!.UserId);
        Assert.Contains("あいア", album.Photos[0].Metadata!.UserName);
    }

    [Fact]
    public void LoadSaveAlbum_extracts_pxlr_metadata()
    {
        byte[] save = GameBoyCameraFixtureFactory.CreateSaveFixture(romType: "pxlr");

        using MemoryStream stream = new(save);
        var album = GameBoyCameraCompatibility.LoadSaveAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Strip,
        });

        var metadata = album.Photos.First(static photo => photo.Metadata!.AlbumIndex >= 0).Metadata!;
        Assert.Equal("pxlr", metadata.RomType);
        Assert.Equal("32.0 (d)", metadata.Gain);
        Assert.Equal("Low/Off", metadata.DitherSet);
    }

    [Fact]
    public void LoadRomAlbum_extracts_photo_metadata_from_fixture()
    {
        byte[] rom = GameBoyCameraFixtureFactory.CreatePhotoRomFixture();

        using MemoryStream stream = new(rom);
        var album = GameBoyCameraCompatibility.LoadRomAlbum(stream, new GameBoyCameraLoadOptions
        {
            SourceKind = GameBoyCameraSourceKind.RomDump,
            FrameMode = GameBoyCameraFrameMode.Strip,
            ForceMagicCheck = false,
            IncludeLastSeen = false,
        });

        var metadata = Assert.Single(album.Photos).Metadata!;
        Assert.Equal("photo", metadata.RomType);
        Assert.Equal("positive", metadata.CaptureMode);
        Assert.Equal("0.992mV", metadata.VoltageOutput);
    }

    [Fact]
    public void LoadGbBinAlbum_pads_incomplete_last_tile_with_black_bytes()
    {
        byte[] gbBin = GameBoyCameraFixtureFactory.CreateGbBinFixture(incompleteTile: true);

        using MemoryStream stream = new(gbBin);
        var album = GameBoyCameraCompatibility.LoadGbBinAlbum(stream);

        var photo = Assert.Single(album.Photos);
        Assert.Equal(2, photo.TileGrid.Tiles.Count);
        Assert.Equal("42 BD 42 BD 42 BD 42 BD 42 BD 42 BD 42 BD 42 BD", GameBoyCameraTileTextCodec.FormatTile(photo.TileGrid.Tiles[0]));
        Assert.Equal("43 FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF", GameBoyCameraTileTextCodec.FormatTile(photo.TileGrid.Tiles[1]));
    }

    [Fact]
    public void LoadGbPrinterWebAlbum_supports_legacy_frame_payloads()
    {
        byte[] json = GameBoyCameraFixtureFactory.CreateJsonFixture(legacyFramePayload: true);

        using MemoryStream stream = new(json);
        var album = GameBoyCameraCompatibility.LoadGbPrinterWebAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Extract,
        });

        var photo = Assert.Single(album.Photos);
        Assert.NotNull(photo.FrameOverlay);
        Assert.Equal(GameBoyCameraConstants.RawPhotoTileWidth, photo.TileGrid.WidthInTiles);
        Assert.Equal(GameBoyCameraConstants.RawPhotoTileHeight, photo.TileGrid.HeightInTiles);
    }

    [Fact]
    public void LoadGbPrinterWebAlbum_skips_invalid_entries_when_valid_photos_exist()
    {
        using JsonDocument validDocument = JsonDocument.Parse(GameBoyCameraFixtureFactory.CreateJsonFixture());
        JsonElement validRoot = validDocument.RootElement;
        JsonElement validImage = validRoot.GetProperty("state").GetProperty("images")[0];
        string validHash = validImage.GetProperty("hash").GetString()!;
        string validFrame = validImage.GetProperty("frame").GetString()!;

        var document = new Dictionary<string, object?>
        {
            ["state"] = new Dictionary<string, object?>
            {
                ["lastUpdateUTC"] = 1,
                ["version"] = 1,
                ["images"] = new object?[]
                {
                    new Dictionary<string, object?>
                    {
                        ["hash"] = "missing-payload",
                        ["title"] = "Broken",
                        ["created"] = "2026-04-14T00:00:00.0000000Z",
                        ["tags"] = Array.Empty<string>(),
                        ["palette"] = "default",
                        ["invertPalette"] = false,
                        ["framePalette"] = "default",
                        ["invertFramePalette"] = false,
                        ["frame"] = string.Empty,
                        ["lines"] = 224,
                    },
                    JsonSerializer.Deserialize<object>(validImage.GetRawText()),
                },
            },
            [validHash] = validRoot.GetProperty(validHash).GetString(),
            [$"frame-{validFrame}"] = validRoot.GetProperty($"frame-{validFrame}").GetString(),
        };

        using MemoryStream stream = new(JsonSerializer.SerializeToUtf8Bytes(document));
        GbcAlbum album = GameBoyCameraCompatibility.LoadGbPrinterWebAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Keep,
        });

        Assert.Single(album.Photos);
    }

    [Fact]
    public void ExportGbBin_writes_valid_header_and_tile_payload()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using MemoryStream stream = new();

        GameBoyCameraCompatibility.ExportGbBin(image, stream);

        byte[] bytes = stream.ToArray();
        Assert.True(bytes.AsSpan(0, 8).SequenceEqual("GB-BIN01"u8));
        Assert.Equal(8 + (224 * 16), bytes.Length);
    }

    [Fact]
    public void ExportTxt_writes_gb_printer_web_style_tile_lines()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using MemoryStream stream = new();

        GameBoyCameraCompatibility.ExportTxt(image, stream);

        string text = Encoding.UTF8.GetString(stream.ToArray());
        string[] lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Equal(224, lines.Length);
        Assert.All(lines, static line =>
        {
            Assert.Equal(32, line.Length);
            Assert.Matches("^[0-9A-F]{32}$", line);
        });
    }

    [Fact]
    public void ExportGbBinBase64_matches_gbbin_payload_when_decoded()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.RawPhotoTileWidth, GameBoyCameraConstants.RawPhotoTileHeight);
        using MemoryStream binaryStream = new();
        using MemoryStream base64Stream = new();

        GameBoyCameraCompatibility.ExportGbBin(image, binaryStream);
        GameBoyCameraCompatibility.ExportGbBinBase64(image, base64Stream);

        byte[] expected = binaryStream.ToArray();
        byte[] actual = Convert.FromBase64String(Encoding.UTF8.GetString(base64Stream.ToArray()));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void LoadGbBinAlbum_preserves_framed_dimensions_when_round_tripping()
    {
        using SKBitmap image = CreateRenderedImage(GameBoyCameraConstants.FramedPhotoTileWidth, GameBoyCameraConstants.FramedPhotoTileHeight);
        using MemoryStream stream = new();

        GameBoyCameraCompatibility.ExportGbBin(image, stream);
        stream.Position = 0;

        GbcAlbum album = GameBoyCameraCompatibility.LoadGbBinAlbum(stream, new GameBoyCameraLoadOptions
        {
            FrameMode = GameBoyCameraFrameMode.Keep,
        });

        GbcPhoto photo = Assert.Single(album.Photos);
        Assert.Equal(GameBoyCameraConstants.FramedPhotoTileWidth, photo.TileGrid.WidthInTiles);
        Assert.Equal(GameBoyCameraConstants.FramedPhotoTileHeight, photo.TileGrid.HeightInTiles);
    }

    private static byte[] CreateTileBytes(int tileCount)
    {
        byte[] bytes = new byte[tileCount * GameBoyCameraConstants.TileByteCount];
        for (int tileIndex = 0; tileIndex < tileCount; tileIndex++)
        {
            byte value = (byte)(tileIndex % 4 == 0 ? 0xFF : 0x00);
            for (int byteIndex = 0; byteIndex < GameBoyCameraConstants.TileByteCount; byteIndex++)
            {
                bytes[(tileIndex * GameBoyCameraConstants.TileByteCount) + byteIndex] = value;
            }
        }

        bytes[0] = 0xFF;
        bytes[1] = 0xAA;
        return bytes;
    }

    private static SKBitmap CreateRenderedImage(int widthInTiles, int heightInTiles)
    {
        string[] rawTiles = Enumerable.Range(0, widthInTiles * heightInTiles)
            .Select(index => string.Join(" ", Enumerable.Repeat((index % 256).ToString("X2"), 16)))
            .ToArray();
        return GameBoyCameraTileGridRenderer.Render(GameBoyCameraTileGridFactory.CreateFromTextTiles(rawTiles, widthInTiles));
    }
}