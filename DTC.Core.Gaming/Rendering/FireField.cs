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
using System.Numerics;

namespace DTC.Core.Gaming;

/// <summary>
/// A 2D fire and smoke simulation for fixed 60 Hz updates. Coordinates are in cells,
/// with Y increasing downwards. Leave a one-cell margin for the open boundaries.
/// </summary>
public sealed class FireField
{
    // Velocity (cells per step), heat and smoke travel together. Fuel stays at the source.
    private Vector4[] m_flow, m_next;
    private readonly float[] m_fuel, m_pressure, m_work;
    private readonly bool[] m_solid;
    private readonly int m_seed;
    private int m_tick;

    public int Width { get; }
    public int Height { get; }

    public FireField(int width, int height, int seed = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 3);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 3);
        Width = width;
        Height = height;
        m_seed = seed;
        int count = checked(width * height);
        m_flow = new Vector4[count];
        m_next = new Vector4[count];
        m_fuel = new float[count];
        m_pressure = new float[count];
        m_work = new float[count];
        m_solid = new bool[count];
    }

    /// <summary>
    /// Local heat and smoke density. Both start at zero and may exceed one during a blast.
    /// </summary>
    public (float Heat, float Smoke) this[int x, int y]
    {
        get
        {
            var cell = m_flow[Index(x, y)];
            return (cell.Z, cell.W);
        }
    }

    private int Index(int x, int y)
    {
        if ((uint)x >= Width || (uint)y >= Height) throw new IndexOutOfRangeException();
        return y * Width + x;
    }

    /// <summary>
    /// Remove all fuel, heat and motion. Obstacles remain in place.
    /// </summary>
    public void Clear()
    {
        Array.Clear(m_flow);
        Array.Clear(m_next);
        Array.Clear(m_pressure);
        Array.Clear(m_fuel);
        m_tick = 0;
    }

    /// <summary>
    /// Obstruct or reopen one cell. Inserting an obstacle extinguishes the cell.
    /// </summary>
    public void SetSolid(int x, int y, bool solid)
    {
        int k = Index(x, y);
        m_solid[k] = solid;
        if (!solid) return;
        m_flow[k] = m_next[k] = default;
        m_pressure[k] = m_fuel[k] = 0;
    }

    /// <summary>
    /// Ignite a patch of fuel and push hot gas outwards. Call again to feed a sustained fire.
    /// </summary>
    public void Ignite(float x, float y, float radius, float strength = 1)
    {
        if (radius <= 0 || strength <= 0) return;
        int right = Math.Min(Width - 2, (int)(x + radius));
        int bottom = Math.Min(Height - 2, (int)(y + radius));
        for (int j = Math.Max(1, (int)(y - radius)); j <= bottom; j++)
        for (int i = Math.Max(1, (int)(x - radius)); i <= right; i++)
        {
            int k = j * Width + i;
            float dx = (i - x) / radius, dy = (j - y) / radius;
            float falloff = 1 - dx * dx - dy * dy;
            if (m_solid[k] || falloff <= 0) continue;
            float noise = (float)ParticleNoise.RandomUnit(m_seed + k + m_tick * 7919);
            float amount = strength * falloff * (0.25f + 1.2f * noise);
            m_fuel[k] = Math.Min(1.3f, m_fuel[k] + amount * noise * 1.5f);
            ref var cell = ref m_flow[k];
            cell.X += (3.4f * dx + 2 * noise - 1) * amount;
            cell.Y += (3.4f * dy - 0.26f) * amount;
            cell.Z = Math.Min(1.75f, cell.Z + amount * 1.55f);
            cell.W = Math.Min(1, cell.W + amount * 0.77f);
        }
    }

    /// <summary>
    /// Advance one tick without allocating. The optional wind is a horizontal speed in cells per tick.
    /// </summary>
    public void Step(float wind = 0)
    {
        int w = Width;
        for (int j = 1; j < Height - 1; j++)
        for (int i = 1; i < w - 1; i++)
        {
            int k = j * w + i;
            if (m_solid[k]) continue;
            var previous = m_flow[k];
            // Trace back at most one cell per axis so gas cannot cross a thin wall.
            float dx = -Math.Clamp(previous.X, -1, 1);
            float dy = -Math.Clamp(previous.Y, -1, 1);
            int p = k + (dx < 0 ? -1 : 0) + (dy < 0 ? -w : 0);
            float u = dx < 0 ? dx + 1 : dx, v = dy < 0 ? dy + 1 : dy;
            var a = Vector4.Lerp(m_flow[p], m_flow[p + 1], u);
            var b = Vector4.Lerp(m_flow[p + w], m_flow[p + w + 1], u);
            var cell = Vector4.Lerp(a, b, v);

            float burn = Math.Min(m_fuel[k], 0.027f);
            m_fuel[k] -= burn;
            cell.Z = Math.Clamp(cell.Z * 0.927f - 0.006f + burn * 2.6f, 0, 2);
            cell.W = Math.Clamp(cell.W * 0.989f - 0.001f + burn * 1.2f + cell.Z * 0.024f, 0, 1.4f);
            cell.X += (wind - cell.X) * 0.045f;
            cell.Y = cell.Y * 0.94f - 0.049f * cell.Z - 0.009f * cell.W;
            m_next[k] = cell;
        }

        // Restore small eddies lost to interpolation by pushing along the curl contours.
        for (int j = 1; j < Height - 1; j++)
        for (int k = j * w + 1; k < (j + 1) * w - 1; k++)
            m_work[k] = 0.5f * (m_next[k + 1].Y - m_next[k - 1].Y - m_next[k + w].X + m_next[k - w].X);
        for (int j = 1; j < Height - 1; j++)
        for (int k = j * w + 1; k < (j + 1) * w - 1; k++)
        {
            if (m_solid[k]) continue;
            float dx = Math.Abs(m_work[k + 1]) - Math.Abs(m_work[k - 1]);
            float dy = Math.Abs(m_work[k + w]) - Math.Abs(m_work[k - w]);
            float force = 0.45f * m_work[k] / MathF.Sqrt(dx * dx + dy * dy + 0.0001f);
            m_next[k].X += dy * force;
            m_next[k].Y -= dx * force;
        }
        Project();
        (m_next, m_flow) = (m_flow, m_next);
        m_tick++;
    }

    private void Project()
    {
        // Reuse the curl buffer for divergence. Retain pressure between steps so
        // a few relaxation passes are sufficient for the smoke to roll outwards.
        int w = Width;
        var p = m_pressure;
        for (int j = 1; j < Height - 1; j++)
        for (int k = j * w + 1; k < (j + 1) * w - 1; k++)
            m_work[k] = 0.5f * (m_next[k + 1].X - m_next[k - 1].X + m_next[k + w].Y - m_next[k - w].Y);
        for (int pass = 0; pass < 3; pass++)
        for (int j = 1; j < Height - 1; j++)
        for (int k = j * w + 1; k < (j + 1) * w - 1; k++)
        {
            if (m_solid[k]) continue;
            p[k] = 0.25f * (p[k - 1] + p[k + 1] + p[k - w] + p[k + w] - m_work[k]);
        }
        for (int j = 1; j < Height - 1; j++)
        for (int k = j * w + 1; k < (j + 1) * w - 1; k++)
        {
            if (m_solid[k]) continue;
            ref var cell = ref m_next[k];
            cell.X = Math.Clamp(cell.X - 0.5f * (p[k + 1] - p[k - 1]), -1, 1);
            cell.Y = Math.Clamp(cell.Y - 0.5f * (p[k + w] - p[k - w]), -1, 1);
            if (m_solid[k + Math.Sign(cell.X)]) cell.X = 0;
            if (m_solid[k + w * Math.Sign(cell.Y)]) cell.Y = 0;
        }
    }
}
