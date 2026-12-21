using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Training's course: glowing orange boost rings (the map's own rings plus a loop of built ones) and glowing yellow targets that give nitro.</summary>
    public class Practice : MonoBehaviour
    {
        const float RingRadius = 32f, BoostKick = 1.3f, NitroKick = 3.5f, TargetReturnSeconds = 8f;
        const int TargetHits = 1;
        const float RingLightRange = 110f, RingLightIntensity = 3f, TargetLightRange = 45f, TargetLightIntensity = 2.5f;

        class Ring
        {
            public Vector3 centre, facing;
            public float radius;
        }

        class Target
        {
            public Damageable health;
            public GameObject look;
            public float downFor;
        }

        readonly List<Ring> rings = new();
        readonly List<Target> targets = new();
        readonly Dictionary<Transform, Vector3> last = new();
        ArenaMap map;
        IReadOnlyList<FighterMovement> crafts;
        IReadOnlyList<Hud> huds;
        Roster roster;
        Mesh ringMesh;

        public static Practice Create(ArenaMap map, IReadOnlyList<FighterMovement> crafts, IReadOnlyList<Hud> huds, Roster roster, int ringCount, int targetCount)
        {
            var practice = new GameObject("Practice").AddComponent<Practice>();
            practice.map = map;
            practice.crafts = crafts;
            practice.huds = huds;
            practice.roster = roster;
            practice.Build(ringCount, targetCount);
            Damageable.AnyDied += practice.OnDestroyed;
            return practice;
        }

        // --- The course ------------------------------------------------------------------------------

        void Build(int ringCount, int targetCount)
        {
            foreach (var root in map.gameObject.scene.GetRootGameObjects())
                foreach (var glow in root.GetComponentsInChildren<Glow>())
                    if (glow.name.Contains("Ring") && !glow.GetComponentInParent<CaptureTheFlag>() && glow.TryGetComponent(out MeshFilter shape) && shape.sharedMesh) rings.Add(FromScene(glow.transform, shape.sharedMesh));

            ringMesh = CaptureTheFlag.Ring(RingRadius, CaptureTheFlag.RingThickness);
            var loop = PlanLoop(ringCount);
            for (int i = 0; i < loop.Count; i++)
            {
                Vector3 facing = (loop[(i + 1) % loop.Count] - loop[(i - 1 + loop.Count) % loop.Count]).normalized;
                rings.Add(MakeRing($"Boost Ring {i + 1}", loop[i], facing));
            }

            // Between each pair of rings, off to one side; then anywhere clear, until there are enough.
            for (int i = 0; i < loop.Count && targets.Count < targetCount; i++)
            {
                Vector3 a = loop[i], b = loop[(i + 1) % loop.Count];
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized).normalized * (i % 2 == 0 ? 1f : -1f);
                Vector3 spot = Vector3.Lerp(a, b, 0.5f) + side * RingRadius * 2.2f + Vector3.up * 18f;
                if (Clear(spot, 8f)) targets.Add(MakeTarget(spot));
            }
            for (int tries = 0; tries < 200 && targets.Count < targetCount; tries++)
            {
                Vector3 spot = Around(Random.Range(0f, 360f), Random.Range(0.15f, 0.4f), Random.Range(25f, 110f));
                if (Clear(spot, 8f)) targets.Add(MakeTarget(spot));
            }
        }

        /// <summary>A ring already in the map (the Simulator's): its thin side is the way through.</summary>
        static Ring FromScene(Transform ring, Mesh mesh)
        {
            Vector3 size = Vector3.Scale(mesh.bounds.size, ring.lossyScale);
            int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            Vector3 facing = thin == 0 ? ring.right : thin == 1 ? ring.up : ring.forward;
            float radius = Mathf.Max(size.x, size.y, size.z) * 0.45f;
            return new Ring { centre = ring.TransformPoint(mesh.bounds.center), facing = facing, radius = radius };
        }

        /// <summary>A loop round the map's middle, weaving up and down; spots that are blocked are skipped.</summary>
        List<Vector3> PlanLoop(int count)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < count * 3 && points.Count < count; i++)
            {
                float reach = 0.28f - 0.04f * (i / count); // a tighter loop if the first try is blocked
                Vector3 spot = Around((i % count) * 360f / count, reach, 70f + Mathf.Sin(i * 1.3f) * 30f);
                if (Clear(spot, RingRadius + 6f) && points.All(p => (p - spot).sqrMagnitude > RingRadius * RingRadius * 9f)) points.Add(spot);
            }
            return points;
        }

        /// <summary>A spot this many degrees round the map's middle, this share of its size out, this high over the ground (or the safe middle there, in a walled map).</summary>
        Vector3 Around(float degrees, float share, float height)
        {
            Vector3 middle = map.Centre;
            float size = Mathf.Min(map.playAreaSize.x, map.playAreaSize.z) * share;
            Vector3 spot = middle + Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * size;
            spot = ArenaMap.GroundBelow(spot) + Vector3.up * height;
            return map.Contains(spot) ? spot : map.Inside(spot);
        }

        /// <summary>Nothing solid within this distance of a spot (ships don't count), and it's inside the map.</summary>
        bool Clear(Vector3 spot, float room)
        {
            if (!map.Contains(spot)) return false;
            int count = Physics.OverlapSphereNonAlloc(spot, room, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!overlaps[i].attachedRigidbody && !overlaps[i].GetComponentInParent<Damageable>()) return false;
            return true;
        }

        static readonly Collider[] overlaps = new Collider[16];

        Ring MakeRing(string name, Vector3 centre, Vector3 facing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(facing, Vector3.up));
            go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            go.AddComponent<MeshRenderer>();
            Glow.On(go, Palette.Amber, RingLightRange, RingLightIntensity);
            return new Ring { centre = centre, facing = facing, radius = RingRadius };
        }

        /// <summary>A glowing yellow diamond: a hit or flying into it destroys it.</summary>
        Target MakeTarget(Vector3 spot)
        {
            var go = Palette.Shape(PrimitiveType.Cube, "Target", transform, spot, Vector3.one * 7f, null, keepCollider: true);
            Glow.On(go, Palette.Yellow, TargetLightRange, TargetLightIntensity);
            go.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
            var health = go.AddComponent<Damageable>();
            health.hitsToKill = TargetHits;
            health.Restore(); // Awake ran before this, at the default health
            go.AddComponent<Smashable>();
            return new Target { health = health, look = go };
        }

        // --- Flying ----------------------------------------------------------------------------------

        IEnumerable<Transform> Ships()
        {
            foreach (var c in crafts) if (c) yield return c.transform;
            if (roster) foreach (var seat in roster.Seats) if (seat.bot && seat.ship) yield return seat.ship;
        }

        void Update()
        {
            foreach (var ship in Ships())
            {
                Vector3 now = ship.position;
                // A jump this big is a respawn, not flying.
                if (last.TryGetValue(ship, out var before) && (now - before).sqrMagnitude < 300f * 300f)
                    foreach (var ring in rings)
                        if (Through(before, now, ring)) Kick(ship, BoostKick, Palette.Amber);
                last[ship] = now;
            }
            foreach (var t in targets) ReturnTarget(t, Time.deltaTime);
        }

        /// <summary>Through the ring between two spots, either way.</summary>
        static bool Through(Vector3 from, Vector3 to, Ring ring)
        {
            float before = Vector3.Dot(from - ring.centre, ring.facing);
            float after = Vector3.Dot(to - ring.centre, ring.facing);
            if (Mathf.Sign(before) == Mathf.Sign(after) || before == after) return false;
            Vector3 crossing = Vector3.Lerp(from, to, before / (before - after));
            return Vector3.Distance(crossing, ring.centre) < ring.radius;
        }

        void Kick(Transform ship, float seconds, Color flash)
        {
            if (ship.TryGetComponent(out FighterMovement craft))
            {
                craft.Kick(seconds);
                int player = crafts.ToList().IndexOf(craft);
                if (player >= 0 && player < huds.Count) huds[player].FlashEdges(flash);
            }
            else if (ship.TryGetComponent(out BotPilot bot)) bot.Kick(seconds);
        }

        // --- Targets ---------------------------------------------------------------------------------

        void OnDestroyed(Damageable victim, GameObject source)
        {
            var target = targets.FirstOrDefault(t => t.health == victim);
            if (target == null) return;
            target.downFor = 0f;
            Show(target, false);
            for (int i = 0; i < 24; i++)
                ShipFx.Emit(target.look.transform.position, Random.insideUnitSphere * 30f, 0.5f, 0.6f, ShipFx.Spark());
            var shooter = source ? Ships().FirstOrDefault(s => source.transform.IsChildOf(s)) : null;
            if (shooter) Kick(shooter, NitroKick, Palette.TealGlow);
        }

        void ReturnTarget(Target t, float dt)
        {
            if (!t.health.IsDead) return;
            t.downFor += dt;
            if (t.downFor < TargetReturnSeconds) return;
            t.health.Restore();
            Show(t, true);
        }

        static void Show(Target t, bool on)
        {
            t.look.GetComponent<Renderer>().enabled = on;
            t.look.GetComponent<Light>().enabled = on;
            t.look.GetComponent<Collider>().enabled = on;
        }

        void OnDestroy()
        {
            Damageable.AnyDied -= OnDestroyed;
            if (ringMesh) Destroy(ringMesh);
        }
    }
}
