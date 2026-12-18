// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any non-commercial
// purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;

namespace DTC.Core.Gaming;

/// <summary>
/// Accumulates smoke and its opacity-weighted soot density before colour grading.
/// Coordinates are projected pixels. Age and duration are 60 Hz ticks.
/// </summary>
public sealed class SmokeLayer(int width, int height)
{
    private readonly (byte Opacity, byte Soot)[] m_pixels = new (byte, byte)[width * height];

    public (byte Opacity, byte Soot) this[int offset] => m_pixels[offset];
    public void Clear() => Array.Clear(m_pixels);
    public void Clear(int offset) => m_pixels[offset] = default;

    public void DrawPuff(double x, double y, int age, int duration, int seed,
        double scale = 1, double opacity = 1, double soot = 1)
    {
        if (age <= 0 || age >= duration)
            return;
        var progress = age / (double)duration;
        var phase = ParticleNoise.RandomUnit(seed) * Math.PI * 2;
        x += Math.Sin(phase + progress * 4) * progress * 7;
        y -= age / 120.0 * 44 * Math.Sqrt(scale);
        var strength = 180 * opacity * Math.Min(1, age / 5.0) * Math.Pow(1 - progress, 0.8);
        DrawEllipse(x, y, (5 + progress * 12) * scale, (6 + progress * 15) * scale, strength,
            (byte)(255 * soot * Math.Pow(1 - progress, 1.5)));
    }

    public void DrawEllipse(double x, double y, double radiusX, double radiusY, double strength, byte soot)
    {
        SoftEllipse.Draw(width, height, x, y, radiusX, radiusY, strength, (m_pixels, soot),
            static (state, offset, opacity) =>
            {
                ref var pixel = ref state.m_pixels[offset];
                var remaining = pixel.Opacity * (255 - opacity) / 255;
                var combined = remaining + opacity;
                pixel = ((byte)combined, (byte)((pixel.Soot * remaining + state.soot * opacity) / combined));
            });
    }
}
