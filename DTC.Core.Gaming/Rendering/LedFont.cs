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
using System.Numerics;

namespace DTC.Core.Gaming;

/// <summary>
/// A five-by-seven LED alphabet with a one-pixel halo around each lit lamp.
/// </summary>
public static class LedFont
{
    // Seven rows of five lamps per digit, with a dark column between digits.
    private static readonly byte[] s_scoreDots =
    [
        14, 17, 17, 17, 17, 17, 14,
         4, 12,  4,  4,  4,  4, 14,
        14, 17,  1,  2,  4,  8, 31,
        30,  1,  1, 14,  1,  1, 30,
         2,  6, 10, 18, 31,  2,  2,
        31, 16, 16, 30,  1,  1, 30,
         6,  8, 16, 30, 17, 17, 14,
        31,  1,  2,  4,  8,  8,  8,
        14, 17, 17, 14, 17, 17, 14,
        14, 17, 17, 15,  1,  2, 12
    ];

    public static ReadOnlySpan<byte> Glyph(char c) => c switch
    {
        >= '0' and <= '9' => new ReadOnlySpan<byte>(s_scoreDots, (c - '0') * 7, 7),
        'A' => [14,17,17,31,17,17,17],
        'B' => [30,17,17,30,17,17,30],
        'C' => [14,17,16,16,16,17,14],
        'D' => [30,17,17,17,17,17,30],
        'E' => [31,16,16,30,16,16,31],
        'F' => [31,16,16,30,16,16,16],
        'G' => [14,17,16,23,17,17,15],
        'H' => [17,17,17,31,17,17,17],
        'I' => [14,4,4,4,4,4,14],
        'J' => [7,2,2,2,2,18,12],
        'K' => [17,18,20,24,20,18,17],
        'L' => [16,16,16,16,16,16,31],
        'M' => [17,27,21,21,17,17,17],
        'N' => [17,25,25,21,19,19,17],
        'O' => [14,17,17,17,17,17,14],
        'P' => [30,17,17,30,16,16,16],
        'Q' => [14,17,17,17,21,18,13],
        'R' => [30,17,17,30,20,18,17],
        'S' => [15,16,16,14,1,1,30],
        'T' => [31,4,4,4,4,4,4],
        'U' => [17,17,17,17,17,17,14],
        'V' => [17,17,17,17,17,10,4],
        'W' => [17,17,17,21,21,21,10],
        'X' => [17,17,10,4,10,17,17],
        'Y' => [17,17,10,4,4,4,4],
        'Z' => [31,1,2,4,8,16,31],
        '!' => [4,4,4,4,4,0,4],
        _ => [0,0,0,0,0,0,0]
    };

    /// <summary>
    /// Draws a glyph, including custom narrower glyphs, into an opaque pixel buffer.
    /// The origin is the centre of the first lamp. Halo components are additive RGB.
    /// </summary>
    public static void Draw(Span<int> pixels, int stride, int x, int y, ReadOnlySpan<byte> rows,
        int width, int colour, Vector3 halo, int unlit = 0x371604)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);
        int height = pixels.Length / stride;
        for (int row = 0; row < rows.Length; row++)
        for (int column = 0; column < width; column++)
        {
            int u = x + column * 2, v = y + row * 2;
            if ((uint)u >= stride || (uint)v >= height) continue;
            int index = v * stride + u;
            bool on = (rows[row] & (1 << (width - column - 1))) != 0;
            pixels[index] = (255 << 24) | (on ? colour : unlit);
            if (!on) continue;
            if (u > 0) Light(ref pixels[index - 1], halo);
            if (u + 1 < stride) Light(ref pixels[index + 1], halo);
            if (v > 0) Light(ref pixels[index - stride], halo);
            if (v + 1 < height) Light(ref pixels[index + stride], halo);
        }
    }

    private static void Light(ref int pixel, Vector3 halo)
    {
        int r = Math.Clamp(((pixel >> 16) & 255) + (int)halo.X, 0, 255);
        int g = Math.Clamp(((pixel >> 8) & 255) + (int)halo.Y, 0, 255);
        int b = Math.Clamp((pixel & 255) + (int)halo.Z, 0, 255);
        pixel = (255 << 24) | (r << 16) | (g << 8) | b;
    }
}
