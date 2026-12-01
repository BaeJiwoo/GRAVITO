using System;
using UnityEngine;

namespace Gravito.Sim
{
    // The Sim namespace is pure C#: it only uses UnityEngine.Vector2 as a data type and System.Math,
    // so the exact same code also runs headless (Tools/simtest) for tests and level verification.

    public enum BodyKind
    {
        Planet,
        Star,
        Moon,
        BlackHole,
        WhiteHole,
        Anchor,
        Asteroid
    }

    /// <summary>Static position, or a circular orbit around a fixed point or an earlier body.</summary>
    [Serializable]
    public struct BodyMotion
    {
        /// <summary>Static position, or orbit center when <see cref="aroundBody"/> is false.</summary>
        public Vector2 position;

        /// <summary>Orbit the body with index <see cref="body"/> (must be an earlier body).</summary>
        public bool aroundBody;

        public int body;

        /// <summary>0 = static.</summary>
        public float orbitRadius;

        /// <summary>Seconds per revolution. Negative = clockwise.</summary>
        public float period;

        /// <summary>Angle (degrees, 0 = +X, counter-clockwise) at world time 0.</summary>
        public float phaseDeg;

        public bool IsOrbit
        {
            get { return orbitRadius > 0f && period != 0f; }
        }

        public static BodyMotion At(Vector2 p)
        {
            return new BodyMotion { position = p };
        }

        public static BodyMotion At(float x, float y)
        {
            return new BodyMotion { position = new Vector2(x, y) };
        }

        public static BodyMotion Orbit(Vector2 center, float radius, float period, float phaseDeg)
        {
            return new BodyMotion { position = center, orbitRadius = radius, period = period, phaseDeg = phaseDeg };
        }

        public static BodyMotion OrbitBody(int bodyIndex, float radius, float period, float phaseDeg)
        {
            return new BodyMotion { aroundBody = true, body = bodyIndex, orbitRadius = radius, period = period, phaseDeg = phaseDeg };
        }
    }

    [Serializable]
    public class BodyDef
    {
        public string name = "Body";
        public BodyKind kind = BodyKind.Planet;

        /// <summary>Gravitational parameter (G·M). Negative pushes away (white hole). 0 = no gravity.</summary>
        public float mu = 10f;

        /// <summary>Surface / crash radius (also the visual radius).</summary>
        public float radius = 0.6f;

        public BodyMotion motion;

        /// <summary>Placed by the player (anchor tool).</summary>
        public bool playerPlaced;

        public BodyDef Clone()
        {
            return (BodyDef)MemberwiseClone();
        }
    }

    [Serializable]
    public class BeaconDef
    {
        public Vector2 position;
        public float radius = 0.28f;
    }

    [Serializable]
    public class WormholeDef
    {
        public Vector2 a;
        public Vector2 b;
        public float radius = 0.45f;
    }

    [Serializable]
    public class StationDef
    {
        public BodyMotion motion;
        public float radius = 0.6f;

        /// <summary>Maximum relative speed for a successful dock. 0 = any speed.</summary>
        public float maxDockSpeed;
    }

    [Serializable]
    public class LaunchDef
    {
        public Vector2 position = new Vector2(0f, -6.5f);
        public float minSpeed = 0.5f;
        public float maxSpeed = 5f;
        public float defaultAngleDeg = 90f;

        [Range(0f, 1f)]
        public float defaultPower = 0.5f;

        /// <summary>World distance from the pad that maps to full power when aiming by pointer.</summary>
        public float aimRadius = 3f;

        public float SpeedFor(float power)
        {
            if (power < 0f) power = 0f;
            if (power > 1f) power = 1f;
            return minSpeed + (maxSpeed - minSpeed) * power;
        }
    }

    public enum FlightStatus
    {
        Flying,
        Docked,
        Crashed,
        TooFast,
        Lost,
        Timeout
    }

    [Flags]
    public enum ExitSide
    {
        None = 0, West = 1, East = 2, South = 4, North = 8
    }

    /// <summary>Everything the player decides before launch.</summary>
    [Serializable]
    public struct FlightPlan
    {
        /// <summary>World time at launch (launch window).</summary>
        public double launchTime;

        public float angleDeg;
        public float speed;

        /// <summary>Flight time of the single burn; negative = no burn.</summary>
        public float burnTime;

        /// <summary>Burn strength: positive = along velocity (boost), negative = against it (brake).</summary>
        public float burnDeltaV;

        /// <summary>Optional chronological maneuver plan. When present, replaces the single burn above.</summary>
        public BurnSequence burnSequence;

        public bool HasBurn
        {
            get { return burnSequence != null ? burnSequence.Count > 0 : burnTime >= 0f && burnDeltaV != 0f; }
        }
    }

    public struct FlightState
    {
        public Vector2 position;
        public Vector2 velocity;
        public Vector2 acceleration;

        /// <summary>Integration steps since launch.</summary>
        public int step;

        /// <summary>World time = launchTime + step · h.</summary>
        public double time;

        public FlightStatus status;

        /// <summary>Body index hit on Crashed, otherwise -1.</summary>
        public int hitIndex;

        public bool burned;
        public int burnCount;
        public float deltaVUsed;
        public uint beacons;
        public float wormholeCooldown;
        public int wormholeJumps;

        /// <summary>Speed relative to the station when touching it.</summary>
        public float arrivalSpeed;
        public float dockSpeedLimit;
        public string hitBodyName;
        public ExitSide exitSide;

        /// <summary>Closest fixed-step sample to the station center at that sample's world time.</summary>
        public bool hasClosestApproach;
        public float closestStationDistanceSquared;
        public float closestFlightTime;
        public Vector2 closestProbePosition;

        public float FlightTime
        {
            get { return step * FlightSim.StepSeconds; }
        }

        public bool Done
        {
            get { return status != FlightStatus.Flying; }
        }
    }

    /// <summary>One recorded point of a simulated path.</summary>
    public struct PathSample
    {
        public Vector2 position;
        public Vector2 velocity;
        public float flightTime;
        public bool afterBurn;

        /// <summary>Increments after each wormhole jump (draw separate line segments).</summary>
        public int segment;
    }
}
