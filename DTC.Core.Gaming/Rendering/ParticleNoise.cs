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
/// Reproducible particle variation independent of draw order and frame rate.
/// </summary>
public static class ParticleNoise
{
    public static double RandomUnit(int seed)
    {
        var value = unchecked((uint)seed);
        value ^= value >> 16;
        value = unchecked(value * 0x7feb352d);
        value ^= value >> 15;
        value = unchecked(value * 0x846ca68b);
        value ^= value >> 16;
        return (value & 0xffffff) / 16777216.0;
    }
}
