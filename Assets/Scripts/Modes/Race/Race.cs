using System;
using System.Collections.Generic;
using System.Linq;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>A race: three laps round the ring tube (The Sewer). Its orange rings are optional: fly through one for a boost.</summary>
    public class Race : MonoBehaviour
    {
        [field: SerializeField] private EventInstance musicEventInstance;

        public const int Laps = 3;
        const float RingRadius = 32f;
        const float CountdownSeconds = 3f, TimeLimit = 420f;
        const float BoostRingKick = 1.3f, NitroKick = 3.5f, ShockSeconds = 2.5f, ShieldSeconds = 20f, TargetReturnSeconds = 8f;
        const int TargetHits = 1;
        const float FinishedTextSeconds = 2.5f;
        const float WrongWaySeconds = 0.8f, WrongWayFacing = -0.25f; // facing back down the tube this long says WRONG WAY
        const float RingLightRange = 110f, RingLightIntensity = 3f, TargetLightRange = 45f, TargetLightIntensity = 2.5f;

        enum PowerUp { Nitro, Shock, Shield }

        class Racer
        {
            public string name;
            public bool you;
            public int player = -1;    // a local player's number, or -1
            public int shownPlace = -1, shownLap = -1;
            public Transform ship;
            public FighterMovement craft;   // a local player's
            public BotPilot bot;       // a computer pilot
            public float progress;     // degrees flown round the tube since the start line (negative on the grid)
            public int lapsDone;
            public Vector3 last;
            public float lastDegrees;
            public float lapStartedAt, bestLap = float.MaxValue, finishedAt = -1f, shieldLeft, wrongFor;
            public bool wrongShown;
            public bool Finished => finishedAt >= 0f;

            public void Kick(float seconds)
            {
                if (craft) craft.Kick(seconds);
                if (bot) bot.Kick(seconds);
            }

            public void Slow(float seconds)
            {
                if (craft) craft.Slow(seconds);
                if (bot) bot.Slow(seconds);
            }
        }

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

        public MatchSetup Setup { get; private set; }
        public bool Over { get; private set; }
        /// <summary>Still counting down: nobody can move yet.</summary>
        public bool Holding => countdown > 0f;
        /// <summary>The race has ended: the heading (like "YOU WIN!") and everyone's results.</summary>
        public event Action<string, ResultsPanel.Table> Ended;
        /// <summary>The countdown waits while this says so (the camera still swooping down onto your jet).</summary>
        public Func<bool> waitFor;

        readonly List<Racer> racers = new();
        readonly List<Ring> rings = new();
        readonly List<Target> targets = new();
        readonly List<UnityEngine.Object> made = new();
        readonly List<Racer> humans = new();
        ArenaMap map;
        PlayAreaTube tube;
        float startDegrees; // where the start/finish line is round the tube
        Roster roster;
        IReadOnlyList<Hud> huds;
        float countdown = CountdownSeconds, clock;
        int shownCount = -1;

        public IEnumerable<Transform> RivalsOf(Transform ship) => racers.Where(r => r.ship != ship && r.ship).Select(r => r.ship);

        public static Race Create(MatchSetup setup, ArenaMap map, IReadOnlyList<FighterMovement> players, IReadOnlyList<Hud> huds, Roster roster)
        {
            var race = new GameObject("Race").AddComponent<Race>();
            race.Setup = setup;
            race.map = map;
            race.huds = huds;
            race.roster = roster;
            race.BuildCourse();
            race.Seat(players);
            Damageable.AnyDied += race.OnDestroyed;
            return race;
        }
        
        void Start()
        {
            musicEventInstance = AudioManager.instance.CreateEventInstance(FMODEvents.instance.raceMusic);
            musicEventInstance.start();
        }

        // --- The course ------------------------------------------------------------------------------

        void BuildCourse()
        {
            tube = FindInMap<PlayAreaTube>();
            if (!tube)
            {
                Debug.LogError($"Races need a ring tube map ({Maps.RaceMap}): this one has no PlayAreaTube.", map);
                return;
            }
            var mesh = Keep(CaptureTheFlag.Ring(RingRadius, CaptureTheFlag.RingThickness));

            var points = PlanLoop();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 facing = (points[(i + 1) % n] - points[(i - 1 + n) % n]).normalized;
                rings.Add(MakeRing($"Boost Ring {i + 1}", points[i], facing, RingRadius, mesh));
            }
            startDegrees = tube.DegreesAt(points[0]);

            // Between each pair of rings: a target off to one side.
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[i], b = points[(i + 1) % n];
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized).normalized;
                float flip = i % 2 == 0 ? 1f : -1f;
                Vector3 targetSpot = Vector3.Lerp(a, b, 0.35f) - side * flip * RingRadius * 2.2f + Vector3.up * 18f;
                if (Clear(targetSpot, 8f)) targets.Add(MakeTarget(targetSpot));
            }
        }

        /// <summary>Where the rings go: round the tube, weaving up and down and in and out.</summary>
        List<Vector3> PlanLoop()
        {
            var points = new List<Vector3>();
            const int count = 12;
            for (int i = 0; i < count; i++)
            {
                float degrees = i * 360f / count;
                Vector3 middle = tube.MiddleAt(degrees);
                Vector3 outward = Vector3.ProjectOnPlane(middle - tube.transform.position, Vector3.up).normalized;
                float room = tube.tubeRadius - RingRadius - 20f; // keep the whole ring inside the tube
                points.Add(middle + Vector3.up * Mathf.Sin(i * 1.3f) * room * 0.6f + outward * Mathf.Cos(i * 0.9f) * room * 0.5f);
            }
            return points;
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

        T FindInMap<T>() where T : Component
        {
            foreach (var root in map.gameObject.scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>();
                if (found) return found;
            }
            return null;
        }

        Ring MakeRing(string name, Vector3 centre, Vector3 facing, float radius, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(facing, Vector3.up));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            Glow.On(go, Palette.Amber, RingLightRange, RingLightIntensity);
            return new Ring { centre = centre, facing = facing, radius = radius };
        }

        /// <summary>A glowing yellow drone: a hit or flying into it destroys it.</summary>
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

        T Keep<T>(T thing) where T : UnityEngine.Object
        {
            made.Add(thing);
            return thing;
        }

        // --- The racers ------------------------------------------------------------------------------

        void Seat(IReadOnlyList<FighterMovement> players)
        {
            // Everyone's on one team, so lasers can't hurt another racer: only targets (no team) can be hit.
            roster.Fill(map, players, Setup.fighter, Setup.Seats, _ => 0, teamColors: false);
            foreach (var seat in roster.Seats)
            {
                var racer = new Racer { name = seat.name, you = seat.you, player = seat.player, ship = seat.ship, craft = seat.player >= 0 ? players[seat.player] : null };
                racers.Add(racer);
                if (seat.player >= 0) humans.Add(racer);
                if (!seat.bot) continue;
                racer.bot = seat.bot.Pilot;
                racer.bot.goal = () => CoursePoint(racer);
                racer.bot.quickTrigger = true;
            }
            roster.enemiesOf = _ => targets.Where(t => !t.health.IsDead).Select(t => t.health);
            roster.spawnAt = seat => Spot(racers.First(r => r.ship == seat.ship));
            roster.SpawnBots();
            roster.Hold(true); // still until the countdown ends
            foreach (var r in racers) OnGrid(r);
        }

        /// <summary>On the grid (rows of three behind the start line, you in front) until you've crossed it; after that, the tube's middle where you'd got to.</summary>
        Pose Spot(Racer racer)
        {
            if (racer.progress <= 0f)
            {
                var start = rings[0];
                int slot = racers.IndexOf(racer);
                Vector3 side = Vector3.Cross(Vector3.up, start.facing).normalized;
                Vector3 spot = start.centre - start.facing * (55f + slot / 3 * 26f) + side * (slot % 3 - 1) * 18f;
                return new Pose(spot, Quaternion.LookRotation(start.facing, Vector3.up));
            }
            float at = startDegrees + racer.progress;
            Vector3 ahead = tube.MiddleAt(at + 1f) - tube.MiddleAt(at - 1f);
            return new Pose(tube.MiddleAt(at), Quaternion.LookRotation(ahead, Vector3.up));
        }

        void Settle(Racer r)
        {
            r.last = r.ship.position;
            r.lastDegrees = tube.DegreesAt(r.last);
        }

        /// <summary>Not over the start line yet: progress is just where it sits, a little short of the line.</summary>
        void OnGrid(Racer r)
        {
            Settle(r);
            r.progress = Mathf.DeltaAngle(startDegrees, r.lastDegrees);
        }

        /// <summary>Where a local player starts, and comes back to if their ship is destroyed or reset.</summary>
        public Pose SpawnOf(int player) => Spot(humans[player]);

        /// <summary>A local racer's edges flash this color.</summary>
        void Flash(Racer r, Color color)
        {
            if (r.player >= 0) huds[r.player].FlashEdges(color);
        }

        /// <summary>The next ring ahead of a racer round the tube.</summary>
        Ring NextRing(Racer racer)
        {
            float step = 360f / rings.Count;
            return rings[(int)Mathf.Repeat(Mathf.FloorToInt(racer.progress / step) + 1, rings.Count)];
        }

        /// <summary>Where a bot should fly: through the next ring, for its boost.</summary>
        Vector3? CoursePoint(Racer racer) => NextRing(racer).centre;

        // --- Racing ----------------------------------------------------------------------------------

        void Update()
        {
            if (Over || !tube) return;
            float dt = Time.deltaTime;
            if (countdown > 0f)
            {
                foreach (var r in racers) if (r.ship) OnGrid(r);
                if (waitFor != null && waitFor()) return; // everyone holds on the grid; the count starts once the camera is behind your jet
                countdown -= dt;
                foreach (var hud in huds) hud.ShowCountdown(Mathf.CeilToInt(Mathf.Max(countdown, 0.01f)));
                if (countdown <= 0f)
                {
                    roster.Hold(false);
                    shownCount = -1; // show the race HUD straight away
                }
                return;
            }

            clock += dt;
            foreach (var r in racers)
            {
                if (!r.ship) continue;
                Vector3 now = r.ship.position;
                // A jump this big is a respawn, not flying: nothing along it counts.
                if ((now - r.last).sqrMagnitude < 300f * 300f && !r.Finished)
                {
                    foreach (var ring in rings)
                        if (Through(r.last, now, ring)) Boost(r);
                    r.progress += Mathf.DeltaAngle(r.lastDegrees, tube.DegreesAt(now));
                    CountLap(r);
                }
                else if (r.progress <= 0f) OnGrid(r); // back on the grid after a respawn
                Settle(r);
                r.shieldLeft -= dt;
            }
            foreach (var t in targets) ReturnTarget(t, dt);

            ShowStanding();
            foreach (var r in humans) ShowWay(r, dt);
            if (racers.All(r => r.Finished) || clock >= TimeLimit) Finish(); // everyone, bots too, or time's up
        }

        /// <summary>Did a ship pass through this ring between two spots, going the right way?</summary>
        static bool Through(Vector3 from, Vector3 to, Ring ring)
        {
            float before = Vector3.Dot(from - ring.centre, ring.facing);
            float after = Vector3.Dot(to - ring.centre, ring.facing);
            if (before >= 0f || after < 0f) return false;
            Vector3 crossing = Vector3.Lerp(from, to, before / (before - after));
            return Vector3.Distance(crossing, ring.centre) < ring.radius;
        }

        /// <summary>A full turn further round the tube than ever before is a lap (backing up and crossing again doesn't count twice).</summary>
        void CountLap(Racer r)
        {
            int done = Mathf.FloorToInt(r.progress / 360f);
            if (done <= r.lapsDone) return;
            r.lapsDone = done;
            r.bestLap = Mathf.Min(r.bestLap, clock - r.lapStartedAt);
            r.lapStartedAt = clock;
            if (done < Laps) return;
            r.finishedAt = clock;
            if (r.player >= 0) StartCoroutine(Finished(r));
        }

        /// <summary>A local player's place, big, for a moment; they fly on freely until the others finish.</summary>
        System.Collections.IEnumerator Finished(Racer r)
        {
            int place = Standing().IndexOf(r) + 1;
            huds[r.player].ShowBigText($"{place}{Ordinal(place)}!");
            yield return new WaitForSeconds(FinishedTextSeconds);
            if (!Over) huds[r.player].ShowBigText("");
        }

        void Boost(Racer r)
        {
            r.Kick(BoostRingKick);
            Flash(r, Palette.Amber);
        }

        /// <summary>Who's ahead: finished first, then furthest round the tube.</summary>
        List<Racer> Standing() => racers
            .OrderBy(r => r.Finished ? 0 : 1).ThenBy(r => r.Finished ? r.finishedAt : 0f)
            .ThenByDescending(r => r.progress)
            .ToList();

        /// <summary>Slight cues: a diamond over your next ring, and WRONG WAY blinking under your place while you face back down the tube.</summary>
        void ShowWay(Racer r, float dt)
        {
            var hud = huds[r.player];
            hud.SetObjective(r.Finished || !r.ship ? null : NextRing(r).centre);
            bool back = false;
            if (!r.Finished && r.ship)
            {
                float at = tube.DegreesAt(r.ship.position);
                Vector3 ahead = (tube.MiddleAt(at + 1f) - tube.MiddleAt(at - 1f)).normalized;
                back = Vector3.Dot(r.ship.forward, ahead) < WrongWayFacing;
            }
            r.wrongFor = back ? r.wrongFor + dt : 0f;
            bool wrong = r.wrongFor > WrongWaySeconds;
            if (wrong == r.wrongShown) return;
            r.wrongShown = wrong;
            if (wrong) hud.SetTimer("WRONG WAY", Palette.Blush, blink: true);
            else r.shownLap = -1; // the lap comes back on the next standing
        }

        void ShowStanding()
        {
            var order = Standing();
            bool recount = racers.Count != shownCount;
            shownCount = racers.Count;
            foreach (var r in humans)
            {
                int place = order.IndexOf(r) + 1;
                int lap = Mathf.Clamp(r.lapsDone + 1, 1, Laps);
                if (r.wrongShown || place == r.shownPlace && lap == r.shownLap && !recount) continue;
                r.shownPlace = place;
                r.shownLap = lap;
                huds[r.player].ShowRace(place, racers.Count, lap, Laps);
            }
        }

        // --- Targets and power-ups -------------------------------------------------------------------

        void OnDestroyed(Damageable victim, GameObject source)
        {
            if (Over) return;
            var target = targets.FirstOrDefault(t => t.health == victim);
            if (target == null) return;
            target.downFor = 0f;
            target.look.GetComponent<Renderer>().enabled = false;
            target.look.GetComponent<Light>().enabled = false;
            target.look.GetComponent<Collider>().enabled = false;
            for (int i = 0; i < 24; i++)
                ShipFx.Emit(target.look.transform.position, UnityEngine.Random.insideUnitSphere * 30f, 0.5f, 0.6f, ShipFx.Spark());

            var shooter = source ? racers.FirstOrDefault(r => r.ship && source.transform.IsChildOf(r.ship)) : null;
            if (shooter != null) Grant(shooter);
        }

        void ReturnTarget(Target t, float dt)
        {
            if (!t.health.IsDead) return;
            t.downFor += dt;
            if (t.downFor < TargetReturnSeconds) return;
            t.health.Restore();
            t.look.GetComponent<Renderer>().enabled = true;
            t.look.GetComponent<Light>().enabled = true;
            t.look.GetComponent<Collider>().enabled = true;
        }

        /// <summary>A random power-up, used at once.</summary>
        void Grant(Racer r)
        {
            var power = (PowerUp)UnityEngine.Random.Range(0, 3);
            var order = Standing();
            int place = order.IndexOf(r);
            if (power == PowerUp.Shock && place == 0) power = PowerUp.Nitro;
            switch (power)
            {
                case PowerUp.Nitro:
                    r.Kick(NitroKick);
                    Flash(r, Palette.TealGlow);
                    break;
                case PowerUp.Shield:
                    r.shieldLeft = ShieldSeconds;
                    Flash(r, Palette.Amber);
                    break;
                case PowerUp.Shock:
                    Flash(r, Palette.Yellow);
                    Shock(order[place - 1]);
                    break;
            }
        }

        void Shock(Racer victim)
        {
            Vector3 at = victim.ship.position;
            if (victim.shieldLeft > 0f)
            {
                victim.shieldLeft = 0f; // the shield takes it, and is used up
                for (int i = 0; i < 12; i++) ShipFx.Emit(at, UnityEngine.Random.insideUnitSphere * 20f, 0.4f, 0.4f, Palette.Amber);
                return;
            }
            victim.Slow(ShockSeconds);
            for (int i = 0; i < 20; i++) ShipFx.Emit(at, UnityEngine.Random.insideUnitSphere * 25f, 0.4f, 0.5f, Palette.Yellow);
            Flash(victim, Palette.Blush);
        }

        // --- The end ---------------------------------------------------------------------------------

        public void Finish()
        {
            if (Over) return;
            Over = true;
            var order = Standing();
            int place = order.IndexOf(humans[0]) + 1;
            string heading = !humans[0].you ? $"{order[0].name} WINS" : place == 1 ? "YOU WIN!" : $"{place}{Ordinal(place)} PLACE";

            var results = new ResultsPanel.Table { columns = new[] { "TIME", "BEST LAP" } };
            foreach (var r in order)
            {
                string time = r.Finished ? Clock(r.finishedAt) : "—";
                string best = r.bestLap < float.MaxValue ? Clock(r.bestLap) : "—";
                results.lines.Add(new ResultsPanel.Line { pilot = $"{order.IndexOf(r) + 1}. {r.name}", values = new[] { time, best }, you = r.you });
            }
            foreach (var hud in huds)
            {
                hud.SetObjective(null);
                hud.SetTimer("", Palette.Amber);
                hud.ShowBigText("");
            }
            Ended?.Invoke(heading, results);
        }

        static string Ordinal(int n) => n % 100 is >= 11 and <= 13 ? "TH" : (n % 10) switch { 1 => "ST", 2 => "ND", 3 => "RD", _ => "TH" };
        static string Clock(float seconds) => $"{(int)(seconds / 60f)}:{seconds % 60f:00.0}";

        void OnDestroy()
        {
            Damageable.AnyDied -= OnDestroyed;
            foreach (var thing in made) if (thing) Destroy(thing);

            musicEventInstance.release();
        }
    }
}
