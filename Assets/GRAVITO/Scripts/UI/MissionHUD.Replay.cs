using UnityEngine.UI;

namespace Gravito
{
    public partial class MissionHUD
    {
        private readonly FuiFrame[] replayChoiceFrames = new FuiFrame[3];
        private readonly Text[] replayChoiceLabels = new Text[3];
        private Text replayChoicesCaption;

        private void BuildReplayChoices()
        {
            replayChoicesCaption = UIFactory.Caption("PersonalRecords", resultContent,
                "PERSONAL BEST  /  SELECT GHOST", 24, UnityEngine.TextAnchor.MiddleLeft);
            TL(RT(replayChoicesCaption), 48f, 658f, 804f, 36f);
            float width = (804f - 2f * Gap) / 3f;
            for (int i = 0; i < replayChoiceLabels.Length; i++)
            {
                ReplayMetric metric = (ReplayMetric)i;
                Button button = MakeButton(resultContent, metric.ToString(), 28, false, Fui.TL | Fui.BR,
                    out replayChoiceLabels[i], out replayChoiceFrames[i]);
                TL(RT(replayChoiceFrames[i]), 48f + i * (width + Gap), 698f, width, 76f);
                button.onClick.AddListener(() =>
                {
                    MissionManager mission = MissionManager.Instance;
                    mission.SelectPersonalReplay(metric);
                    RefreshReplayChoices(mission);
                });
            }
        }

        private void RefreshReplayChoices(MissionManager mission)
        {
            bool available = mission.PersonalRecords != null;
            replayChoicesCaption.gameObject.SetActive(available);
            for (int i = 0; i < replayChoiceLabels.Length; i++)
            {
                ReplayMetric metric = (ReplayMetric)i;
                FlightReplay replay = available ? mission.PersonalRecords.Get(metric) : null;
                FuiFrame frame = replayChoiceFrames[i];
                frame.gameObject.SetActive(replay != null);
                if (replay == null) continue;
                bool selected = mission.PersonalGhostMetric == metric;
                frame.Set(selected ? UIFactory.AccentFill : UIFactory.Panel, selected ? UIFactory.Accent : UIFactory.Line);
                Text label = replayChoiceLabels[i];
                label.color = selected ? UIFactory.TextOnAccent : UIFactory.TextMain;
                switch (metric)
                {
                    case ReplayMetric.FlightTime: label.text = "FASTEST\n" + replay.FlightTime.ToString("0.000") + "s"; break;
                    case ReplayMetric.DockSpeed: label.text = "SOFTEST DOCK\n" + replay.DockSpeed.ToString("0.000"); break;
                    default: label.text = "FEWEST TRIES\n" + replay.Attempts; break;
                }
                if (selected && replay.UsedAnswerGhost) replayChoicesCaption.text = "PERSONAL BEST  /  GHOST REQUIRES HINT 3";
                else if (selected) replayChoicesCaption.text = "PERSONAL BEST  /  SELECT GHOST";
            }
        }
    }
}
