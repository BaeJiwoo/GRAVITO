using System.Collections.Generic;
using Gravito.Sim;

namespace Gravito
{
    public partial class MissionManager
    {
        public readonly List<PathSample> PersonalGhostSamples = new List<PathSample>(1024);
        public ReplayMetric PersonalGhostMetric { get; private set; }
        public bool PersonalGhostRequiresHint { get; private set; }
        public PersonalFlightRecords PersonalRecords { get; private set; }

        private void LoadPersonalReplays()
        {
            PersonalRecords = Stage.isSandbox ? null : PersonalFlightRecords.Decode(Stage, Progress.GetReplayData(Stage.id));
            PersonalGhostMetric = ReplayMetric.FlightTime;
            PersonalGhostSamples.Clear();
            if (PersonalRecords != null) PersonalRecords.ValidateRoutes(Stage, PersonalGhostSamples);
            FlightReplay record = PersonalRecords != null ? PersonalRecords.Get(PersonalGhostMetric) : null;
            PersonalGhostRequiresHint = record != null && record.UsedAnswerGhost;
        }

        private string RecordPersonalReplay()
        {
            FlightReplay replay = FlightReplay.Capture(Stage, plan, Power, Anchors, flight, Attempts, HintTier >= 3);
            if (PersonalRecords == null || !PersonalRecords.Record(replay)) return null;
            if (PersonalRecords.Get(PersonalGhostMetric) == replay)
                SelectPersonalReplay(PersonalGhostMetric);
            return PersonalRecords.Encode();
        }

        public void SelectPersonalReplay(ReplayMetric metric)
        {
            PersonalGhostMetric = metric;
            PersonalGhostSamples.Clear();
            FlightReplay replay = PersonalRecords != null ? PersonalRecords.Get(metric) : null;
            PersonalGhostRequiresHint = replay != null && replay.UsedAnswerGhost;
            if (replay == null) return;
            replay.Simulate(Stage, PersonalGhostSamples);
        }
    }
}
