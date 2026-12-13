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

    /// <summary>Mouse position in window (back buffer) pixels.</summary>
    public Point MouseWindowPosition => _currentMouse.Position;

    /// <summary>Samples the devices. Must run before any game logic reads input this frame.</summary>
    public void Update()
    {
        _previousKeyboard = _currentKeyboard;
        _previousMouse = _currentMouse;
        _currentKeyboard = Keyboard.GetState();
        _currentMouse = Mouse.GetState();
    }

    /// <summary>True while the key is held.</summary>
    public bool IsKeyDown(Keys key) => _currentKeyboard.IsKeyDown(key);

    /// <summary>True only on the frame the key goes down.</summary>
    public bool IsKeyPressed(Keys key) => _currentKeyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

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
