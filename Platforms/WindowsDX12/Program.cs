using System.Drawing;
using System.Windows.Forms;
using AIGame;
using AIGame.Core;
using AIGame.WindowsDX12;

// Platform-specific: sprite files are decoded on the CPU with GDI+.
using var game = new Game1(new GdiImageDecoder());

// Platform-specific: the Windows window is a WinForms form, which can enforce a minimum client size.
if (Control.FromHandle(game.Window.Handle) is Form form)
{
    Size border = form.Size - form.ClientSize;
    form.MinimumSize = new Size(
        (GameConfig.Display.VirtualWidth * GameConfig.Display.MinimumWindowScale) + border.Width,
        (GameConfig.Display.VirtualHeight * GameConfig.Display.MinimumWindowScale) + border.Height);
}

game.Run();
