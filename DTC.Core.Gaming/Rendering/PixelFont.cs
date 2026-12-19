using System;

namespace DTC.Core.Gaming;

/// <summary>A fixed-width bitmap font. Unknown characters advance by one blank cell.</summary>
public sealed class PixelFont
{
    private readonly string m_keys;
    private readonly ulong[] m_glyphs;

    public int Width { get; }
    public int Height { get; }
    public int Advance { get; }

    public static PixelFont Default { get; } = new(4, 5, "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-/:",
    [
        0x699f9,0xe9e9e,0x78887,0xe999e,0xf8e8f,0xf8e88,0x78b97,0x99f99,0xe444e,
        0x71196,0x9aca9,0x8888f,0x9ff99,0x9db99,0x69996,0xe9e88,0x699b7,0xe9ea9,
        0x78e1e,0xe4444,0x99996,0x99964,0x99ff9,0x99699,0x99644,0xf124f,
        0x69996,0x4c44e,0xe168f,0xe161e,0x99f11,0xf8e1e,0x68e96,0xf1244,0x69696,0x69716,
        0x00e00,0x11248,0x04040
    ]);

    /// <summary>
    /// Supply one packed bitmap per character in keys, up to 64 pixels each.
    /// Read the low width × height bits from most to least significant, row by row,
    /// left to right. For example, a 4×5 A is 0x699f9. Spacing is in unscaled pixels.
    /// </summary>
    public PixelFont(int width, int height, string keys, ReadOnlySpan<ulong> glyphs, int spacing = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegative(spacing);
        ArgumentNullException.ThrowIfNull(keys);
        if ((long)width * height > 64)
            throw new ArgumentException("Each glyph must fit in 64 bits.");
        if (keys.Length != glyphs.Length)
            throw new ArgumentException("Supply one glyph per character.", nameof(glyphs));

        Width = width;
        Height = height;
        Advance = checked(width + spacing);
        m_keys = keys;
        m_glyphs = glyphs.ToArray();
    }

    /// <summary>Returns the single-line layout size, including spacing after the last character.</summary>
    public (int Width, int Height) MeasureText(string message, int size = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        return message.Length == 0 ? (0, 0) : checked((message.Length * Advance * size, Height * size));
    }

    internal void Draw(PixelSurface target, int x, int y, string message, int size, int color, int opacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)opacity, 255u, nameof(opacity));
        if (opacity == 0) return;
        foreach (char c in message)
        {
            int index = m_keys.IndexOf(c);
            if (index >= 0)
                for (int bit = 0; bit < Width * Height; bit++)
                {
                    if ((m_glyphs[index] & (1UL << (Width * Height - 1 - bit))) == 0) continue;
                    int left = x + bit % Width * size, top = y + bit / Width * size;
                    if (opacity == 255)
                    {
                        target.Rect(left, top, size, size, color);
                        continue;
                    }
                    for (int row = Math.Max(0, top); row < Math.Min(target.Height, top + size); row++)
                    for (int col = Math.Max(0, left); col < Math.Min(target.Width, left + size); col++)
                    {
                        ref int pixel = ref target.Pixels[row * target.Width + col];
                        pixel = PixelSurface.Blend(pixel, color, opacity);
                    }
                }
            x += size * Advance;
        }
    }
}

public static class PixelSurfaceTextExtensions
{
    /// <summary>Draws a single line using the default 4×5 font or a supplied bitmap font.</summary>
    public static void Text(this PixelSurface target, int x, int y, string message, int size, int color,
        int opacity = 255, PixelFont font = null) =>
        (font ?? PixelFont.Default).Draw(target, x, y, message, size, color, opacity);
}
