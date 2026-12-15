using GBTools.Common;
using SkiaSharp;

namespace GBTools.Graphics.Services;

public class ImageProcessingService
{
    public async Task<string> AverageAsync(List<string> base64Images)
    {
        if (base64Images == null || base64Images.Count == 0)
            throw new ArgumentException("List of base64 images cannot be empty.");

        List<SKBitmap> images = [];
        try
        {
            foreach (string base64Image in base64Images)
            {
                images.Add(DecodeBase64Image(base64Image));
            }

            using SKBitmap result = images[0].Copy();
            using SKCanvas canvas = new(result);
            for (int index = 1; index < images.Count; index++)
            {
                float alpha = 1f / (index + 1);
                using SKPaint paint = new()
                {
                    Color = SKColors.White.WithAlpha((byte)(255 * alpha)),
                };
                canvas.DrawBitmap(images[index], 0, 0, paint);
            }

            return await Task.Run(() => EncodeImageToBase64(result));
        }
        finally
        {
            foreach (SKBitmap image in images)
            {
                image.Dispose();
            }
        }
    }

    public async Task<List<string>> RGBMergeAsync(List<string> base64Images, ChannelOrder channelOrder)
    {
        if (base64Images == null || base64Images.Count % 3 != 0)
            throw new ArgumentException("The list must contain images divisible by 3.");

        List<SKBitmap> grayscaleImages = [];
        List<SKBitmap> rgbImages = [];
        try
        {
            foreach (string base64Image in base64Images)
            {
                grayscaleImages.Add(DecodeBase64ImageL8(base64Image));
            }

            int groupSize = grayscaleImages.Count / 3;
            for (int i = 0; i < groupSize; i++)
            {
                SKBitmap redChannel, greenChannel, blueChannel;
                switch (channelOrder)
                {
                    case ChannelOrder.Sequential:
                        redChannel = grayscaleImages[i];
                        greenChannel = grayscaleImages[i + groupSize];
                        blueChannel = grayscaleImages[i + (2 * groupSize)];
                        break;
                    case ChannelOrder.Interleaved:
                        redChannel = grayscaleImages[3 * i];
                        greenChannel = grayscaleImages[3 * i + 1];
                        blueChannel = grayscaleImages[3 * i + 2];
                        break;
                    default:
                        throw new ArgumentException("Unsupported channel order.");
                }

                if (redChannel.Width != greenChannel.Width
                    || redChannel.Width != blueChannel.Width
                    || redChannel.Height != greenChannel.Height
                    || redChannel.Height != blueChannel.Height)
                {
                    throw new InvalidDataException("Channel images in each RGB group must have identical dimensions.");
                }

                SKBitmap rgbImage = new(redChannel.Width, redChannel.Height);
                for (int y = 0; y < redChannel.Height; y++)
                {
                    for (int x = 0; x < redChannel.Width; x++)
                    {
                        byte r = redChannel.GetPixel(x, y).Red;
                        byte g = greenChannel.GetPixel(x, y).Red;
                        byte b = blueChannel.GetPixel(x, y).Red;
                        rgbImage.SetPixel(x, y, new SKColor(r, g, b));
                    }
                }

                rgbImages.Add(rgbImage);
            }

            return await Task.Run(() => rgbImages.Select(EncodeImageToBase64).ToList());
        }
        finally
        {
            foreach (SKBitmap image in grayscaleImages)
            {
                image.Dispose();
            }

            foreach (SKBitmap image in rgbImages)
            {
                image.Dispose();
            }
        }
    }

    private static SKBitmap DecodeBase64Image(string base64String)
        => SKBitmap.Decode(Convert.FromBase64String(base64String))
            ?? throw new InvalidDataException("Base64 payload does not contain a supported image.");

    private static SKBitmap DecodeBase64ImageL8(string base64String)
    {
        using SKBitmap image = DecodeBase64Image(base64String);
        SKBitmap grayscale = new(image.Width, image.Height);
        try
        {
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    SKColor pixel = image.GetPixel(x, y);
                    byte luminance = (byte)((pixel.Red * 299 + pixel.Green * 587 + pixel.Blue * 114 + 500) / 1000);
                    grayscale.SetPixel(x, y, new SKColor(luminance, luminance, luminance));
                }
            }

            return grayscale;
        }
        catch
        {
            grayscale.Dispose();
            throw;
        }
    }

    private static string EncodeImageToBase64(SKBitmap image)
        => Convert.ToBase64String(EncodeImage(image));

    private static byte[] EncodeImage(SKBitmap image)
    {
        using SKImage skImage = SKImage.FromBitmap(image);
        using SKData data = skImage.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("SkiaSharp could not encode the bitmap as PNG.");
        return data.ToArray();
    }
}