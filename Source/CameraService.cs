using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using FlashCap;

namespace ChainView;

public class CameraService : IAsyncDisposable
{
    private CaptureDevice? _device;
    private readonly object _frameLock = new();
    private byte[]? _latestJpeg; // latest frame for VLM
    private WriteableBitmap? _previewBitmap;

    public WriteableBitmap? PreviewBitmap
    {
        get
        {
            lock (_frameLock) return _previewBitmap;
        }
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        var devices = new CaptureDevices();
        var descriptor = devices.EnumerateDescriptors()
            .FirstOrDefault(d => d.Characteristics.Length > 0);

        if (descriptor == null)
            throw new InvalidOperationException("No camera found");

        // Prefer JPEG if available (best for VLM), else first format
        var format = descriptor.Characteristics
                         .FirstOrDefault(c => c.PixelFormat == PixelFormats.JPEG)
                     ?? descriptor.Characteristics[0];

        _device = await descriptor.OpenAsync(format, OnFrameArrivedAsync, ct);
        await _device.StartAsync(ct);
    }

    private async Task OnFrameArrivedAsync(PixelBufferScope bufferScope)
    {
        // Prefer zero-copy when possible
        var image = bufferScope.Buffer.ReferImage();

        // Keep a copy for the VLM (JPEG preferred)
        byte[] jpegCopy = EncodeToJpeg(image); // implement with SkiaSharp or ImageSharp
        // Update preview (on UI thread)
        var preview = DecodeToWriteableBitmap(image); // or reuse SKBitmap path

        lock (_frameLock)
        {
            _latestJpeg = jpegCopy;
            _previewBitmap = preview;
        }

        bufferScope.ReleaseNow();

        // Optional: raise event so ViewModel can bind PreviewBitmap
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            // notify property change if using MVVM
        });
    }

    /// <summary>
    /// Get current frame as JPEG bytes for Qwen3-VL / LLamaSharp.
    /// </summary>
    public byte[]? CaptureLatestJpeg()
    {
        lock (_frameLock)
            return _latestJpeg?.ToArray();
    }

    /// <summary>
    /// One-shot capture (simpler if you don't need continuous preview).
    /// </summary>
    public static async Task<byte[]> TakeOneShotAsync(CancellationToken ct = default)
    {
        var devices = new CaptureDevices();
        var descriptor = devices.EnumerateDescriptors()
                             .FirstOrDefault(d => d.Characteristics.Length > 0)
                         ?? throw new InvalidOperationException("No camera");

        var format = descriptor.Characteristics
                         .FirstOrDefault(c => c.PixelFormat == PixelFormats.JPEG)
                     ?? descriptor.Characteristics[0];

        return await descriptor.TakeOneShotAsync(format, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_device != null)
        {
            await _device.StopAsync();
            await _device.DisposeAsync();
            _device = null;
        }
    }

    // Helpers (implement with SkiaSharp or Avalonia)
    private static WriteableBitmap DecodeToWriteableBitmap(ArraySegment<byte> image)
    {
        using var ms = new MemoryStream(image.Array!, image.Offset, image.Count);
        return WriteableBitmap.Decode(ms); // Avalonia 11+
    }

    private static byte[] EncodeToJpeg(ArraySegment<byte> raw)
    {
        // Use SkiaSharp SKBitmap.Decode + Encode to JPEG
        // or ImageSharp. Keep quality ~85 for VLM.
        throw new NotImplementedException("Add SkiaSharp or ImageSharp encoder");
    }
}