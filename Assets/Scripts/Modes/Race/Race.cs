using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>
    /// A race: every pilot flies the same course of gates, in order, three laps. First across the line wins.
    ///   Gates:        big amber rings, flown in order. Miss one and you have to go back for it. Your next gate glows
    ///                 and the diamond on screen points to it. The first gate is the start and finish line.
    ///   Boost rings:  small teal rings off the racing line, on the riskier way round. Fly through one for a kick.
    ///   Targets:      yellow drones beside the course. Shoot one for a random power-up, used at once:
    ///                   NITRO   a long kick                    (the screen's edges flash teal)
    ///                   SHOCK   slows the racer just ahead     (yellow; it reaches you as a red flash)
    ///                   SHIELD  blocks the next shock          (amber)
    ///                 Three targets in a row charge your fighter's own special, as kills do in a match.
    ///   No fighting:  everyone's on one team, so lasers only hurt targets.
    /// The course is laid out by the race itself, so every map can host one: around the tube in The Sewer,
    /// and a loop around the middle of the others, lifted clear of anything solid.
    /// The race ends when you finish (or after a time limit); everyone's place and times go to the results.
    /// </summary>
    public class Race : MonoBehaviour
    {
        public const int Laps = 3;
        const float GateRadius = 32f, BoostRingRadius = 11f;
        const float CountdownSeconds = 3f, TimeLimit = 420f;
        const float BoostRingKick = 1.3f, NitroKick = 3.5f, ShockSeconds = 2.5f, ShieldSeconds = 20f, TargetReturnSeconds = 8f;
        const float TargetHealth = 20f;

        enum PowerUp { Nitro, Shock, Shield }

        class Racer
        {
            public string name;
            public bool you;
            public Transform ship;
            public HoverCraft craft;   // you
            public BotPilot bot;       // a computer pilot
            public BotShip botShip;
            public int passed;         // gates passed in order since the start (the start line counts as the first)
            public Vector3 last;
            public float lapStartedAt, bestLap = float.MaxValue, finishedAt = -1f, shieldLeft;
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
            public Renderer look;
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
        readonly List<Ring> gates = new(), boostRings = new();
        readonly List<Target> targets = new();
        readonly List<UnityEngine.Object> made = new();
        Racer you;
        ArenaMap map;
        Hud hud;
        float countdown = CountdownSeconds, clock;
        Material gateLit, gateDim, gateFaint;
        int shownPlace = -1, shownLap = -1, shownCount = -1;

        public IEnumerable<Transform> RivalsOfYou => racers.Where(r => !r.you && r.ship).Select(r => r.ship);

        public static Race Create(MatchSetup setup, ArenaMap map, HoverCraft player, Hud hud)
        {
            var race = new GameObject("Race").AddComponent<Race>();
            race.Setup = setup;
            race.map = map;
            race.hud = hud;
            race.BuildCourse();
            race.Seat(player);
            Damageable.AnyDied += race.OnDestroyed;
            return race;
        }

        // --- The course ------------------------------------------------------------------------------

        void BuildCourse()
        {
            gateLit = Keep(Palette.Unlit(Palette.Amber));
            gateDim = Keep(Palette.Unlit(new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.45f)));
            gateFaint = Keep(Palette.Unlit(new Color(Palette.AmberDim.r, Palette.AmberDim.g, Palette.AmberDim.b, 0.25f)));
            var boostLook = Keep(Palette.Unlit(Palette.TealGlow));
            var gateMesh = Keep(CaptureTheFlag.Ring(GateRadius, 2.2f));
            var boostMesh = Keep(CaptureTheFlag.Ring(BoostRingRadius, 1.2f));

            var points = PlanLoop();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 facing = (points[(i + 1) % n] - points[(i - 1 + n) % n]).normalized;
                gates.Add(MakeRing($"Gate {i + 1}", points[i], facing, GateRadius, gateMesh, gateFaint));
            }

            // Between each pair of gates: a boost ring off the line on one side, a target on the other.
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[i], b = points[(i + 1) % n];
                Vector3 along = (b - a).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
                if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                float flip = i % 2 == 0 ? 1f : -1f;

                Vector3 boostSpot = Vector3.Lerp(a, b, 0.55f) + side * flip * GateRadius * 1.7f + Vector3.up * 12f * flip;
                if (Clear(boostSpot, BoostRingRadius + 4f))
                    boostRings.Add(MakeRing($"Boost Ring {i + 1}", boostSpot, along, BoostRingRadius, boostMesh, boostLook));

                Vector3 targetSpot = Vector3.Lerp(a, b, 0.35f) - side * flip * GateRadius * 2.2f + Vector3.up * 18f;
                if (Clear(targetSpot, 8f)) targets.Add(MakeTarget(targetSpot));
            }
        }

        /// <summary>
        /// Where the gates go: around the tube in a ring-tube map; otherwise an oval loop around the middle of the map,
        /// rising and dipping, as wide as the map allows. Each gate is moved clear of anything solid and kept inside.
        /// </summary>
        List<Vector3> PlanLoop()
        {
            var points = new List<Vector3>();
            var tube = FindInMap<RingTube>();
            if (tube)
            {
                const int count = 12;
                for (int i = 0; i < count; i++)
                {
                    float degrees = i * 360f / count;
                    Vector3 middle = tube.MiddleAt(degrees);
                    Vector3 outward = Vector3.ProjectOnPlane(middle - tube.transform.position, Vector3.up).normalized;
                    float room = tube.tubeRadius - GateRadius - 20f; // keep the whole gate inside the tube
                    points.Add(middle + Vector3.up * Mathf.Sin(i * 1.3f) * room * 0.6f + outward * Mathf.Cos(i * 0.9f) * room * 0.5f);
                }
                return points;
            }

            Vector3 centre = map.Inside(map.Centre);
            centre.y = Mathf.Max(centre.y, ArenaMap.GroundBelow(centre).y + 70f);
            float radius = 150f;
            for (float r = 650f; r >= 150f; r -= 50f)
            {
                bool fits = true;
                for (int k = 0; k < 16 && fits; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    fits = map.Contains(centre + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.75f));
                }
                if (fits) { radius = r * 0.85f; break; }
            }
            const int gatesInLoop = 10;
            for (int i = 0; i < gatesInLoop; i++)
            {
                float a = i * 2f * Mathf.PI / gatesInLoop;
                Vector3 spot = centre + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(2f * a) * radius * 0.12f, Mathf.Sin(a) * radius * 0.75f);
                points.Add(MakeClear(spot, GateRadius));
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

        /// <summary>Lift a spot until it's clear of buildings and well above the ground; keep it inside the map.</summary>
        Vector3 MakeClear(Vector3 spot, float room)
        {
            spot.y = Mathf.Max(spot.y, ArenaMap.GroundBelow(spot).y + room + 25f);
            for (int tries = 0; tries < 30 && !Clear(spot, room); tries++)
            {
                if (!map.Contains(spot)) spot = Vector3.Lerp(spot, map.Inside(spot), 0.25f);
                else spot.y += 20f;
            }
            return spot;
        }

        T FindInMap<T>() where T : Component
        {
            foreach (var root in map.gameObject.scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>();
                if (found) return found;
            }
            return null;
        }

        Ring MakeRing(string name, Vector3 centre, Vector3 facing, float radius, Mesh mesh, Material look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(facing, Vector3.up));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Ring { centre = centre, facing = facing, radius = radius, look = renderer };
        }

        /// <summary>A yellow drone to shoot: a spinning diamond with a little health. It comes back a while after.</summary>
        Target MakeTarget(Vector3 spot)
        {
            var go = Palette.Shape(PrimitiveType.Cube, "Target", transform, spot, Vector3.one * 7f, Keep(Palette.TechToon(Palette.Yellow)), keepCollider: true);
            go.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
            var health = go.AddComponent<Damageable>();
            health.maxHealth = TargetHealth;
            return new Target { health = health, look = go };
        }

        T Keep<T>(T thing) where T : UnityEngine.Object
        {
            made.Add(thing);
            return thing;
        }

        // --- The racers ------------------------------------------------------------------------------

        void Seat(HoverCraft player)
        {
            // Everyone's on one team, so lasers can't hurt another racer: only targets (no team) can be hit.
            var yourHealth = player.GetComponent<Damageable>();
            yourHealth.team = 0;
            you = new Racer { name = Setup.fighter.name, you = true, ship = player.transform, craft = player };
            racers.Add(you);

            var model = player.transform.Find("BankPivot");
            var shape = player.GetComponent<BoxCollider>();
            var names = Fighters.All.Where(f => f != Setup.fighter).Select(f => f.name).ToList();
            for (int seat = 1; seat < Setup.Seats; seat++)
            {
                var racer = new Racer { name = names[(seat - 1) % names.Count] + " (BOT)" };
                var ship = BotShip.Build(transform, racer.name, model, shape, BotShip.Colors[seat % BotShip.Colors.Length], 0, map,
                    () => targets.Where(t => !t.health.IsDead).Select(t => t.health), s => PlaceBot(racer));
                racer.botShip = ship;
                racer.bot = ship.GetComponent<BotPilot>();
                racer.ship = ship.transform;
                racer.bot.course = () => CoursePoint(racer);
                racer.bot.enabled = false; // still until the countdown ends
                racers.Add(racer);
                PlaceBot(racer);
            }
            foreach (var r in racers) r.last = r.ship.position;
        }

        /// <summary>The starting grid: rows of three behind the start line, you in front. Later, the last gate passed.</summary>
        Pose Spot(Racer racer)
        {
            if (racer.passed == 0)
            {
                var start = gates[0];
                int slot = racers.IndexOf(racer);
                Vector3 side = Vector3.Cross(Vector3.up, start.facing).normalized;
                Vector3 spot = start.centre - start.facing * (55f + slot / 3 * 26f) + side * (slot % 3 - 1) * 18f;
                return new Pose(spot, Quaternion.LookRotation(start.facing, Vector3.up));
            }
            var gate = gates[(racer.passed - 1) % gates.Count];
            return new Pose(gate.centre, Quaternion.LookRotation(gate.facing, Vector3.up));
        }

        /// <summary>Where you start, and come back to if your ship is destroyed or reset.</summary>
        public Pose YourSpawn => Spot(you);

        void PlaceBot(Racer racer)
        {
            if (!this) return;
            var pose = Spot(racer);
            racer.botShip.PlaceAt(pose.position, pose.position + pose.rotation * Vector3.forward * 100f);
            racer.last = pose.position;
        }

        Ring NextGate(Racer racer) => gates[racer.passed % gates.Count];

        /// <summary>
        /// Where a bot should fly: its next gate's middle. A gate only counts flown through the right way, so a bot
        /// that ended up past one it missed first swings round behind it, then comes through properly.
        /// </summary>
        Vector3 CoursePoint(Racer racer)
        {
            var gate = NextGate(racer);
            float past = Vector3.Dot(racer.ship.position - gate.centre, gate.facing);
            return past > 5f ? gate.centre - gate.facing * 90f : gate.centre;
        }

        // --- Racing ----------------------------------------------------------------------------------

        void Update()
        {
            if (Over) return;
            float dt = Time.deltaTime;
            if (countdown > 0f)
            {
                if (waitFor != null && waitFor())
                {
                    foreach (var r in racers) r.last = r.ship.position;
                    return; // everyone holds on the grid; the count starts once the camera is behind your jet
                }
                countdown -= dt;
                hud.ShowCountdown(Mathf.CeilToInt(Mathf.Max(countdown, 0.01f)));
                if (countdown <= 0f)
                {
                    foreach (var r in racers) if (r.bot) r.bot.enabled = true;
                    shownPlace = -1; // show the race HUD straight away
                }
                foreach (var r in racers) r.last = r.ship.position;
                UpdateGates();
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
                    if (Through(r.last, now, NextGate(r))) PassGate(r);
                    foreach (var ring in boostRings)
                        if (Through(r.last, now, ring)) Boost(r);
                }
                r.last = now;
                r.shieldLeft -= dt;
            }
            foreach (var t in targets) ReturnTarget(t, dt);

            UpdateGates();
            ShowStanding();
            if (you.Finished || clock >= TimeLimit) Finish();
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

        void PassGate(Racer r)
        {
            r.passed++;
            bool line = (r.passed - 1) % gates.Count == 0; // through the start/finish line
            if (!line) return;
            if (r.passed > 1)
            {
                float lap = clock - r.lapStartedAt;
                r.bestLap = Mathf.Min(r.bestLap, lap);
            }
            r.lapStartedAt = clock;
            if (r.passed == Laps * gates.Count + 1) r.finishedAt = clock;
        }

        void Boost(Racer r)
        {
            r.Kick(BoostRingKick);
            if (r.you) hud.FlashEdges(Palette.TealGlow);
        }

        /// <summary>Your next gate glows, the one after is dim, the rest are faint; the diamond points at your next gate.</summary>
        void UpdateGates()
        {
            int next = you.passed % gates.Count;
            for (int i = 0; i < gates.Count; i++)
            {
                var look = i == next ? gateLit : i == (next + 1) % gates.Count ? gateDim : gateFaint;
                if (gates[i].look.sharedMaterial != look) gates[i].look.sharedMaterial = look;
            }
            hud.SetObjective(you.Finished ? null : gates[next].centre);
        }

        /// <summary>Who's ahead: more gates passed, or nearer the next gate. Finishers by their time.</summary>
        List<Racer> Standing() => racers
            .OrderBy(r => r.Finished ? 0 : 1).ThenBy(r => r.Finished ? r.finishedAt : 0f)
            .ThenByDescending(r => r.passed)
            .ThenBy(r => r.ship ? Vector3.Distance(r.ship.position, NextGate(r).centre) : float.MaxValue)
            .ToList();

        void ShowStanding()
        {
            int place = Standing().IndexOf(you) + 1;
            int lap = Mathf.Clamp((Mathf.Max(you.passed, 1) - 1) / gates.Count + 1, 1, Laps);
            if (place == shownPlace && lap == shownLap && racers.Count == shownCount) return;
            shownPlace = place;
            shownLap = lap;
            shownCount = racers.Count;
            hud.ShowRace(place, racers.Count, lap, Laps);
        }

        // --- Targets and power-ups -------------------------------------------------------------------

        void OnDestroyed(Damageable victim, GameObject source)
        {
            if (Over) return;
            var target = targets.FirstOrDefault(t => t.health == victim);
            if (target == null) return;
            target.downFor = 0f;
            target.look.GetComponent<Renderer>().enabled = false;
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
            t.look.GetComponent<Collider>().enabled = true;
        }

        /// <summary>A random power-up, used at once. A shock with nobody ahead to hit becomes nitro.</summary>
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
                    if (r.you) hud.FlashEdges(Palette.TealGlow);
                    break;
                case PowerUp.Shield:
                    r.shieldLeft = ShieldSeconds;
                    if (r.you) hud.FlashEdges(Palette.Amber);
                    break;
                case PowerUp.Shock:
                    if (r.you) hud.FlashEdges(Palette.Yellow);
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
            if (victim.you) hud.FlashEdges(Palette.Blush);
        }

        // --- The end ---------------------------------------------------------------------------------

        public void Finish()
        {
            if (Over) return;
            Over = true;
            var order = Standing();
            int place = order.IndexOf(you) + 1;
            string heading = place == 1 ? "YOU WIN!" : $"{place}{Ordinal(place)} PLACE";

            var results = new ResultsPanel.Table { columns = new[] { "TIME", "BEST LAP" } };
            foreach (var r in order)
            {
                string time = r.Finished ? Clock(r.finishedAt) : "—";
                string best = r.bestLap < float.MaxValue ? Clock(r.bestLap) : "—";
                results.lines.Add(new ResultsPanel.Line { pilot = $"{order.IndexOf(r) + 1}. {r.name}", values = new[] { time, best }, you = r.you });
            }
            hud.SetObjective(null);
            hud.SetTimer("", Palette.Amber);
            Ended?.Invoke(heading, results);
        }

        static string Ordinal(int n) => n % 100 is >= 11 and <= 13 ? "TH" : (n % 10) switch { 1 => "ST", 2 => "ND", 3 => "RD", _ => "TH" };
        static string Clock(float seconds) => $"{(int)(seconds / 60f)}:{seconds % 60f:00.0}";

        void OnDestroy()
        {
            Damageable.AnyDied -= OnDestroyed;
            if (you != null && you.ship) you.ship.GetComponent<Damageable>().team = -1;
            foreach (var thing in made) if (thing) Destroy(thing);
            if (hud) hud.SetObjective(null);
        }
    }
}
