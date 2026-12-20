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
using System.Collections.Generic;
using Raylib_cs;

namespace DTC.Core.Gaming;

/// <summary>
/// Streams one music track and mixes short, independently triggered effects.
/// </summary>
public sealed class GameAudio : IDisposable
{
    internal const float EffectVolume = 0.8f;
    private readonly Dictionary<(string Path, int Voice), Sound> m_effects = [];
    private readonly object m_lock = new();
    private Music m_music;
    private MusicTrack? m_track;
    private float m_gain;
    private bool m_closed;
    private bool m_resumeMusic;
    private readonly List<Sound> m_pausedSounds = [];

    private GameAudio() { }

    public static GameAudio TryOpen()
    {
        try
        {
            Raylib.InitAudioDevice();
            return Raylib.IsAudioDeviceReady() ? new GameAudio() : null;
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException)
        {
            System.Diagnostics.Trace.TraceWarning($"Game audio unavailable: {ex.Message}");
            return null;
        }
    }

    public void Play(string path, float pan = 0.5f, float volume = 1) => Play(path, pan, volume, 1);

    /// <summary>Pitch is a playback rate multiplier. Values below one sound deeper and last longer.</summary>
    public void Play(string path, float pan, float volume, float pitch) => Play(path, pan, volume, pitch, 0);

    /// <summary>
    /// Each voice plays independently so repeated effects can overlap. Reuse a bounded set of voice IDs.
    /// </summary>
    public void Play(string path, float pan, float volume, float pitch, int voice)
    {
        if (!float.IsFinite(pitch) || pitch <= 0) throw new ArgumentOutOfRangeException(nameof(pitch));
        lock (m_lock)
        {
            if (m_closed)
                return;
            if (!m_effects.TryGetValue((path, voice), out var sound))
            {
                sound = Raylib.LoadSound(path);
                m_effects.Add((path, voice), sound);
            }
            if (Raylib.IsSoundValid(sound))
            {
                // Raylib 5.5 takes the left-channel weight. Our pan increases to screen right.
                Raylib.SetSoundVolume(sound, EffectVolume * Math.Clamp(volume, 0, 1));
                Raylib.SetSoundPan(sound, 1 - pan);
                Raylib.SetSoundPitch(sound, pitch);
                Raylib.PlaySound(sound);
            }
        }
    }

    public void Update(MusicTrack? requested, double elapsed, float sceneGain = 1)
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            var step = (float)Math.Clamp(elapsed / 0.35, 0, 1);
            m_gain = m_track == requested ? Math.Min(1, m_gain + step) : Math.Max(0, m_gain - step);
            var next = m_gain == 0 ? requested : m_track;
            m_gain = Math.Min(sceneGain, m_gain);
            if (next != m_track)
            {
                if (Raylib.IsMusicValid(m_music))
                    Raylib.UnloadMusicStream(m_music);
                m_music = default;
                m_track = next;
                if (next is { } track)
                {
                    m_music = Raylib.LoadMusicStream(track.Path);
                    if (Raylib.IsMusicValid(m_music))
                    {
                        m_music.Looping = track.LoopWholeTrack;
                        Raylib.SetMusicVolume(m_music, 0);
                        Raylib.PlayMusicStream(m_music);
                    }
                }
            }
            if (!Raylib.IsMusicValid(m_music))
                return;
            Raylib.SetMusicVolume(m_music, m_track.Value.Volume * m_gain);
            Raylib.UpdateMusicStream(m_music);
            // A WAV seek can leave the playback clock past the loop point.
            // Whole-file loops are already handled in the streaming buffer.
            if (m_track.Value is { LoopWholeTrack: false, LoopEnd: < float.PositiveInfinity } timed &&
                Raylib.GetMusicTimePlayed(m_music) >= timed.LoopEnd)
                Raylib.SeekMusicStream(m_music, timed.LoopStart);
        }
    }

    public void StopEffects()
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            foreach (var sound in m_effects.Values)
                if (Raylib.IsSoundValid(sound))
                    Raylib.StopSound(sound);
            m_pausedSounds.Clear();
        }
    }

    public void SetPaused(bool paused)
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            if (paused)
            {
                m_resumeMusic = Raylib.IsMusicValid(m_music) && Raylib.IsMusicStreamPlaying(m_music);
                if (m_resumeMusic)
                    Raylib.PauseMusicStream(m_music);
                foreach (var sound in m_effects.Values)
                {
                    if (!Raylib.IsSoundValid(sound) || !Raylib.IsSoundPlaying(sound))
                        continue;
                    Raylib.PauseSound(sound);
                    m_pausedSounds.Add(sound);
                }
            }
            else
            {
                if (m_resumeMusic)
                    Raylib.ResumeMusicStream(m_music);
                foreach (var sound in m_pausedSounds)
                    Raylib.ResumeSound(sound);
                m_pausedSounds.Clear();
            }
        }
    }

    public void Dispose()
    {
        lock (m_lock)
        {
            if (m_closed)
                return;
            m_closed = true;
            if (Raylib.IsMusicValid(m_music))
                Raylib.UnloadMusicStream(m_music);
            foreach (var sound in m_effects.Values)
                if (Raylib.IsSoundValid(sound))
                    Raylib.UnloadSound(sound);
            Raylib.CloseAudioDevice();
        }
    }
}
