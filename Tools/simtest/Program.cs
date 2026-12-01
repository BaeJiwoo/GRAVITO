using System;

public static class Program
{
    public static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "tests";
        switch (mode)
        {
            case "tests":
                int failures = SimTests.Run();
                failures += FlightFeedbackTests.Run();
                failures += HintTests.Run();
                failures += CampaignSaveTests.Run();
                failures += ReplayTests.Run();
                failures += RoamingTests.Run();
                return failures == 0 ? 0 : 1;
            default:
                return StageTools.Run(args);
        }
    }
}
