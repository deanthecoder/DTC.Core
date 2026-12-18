using System;

namespace DTC.Core.Gaming;

/// <summary>
/// Drops a snapshot of the outgoing frame in narrow strips over a new scene.
/// Neighbouring strips start close together and accelerate as they fall.
/// </summary>
public sealed class ColumnMelt
{
    // The original curve drops 480 pixels in 48 steps, after up to 22 steps of delay.
    private const int MaxDelay = 22, TotalSteps = MaxDelay + 48;
    private readonly int m_width, m_height, m_stripWidth;
    private readonly int[] m_pixels;
    private readonly int[] m_delay;
    private readonly double m_stepsPerSecond;
    private double m_position;

    /// <summary>
    /// Copies the outgoing pixels. The same seed repeats the pattern of strip delays.
    /// </summary>
    public ColumnMelt(int width, int height, ReadOnlySpan<int> screen, double durationSeconds,
        int stripWidth = 4, int seed = 1993)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stripWidth);
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));

        m_width = width;
        m_height = height;
        m_stripWidth = stripWidth;
        m_pixels = screen[..checked(width * height)].ToArray();
        m_stepsPerSecond = TotalSteps / durationSeconds;
        m_delay = new int[1 + (width - 1) / stripWidth];
        var random = new Random(seed);
        int delay = 10;
        for (int i = 0; i < m_delay.Length; i++)
        {
            delay = Math.Clamp(delay + random.Next(-3, 4), 0, MaxDelay);
            m_delay[i] = delay;
        }
    }

    /// <summary>
    /// Advances the transition and returns true once the new scene is fully visible.
    /// </summary>
    public bool Advance(double elapsedSeconds)
    {
        m_position = Math.Min(TotalSteps, m_position + elapsedSeconds * m_stepsPerSecond);
        return Step >= TotalSteps;
    }

    // Avoid delaying a step when accumulated time is just below an integer boundary.
    private int Step => (int)(m_position + 1e-9);

    /// <summary>
    /// Overlays the remaining strips on the freshly drawn incoming frame.
    /// </summary>
    public void Draw(Span<int> frame)
    {
        int step = Step;
        for (int i = 0; i < m_delay.Length; i++)
        {
            int x = i * m_stripWidth, width = Math.Min(m_stripWidth, m_width - x);
            int t = Math.Max(0, step - m_delay[i]);
            int drop = (int)((long)t * (t + 3) * m_height / (5 * 480));
            for (int y = drop; y < m_height; y++)
                m_pixels.AsSpan((y - drop) * m_width + x, width).CopyTo(frame.Slice(y * m_width + x, width));
        }
    }
}
