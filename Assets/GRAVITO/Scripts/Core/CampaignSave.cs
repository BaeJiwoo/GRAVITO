using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace Gravito
{
    [DataContract]
    public sealed class StageProgress
    {
        [DataMember(IsRequired = true)] public string id;
        [DataMember] public int stars;
        [DataMember] public int highestHint;
        [DataMember] public bool unlocked;
        [DataMember(EmitDefaultValue = false)] public string replays;
    }

    [DataContract]
    public sealed class CampaignSave
    {
        public const int CurrentVersion = 1;
        // Tuning value for the campaign. Awarded unlocks are permanent.
        public const int DefaultHardUnlockStars = 8;

        [DataMember(IsRequired = true)] public int version = CurrentVersion;
        [DataMember] public int lastStage;
        [DataMember(IsRequired = true)] public float musicVolume = 1f;
        [DataMember(IsRequired = true)] public float effectsVolume = 1f;
        [DataMember(IsRequired = true)] public bool vibration = true;
        [DataMember] public bool fineDefault;
        [DataMember(IsRequired = true)] public List<StageProgress> stages = new List<StageProgress>();

        public StageProgress Find(string id)
        {
            for (int i = 0; i < stages.Count; i++)
                if (stages[i].id == id) return stages[i];
            return null;
        }

        public int TotalStars()
        {
            int total = 0;
            for (int i = 0; i < StageLibrary.Count; i++)
            {
                StageProgress row = Find(StageLibrary.Get(i).id);
                if (row != null) total += row.stars;
            }
            return total;
        }

        public bool UpdateDock(string stageId, int stars, string updatedReplays)
        {
            StageProgress row = Find(stageId);
            stars = Math.Max(0, Math.Min(3, stars));
            bool betterStars = row != null && stars > row.stars;
            bool betterReplay = row != null && updatedReplays != null && row.replays != updatedReplays;
            if (!betterStars && !betterReplay) return false;
            if (betterReplay) row.replays = updatedReplays;
            if (betterStars)
            {
                row.stars = stars;
                RefreshUnlocks();
            }
            return true;
        }

        public void RefreshUnlocks(int hardStars = DefaultHardUnlockStars)
        {
            int total = TotalStars();
            bool previousChaptersComplete = true;
            bool chapterComplete = true;
            int chapter = 0;
            // StageLibrary is in campaign order, with challenges after the lessons in a chapter.
            for (int i = 0; i < StageLibrary.Count; i++)
            {
                StageDefinition stage = StageLibrary.Get(i);
                if (stage.chapter != chapter)
                {
                    previousChaptersComplete &= chapterComplete;
                    chapterComplete = true;
                    chapter = stage.chapter;
                }
                StageProgress row = Find(stage.id);
                if (row == null)
                {
                    row = new StageProgress { id = stage.id };
                    stages.Add(row);
                }
                row.unlocked |= row.stars > 0 || (previousChaptersComplete &&
                    (!stage.isHard || (chapterComplete && total >= hardStars)));
                if (!stage.isHard && row.stars == 0) chapterComplete = false;
            }
        }

        public string ToJson()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(CampaignSave)).WriteObject(stream, this);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static CampaignSave FromJson(string json)
        {
            CampaignSave save = null;
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                        save = (CampaignSave)new DataContractJsonSerializer(typeof(CampaignSave)).ReadObject(stream);
                }
                catch (SerializationException) { }
                catch (XmlException) { }
                catch (FormatException) { }
                catch (OverflowException) { }
            }
            if (save == null || !save.IsValid()) save = new CampaignSave();
            save.RefreshUnlocks();
            return save;
        }

        public static CampaignSave FromLegacy(int lastStage, Func<string, int> readStars)
        {
            CampaignSave save = new CampaignSave();
            save.lastStage = Math.Max(0, Math.Min(StageLibrary.Count - 1, lastStage));
            for (int i = 0; i < StageLibrary.Count; i++)
            {
                string id = StageLibrary.Get(i).id;
                save.stages.Add(new StageProgress
                {
                    id = id,
                    stars = Math.Max(0, Math.Min(3, readStars(id))),
                    unlocked = i == save.lastStage
                });
            }
            save.RefreshUnlocks();
            return save;
        }

        private bool IsValid()
        {
            if (version != CurrentVersion || stages == null ||
                !ValidVolume(musicVolume) || !ValidVolume(effectsVolume)) return false;
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < stages.Count; i++)
            {
                StageProgress row = stages[i];
                if (row == null || string.IsNullOrEmpty(row.id) || !ids.Add(row.id) ||
                    row.stars < 0 || row.stars > 3 || row.highestHint < 0 || row.highestHint > 3) return false;
            }
            return true;
        }

        private static bool ValidVolume(float value) { return value >= 0f && value <= 1f; }
    }
}
