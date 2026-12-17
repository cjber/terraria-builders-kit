namespace Tests;

internal static class TestRunner
{
    public static int Failures;

    public static void Check(string name, bool condition)
    {
        if (condition)
        {
            return;
        }
        Failures++;
        Console.WriteLine($"FAIL {name}");
    }

    public static void Equal<T>(string name, T actual, T expected)
    {
        if (EqualityComparer<T>.Default.Equals(actual, expected))
        {
            return;
        }
        Failures++;
        Console.WriteLine($"FAIL {name}: expected {expected}, got {actual}");
    }

    public static void CheckClose(string name, float actual, float expected, float tolerance = 0.0005f)
    {
        Close(name, actual, expected, tolerance);
    }

    public static void Close(string name, float actual, float expected, float tolerance = 0.0005f)
    {
        Check($"{name} (expected {expected}, got {actual})", Math.Abs(actual - expected) <= tolerance);
    }
}
