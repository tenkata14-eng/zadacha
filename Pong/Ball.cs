namespace Pong;

/// <summary>Топката: позиция (X, Y) и посока (DX, DY) в клетки за тик.</summary>
public class Ball
{
    public int X { get; set; }
    public int Y { get; set; }
    public int DX { get; set; }   // -1 наляво, +1 надясно
    public int DY { get; set; }   // -1 нагоре, 0 право, +1 надолу

    public void Reset(int centerX, int centerY, Random random)
    {
        X = centerX;
        Y = centerY;
        DX = random.Next(2) == 0 ? -1 : 1;
        DY = random.Next(2) == 0 ? -1 : 1;
    }
}
