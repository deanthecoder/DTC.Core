using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace DTC.Core.Gaming;

internal sealed class GameBackdrop : Avalonia.Controls.Image, IDisposable
{
    private const int Block = 16;
    private readonly int m_width, m_height, m_columns, m_rows;
    private readonly int[] m_colours;
    private readonly WriteableBitmap m_bitmap;

    public GameBackdrop(int width, int height)
    {
        m_width = width;
        m_height = height;
        m_columns = (width + Block - 1) / Block;
        m_rows = (height + Block - 1) / Block;
        m_colours = new int[m_columns * m_rows];
        m_bitmap = new WriteableBitmap(new PixelSize(m_columns, m_rows),
            new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        Source = m_bitmap;
        Stretch = Stretch.Fill;
        Opacity = 0.55;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.LowQuality);
    }

    public void Update(int[] frame, Size window)
    {
        if (Math.Abs(window.Width - window.Height * m_width / m_height) < 1)
            return;

        // Average 8 x 8 samples in each block. Linear magnification blends adjacent blocks.
        for (int row = 0; row < m_rows; row++)
        for (int column = 0; column < m_columns; column++)
        {
            int red = 0, green = 0, blue = 0;
            for (int y = 1; y < Block; y += 2)
            {
                int start = Math.Min(m_height - 1, row * Block + y) * m_width;
                for (int x = 1; x < Block; x += 2)
                {
                    int pixel = frame[start + Math.Min(m_width - 1, column * Block + x)];
                    red += (pixel >> 16) & 255;
                    green += (pixel >> 8) & 255;
                    blue += pixel & 255;
                }
            }
            m_colours[row * m_columns + column] = unchecked((int)0xff000000) |
                ((red / 64) << 16) | ((green / 64) << 8) | (blue / 64);
        }

        using (var surface = m_bitmap.Lock())
        {
            for (int row = 0; row < m_rows; row++)
                Marshal.Copy(m_colours, row * m_columns, surface.Address + row * surface.RowBytes, m_columns);
        }
        InvalidateVisual();
    }

    public void Dispose() => m_bitmap.Dispose();
}
