using System;

namespace DTC.Core.Gaming;

/// <summary>
/// Accumulates real seconds for a 60 Hz simulation, limiting catch-up after a stall.
/// </summary>
public sealed class FixedStepClock
{
    private const double Step = 1.0 / 60;
    private double m_remaining;

    public void Advance(double elapsed) => m_remaining += Math.Clamp(elapsed, 0, 0.1);
    public void Reset() => m_remaining = 0;

    public bool TryStep()
    {
        if (m_remaining < Step)
            return false;
        m_remaining -= Step;
        return true;
    }
}
