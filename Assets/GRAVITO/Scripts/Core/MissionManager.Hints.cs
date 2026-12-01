using System.Collections.Generic;
using Gravito.Sim;

namespace Gravito
{
    public partial class MissionManager
    {
        public int HintTier { get; private set; }
        public int HintFailures { get; private set; }
        public string HintMessage { get; private set; }
        public int HintPlaybackVersion { get; private set; }
        public readonly List<PathSample> AnswerGhostSamples = new List<PathSample>();
        public readonly List<HintRegion> HintRegions = new List<HintRegion>();

        public bool CanShowPersonalGhost
        {
            get { return PersonalGhostSamples.Count > 0 && (!PersonalGhostRequiresHint || HintTier >= 3); }
        }

        private void ResetHints()
        {
            HintTier = 0;
            HintFailures = 0;
            HintMessage = "";
            HintRegions.Clear();
            AnswerGhostSamples.Clear();
            HintPlaybackVersion++;
        }

        public void RevealHint()
        {
            if (Stage == null || Stage.isSandbox || !CanEditPlan) return;
            if (State == MissionState.Result) Retry();
            if (HintTier == 3)
            {
                HintPlaybackVersion++;
                return;
            }
            int next = HintTier + 1;
            if (next == 2) HintGuide.GetRegions(Stage, HintRegions);
            if (next == 3)
            {
                FlightState end;
                if (!CampaignReference.TryFly(Stage, AnswerGhostSamples, out end)) return;
                HintPlaybackVersion++;
            }
            HintTier = next;
            HintMessage = HintGuide.Message(Stage, next);
            Progress.RecordHint(Stage.id, next);
        }
    }
}
