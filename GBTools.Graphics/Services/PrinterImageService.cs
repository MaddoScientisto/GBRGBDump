using SkiaSharp;

namespace GBTools.Graphics.Services;

public class PrinterImageService()
{
    private const int CommandInit = 0x01;
    private const int CommandPrint = 0x02;
    private const int CommandData = 0x04;
    private const int CommandTransfer = 0x10;

    private const int PrinterWidth = 20;
    private const int CameraWidth = 16;
    private const int TileByteCount = 0x10;
    private const int TileHeight = 8;
    private const int TileWidth = 8;

    public async Task<List<string>> GetImages(byte[] resData)
    {
        int size = resData.Length;
        byte[] processedData = new byte[Math.Max(1024 * 1024, size)];
        SKBitmap canvas = new(1, 1);
        int bufferStart = 0;
        int ptr = 0;
        int idx = 0;
        int len = 0;
        List<string> canvases = [];

        try
        {
            await Task.Run(() =>
            {
                while (idx < size)
                {
                    byte command = resData[idx++];
                    switch (command)
                    {
                        case CommandInit:
                            break;
                        case CommandPrint:
                            if ((len = resData[idx++] | (resData[idx++] << 8)) != 4)
                            {
                                idx = size;
                                break;
                            }

                            byte sheets = resData[idx++];
                            byte margins = resData[idx++];
                            byte palette = resData[idx++];
                            byte exposure = (byte)Math.Min(0xFF, 0x80 + resData[idx++]);
                            palette = palette != 0 ? palette : (byte)0xE4;

                            if (Render(ref canvas, processedData, bufferStart, ptr, PrinterWidth, sheets, margins, palette, exposure))
                            {
                                canvases.Add(Utilities.CanvasToBase64(canvas));
                                ResetCanvas(ref canvas);
                            }

                            bufferStart = ptr;
                            break;
                        case CommandTransfer:
                            len = resData[idx++] | (resData[idx++] << 8);
                            int currentImageStart = ptr;
                            ptr = Decode(false, resData, size, len, idx, processedData, ptr);
                            idx += len;
                            Render(ref canvas, processedData, currentImageStart, ptr, CameraWidth, 1, 0x03, 0xE4, 0xFF);
                            canvases.Add(Utilities.CanvasToBase64(canvas));
                            ResetCanvas(ref canvas);
                            bufferStart = ptr;
                            break;
                        case CommandData:
                            byte compression = resData[idx++];
                            len = resData[idx++] | (resData[idx++] << 8);
                            ptr = Decode(compression != 0, resData, size, len, idx, processedData, ptr);
                            idx += len;
                            break;
                        default:
                            idx = size;
                            break;
                    }

                    if (canvas.Height > 1)
                    {
                        canvases.Add(Utilities.CanvasToBase64(canvas));
                        ResetCanvas(ref canvas);
                    }
                }
            });

            return canvases;
        }
        finally
        {
            canvas.Dispose();
        }
    }

    private bool Render(ref SKBitmap canvas, byte[] imageData, int imageStart, int imageEnd, int imageTileWidth, int sheets,
        byte margin, byte palette, byte exposure)
    {
        byte[] shades =
        [
            (byte)((exposure * ((palette >> 0) & 0x03)) / 3),
            (byte)((exposure * ((palette >> 2) & 0x03)) / 3),
            (byte)((exposure * ((palette >> 4) & 0x03)) / 3),
            (byte)((exposure * ((palette >> 6) & 0x03)) / 3),
        ];

        int tileY = 0;
        int tileX = 0;
        int newCanvasHeight = ((Math.Max(0, imageEnd - imageStart) / (TileByteCount * imageTileWidth))) * TileHeight;
        SKBitmap rendered = new(imageTileWidth * TileWidth, newCanvasHeight);
        using (SKCanvas skCanvas = new(rendered))
        {
            skCanvas.Clear(SKColors.Transparent);
        }

        canvas.Dispose();
        canvas = rendered;

        for (int i = imageStart; i < imageEnd;)
        {
            for (int y = 0; y < TileHeight; y++)
            {
                byte low = imageData[i++];
                byte high = imageData[i++];

                for (int x = 0; x < TileWidth; x++)
                {
                    int colorIndex = ((low >> (7 - x)) & 1) | (((high >> (7 - x)) & 1) << 1);
                    byte shade = (byte)(0xFF - shades[colorIndex]);
                    canvas.SetPixel((tileX * TileWidth) + x, (tileY * TileHeight) + y, new SKColor(shade, shade, shade));
                }
            }

            tileX++;
            if (tileX >= imageTileWidth)
            {
                tileX = 0;
                tileY++;
            }
        }

        return (margin & 0x0F) != 0;
    }

    private static void ResetCanvas(ref SKBitmap canvas)
    {
        canvas.Dispose();
        canvas = new SKBitmap(1, 1);
        canvas.Erase(SKColors.Transparent);
    }

    private int Decode(
        bool isCompressed,
        byte[] sour,
        int sourSize,
        int sourDataLen,
        int sourPtr,
        byte[] dest,
        int destPtr)
    {
        if (sourPtr + sourDataLen <= sourSize)
        {
            if (isCompressed)
            {
                int stop = sourPtr + sourDataLen;
                while (sourPtr < stop)
                {
                    byte tag = sour[sourPtr++];
                    if ((tag & 0x80) != 0)
                    {
                        byte data = sour[sourPtr++];
                        for (int i = 0; i < ((tag & 0x7F) + 2); i++)
                        {
                            dest[destPtr++] = data;
                        }
                    }
                    else
                    {
                        for (int i = 0; i < (tag + 1); i++)
                        {
                            dest[destPtr++] = sour[sourPtr++];
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < sourDataLen; i++)
                {
                    dest[destPtr++] = sour[sourPtr++];
                }
            }
        }

        return destPtr;
    }
}
