param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputFolder = '',
    [ValidateRange(1, 4)]
    [int]$Scale = 2
)

$ErrorActionPreference = 'Stop'

$processorSource = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

public static class MechatronicsTeachingImageDarkener
{
    public struct Region
    {
        public float Left;
        public float Top;
        public float Right;
        public float Bottom;

        public Region(float left, float top, float right, float bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public bool Contains(float x, float y)
        {
            return x >= Left && x <= Right && y >= Top && y <= Bottom;
        }
    }

    public static Region MakeRegion(float left, float top, float right, float bottom)
    {
        return new Region(left, top, right, bottom);
    }

    public static void Process(string sourcePath, string destinationPath, Region[] photoRegions, int scale)
    {
        using (var original = new Bitmap(sourcePath))
        using (var bitmap = new Bitmap(original.Width * scale, original.Height * scale, PixelFormat.Format32bppArgb))
        {
            bitmap.SetResolution(96f, 96f);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.DrawImage(
                    original,
                    new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                    0,
                    0,
                    original.Width,
                    original.Height,
                    GraphicsUnit.Pixel);
            }

            Rectangle bounds = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            BitmapData data = bitmap.LockBits(bounds, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int byteCount = Math.Abs(data.Stride) * bitmap.Height;
                byte[] bytes = new byte[byteCount];
                Marshal.Copy(data.Scan0, bytes, 0, byteCount);
                bool[] photoBackground = BuildPhotoBackgroundMask(
                    bytes,
                    bitmap.Width,
                    bitmap.Height,
                    data.Stride,
                    photoRegions);

                for (int y = 0; y < bitmap.Height; y++)
                {
                    float normalizedY = (y + 0.5f) / bitmap.Height;
                    int row = y * data.Stride;
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        float normalizedX = (x + 0.5f) / bitmap.Width;
                        int index = row + (x * 4);
                        float blue = bytes[index] / 255f;
                        float green = bytes[index + 1] / 255f;
                        float red = bytes[index + 2] / 255f;

                        float outRed;
                        float outGreen;
                        float outBlue;
                        int pixelIndex = (y * bitmap.Width) + x;
                        if (photoBackground[pixelIndex])
                        {
                            outRed = 0.055f;
                            outGreen = 0.055f;
                            outBlue = 0.055f;
                        }
                        else if (InsidePhoto(normalizedX, normalizedY, photoRegions))
                        {
                            outRed = red;
                            outGreen = green;
                            outBlue = blue;
                        }
                        else
                        {
                            float hslHue;
                            float hslSaturation;
                            float lightness;
                            RgbToHsl(red, green, blue, out hslHue, out hslSaturation, out lightness);

                            // A continuous lightness inversion keeps the source antialiasing
                            // intact: white becomes near-black, black becomes off-white, and coloured
                            // diagram elements retain their hue instead of developing hard masks.
                            float mappedLightness = Lerp(0.055f, 0.955f, SmoothStep(1f - lightness));
                            float chroma = Math.Max(red, Math.Max(green, blue))
                                - Math.Min(red, Math.Min(green, blue));
                            float chromaWeight = SmoothStep(Clamp((chroma - 0.025f) / 0.16f, 0f, 1f));
                            float mappedSaturation = hslSaturation * chromaWeight;
                            HslToRgb(hslHue, mappedSaturation, mappedLightness, out outRed, out outGreen, out outBlue);
                        }

                        bytes[index] = ToByte(outBlue);
                        bytes[index + 1] = ToByte(outGreen);
                        bytes[index + 2] = ToByte(outRed);
                    }
                }

                Marshal.Copy(bytes, 0, data.Scan0, byteCount);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            string temporaryPath = destinationPath + ".dark.tmp.png";
            bitmap.Save(temporaryPath, ImageFormat.Png);
            File.Copy(temporaryPath, destinationPath, true);
            File.Delete(temporaryPath);
        }
    }

