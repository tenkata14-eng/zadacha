using System.Text;

namespace Pong;

public class Game
{
    private const int Width = 24;          // вътрешни клетки по хоризонтала
    private const int Height = 12;         // вътрешни клетки по вертикала
    private const int WinningScore = 5;
    private const int NormalTickMs = 150;
    private const int FastTickMs = 90;
    private const double CpuReaction = 0.85; // шанс CPU да реагира в даден тик

    private readonly Ball ball = new();
    private readonly Paddle player = new(0, Height);
    private readonly Paddle cpu = new(Width - 1, Height);
    private readonly Random random = new();

    private int playerScore;
    private int cpuScore;
    private bool paused;
    private bool fastMode;
    private bool running = true;
    private string message = "";
    private int cpuAimError;

    public void Run()
    {
        Console.CursorVisible = false;
        Console.Clear();
        try
        {
            do
            {
                NewMatch();
                PlayMatch();
            } while (running && AskPlayAgain());
        }
        finally
        {
            Console.CursorVisible = true;
            Console.ResetColor();
            Console.Clear();
            Console.WriteLine("Благодаря за играта!");
        }
    }

    private void NewMatch()
    {
        playerScore = 0;
        cpuScore = 0;
        paused = false;
        ResetRound();
    }

    private void ResetRound()
    {
        ball.Reset(Width / 2, Height / 2, random);
        player.ResetPosition();
        cpu.ResetPosition();
        NewCpuAim();
    }

    private void PlayMatch()
    {
        while (running && playerScore < WinningScore && cpuScore < WinningScore)
        {
            HandleInput();
            if (!running) break;

            if (!paused)
            {
                MoveCpu();
                MoveBall();
            }

            Draw();
            Thread.Sleep(fastMode ? FastTickMs : NormalTickMs);
        }
    }

    // ---------- Вход ----------

    private void HandleInput()
    {
        // Неблокиращо: четем само ако има натиснат клавиш.
        while (Console.KeyAvailable)
        {
            ConsoleKey key = Console.ReadKey(true).Key;
            switch (key)
            {
                case ConsoleKey.W:
                case ConsoleKey.UpArrow:
                    if (!paused) player.Move(-1);
                    break;
                case ConsoleKey.S:
                case ConsoleKey.DownArrow:
                    if (!paused) player.Move(1);
                    break;
                case ConsoleKey.P:
                    paused = !paused;
                    break;
                case ConsoleKey.F:
                    fastMode = !fastMode;
                    break;
                case ConsoleKey.Q:
                    running = false;
                    return;
            }
        }
    }

    // ---------- Компютър ----------

    private void MoveCpu()
    {
        // Не реагира във всеки тик – иначе е почти непобедим.
        if (random.NextDouble() > CpuReaction)
            return;

        // Топката идва към CPU → цели предвидената точка на пристигане (с малка грешка).
        // Топката се отдалечава → връща се към центъра.
        int target = ball.DX > 0 ? PredictArrivalY() + cpuAimError : Height / 2;

        int center = cpu.Top + 1;
        if (target < center) cpu.Move(-1);
        else if (target > center) cpu.Move(1);
    }

    /// <summary>Симулира движението на топката до колоната пред CPU, с отскоци от стените.</summary>
    private int PredictArrivalY()
    {
        int x = ball.X, y = ball.Y, dy = ball.DY;
        while (x < cpu.X - 1)
        {
            if (y + dy < 0 || y + dy >= Height) dy = -dy;
            y += dy;
            x++;
        }
        return y;
    }

    /// <summary>Обикновено грешка -1..1 (пак удря), но в ~20% от случаите ±2 (пропуска).</summary>
    private void NewCpuAim()
    {
        cpuAimError = random.NextDouble() < 0.2
            ? (random.Next(2) == 0 ? -2 : 2)
            : random.Next(-1, 2);
    }

    // ---------- Физика ----------

    private void MoveBall()
    {
        // 1) Отскок от горна/долна стена – проверяваме бъдещата позиция.
        int nextY = ball.Y + ball.DY;
        if (nextY < 0 || nextY >= Height)
        {
            ball.DY = -ball.DY;
            nextY = ball.Y + ball.DY;
        }

        // 2) Отскок от платформа – ако следващата колона е колоната на платформа.
        int nextX = ball.X + ball.DX;
        Paddle? paddle = nextX == player.X ? player : nextX == cpu.X ? cpu : null;

        if (paddle != null)
        {
            int hitY = paddle.Covers(nextY) ? nextY : paddle.Covers(ball.Y) ? ball.Y : -1;
            if (hitY != -1)
            {
                switch (paddle.SegmentAt(hitY))
                {
                    case 0: ball.DY = -1; break;                       // горен сегмент → нагоре
                    case 2: ball.DY = 1; break;                        // долен сегмент → надолу
                    default: if (ball.DY == 0) ball.DY = random.Next(2) == 0 ? -1 : 1; break;
                }
                ball.DX = -ball.DX;
                if (paddle == player) NewCpuAim();

                nextX = ball.X + ball.DX;
                nextY = ball.Y + ball.DY;
                if (nextY < 0 || nextY >= Height)
                {
                    ball.DY = -ball.DY;
                    nextY = ball.Y + ball.DY;
                }
            }
        }

        // 3) Точка – топката излиза от полето.
        if (nextX < 0)
        {
            cpuScore++;
            OnPoint("CPU печели точка!");
            return;
        }
        if (nextX >= Width)
        {
            playerScore++;
            OnPoint("Ти печелиш точка!");
            return;
        }

        ball.X = nextX;
        ball.Y = nextY;
    }

    private void OnPoint(string text)
    {
        message = text;
        ResetRound();
        Draw();
        Thread.Sleep(700);
        message = "";
        while (Console.KeyAvailable) Console.ReadKey(true); // изчистваме буфера
    }

    // ---------- Рисуване ----------

    private void Draw()
    {
        var sb = new StringBuilder();
        string mode = fastMode ? "FAST" : "NORMAL";
        sb.AppendLine($"PONG   YOU {playerScore} : {cpuScore} CPU      [{mode}]".PadRight(Width + 20));

        string border = "+" + new string('-', Width) + "+";
        sb.AppendLine(border);
        for (int y = 0; y < Height; y++)
        {
            sb.Append('|');
            for (int x = 0; x < Width; x++)
            {
                if (x == ball.X && y == ball.Y) sb.Append('O');
                else if (x == player.X && player.Covers(y)) sb.Append('|');
                else if (x == cpu.X && cpu.Covers(y)) sb.Append('|');
                else sb.Append('.');
            }
            sb.AppendLine("|");
        }
        sb.AppendLine(border);
        sb.AppendLine("W/S: Move | P: Pause | F: Fast/Normal | Q: Exit");

        string status = paused ? "*** ПАУЗА – натисни P ***" : message;
        sb.AppendLine(status.PadRight(Width + 20));

        Console.SetCursorPosition(0, 0);
        Console.Write(sb.ToString());
    }

    private bool AskPlayAgain()
    {
        message = playerScore >= WinningScore ? "ПОБЕДА! Ти спечели!" : "Загуба. CPU спечели.";
        Draw();
        Console.WriteLine("R: нова игра | Q: изход".PadRight(Width + 20));
        while (true)
        {
            ConsoleKey key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.R) { message = ""; Console.Clear(); return true; }
            if (key == ConsoleKey.Q) return false;
        }
    }
}
