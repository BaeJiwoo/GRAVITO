using System;
using Gravito;

internal static class CampaignSaveTests
{
    public static int Run()
    {
        int failures = 0;
        CampaignSave save = CampaignSave.FromJson(null);
        Check(save.version == 1 && save.Find("1-1").unlocked && !save.Find("2-1").unlocked &&
            !save.Find("5-H1").unlocked && save.vibration && save.musicVolume == 1f, "new campaign", ref failures);

        save.Find("1-1").stars = 2;
        save.RefreshUnlocks();
        Check(save.Find("2-1").unlocked && !save.Find("3-1").unlocked, "next chapter on clear", ref failures);

        save.lastStage = 1;
        save.musicVolume = 0.5f;
        save.effectsVolume = 0.2f;
        save.vibration = false;
        save.fineDefault = true;
        StageProgress stage = save.Find("1-1");
        stage.highestHint = 3;
        stage.replays = "{\"best\":\"개인 기록\\n2\"}";
        string json = save.ToJson();
        CampaignSave loaded = CampaignSave.FromJson(json);
        StageProgress copied = loaded.Find("1-1");
        Check(copied.stars == 2 && copied.highestHint == 3 && copied.replays == stage.replays &&
            loaded.lastStage == 1 && loaded.Find("2-1").unlocked && loaded.musicVolume == 0.5f &&
            loaded.effectsVolume == 0.2f && !loaded.vibration && loaded.fineDefault,
            "JSON round trip with settings, hint and replay", ref failures);

        for (int i = 0; i < StageLibrary.Count; i++)
            if (!StageLibrary.Get(i).isHard) loaded.Find(StageLibrary.Get(i).id).stars = 1;
        loaded.RefreshUnlocks();
        Check(!loaded.Find("5-H1").unlocked && !loaded.Find("5-H2").unlocked,
            "hard missions respect star threshold", ref failures);
        loaded.RefreshUnlocks(5);
        Check(loaded.Find("5-H1").unlocked && loaded.Find("5-H2").unlocked &&
            CampaignSave.FromJson(loaded.ToJson()).Find("5-H1").unlocked,
            "tunable threshold and durable unlocks", ref failures);
        Check(save.UpdateDock("1-1", 3, "record B") &&
            save.Find("1-1").replays == "record B" && save.Find("1-1").stars == 3 &&
            save.UpdateDock("1-1", 2, "record C") &&
            !save.UpdateDock("1-1", 2, null) && save.Find("1-1").stars == 3 &&
            save.Find("1-1").replays == "record C", "dock updates stars and replay in one snapshot", ref failures);
        Check(CampaignSave.FromJson("{broken").TotalStars() == 0 &&
            CampaignSave.FromJson(json.Replace("\"version\":1", "\"version\":0")).TotalStars() == 0 &&
            CampaignSave.FromJson(json.Replace("\"stars\":2", "\"stars\":99")).TotalStars() == 0,
            "malformed, unsupported and invalid saves use defaults", ref failures);

        CampaignSave legacy = CampaignSave.FromLegacy(5, id => id == "4-1" ? 3 : 0);
        Check(legacy.lastStage == 5 && legacy.Find("5-H1").unlocked && legacy.Find("4-1").unlocked &&
            legacy.Find("4-1").stars == 3 && !legacy.Find("5-H2").unlocked,
            "legacy stars and last visited stage survive migration", ref failures);
        return failures;
    }

    private static void Check(bool passed, string name, ref int failures)
    {
        Console.WriteLine("  " + (passed ? "PASS" : "FAIL") + "  save: " + name);
        if (!passed) failures++;
    }
}
