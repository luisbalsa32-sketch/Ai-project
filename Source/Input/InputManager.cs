using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AIGame.Input;

/// <summary>Keyboard and mouse state for the current and previous frame. Call <see cref="Update"/> once per frame.</summary>
public sealed class InputManager
{
    private KeyboardState _currentKeyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _currentMouse;
    private MouseState _previousMouse;
    private Keys _consumedKey = Keys.None;

    /// <summary>Mouse position in window (back buffer) pixels.</summary>
    public Point MouseWindowPosition => _currentMouse.Position;

    /// <summary>Samples the devices. Must run before any game logic reads input this frame.</summary>
    public void Update()
    {
        _consumedKey = Keys.None;
        _previousKeyboard = _currentKeyboard;
        _previousMouse = _currentMouse;
        _currentKeyboard = Keyboard.GetState();
        _currentMouse = Mouse.GetState();
    }

    /// <summary>True while the key is held.</summary>
    public bool IsKeyDown(Keys key) => _currentKeyboard.IsKeyDown(key);

    /// <summary>True only on the frame the key goes down (false if the press was consumed this frame).</summary>
    public bool IsKeyPressed(Keys key) =>
        key != _consumedKey && _currentKeyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

    /// <summary>Hides this frame's press of <paramref name="key"/> from later readers (e.g. Alt+Enter must not also start a run).</summary>
    public void ConsumePress(Keys key) => _consumedKey = key;

    /// <summary>True only on the frame the key goes up.</summary>
    public bool IsKeyReleased(Keys key) => _currentKeyboard.IsKeyUp(key) && _previousKeyboard.IsKeyDown(key);

    /// <summary>True while the left mouse button is held.</summary>
    public bool IsLeftButtonDown() => _currentMouse.LeftButton == ButtonState.Pressed;

    /// <summary>True only on the frame the left mouse button goes down.</summary>
    public bool IsLeftButtonPressed() =>
        _currentMouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    /// <summary>True while the right mouse button is held.</summary>
    public bool IsRightButtonDown() => _currentMouse.RightButton == ButtonState.Pressed;

    /// <summary>True only on the frame the right mouse button goes down.</summary>
    public bool IsRightButtonPressed() =>
        _currentMouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;
}
