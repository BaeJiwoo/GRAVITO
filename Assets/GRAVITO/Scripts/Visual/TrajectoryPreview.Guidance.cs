using System.Collections.Generic;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    public partial class TrajectoryPreview
    {
        private static readonly Color AnswerTint = new Color(0.77f, 0.46f, 1f, 0.65f);
        private static readonly Color PersonalTint = new Color(0.45f, 1f, 0.58f, 0.47f);
        private static readonly Vector2[] RingUnit = BuildRing();
        private readonly List<LineRenderer> guideRings = new List<LineRenderer>();
        private Material guideRingMaterial;
        private LinePool playbackLines;
        private Transform answerProbe;
        private Transform personalProbe;
        private int lastPlaybackVersion = -1;
        private int lastGuidancePlan = -1;
        private int lastGuidanceTier = -1;
        private ReplayMetric lastGuidanceMetric;
        private float playbackStarted;
        private bool wasGuiding;

        private static Vector2[] BuildRing()
        {
            var vertices = new Vector2[64];
            for (int i = 0; i < vertices.Length; i++)
            {
                float angle = 2f * Mathf.PI * i / vertices.Length;
                vertices[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return vertices;
        }

        private void DrawGuidance(MissionManager mission, bool aiming)
        {
            if (!aiming && !wasGuiding) return;
            bool redraw = aiming != wasGuiding || mission.PlanVersion != lastGuidancePlan ||
                mission.HintTier != lastGuidanceTier || mission.PersonalGhostMetric != lastGuidanceMetric;
            if (aiming && (!wasGuiding || mission.HintPlaybackVersion != lastPlaybackVersion))
            {
                playbackStarted = Time.time;
                lastPlaybackVersion = mission.HintPlaybackVersion;
            }
            wasGuiding = aiming;
            var answer = aiming && mission.HintTier >= 3 ? mission.AnswerGhostSamples : null;
            var personal = aiming && mission.CanShowPersonalGhost ? mission.PersonalGhostSamples : null;
            // During aiming the surface stays at the selected launch window. Only the replay dots move.
            if (redraw)
            {
                lastGuidancePlan = mission.PlanVersion;
                lastGuidanceTier = mission.HintTier;
                lastGuidanceMetric = mission.PersonalGhostMetric;
                DrawHintRegions(aiming && mission.HintTier >= 2 ? mission.HintRegions : null);
                if (playbackLines == null && ((answer != null && answer.Count > 0) || (personal != null && personal.Count > 0)))
                    playbackLines = new LinePool(transform, "ReplayGhost", 0.9f, 0.55f, 0f, false);
                if (playbackLines != null)
                {
                    playbackLines.Begin();
                    DrawPlaybackPath(answer, AnswerTint);
                    DrawPlaybackPath(personal, PersonalTint);
                    playbackLines.End();
                }
            }
            AnimateProbe(answer, AnswerTint, "AnswerProbe", ref answerProbe);
            AnimateProbe(personal, PersonalTint, "PersonalBestProbe", ref personalProbe);
        }

        private const float PlaybackHeight = 0.105f;

        private void DrawPlaybackPath(List<PathSample> samples, Color tint)
        {
            if (samples == null) return;
            for (int start = 0; start < samples.Count;)
            {
                int end = start + 1;
                while (end < samples.Count && samples[end].segment == samples[start].segment) end++;
                if (end - start > 1)
                    EmitLine(playbackLines, samples, start, end - start, tint, 0.039f, PlaybackHeight);
                start = end;
            }
        }

        private void AnimateProbe(List<PathSample> samples, Color tint, string name, ref Transform probe)
        {
            if (samples == null || samples.Count == 0)
            {
                if (probe != null) probe.gameObject.SetActive(false);
                return;
            }
            if (probe == null)
            {
                probe = VisualLibrary.CreateMeshObject(name, transform, VisualLibrary.QuadMesh,
                    VisualLibrary.AdditiveRadial(tint, 0.90f, 1.2f, 0.50f)).transform;
                probe.localScale = Vector3.one * 0.46f;
            }
            probe.gameObject.SetActive(true);
            float duration = samples[samples.Count - 1].flightTime;
            float time = Mathf.Min(duration, Mathf.Repeat(Time.time - playbackStarted, duration + 0.9f));
            Vector2 point = PlaybackPosition(samples, time);
            probe.position = GravityFieldSurface.ToSurface(point, PlaybackHeight + 0.02f);
            probe.rotation = GravityFieldSurface.SurfaceRotation(point);
        }

        // Interpolate the recorded samples for presentation, jumping directly between wormhole segments.
        private static Vector2 PlaybackPosition(List<PathSample> samples, float time)
        {
            int lo = 0, hi = samples.Count - 1;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (samples[mid].flightTime < time) lo = mid + 1;
                else hi = mid;
            }
            var next = samples[lo];
            if (lo == 0 || time >= next.flightTime) return next.position;
            var prev = samples[lo - 1];
            if (next.segment != prev.segment) return prev.position;
            return Vector2.Lerp(prev.position, next.position, (time - prev.flightTime) / (next.flightTime - prev.flightTime));
        }

        private void DrawHintRegions(List<HintRegion> regions)
        {
            SpaceView view = SpaceView.Instance;
            int count = regions != null && view != null ? regions.Count : 0;
            for (int i = 0; i < count; i++)
            {
                if (i == guideRings.Count)
                {
                    if (guideRingMaterial == null) guideRingMaterial = VisualLibrary.AdditiveVertexColor(AnswerTint, 0.9f);
                    var ring = VisualLibrary.CreateLine("HintRange", transform, guideRingMaterial, 0.034f, true);
                    ring.positionCount = RingUnit.Length;
                    guideRings.Add(ring);
                }
                HintRegion region = regions[i];
                Vector2 center = region.bodyIndex >= 0 ? view.BodyPosition(region.bodyIndex) :
                    region.station ? view.StationPosition : region.position;
                LineRenderer line = guideRings[i];
                line.enabled = true;
                for (int j = 0; j < RingUnit.Length; j++)
                    line.SetPosition(j, GravityFieldSurface.ToSurface(center + RingUnit[j] * region.radius, 0.11f));
            }
            for (int i = count; i < guideRings.Count; i++) guideRings[i].enabled = false;
        }
    }
}