    private static bool[] BuildPhotoBackgroundMask(
        byte[] bytes,
        int width,
        int height,
        int stride,
        IList<Region> regions)
    {
        var result = new bool[width * height];
        for (int regionIndex = 0; regionIndex < regions.Count; regionIndex++)
        {
            Region region = regions[regionIndex];
            int left = Math.Max(0, (int)Math.Floor(region.Left * width));
            int top = Math.Max(0, (int)Math.Floor(region.Top * height));
            int right = Math.Min(width - 1, (int)Math.Ceiling(region.Right * width));
            int bottom = Math.Min(height - 1, (int)Math.Ceiling(region.Bottom * height));
            var examined = new bool[width * height];
            var queue = new Queue<int>();

            for (int x = left; x <= right; x++)
            {
                TryQueueBackdrop(x, top, left, top, right, bottom, bytes, width, stride, examined, queue);
                TryQueueBackdrop(x, bottom, left, top, right, bottom, bytes, width, stride, examined, queue);
            }
            for (int y = top; y <= bottom; y++)
            {
                TryQueueBackdrop(left, y, left, top, right, bottom, bytes, width, stride, examined, queue);
                TryQueueBackdrop(right, y, left, top, right, bottom, bytes, width, stride, examined, queue);
            }

            while (queue.Count > 0)
            {
                int pixelIndex = queue.Dequeue();
                result[pixelIndex] = true;
                int x = pixelIndex % width;
                int y = pixelIndex / width;
                TryQueueBackdrop(x - 1, y, left, top, right, bottom, bytes, width, stride, examined, queue);
                TryQueueBackdrop(x + 1, y, left, top, right, bottom, bytes, width, stride, examined, queue);
                TryQueueBackdrop(x, y - 1, left, top, right, bottom, bytes, width, stride, examined, queue);
                TryQueueBackdrop(x, y + 1, left, top, right, bottom, bytes, width, stride, examined, queue);
            }
        }

        return result;
    }

    private static void TryQueueBackdrop(
        int x,
        int y,
        int left,
        int top,
        int right,
        int bottom,
        byte[] bytes,
        int width,
        int stride,
        bool[] examined,
        Queue<int> queue)
    {
        if (x < left || x > right || y < top || y > bottom)
            return;

        int pixelIndex = (y * width) + x;
        if (examined[pixelIndex])
            return;
        examined[pixelIndex] = true;

        int byteIndex = (y * stride) + (x * 4);
        float blue = bytes[byteIndex] / 255f;
        float green = bytes[byteIndex + 1] / 255f;
        float red = bytes[byteIndex + 2] / 255f;
        float hue;
        float saturation;
        float value;
        RgbToHsv(red, green, blue, out hue, out saturation, out value);
        if (value >= 0.90f && saturation <= 0.24f)
            queue.Enqueue(pixelIndex);
    }

    private static bool InsidePhoto(float x, float y, IList<Region> regions)
    {
        for (int i = 0; i < regions.Count; i++)
        {
            if (regions[i].Contains(x, y))
                return true;
        }
        return false;
    }

    private static byte ToByte(float value)
    {
        return (byte)Math.Round(Clamp(value, 0f, 1f) * 255f);
    }

    private static float Clamp(float value, float minimum, float maximum)
    {
        return Math.Max(minimum, Math.Min(maximum, value));
    }

    private static float Lerp(float start, float end, float amount)
    {
        return start + ((end - start) * amount);
    }

    private static float SmoothStep(float value)
    {
        value = Clamp(value, 0f, 1f);
        return value * value * (3f - (2f * value));
    }

    private static void RgbToHsv(float red, float green, float blue, out float hue, out float saturation, out float value)
    {
        float maximum = Math.Max(red, Math.Max(green, blue));
        float minimum = Math.Min(red, Math.Min(green, blue));
        float delta = maximum - minimum;

        value = maximum;
        saturation = maximum <= 0f ? 0f : delta / maximum;
        if (delta <= 0.00001f)
        {
            hue = 0f;
            return;
        }

        if (maximum == red)
            hue = ((green - blue) / delta) % 6f;
        else if (maximum == green)
            hue = ((blue - red) / delta) + 2f;
        else
            hue = ((red - green) / delta) + 4f;

        hue /= 6f;
        if (hue < 0f)
            hue += 1f;
    }

