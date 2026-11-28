using UnityEngine;

namespace Gravito
{
    /// <summary>Best stars per stage and the last played stage (PlayerPrefs).</summary>
    public static class Progress
    {
        private const string StarsPrefix = "gravito.stars.";
        private const string LastKey = "gravito.last";

        public static int GetStars(string stageId)
        {
            return PlayerPrefs.GetInt(StarsPrefix + stageId, 0);
        }

        /// <summary>Stores the stars if better than the saved record. Returns true on a new record.</summary>
        public static bool RecordStars(string stageId, int stars)
        {
            if (stars <= GetStars(stageId))
            {
                return false;
            }
            PlayerPrefs.SetInt(StarsPrefix + stageId, stars);
            PlayerPrefs.Save();
            return true;
        }

        public static int LastStageIndex
        {
            get { return PlayerPrefs.GetInt(LastKey, 0); }
            set
            {
                PlayerPrefs.SetInt(LastKey, value);
                PlayerPrefs.Save();
            }
        }

        public static int TotalStars()
        {
            int total = 0;
            for (int i = 0; i < StageLibrary.Count; i++)
            {
                total += GetStars(StageLibrary.Get(i).id);
            }
            return total;
        }

        public static void ResetAll()
        {
            for (int i = 0; i < StageLibrary.Count; i++)
            {
                PlayerPrefs.DeleteKey(StarsPrefix + StageLibrary.Get(i).id);
            }
            PlayerPrefs.DeleteKey(LastKey);
            PlayerPrefs.Save();
        }
    }
}
