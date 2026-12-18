namespace DTC.Core.Gaming;

/// <summary>
/// Loop times are seconds. By default the track plays once.
/// </summary>
public readonly record struct MusicTrack(string Path, float Volume = 1, float LoopStart = 0, float LoopEnd = float.PositiveInfinity)
{
    /// <summary>
    /// Let the decoder wrap at the end of the file instead of seeking between loop points.
    /// </summary>
    public bool LoopWholeTrack { get; init; }
}
