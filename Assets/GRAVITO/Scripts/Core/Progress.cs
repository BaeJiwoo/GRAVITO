using System;
using UnityEngine;

namespace Gravito
{
    /// <summary>A single versioned JSON snapshot holds campaign progress and player preferences.</summary>
    public static class Progress
    {
        private const string SaveKey = "gravito.campaign";
        private const string StarsPrefix = "gravito.stars.";
        private const string LastKey = "gravito.last";
        private static CampaignSave loaded;

        public static event Action SettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = null;
            SettingsChanged = null;
        }

        private static CampaignSave Save
        {
            get
            {
                if (loaded != null) return loaded;
                string json = PlayerPrefs.GetString(SaveKey, "");
                // Legacy builds let players visit every stage. Keep their last visit and all earned stars.
                loaded = json.Length == 0
                    ? CampaignSave.FromLegacy(PlayerPrefs.GetInt(LastKey, 0), id => PlayerPrefs.GetInt(StarsPrefix + id, 0))
                    : CampaignSave.FromJson(json);
                return loaded;
            }
        }

        private static void Write()
        {
            PlayerPrefs.SetString(SaveKey, Save.ToJson());
            PlayerPrefs.Save();
        }

        public static int GetStars(string stageId)
        {
            StageProgress row = Save.Find(stageId);
            return row == null ? 0 : row.stars;
        }

        public static bool RecordStars(string stageId, int stars)
        {
            return RecordDock(stageId, stars, null);
        }

        public static bool RecordDock(string stageId, int stars, string updatedReplays)
        {
            if (!Save.UpdateDock(stageId, stars, updatedReplays)) return false;
            Write();
            return true;
        }

        public static int LastStageIndex
        {
            get { return Save.lastStage; }
            set
            {
                if (Save.lastStage == value) return;
                Save.lastStage = value;
                Write();
            }
        }

        public static int TotalStars() { return Save.TotalStars(); }

        public static bool IsUnlocked(int index)
        {
            return index >= 0 && index < StageLibrary.Count && Save.Find(StageLibrary.Get(index).id).unlocked;
        }

        public static void RecordHint(string stageId, int level)
        {
            StageProgress row = Save.Find(stageId);
            level = Mathf.Clamp(level, 0, 3);
            if (row == null || row.highestHint >= level) return;
            row.highestHint = level;
            Write();
        }

        public static int GetHintLevel(string stageId)
        {
            StageProgress row = Save.Find(stageId);
            return row == null ? 0 : row.highestHint;
        }

        public static string GetReplayData(string stageId)
        {
            StageProgress row = Save.Find(stageId);
            return row == null ? null : row.replays;
        }

        public static float MusicVolume { get { return Save.musicVolume; } }
        public static float EffectsVolume { get { return Save.effectsVolume; } }
        public static bool Vibration { get { return Save.vibration; } }
        public static bool FineDefault { get { return Save.fineDefault; } }

        public static void SetSettings(float music, float effects, bool vibration, bool fine)
        {
            CampaignSave save = Save;
            music = Mathf.Clamp01(music);
            effects = Mathf.Clamp01(effects);
            if (save.musicVolume == music && save.effectsVolume == effects &&
                save.vibration == vibration && save.fineDefault == fine) return;
            save.musicVolume = music;
            save.effectsVolume = effects;
            save.vibration = vibration;
            save.fineDefault = fine;
            Write();
            if (SettingsChanged != null) SettingsChanged();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < StageLibrary.Count; i++)
                PlayerPrefs.DeleteKey(StarsPrefix + StageLibrary.Get(i).id);
            PlayerPrefs.DeleteKey(LastKey);
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            loaded = null;
            if (SettingsChanged != null) SettingsChanged();
        }
    }
}
