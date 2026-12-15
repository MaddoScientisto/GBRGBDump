using System.Linq;
using GBTools.Common;
using SkiaSharp;

namespace GBTools.Graphics
{
    public interface IGameboyPrinterService
    {
        Task RenderAndSaveAsPng(List<string> rawTiles, string filePath);
        Task<string> RenderAndSaveToBase64Png(List<string> rawTiles);
        SKImage RenderImage(List<string> rawTiles);
        Task SaveImageAsync(SKImage image, string filePath);
        Task RenderAndHDRMerge(List<ImportItem> rawItems, string outputPath, AverageTypes averageType, ChannelOrder channelOrder);
    }

    public class GameboyPrinterService : IGameboyPrinterService
    {
        private const int TilePixelWidth = 8;
        private const int TilePixelHeight = 8;
        private const int TilesPerLine = 20;

        private readonly IRgbImageProcessingService _rgbImageProcessingService;

        public GameboyPrinterService(IRgbImageProcessingService rgbImageProcessingService)
        {
            _rgbImageProcessingService = rgbImageProcessingService;
        }

        public async Task RenderAndSaveAsPng(List<string> rawTiles, string filePath)
        {
            using var image = RenderImage(rawTiles);
            await SaveImageAsync(image, filePath);
        }

        public async Task<string> RenderAndSaveToBase64Png(List<string> rawTiles)
        {
            return await Task.Run(() =>
            {
                var tiles = ParseAndDecode(rawTiles);

                using var image = RenderTilesToBitmap(tiles);

                var base64EncodedImage = Utilities.CanvasToBase64(image);

                return base64EncodedImage;
            });


        }

        public SKImage RenderImage(List<string> rawTiles)
        {
            var tiles = ParseAndDecode(rawTiles);



            using var bitmap = RenderTilesToBitmap(tiles);
            return SKImage.FromBitmap(bitmap);
        }

        public async Task SaveImageAsync(SKImage image, string filePath)
        {
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            await using var stream = File.OpenWrite(filePath);
            data.SaveTo(stream);
            
        }

        public async Task RenderAndHDRMerge(List<ImportItem> rawItems, string outputPath, AverageTypes averageType, ChannelOrder channelOrder)
        {
            var renderedItems = RenderImages(rawItems);

            await _rgbImageProcessingService.ProcessImages(renderedItems, outputPath, channelOrder, averageType);
            
            foreach (var renderedGameBoyImage in renderedItems)
            {
                renderedGameBoyImage.RenderedImage?.Dispose();
            }

            // Do HDR
            // Save Images
            // Dispose

        }

        private List<RenderedGameBoyImage> RenderImages(List<ImportItem> rawItems)
        {
            var renderedItems = new List<RenderedGameBoyImage>();

            foreach (var importItem in rawItems)
            {
                var renderedItem = new RenderedGameBoyImage()
                {
                    RawData = importItem,
                    RenderedImage = RenderImage(importItem.Tiles)
                };
                renderedItems.Add(renderedItem);
            }

            return renderedItems;
        }

        private List<int[]> ParseAndDecode(List<string> rawTiles)
        {
            
            //var lines = rawBytes.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var tiles = new List<int[]>();

            foreach (var line in rawTiles)
            {
                var tile = Decode(line);
                if (tile != null)
                    tiles.Add(tile);
            }

            return tiles;
        }

        private int[] Decode(string rawBytes)
        {
            var bytes = new string(rawBytes.Where(c => "0123456789ABCDEFabcdef".Contains(c)).ToArray());
            if (bytes.Length != 32) return null;

            var byteArray = new byte[16];
            for (int i = 0; i < byteArray.Length; i++)
            {
                byteArray[i] = Convert.ToByte(bytes.Substring(i * 2, 2), 16);
            }

            var pixels = new int[TilePixelWidth * TilePixelHeight];
            for (int j = 0; j < TilePixelHeight; j++)
            {
                for (int i = 0; i < TilePixelWidth; i++)
                {
                    int hiBit = (byteArray[j * 2 + 1] >> (7 - i)) & 1;
                    int loBit = (byteArray[j * 2] >> (7 - i)) & 1;
                    pixels[j * TilePixelWidth + i] = (hiBit << 1) | loBit;
                }
            }
            return pixels;
        }

        private SKBitmap RenderTilesToBitmap(List<int[]> tiles)
        {
            int tileHeightCount = tiles.Count / TilesPerLine;
            int imageWidth = TilePixelWidth * TilesPerLine;
            int imageHeight = TilePixelHeight * tileHeightCount;
            
            var bitmap = new SKBitmap(imageWidth, imageHeight);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);

            for (int index = 0; index < tiles.Count; index++)
            {
                var pixels = tiles[index];
                int tileXOffset = index % TilesPerLine;
                int tileYOffset = index / TilesPerLine;

                for (int i = 0; i < TilePixelWidth; i++)
                {
                    for (int j = 0; j < TilePixelHeight; j++)
                    {
                        bitmap.SetPixel(
                            tileXOffset * TilePixelWidth + i,
                            tileYOffset * TilePixelHeight + j,
                            ColorFromPixelValue(pixels[j * TilePixelWidth + i]));
                    }
                }
            }

            return bitmap;
        }

        private SKColor ColorFromPixelValue(int value)
        {
            // Simple grayscale palette
            switch (value)
            {
                case 0: return SKColors.White;
                case 1: return SKColor.Parse("#AAAAAA");
                case 2: return SKColor.Parse("#555555");
                default: return SKColors.Black;
            }
        }
    }
}
