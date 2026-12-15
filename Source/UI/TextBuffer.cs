using System;
using AIGame.Core;

namespace AIGame.UI;

/// <summary>
/// Reusable fixed-size character buffer for HUD text, so numbers and times can be drawn every frame without
/// allocating strings. Text that does not fit is cut off.
/// </summary>
public sealed class TextBuffer
{
    private readonly char[] _chars;

    /// <summary>Creates a buffer of <see cref="GameConfig.UI.TextBufferCapacity"/> characters.</summary>
    public TextBuffer()
        : this(GameConfig.UI.TextBufferCapacity)
    {
    }

    /// <summary>Creates a buffer holding at most <paramref name="capacity"/> characters.</summary>
    public TextBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _chars = new char[capacity];
    }

    public int Length { get; private set; }

    /// <summary>The current text.</summary>
    public ReadOnlySpan<char> AsSpan() => new(_chars, 0, Length);

    /// <summary>Empties the buffer and returns it, for chaining.</summary>
    public TextBuffer Clear()
    {
        Length = 0;
        return this;
    }

    public TextBuffer Append(char value)
    {
        if (Length < _chars.Length)
        {
            _chars[Length] = value;
            Length++;
        }

        return this;
    }

    public TextBuffer Append(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            Append(value[i]);
        }

        return this;
    }

    /// <summary>Appends a whole number in decimal.</summary>
    public TextBuffer Append(int value)
    {
        if (value < 0)
        {
            Append('-');
            value = -value;
        }

        int digits = 1;
        for (int rest = value / 10; rest > 0; rest /= 10)
        {
            digits++;
        }

        int start = Length;
        for (int i = 0; i < digits; i++)
        {
            Append('0');
        }

        for (int i = digits - 1; i >= 0; i--)
        {
            int index = start + i;
            if (index < _chars.Length)
            {
                _chars[index] = (char)('0' + (value % 10));
            }

            value /= 10;
        }

        return this;
    }

    /// <summary>Appends seconds as M:SS, rounded up so a timer shows 0:00 only when it has run out.</summary>
    public TextBuffer AppendTime(float seconds)
    {
        int total = (int)MathF.Ceiling(MathF.Max(0f, seconds));
        Append(total / 60).Append(':');
        int remainder = total % 60;
        if (remainder < 10)
        {
            Append('0');
        }

        return Append(remainder);
    }

    /// <summary>Appends seconds with one decimal, rounded up (3.2).</summary>
    public TextBuffer AppendTenths(float seconds)
    {
        int tenths = (int)MathF.Ceiling(MathF.Max(0f, seconds) * 10f);
        return Append(tenths / 10).Append('.').Append(tenths % 10);
    }
}
