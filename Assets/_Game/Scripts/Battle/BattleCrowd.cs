using System.Collections.Generic;
using UnityEngine;

namespace S.Battle
{
    // Plan the next set of planar box positions together, then let PhysX resolve
    // their movement against the player and scenery in its usual simulation step.
    [DefaultExecutionOrder(50)]
    internal sealed class BattleCrowd : MonoBehaviour
    {
        internal sealed class Agent
        {
            public Rigidbody body;
            public BoxCollider box;
            public Vector2 right, forward, centre, half, origin;
            public float y, halfHeight, width, depth;
            public float Left => centre.x - width;
        }

        readonly List<Agent> agents = new List<Agent>();
        internal void Add(Agent a) => agents.Add(a);
        internal void Remove(Agent a) => agents.Remove(a);
        static Vector2 Planar(Vector3 v) => new Vector2(v.x, v.z);
        static int CompareLeft(Agent a, Agent b) => a.Left.CompareTo(b.Left);

        BattleSession session;
        void Awake() => session = GetComponent<BattleSession>();

        void FixedUpdate()
        {
            if (agents.Count < 2) return;
            float dt = Time.fixedDeltaTime;
            foreach (var a in agents)
            {
                var rotation = a.body.rotation;
                Vector3 centre = a.body.position + rotation * a.box.center;
                a.y = centre.y;
                a.halfHeight = a.box.size.y * .5f;
                a.half = Planar(a.box.size) * .5f;
                a.right = Planar(rotation * Vector3.right);
                a.forward = Planar(rotation * Vector3.forward);
                a.width = Mathf.Abs(a.right.x) * a.half.x + Mathf.Abs(a.forward.x) * a.half.y;
                a.depth = Mathf.Abs(a.right.y) * a.half.x + Mathf.Abs(a.forward.y) * a.half.y;
                a.origin = Planar(centre);
                a.centre = a.origin;
            }
            const float gap = .035f;
            for (int pass = 0; pass < 6; ++pass)
            {
                bool changed = false;
                agents.Sort(CompareLeft);
                for (int i = 0; i < agents.Count; ++i)
                {
                    var a = agents[i];
                    for (int j = i + 1; j < agents.Count; ++j)
                    {
                        var b = agents[j];
                        if (b.Left > a.centre.x + a.width + gap) break;
                        if (Mathf.Abs(a.y - b.y) >= a.halfHeight + b.halfHeight) continue;
                        Vector2 delta = b.centre - a.centre;
                        if (Mathf.Abs(delta.y) >= a.depth + b.depth + gap) continue;
                        float depth = float.PositiveInfinity;
                        Vector2 normal = default;
                        if (!Overlap(a.right) || !Overlap(a.forward) || !Overlap(b.right) || !Overlap(b.forward)) continue;
                        if (depth < .001f) continue;
                        Vector2 push = normal * (.5f * depth);
                        a.centre -= push;
                        b.centre += push;
                        changed = true;

                        bool Overlap(Vector2 axis)
                        {
                            float distance = Vector2.Dot(delta, axis);
                            float span = Project(a, axis) + Project(b, axis);
                            float overlap = span + gap - Mathf.Abs(distance);
                            if (overlap <= 0f) return false;
                            if (overlap < depth)
                            {
                                depth = overlap;
                                normal = distance >= 0f ? axis : -axis;
                            }
                            return true;
                        }
                    }
                }
                if (!changed) break;
            }
            foreach (var a in agents)
            {
                Vector2 correction = Vector2.ClampMagnitude(a.centre - a.origin, 7f * dt);
                if (correction.sqrMagnitude < .000001f) continue;
                Vector3 pos = a.body.position;
                var target = session.ClampToMap(Planar(pos) + correction, Mathf.Min(a.half.x, a.half.y));
                a.body.position = new Vector3(target.x, pos.y, target.y);
            }
        }

        static float Project(Agent a, Vector2 axis) =>
            a.half.x * Mathf.Abs(Vector2.Dot(a.right, axis)) + a.half.y * Mathf.Abs(Vector2.Dot(a.forward, axis));
    }
}
