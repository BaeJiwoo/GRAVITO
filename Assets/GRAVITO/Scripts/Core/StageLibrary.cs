using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Built-in PoC stages. Layouts were sanity-checked with Tools/stagesim (a Python port of the
    /// ball physics): every stage fails without player sources and has many solving placements.
    /// </summary>
    public static class StageLibrary
    {
        public const string SandboxId = "SandboxScene";

        public static List<StageDefinition> All()
        {
            return new List<StageDefinition> { Sandbox(), Stage01(), Stage02(), Stage03() };
        }

        public static StageDefinition Get(string id)
        {
            foreach (StageDefinition d in All())
            {
                if (d.id == id)
                {
                    return d;
                }
            }
            return Sandbox();
        }

        public static StageDefinition Sandbox()
        {
            StageDefinition d = new StageDefinition
            {
                id = SandboxId,
                stageName = "SANDBOX",
                isSandbox = true,
                goalsRequired = 0,
                ballLimit = 0,
                maxPlayerSources = 0,
                allowGravity = true,
                allowAnti = true,
                dropZone = new Rect(-4.5f, 6.8f, 9f, 1.2f),
                restrictDropToZone = false,
                startRunning = true,
                hasGoal = true,
                goalPosition = new Vector2(0f, -7f),
                goalRadius = 0.9f,
                nextScene = "Stage01"
            };
            d.obstacles.Add(ObstacleSpec.Regular(new Vector2(-2.6f, 0.5f), 6, 0.8f, 30f));
            d.obstacles.Add(ObstacleSpec.Box(new Vector2(2.3f, -3f), 2.4f, 0.45f, 20f));
            d.sources.Add(new SourceSpec { polarity = Polarity.Gravity, position = new Vector2(1.5f, 2.5f), strength = 12f, range = 5f, locked = false });
            d.sources.Add(new SourceSpec { polarity = Polarity.AntiGravity, position = new Vector2(-1.5f, -3.5f), strength = 10f, range = 5f, locked = false });
            return d;
        }

        /// <summary>One well: pull the ball around the end of a wall.</summary>
        public static StageDefinition Stage01()
        {
            StageDefinition d = new StageDefinition
            {
                id = "Stage01",
                stageName = "01 · SINGLE WELL",
                isSandbox = false,
                goalsRequired = 3,
                ballLimit = 5,
                maxPlayerSources = 1,
                allowGravity = true,
                allowAnti = false,
                dropZone = new Rect(-3.8f, 6.8f, 2f, 1.2f),
                restrictDropToZone = true,
                startRunning = false,
                hasGoal = true,
                goalPosition = new Vector2(2.2f, -7f),
                goalRadius = 0.8f,
                nextScene = "Stage02"
            };
            d.obstacles.Add(ObstacleSpec.Box(new Vector2(-2.5f, -1f), 4f, 0.45f, 0f));
            return d;
        }

        /// <summary>Two wells: slalom left past the upper wall, then right past the lower wall.</summary>
        public static StageDefinition Stage02()
        {
            StageDefinition d = new StageDefinition
            {
                id = "Stage02",
                stageName = "02 · TWIN WELLS",
                isSandbox = false,
                goalsRequired = 3,
                ballLimit = 6,
                maxPlayerSources = 2,
                allowGravity = true,
                allowAnti = false,
                dropZone = new Rect(-1f, 6.8f, 2f, 1.2f),
                restrictDropToZone = true,
                startRunning = false,
                hasGoal = true,
                goalPosition = new Vector2(2.6f, -7f),
                goalRadius = 0.8f,
                nextScene = "Stage03"
            };
            d.obstacles.Add(ObstacleSpec.Box(new Vector2(1.75f, 1f), 5.5f, 0.45f, 0f));
            d.obstacles.Add(ObstacleSpec.Box(new Vector2(-2.25f, -3.5f), 4.5f, 0.45f, 0f));
            return d;
        }

        /// <summary>A locked anti-gravity hill guards the goal; combine pull and push.</summary>
        public static StageDefinition Stage03()
        {
            StageDefinition d = new StageDefinition
            {
                id = "Stage03",
                stageName = "03 · PUSH & PULL",
                isSandbox = false,
                goalsRequired = 3,
                ballLimit = 6,
                maxPlayerSources = 2,
                allowGravity = true,
                allowAnti = true,
                dropZone = new Rect(-1f, 6.8f, 2f, 1.2f),
                restrictDropToZone = true,
                startRunning = false,
                hasGoal = true,
                goalPosition = new Vector2(0f, -7f),
                goalRadius = 0.8f,
                nextScene = SandboxId
            };
            d.obstacles.Add(ObstacleSpec.Regular(new Vector2(-2.4f, -4.6f), 6, 0.85f, 30f));
            d.obstacles.Add(ObstacleSpec.Regular(new Vector2(2.4f, -4.6f), 6, 0.85f, 30f));
            d.obstacles.Add(ObstacleSpec.Box(new Vector2(0f, -1f), 3.2f, 0.4f, 0f));
            d.sources.Add(new SourceSpec { polarity = Polarity.AntiGravity, position = new Vector2(0f, -3.2f), strength = 14f, range = 4.5f, locked = true });
            return d;
        }
    }
}
