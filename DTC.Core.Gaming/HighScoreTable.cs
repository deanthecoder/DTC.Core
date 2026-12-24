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

public readonly record struct HighScore(string Initials, int Score);

/// <summary>
/// A session's arcade scores and three-character initials editor. The supplied
/// scores set the table size. Equal scores keep their original order.
/// </summary>
public sealed class HighScoreTable
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ! ";
    private readonly HighScore[] m_rows;
    private HighScore m_pending;
    private int m_direction;
    private double m_repeatDelay;

    public int Count => m_rows.Length;
    public int SelectedRow { get; private set; } = -1;
    public int Cursor { get; private set; } = -1;
    public bool IsEditing => Cursor >= 0;

    public HighScoreTable(params HighScore[] defaults)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentOutOfRangeException.ThrowIfZero(defaults.Length);
        m_rows = (HighScore[])defaults.Clone();
        for (int i = 0; i < Count; i++)
        {
            if (m_rows[i].Initials is not { Length: 3 })
                throw new ArgumentException("Each name must contain three characters.", nameof(defaults));
            if (i > 0 && m_rows[i].Score > m_rows[i - 1].Score)
                throw new ArgumentException("Scores must be highest first.", nameof(defaults));
        }
    }

    /// <summary>
    /// Includes the draft in its ranked position without displacing a saved score until confirmation.
    /// </summary>
    public HighScore this[int row]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)row, (uint)Count, nameof(row));
            if (!IsEditing || row < SelectedRow) return m_rows[row];
            return row == SelectedRow ? m_pending : m_rows[row - 1];
        }
    }

    /// <summary>
    /// Starts a draft if the score qualifies. A missed score leaves no row selected.
    /// </summary>
    public bool BeginEntry(int score)
    {
        Cancel();
        int row = 0;
        while (row < Count && m_rows[row].Score >= score) row++;
        if (row == Count) return false;
        SelectedRow = row;
        Cursor = 0;
        m_pending = new HighScore("AAA", score);
        return true;
    }

    /// <summary>
    /// Steps immediately, then repeats while held. Pass zero on release.
    /// </summary>
    public void Scroll(int direction)
    {
        m_direction = IsEditing ? Math.Sign(direction) : 0;
        if (m_direction == 0) return;
        m_repeatDelay = 0.35;
        Cycle();
    }

    /// <summary>
    /// Returns true when a held control advances the letter, for sound feedback.
    /// </summary>
    public bool Update(double elapsedSeconds)
    {
        if (m_direction == 0) return false;
        m_repeatDelay -= elapsedSeconds;
        if (m_repeatDelay > 0) return false;
        m_repeatDelay = 0.09;
        Cycle();
        return true;
    }

    private void Cycle()
    {
        var name = m_pending.Initials.ToCharArray();
        int index = Alphabet.IndexOf(name[Cursor]);
        name[Cursor] = Alphabet[(index + m_direction + Alphabet.Length) % Alphabet.Length];
        m_pending = m_pending with { Initials = new string(name) };
    }

    public void Back()
    {
        m_direction = 0;
        if (Cursor > 0) Cursor--;
    }

    /// <summary>
    /// Advances to the next character. Returns true when the third character commits the score.
    /// </summary>
    public bool Confirm()
    {
        m_direction = 0;
        if (!IsEditing || ++Cursor < 3) return false;
        Array.Copy(m_rows, SelectedRow, m_rows, SelectedRow + 1, Count - SelectedRow - 1);
        m_rows[SelectedRow] = m_pending;
        Cursor = -1;
        return true;
    }

    public void Cancel()
    {
        m_direction = 0;
        Cursor = SelectedRow = -1;
    }
}
