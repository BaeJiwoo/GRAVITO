using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravito
{
    [Serializable]
    public class ObstacleSpec
    {
        public Vector2 center;
        public float rotation;
        public float height = 0.8f;
        public Vector2[] points;

        public static ObstacleSpec Box(Vector2 center, float width, float thickness, float rotation)
        {
            float hw = width * 0.5f;
            float ht = thickness * 0.5f;
            return new ObstacleSpec
            {
                center = center,
                rotation = rotation,
                points = new[] { new Vector2(-hw, -ht), new Vector2(hw, -ht), new Vector2(hw, ht), new Vector2(-hw, ht) }
            };
        }

        public static ObstacleSpec Regular(Vector2 center, int sides, float radius, float rotation)
        {
            Vector2[] pts = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (Mathf.PI * 2f * i) / sides;
                pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            return new ObstacleSpec { center = center, rotation = rotation, points = pts, height = 1f };
        }
    }

    [Serializable]
    public class SourceSpec
    {
        public Polarity polarity;
        public Vector2 position;
        public float strength = 10f;
        public float range = 5f;
        public bool locked = true;
    }

    /// <summary>All data needed to build and run one stage.</summary>
    [Serializable]
    public class StageDefinition
    {
        public string id = "Sandbox";
        public string stageName = "SANDBOX";
        public bool isSandbox = true;

        [Tooltip("Balls that must reach the goal. 0 = no clear condition (sandbox).")]
        public int goalsRequired;

        [Tooltip("Balls the player may drop. 0 = unlimited.")]
        public int ballLimit;

        [Tooltip("Player-placed sources allowed. 0 = unlimited.")]
        public int maxPlayerSources;

        public bool allowGravity = true;
        public bool allowAnti = true;

        [Tooltip("Visible play area, Drop Zone (top) to Goal (bottom).")]
        public Rect playBounds = new Rect(-4.5f, -8f, 9f, 16f);

        [Tooltip("Where balls can be dropped.")]
        public Rect dropZone = new Rect(-4.5f, 6.8f, 9f, 1.2f);

        [Tooltip("If true, drops are clamped into the Drop Zone. Sandbox drops anywhere.")]
        public bool restrictDropToZone;

        [Tooltip("Sandbox starts running; puzzle stages wait for START.")]
        public bool startRunning = true;

        public bool hasGoal = true;
        public Vector2 goalPosition = new Vector2(0f, -7f);
        public float goalRadius = 0.8f;

        public string nextScene = "";

        public List<ObstacleSpec> obstacles = new List<ObstacleSpec>();
        public List<SourceSpec> sources = new List<SourceSpec>();
    }
}
