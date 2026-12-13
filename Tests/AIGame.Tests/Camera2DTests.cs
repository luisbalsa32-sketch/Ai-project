using AIGame.Core;
using AIGame.Rendering;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class Camera2DTests
{
    private const int ViewWidth = GameConfig.Display.VirtualWidth;
    private const int ViewHeight = GameConfig.Display.VirtualHeight;

    private static Vector2 FollowForOneSecond(int framesPerSecond, Vector2 target)
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        float deltaTime = 1f / framesPerSecond;
        for (int i = 0; i < framesPerSecond; i++)
        {
            camera.Follow(target, deltaTime);
        }

        return camera.Position;
    }

    [Fact]
    public void Follow_IsFrameRateIndependent()
    {
        var target = new Vector2(300f, -200f);

        Vector2 at30 = FollowForOneSecond(30, target);
        Vector2 at144 = FollowForOneSecond(144, target);

        Assert.Equal(at30.X, at144.X, 0.01f);
        Assert.Equal(at30.Y, at144.Y, 0.01f);
    }

    [Fact]
    public void Follow_MovesTowardTargetWithoutOvershooting()
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        var target = new Vector2(100f, 0f);

        camera.Follow(target, 0.016f);

        Assert.InRange(camera.Position.X, 0.001f, 100f);
    }

    [Fact]
    public void Transform_UsesPixelSnappedPosition_ButPositionStaysFloat()
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        camera.SnapTo(new Vector2(10.4f, -3.6f));

        Vector2 originOnScreen = Vector2.Transform(Vector2.Zero, camera.Transform);

        Assert.Equal(10.4f, camera.Position.X, 0.0001f);
        Assert.Equal((ViewWidth / 2) - 10f, originOnScreen.X);
        Assert.Equal((ViewHeight / 2) + 4f, originOnScreen.Y);
    }

    [Fact]
    public void VirtualToWorld_IsInverseOfTransform()
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        camera.SnapTo(new Vector2(-1234f, 567f));
        var world = new Vector2(-1200.5f, 600.25f);

        Vector2 screen = Vector2.Transform(world, camera.Transform);
        Vector2 roundTrip = camera.VirtualToWorld(screen);

        Assert.Equal(world.X, roundTrip.X, 0.001f);
        Assert.Equal(world.Y, roundTrip.Y, 0.001f);
    }

    [Fact]
    public void VirtualToWorld_ViewCenterIsCameraPosition()
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        camera.SnapTo(new Vector2(50f, 80f));

        Vector2 world = camera.VirtualToWorld(new Vector2(ViewWidth / 2, ViewHeight / 2));

        Assert.Equal(new Vector2(50f, 80f), world);
    }

    [Fact]
    public void VisibleWorldBounds_IsCenteredOnCamera()
    {
        var camera = new Camera2D(ViewWidth, ViewHeight);
        camera.SnapTo(new Vector2(-100f, 40f));

        Rectangle bounds = camera.VisibleWorldBounds;

        Assert.Equal(new Rectangle(-100 - (ViewWidth / 2), 40 - (ViewHeight / 2), ViewWidth, ViewHeight), bounds);
    }
}
