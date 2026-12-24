using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DTC.Core.Gaming;

public class PixelGameWindow : Window
{
    private readonly Stopwatch m_clock = new();
    private const int TicksPerSecond = 60;
    private readonly Action<TimeSpan> m_draw;
    private long m_lastTick;
    private double m_lastFrame;
    private readonly int[] m_frame;
    private readonly CrtDisplay m_image;
    private bool m_displayKeyHeld;
    private readonly GameBackdrop m_backdrop;
    private readonly Cursor m_hiddenCursor = new(StandardCursorType.None);
    private WindowState m_windowedState;
    private bool m_fullscreenKeyHeld;
    private readonly IGameSession m_game;
    private GamepadController m_gamepad;
    private readonly TextBlock m_padNotice = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
        Background = new SolidColorBrush(Color.FromArgb(210, 16, 16, 20)), Foreground = Brushes.White,
        Margin = new Thickness(12), Padding = new Thickness(10, 6),
        TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false, IsVisible = false
    };
    private double m_noticeTime;

    /// <summary>
    /// Use the measured time between frames for games with their own simulation clock.
    /// By default, updates are snapped to 60 Hz to absorb small variations in refresh timing.
    /// </summary>
    public bool UseMeasuredFrameTime { get; init; }

    public PixelGameWindow(IGameSession game, int width, int height, int scale = 3, bool crtAtDoubleScale = false, int thinScanlineCount = 0)
    {
        m_game = game;
        m_frame = new int[checked(width * height)];
        m_image = new CrtDisplay(width, height, crtAtDoubleScale, thinScanlineCount);
        RenderOptions.SetBitmapInterpolationMode(m_image, BitmapInterpolationMode.None);
        m_backdrop = new GameBackdrop(width, height);
        Width = width * scale;
        Height = height * scale;
        MinWidth = width;
        MinHeight = height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brushes.Black;
        Content = new Grid { ClipToBounds = true, Children = { m_backdrop, m_image, m_padNotice } };
        PropertyChanged += (_, change) =>
        {
            if (change.Property == WindowStateProperty)
                Cursor = WindowState == WindowState.FullScreen ? m_hiddenCursor : null;
        };
        m_draw = UpdateFrame;
        Opened += (_, _) =>
        {
            m_gamepad = GamepadController.TryOpen(m_game.SetGamepadKey, m_game as IGamepadAim);
            if (m_gamepad != null)
                m_gamepad.Connected += name =>
                {
                    m_padNotice.Text = $"Connected · {name}";
                    m_padNotice.IsVisible = true;
                    m_noticeTime = 3;
                };
            m_clock.Start();
            RequestAnimationFrame(m_draw);
        };
        Deactivated += (_, _) =>
        {
            m_fullscreenKeyHeld = false;
            m_displayKeyHeld = false;
            m_game.ClearInput();
        };
        Closed += (_, _) =>
        {
            m_clock.Stop();
            m_gamepad?.Dispose();
            m_game.Dispose();
            m_image.Dispose();
            m_backdrop.Dispose();
            m_hiddenCursor.Dispose();
        };
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var modifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Alt;
        if (e.Key == Key.F2)
        {
            if (!m_displayKeyHeld)
                m_image.ToggleCrt();
            m_displayKeyHeld = true;
        }
        else if (e.Key == Key.Enter && (m_fullscreenKeyHeld || e.KeyModifiers == modifier))
        {
            if (!m_fullscreenKeyHeld)
            {
                m_fullscreenKeyHeld = true;
                if (WindowState == WindowState.FullScreen)
                    WindowState = m_windowedState;
                else
                {
                    m_windowedState = WindowState;
                    WindowState = WindowState.FullScreen;
                }
            }
        }
        else if (!IsDisplayModifier(e.Key))
            m_game.SetKey(e.Key, true);
        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.F2)
            m_displayKeyHeld = false;
        else if (e.Key == Key.Enter && m_fullscreenKeyHeld)
            m_fullscreenKeyHeld = false;
        else if (!IsDisplayModifier(e.Key))
            m_game.SetKey(e.Key, false);
        e.Handled = true;
    }

    // A display shortcut must also leave an idle title screen or demo playing.
    private static bool IsDisplayModifier(Key key) => OperatingSystem.IsMacOS()
        ? key is Key.LWin or Key.RWin
        : key is Key.LeftAlt or Key.RightAlt;

    private void UpdateFrame(TimeSpan _)
    {
        if (!m_clock.IsRunning)
            return;
        RequestAnimationFrame(m_draw);

        // Skip extra refreshes on fast displays, but accept a full 16 ms callback
        // even when it lands just inside the previous 60 Hz slot.
        var now = m_clock.Elapsed.TotalSeconds;
        var elapsed = now - m_lastFrame;
        var tick = (long)(now * TicksPerSecond + 0.5);
        if (tick == m_lastTick && (!UseMeasuredFrameTime || elapsed < 0.8 / TicksPerSecond))
            return;
        if (!UseMeasuredFrameTime)
            elapsed = (tick - m_lastTick) / (double)TicksPerSecond;
        m_lastFrame = now;
        m_lastTick = tick;
        m_gamepad?.Poll(IsActive);
        if (m_padNotice.IsVisible)
        {
            m_noticeTime -= elapsed;
            m_padNotice.Opacity = Math.Clamp(m_noticeTime * 2, 0, 1);
            m_padNotice.IsVisible = m_noticeTime > 0;
        }
        m_game.Update(elapsed);
        m_game.CopyFrame(m_frame);
        m_image.Update(m_frame, ClientSize, RenderScaling);
        m_backdrop.Update(m_frame, ClientSize);
    }
}
