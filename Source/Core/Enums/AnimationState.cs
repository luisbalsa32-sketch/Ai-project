namespace AIGame.Core.Enums;

/// <summary>Animation state of a character. Priority: Attack/Cast, then Hurt, then Move, then Idle.</summary>
public enum AnimationState
{
    Idle,
    Move,
    Attack,
    Cast,
    Hurt,
}