    private static void RgbToHsl(float red, float green, float blue, out float hue, out float saturation, out float lightness)
    {
        float maximum = Math.Max(red, Math.Max(green, blue));
        float minimum = Math.Min(red, Math.Min(green, blue));
        float delta = maximum - minimum;
        lightness = (maximum + minimum) * 0.5f;

        if (delta <= 0.00001f)
        {
            hue = 0f;
            saturation = 0f;
            return;
        }

        saturation = delta / (1f - Math.Abs((2f * lightness) - 1f));
        if (maximum == red)
            hue = ((green - blue) / delta) % 6f;
        else if (maximum == green)
            hue = ((blue - red) / delta) + 2f;
        else
            hue = ((red - green) / delta) + 4f;

        hue /= 6f;
        if (hue < 0f)
            hue += 1f;
    }

    private static void HslToRgb(float hue, float saturation, float lightness, out float red, out float green, out float blue)
    {
        if (saturation <= 0.00001f)
        {
            red = lightness;
            green = lightness;
            blue = lightness;
            return;
        }

        float q = lightness < 0.5f
            ? lightness * (1f + saturation)
            : lightness + saturation - (lightness * saturation);
        float p = (2f * lightness) - q;
        red = HueToRgb(p, q, hue + (1f / 3f));
        green = HueToRgb(p, q, hue);
        blue = HueToRgb(p, q, hue - (1f / 3f));
    }

    private static float HueToRgb(float p, float q, float hue)
    {
        if (hue < 0f)
            hue += 1f;
        if (hue > 1f)
            hue -= 1f;
        if (hue < (1f / 6f))
            return p + ((q - p) * 6f * hue);
        if (hue < 0.5f)
            return q;
        if (hue < (2f / 3f))
            return p + ((q - p) * ((2f / 3f) - hue) * 6f);
        return p;
    }
}
'@

Add-Type -TypeDefinition $processorSource -ReferencedAssemblies System.Drawing

$teachingFolder = Join-Path $ProjectRoot 'Assets\Resources\Training\Teaching'
$backupFolder = Join-Path $ProjectRoot 'DesignReferences\MechatronicsTeachingScreenOriginals'
[System.IO.Directory]::CreateDirectory($backupFolder) | Out-Null
if (-not [string]::IsNullOrWhiteSpace($OutputFolder)) {
    [System.IO.Directory]::CreateDirectory($OutputFolder) | Out-Null
}

$images = @(
    @{ Name = 'actuators_motion_map.png'; Regions = @([MechatronicsTeachingImageDarkener]::MakeRegion(0.84, 0.07, 0.985, 0.95)) },
    @{ Name = 'actuators_selection_table.png'; Regions = @() },
    @{ Name = 'control_open_closed_loop.png'; Regions = @(
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.78, 0.035, 0.985, 0.285),
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.75, 0.455, 0.97, 0.77)
    ) },
    @{ Name = 'control_pid_controller.png'; Regions = @() },
    @{ Name = 'control_pid_temperature_example.png'; Regions = @([MechatronicsTeachingImageDarkener]::MakeRegion(0.50, 0.35, 0.61, 0.56)) },
    @{ Name = 'requirements_mechatronics_oven.png'; Regions = @([MechatronicsTeachingImageDarkener]::MakeRegion(0.70, 0.14, 0.97, 0.56)) },
    @{ Name = 'signals_interface_flow.png'; Regions = @(
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.02, 0.16, 0.13, 0.75),
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.39, 0.37, 0.48, 0.56),
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.54, 0.36, 0.62, 0.56),
        [MechatronicsTeachingImageDarkener]::MakeRegion(0.86, 0.24, 0.985, 0.72)
    ) }
)

foreach ($image in $images) {
    $assetPath = Join-Path $teachingFolder $image.Name
    $backupPath = Join-Path $backupFolder $image.Name
    $destinationPath = if ([string]::IsNullOrWhiteSpace($OutputFolder)) {
        $assetPath
    } else {
        Join-Path $OutputFolder $image.Name
    }

    if (-not [System.IO.File]::Exists($assetPath)) {
        throw "Teaching image was not found: $assetPath"
    }
    if (-not [System.IO.File]::Exists($backupPath)) {
        [System.IO.File]::Copy($assetPath, $backupPath, $false)
    }

    $typedRegions = [MechatronicsTeachingImageDarkener+Region[]]$image.Regions
    [MechatronicsTeachingImageDarkener]::Process($backupPath, $destinationPath, $typedRegions, $Scale)
    Write-Output "Updated $($image.Name) at ${Scale}x"
}
