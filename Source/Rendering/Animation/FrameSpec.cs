namespace AIGame.Rendering.Animation;

/// <summary>One generated frame, as whole-pixel deformations of the base sprite.</summary>
/// <param name="RowDelta">Negative squashes by that many rows (and widens by half as many columns); positive stretches.</param>
/// <param name="Lean">Pixels the top row shifts right (negative: left); the feet do not move.</param>
/// <param name="OffsetX">Whole-pixel horizontal shift of the whole frame.</param>
/// <param name="RaiseY">Whole-pixel lift of the whole frame (a bob).</param>
public readonly record struct FrameSpec(int RowDelta = 0, int Lean = 0, int OffsetX = 0, int RaiseY = 0);
