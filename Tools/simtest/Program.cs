using System;

public static class Program
{
    public static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "tests";
        switch (mode)
        {
            case "tests":
                return SimTests.Run();
            default:
                return StageTools.Run(args);
        }
    }
}
