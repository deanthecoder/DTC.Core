// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
// If you modify the code, please retain this copyright header.
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace DTC.Core.Gaming;

/// <summary>Draws the game at the monitor's physical pixel resolution.</summary>
/// <remarks>Keeping the filter after scaling prevents the UI from stretching the phosphor stripes.</remarks>
internal sealed class CrtDisplay(int sourceWidth, int sourceHeight, bool crtAtDoubleScale, int thinScanlineCount) : Control, IDisposable
{
    private WriteableBitmap m_bitmap;
    private CrtMask m_mask;
    private Rect m_picture;
    private bool m_crt = true;

    internal void ToggleCrt() => m_crt = !m_crt;

    internal void Update(int[] frame, Size size, double dpi)
    {
        var width = (int)Math.Round(size.Width * dpi);
        var height = (int)Math.Round(size.Height * dpi);
        if (width < 1 || height < 1)
            return;

        var scale = Math.Min(width / (double)sourceWidth, height / (double)sourceHeight);
        var w = Math.Max(1, (int)Math.Round(sourceWidth * scale));
        var h = Math.Max(1, (int)Math.Round(sourceHeight * scale));
        m_picture = new Rect(((width - w) / 2) / dpi, ((height - h) / 2) / dpi, w / dpi, h / dpi);
        var filtered = m_crt && (scale > 2 || (crtAtDoubleScale && scale == 2));
        var pixels = filtered ? new PixelSize(w, h) : new PixelSize(sourceWidth, sourceHeight);
        if (m_bitmap?.PixelSize != pixels)
        {
            m_bitmap?.Dispose();
            m_bitmap = new WriteableBitmap(pixels, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
            m_mask = filtered ? new CrtMask(sourceWidth, sourceHeight, w, h, crtAtDoubleScale, thinScanlineCount) : null;
        }
        using (var surface = m_bitmap.Lock())
        {
            if (filtered)
                m_mask.Draw(frame, surface.Address, surface.RowBytes);
            else
                for (var y = 0; y < sourceHeight; y++)
                    Marshal.Copy(frame, y * sourceWidth, surface.Address + y * surface.RowBytes, sourceWidth);
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (m_bitmap != null)
            context.DrawImage(m_bitmap, m_picture);
    }

    public void Dispose() => m_bitmap?.Dispose();
}
