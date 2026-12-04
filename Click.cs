using System.Diagnostics;

static class Clock
{
    private static Stopwatch _sw = Stopwatch.StartNew();

    public static void Restart()
    {
        _sw.Restart();
    }

    public static void Log(string text)
    {
        Console.WriteLine($"[{_sw.Elapsed.TotalSeconds:0.0} с] {text}");
    }
}