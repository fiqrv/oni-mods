using System;
using BlueprintMod;

internal static class Program
{
    private static int failures;

    private static Supply S(float stored, float ground = 0f) => new Supply(stored, ground);

    private static void Check(string what, int got, int expected)
    {
        Console.WriteLine($"{(got == expected ? "ok  " : "FAIL")} {what}: {got}, expected {expected}");
        if (got != expected) failures++;
    }

    private static int Main()
    {
        Check("saved material is kept when there is enough", MaterialPick.Choose(new[] { S(500), S(9000) }, 0, 400), 0);
        Check("short of it: most plentiful stored one", MaterialPick.Choose(new[] { S(100), S(900), S(5000) }, 0, 400), 2);
        Check("nothing dug, no sandstone: most in ground", MaterialPick.Choose(new[] { S(0), S(0, 5000), S(0, 90000) }, 0, 1600), 2);
        Check("nothing dug, sandstone in ground: kept", MaterialPick.Choose(new[] { S(0, 5000), S(0, 90000) }, 0, 1600), 0);
        Check("stored beats in ground", MaterialPick.Choose(new[] { S(0), S(2000), S(0, 90000) }, 0, 1600), 1);
        Check("nobody has enough: the most there is", MaterialPick.Choose(new[] { S(10), S(300), S(200) }, 0, 1600), 1);
        Check("nothing anywhere: saved one stays", MaterialPick.Choose(new[] { S(0), S(0), S(0) }, 1, 1600), 1);
        Check("saved one not valid here", MaterialPick.Choose(new[] { S(50), S(700) }, -1, 400), 1);
        Check("no candidates", MaterialPick.Choose(new Supply[0], -1, 400), -1);
        Check("wrap back", MaterialPick.Wrap(-1, 3), 2);
        Check("wrap forward", MaterialPick.Wrap(3, 3), 0);
        Console.WriteLine(failures == 0 ? "ALL OK" : failures + " FAILED");
        return failures == 0 ? 0 : 1;
    }
}
