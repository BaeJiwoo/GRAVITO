using System;
using System.Collections.Generic;
using System.IO;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    public enum ReplayMetric { FlightTime, DockSpeed, Attempts }

    /// <summary>A campaign launch and the measured docking result. Samples are regenerated on demand.</summary>
    public sealed class FlightReplay
    {
        public readonly string StageId;
        public readonly FlightPlan Plan;
        public readonly float Power;
        public readonly float FlightTime;
        public readonly float DockSpeed;
        public readonly int Attempts;
        public readonly bool UsedAnswerGhost;
        private readonly Vector2[] anchorPositions;

        private FlightReplay(string stageId, FlightPlan plan, float power, Vector2[] anchors,
            float flightTime, float dockSpeed, int attempts, bool usedAnswerGhost)
        {
            StageId = stageId;
            Plan = plan;
            Power = power;
            anchorPositions = anchors;
            FlightTime = flightTime;
            DockSpeed = dockSpeed;
            Attempts = attempts;
            UsedAnswerGhost = usedAnswerGhost;
        }

        public static FlightReplay Capture(StageDefinition stage, FlightPlan plan, float power,
            IList<BodyDef> anchors, FlightState result, int attempts, bool usedAnswerGhost)
        {
            // Campaign anchors use the stage's fixed mass/radius. Sandbox edits and roaming multi-burn
            // plans require a different recording format before they can become campaign records.
            if (stage.isSandbox || result.status != FlightStatus.Docked || attempts < 1 || plan.burnSequence != null)
                return null;
            Vector2[] positions = new Vector2[anchors.Count];
            for (int i = 0; i < positions.Length; i++)
                positions[i] = anchors[i].motion.position;
            return new FlightReplay(stage.id, plan, power, positions, result.FlightTime, result.arrivalSpeed,
                attempts, usedAnswerGhost);
        }

        public FlightState Simulate(StageDefinition stage, List<PathSample> samples = null)
        {
            if (stage.id != StageId)
                throw new ArgumentException("Replay belongs to a different stage.", "stage");
            List<BodyDef> anchors = new List<BodyDef>(anchorPositions.Length);
            for (int i = 0; i < anchorPositions.Length; i++)
                anchors.Add(stage.MakeAnchor(anchorPositions[i]));
            return FlightSim.Simulate(stage.BuildWorld(anchors), stage.launch.position, Plan,
                stage.maxFlightTime, samples, 6);
        }

        internal bool Matches(FlightState flown)
        {
            return flown.status == FlightStatus.Docked && flown.FlightTime == FlightTime
                && Math.Abs(flown.arrivalSpeed - DockSpeed) < 0.0005f;
        }

        internal bool Improves(ReplayMetric metric, FlightReplay previous)
        {
            if (previous == null) return true;
            // On an exact tie prefer the independently flown route, which is eligible for a free ghost.
            bool winsTie = previous.UsedAnswerGhost && !UsedAnswerGhost;
            switch (metric)
            {
                case ReplayMetric.FlightTime: return FlightTime < previous.FlightTime || (winsTie && FlightTime == previous.FlightTime);
                case ReplayMetric.DockSpeed: return DockSpeed < previous.DockSpeed || (winsTie && DockSpeed == previous.DockSpeed);
                default: return Attempts < previous.Attempts || (winsTie && Attempts == previous.Attempts);
            }
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Plan.launchTime);
            writer.Write(Plan.angleDeg);
            writer.Write(Power);
            writer.Write(Plan.speed);
            writer.Write(Plan.burnTime);
            writer.Write(Plan.burnDeltaV);
            writer.Write(FlightTime);
            writer.Write(DockSpeed);
            writer.Write(Attempts);
            writer.Write(UsedAnswerGhost);
            writer.Write(anchorPositions.Length);
            for (int i = 0; i < anchorPositions.Length; i++)
            {
                writer.Write(anchorPositions[i].x);
                writer.Write(anchorPositions[i].y);
            }
        }

        internal static FlightReplay Read(BinaryReader reader, StageDefinition stage)
        {
            FlightPlan plan = new FlightPlan();
            plan.launchTime = reader.ReadDouble();
            plan.angleDeg = reader.ReadSingle();
            float power = reader.ReadSingle();
            plan.speed = reader.ReadSingle();
            plan.burnTime = reader.ReadSingle();
            plan.burnDeltaV = reader.ReadSingle();
            float time = reader.ReadSingle();
            float speed = reader.ReadSingle();
            int attempts = reader.ReadInt32();
            byte assistance = reader.ReadByte();
            int count = reader.ReadInt32();
            if (!Finite(plan.launchTime) || !Finite(plan.angleDeg) || !Finite(power) || power < 0f || power > 1f
                || !Finite(plan.speed) || !Finite(plan.burnTime) || !Finite(plan.burnDeltaV)
                || !Finite(time) || time < 0f || !Finite(speed) || speed < 0f || attempts < 1
                || assistance > 1 || count < 0 || count > stage.anchors)
                throw new InvalidDataException("Invalid replay input or result.");
            Vector2[] positions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float x = reader.ReadSingle();
                float y = reader.ReadSingle();
                if (!Finite(x) || !Finite(y)) throw new InvalidDataException("Invalid replay anchor.");
                positions[i] = new Vector2(x, y);
            }
            return new FlightReplay(stage.id, plan, power, positions, time, speed, attempts, assistance == 1);
        }

        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    /// <summary>The three records are independent. On a tie, an unassisted flight takes priority.</summary>
    public sealed class PersonalFlightRecords
    {
        // Bump this when campaign physics or stage changes invalidate old inputs.
        public const int SimulationVersion = 1;
        private readonly FlightReplay[] best = new FlightReplay[3];
        private readonly string stageId;

        public PersonalFlightRecords(string stageId) { this.stageId = stageId; }
        public FlightReplay Get(ReplayMetric metric) { return best[(int)metric]; }

        // Stage geometry can change without a save schema change. Remove incompatible scores so they
        // cannot block a new personal best. Replacements are persisted with the next successful dock.
        public void ValidateRoutes(StageDefinition stage, List<PathSample> fastestGhost)
        {
            fastestGhost.Clear();
            for (int i = 0; i < best.Length; i++)
            {
                FlightReplay record = best[i];
                if (record == null) continue;
                List<PathSample> samples = i == (int)ReplayMetric.FlightTime ? fastestGhost : null;
                if (record.Matches(record.Simulate(stage, samples))) continue;
                best[i] = null;
                if (samples != null) samples.Clear();
            }
        }

        public bool Record(FlightReplay replay)
        {
            if (replay == null || replay.StageId != stageId) return false;
            bool changed = false;
            for (int i = 0; i < best.Length; i++)
            {
                if (!replay.Improves((ReplayMetric)i, best[i])) continue;
                best[i] = replay;
                changed = true;
            }
            return changed;
        }

        // The versioned JSON save carries this compact payload. Binary IEEE values preserve the exact
        // launch input across locales, including the double-precision window of a moving station.
        public string Encode()
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(SimulationVersion);
                writer.Write(stageId);
                for (int i = 0; i < best.Length; i++)
                {
                    writer.Write(best[i] != null);
                    if (best[i] != null) best[i].Write(writer);
                }
                writer.Flush();
                return Convert.ToBase64String(stream.ToArray());
            }
        }

        public static PersonalFlightRecords Decode(StageDefinition stage, string encoded)
        {
            PersonalFlightRecords empty = new PersonalFlightRecords(stage.id);
            if (string.IsNullOrEmpty(encoded) || encoded.Length > 65536) return empty;
            try
            {
                using (MemoryStream stream = new MemoryStream(Convert.FromBase64String(encoded)))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    if (reader.ReadInt32() != SimulationVersion || reader.ReadString() != stage.id) return empty;
                    PersonalFlightRecords loaded = new PersonalFlightRecords(stage.id);
                    for (int i = 0; i < loaded.best.Length; i++)
                    {
                        byte present = reader.ReadByte();
                        if (present > 1) return empty;
                        if (present == 1) loaded.best[i] = FlightReplay.Read(reader, stage);
                    }
                    return stream.Position == stream.Length ? loaded : empty;
                }
            }
            catch (FormatException) { return empty; }
            catch (IOException) { return empty; }
            catch (InvalidDataException) { return empty; }
        }
    }
}
