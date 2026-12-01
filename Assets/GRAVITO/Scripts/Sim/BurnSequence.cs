using System;

namespace Gravito.Sim
{
    /// <summary>A signed impulse along the probe's velocity at a time since launch.</summary>
    public struct BurnNode
    {
        public readonly float flightTime;
        public readonly float deltaV;

        public BurnNode(float flightTime, float deltaV)
        {
            this.flightTime = flightTime;
            this.deltaV = deltaV;
        }
    }

    /// <summary>Immutable so the preview and flight can safely share a maneuver schedule.</summary>
    public sealed class BurnSequence
    {
        private readonly BurnNode[] nodes;

        public BurnSequence(params BurnNode[] nodes)
        {
            if (nodes == null) throw new ArgumentNullException("nodes");
            this.nodes = (BurnNode[])nodes.Clone();
            float previousTime = 0f;
            foreach (BurnNode node in this.nodes)
            {
                if (float.IsNaN(node.flightTime) || float.IsInfinity(node.flightTime) ||
                    node.flightTime < previousTime || float.IsNaN(node.deltaV) ||
                    float.IsInfinity(node.deltaV) || node.deltaV == 0f)
                    throw new ArgumentException("Burns need ordered, finite, nonnegative times and finite nonzero impulses.", "nodes");
                previousTime = node.flightTime;
            }
        }

        public int Count { get { return nodes.Length; } }
        public BurnNode this[int index] { get { return nodes[index]; } }
    }
}
