using System;
using Avalonia.Input;

namespace DTC.Core.Gaming;

/// <summary>
/// A game driven by the desktop host or a headless frame runner.
/// </summary>
public interface IGameSession : IDisposable
{
    void SetKey(Key key, bool down);
    void SetGamepadKey(Key key, bool down);
    void ClearInput();
    void Update(double elapsed);
    void CopyFrame(Span<int> destination);
}
