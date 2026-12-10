namespace Pong;

/// <summary>Платформа с фиксирана колона и височина 3 клетки.</summary>
public class Paddle
{
    public const int Height = 3;

    public int X { get; }
    public int Top { get; private set; }
    private readonly int fieldHeight;

    public Paddle(int x, int fieldHeight)
    {
        X = x;
        this.fieldHeight = fieldHeight;
        ResetPosition();
    }

    public int Bottom => Top + Height - 1;

    public void ResetPosition() => Top = (fieldHeight - Height) / 2;

    /// <summary>Мести платформата с delta клетки, без да излиза от полето.</summary>
    public void Move(int delta)
    {
        Top = Math.Clamp(Top + delta, 0, fieldHeight - Height);
    }

    public bool Covers(int y) => y >= Top && y <= Bottom;

    /// <summary>0 = горен сегмент, 1 = среден, 2 = долен.</summary>
    public int SegmentAt(int y) => y - Top;
}
