// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;

namespace DTC.Core.Gaming;

/// <summary>
/// Rasterises a clipped, soft-edged ellipse. Pass state explicitly so the callback can be static.
/// </summary>
public static class SoftEllipse
{
    public static void Draw<T>(int width, int height, double centerX, double centerY,
        double radiusX, double radiusY, double strength, T state, Action<T, int, byte> paint)
    {
        var left = Math.Max(0, (int)Math.Floor(centerX - radiusX));
        var right = Math.Min(width - 1, (int)Math.Ceiling(centerX + radiusX));
        var top = Math.Max(0, (int)Math.Floor(centerY - radiusY));
        var bottom = Math.Min(height - 1, (int)Math.Ceiling(centerY + radiusY));
        if (right < left || bottom < top || strength < 1)
            return;

        Span<double> horizontalCoverage = right - left < 1024 ? stackalloc double[right - left + 1] : new double[right - left + 1];
        for (var x = left; x <= right; x++)
        {
            var dx = (x + 0.5 - centerX) / radiusX;
            horizontalCoverage[x - left] = 1 - dx * dx;
        }
        for (var y = top; y <= bottom; y++)
        {
            var dy = (y + 0.5 - centerY) / radiusY;
            var verticalFalloff = dy * dy;
            var rowStart = y * width + left;
            for (var x = 0; x < horizontalCoverage.Length; x++)
            {
                var coverage = horizontalCoverage[x] - verticalFalloff;
                if (coverage <= 0)
                    continue;

                var opacity = (byte)(strength * coverage * coverage);
                if (opacity == 0)
                    continue;
                var offset = rowStart + x;
                paint(state, offset, opacity);
            }
        }
    }
}
