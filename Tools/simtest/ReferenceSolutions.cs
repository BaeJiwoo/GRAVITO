using System;
using Gravito;

// Keep the headless tools and the in-game answer ghost on the same reference inputs.
public static class ReferenceSolutions
{
    public static void Register(Action<string, double, float, float, float, float[]> add)
    {
        CampaignReference.Register(add);
    }
}
