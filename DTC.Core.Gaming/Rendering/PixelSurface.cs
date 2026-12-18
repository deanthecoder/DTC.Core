using System;

namespace DTC.Core.Gaming;

/// <summary>
/// Reusable opaque BGRA surface. Drawing coordinates are clipped at the image edges.
/// </summary>
public sealed class PixelSurface(int width, int height)
{
    public int Width => width;
    public int Height => height;
    public int[] Pixels { get; } = new int[checked(width * height)];
    private const int Opaque = unchecked((int)0xff000000);

    public void Rect(int x, int y, int w, int h, int rgb)
    {
        int left = Math.Max(0, x);
        int length = Math.Min(width, x + w) - left;
        if (length <= 0) return;
        for (int row = Math.Max(0, y); row < Math.Min(height, y + h); row++)
            Array.Fill(Pixels, rgb | Opaque, row * width + left, length);
    }

    public void Line(int x, int y, int endX, int endY, int color, int size = 1)
    {
        int dx = endX - x, dy = endY - y;
        int steps = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        for (int i = 0; i <= steps; i++)
            Rect(x + dx * i / steps, y + dy * i / steps, size, size, color);
    }

    public void Glow(int x, int y, int rx, int ry, int color, byte strength)
    {
        SoftEllipse.Draw(width, height, x, y, rx, ry, strength, (Pixels, color), static (s, i, alpha) =>
        {
            int p = s.Pixels[i];
            static int Lift(int p, int c, int a) => Math.Min(255, (p & 255) + (c & 255) * a / 255);
            s.Pixels[i] = Opaque | Lift(p >> 16, s.color >> 16, alpha) << 16 |
                Lift(p >> 8, s.color >> 8, alpha) << 8 | Lift(p, s.color, alpha);
        });
    }

    public static int Blend(int a, int b, int alpha)
    {
        static int Mix(int x, int y, int t) => ((x & 255) * (255 - t) + (y & 255) * t) / 255;
        return Opaque | Mix(a >> 16, b >> 16, alpha) << 16 | Mix(a >> 8, b >> 8, alpha) << 8 | Mix(a, b, alpha);
    }
}
