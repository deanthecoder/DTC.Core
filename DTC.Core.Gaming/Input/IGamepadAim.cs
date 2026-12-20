using System.Numerics;

namespace DTC.Core.Gaming;

/// <summary>
/// Opts a game into right-stick aiming. The left and right triggers also act as the east and west buttons.
/// </summary>
public interface IGamepadAim
{
    /// <summary>
    /// Receives a unit direction in screen coordinates (positive Y down), or zero at rest.
    /// </summary>
    void SetGamepadAim(Vector2 direction);
}
