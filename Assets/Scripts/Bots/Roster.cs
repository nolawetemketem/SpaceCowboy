using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Who's flying: you and the bots, their teams, and where each one spawns and respawns.</summary>
    public class Roster : MonoBehaviour
    {
        public class Seat
        {
            public string name;
            public int team;
            public bool you;
            /// <summary>Which local player flies this seat (split screen), or -1 for a bot.</summary>
            public int player = -1;
            public Damageable health;
            public Transform ship;
            public BotShip bot;
        }

        [Header("Optional")]
        [Tooltip("Leave empty for no bots: the modes still run, with just you.")]
        [SerializeField] BotShip botPrefab;

        [Header("Tuning")]
        [Tooltip("Bot colors by seat, in free for all and Training.")]
        [SerializeField] Color[] seatColors =
            { Palette.Amber, Palette.Hex("#2fc4bd"), Palette.Hex("#b46cff"), Palette.Hex("#4c7fd9"), Palette.Hex("#7ad94a"), Palette.Hex("#f7d51d") };
        [Tooltip("Bots in Training.")]
        public int trainingBots = 5;

        /// <summary>Where a bot appears; set by the mode. Null: somewhere ahead of the map's start.</summary>
        public Func<Seat, Pose> spawnAt;
        /// <summary>Who a bot fights; set by the mode. Null: every other team.</summary>
        public Func<Seat, IEnumerable<Damageable>> enemiesOf;

        readonly List<Seat> seats = new();
        ArenaMap map;
        int spawnTurn;

        public IReadOnlyList<Seat> Seats => seats;
        /// <summary>The local players' seats, in player order.</summary>
        public IEnumerable<Seat> Humans => seats.Where(s => s.player >= 0);

        /// <summary>The ships against this one: every other team's.</summary>
        public IEnumerable<Transform> EnemiesOf(Transform ship)
        {
            var mine = seats.FirstOrDefault(s => s.ship == ship);
            return mine == null ? Enumerable.Empty<Transform>() : seats.Where(s => s.team != mine.team && s.ship).Select(s => s.ship);
        }

        /// <summary>Seat the local players (seats 0 up; "you" when alone), then bots in the rest; teamOf gives each seat's team. Call SpawnBots once the mode is ready.</summary>
        public void Fill(ArenaMap arena, IReadOnlyList<FighterMovement> players, Fighter yours, int seatCount, Func<int, int> teamOf, bool teamColors)
        {
            Clear();
            map = arena;
            bool alone = players.Count == 1;
            for (int i = 0; i < players.Count; i++)
            {
                var health = players[i].GetComponent<Damageable>();
                var human = new Seat { name = alone ? yours.name : $"PLAYER {i + 1}", team = teamOf(i), you = alone, player = i, health = health, ship = players[i].transform };
                health.team = human.team;
                seats.Add(human);
            }
            if (!botPrefab) return;

            var names = Fighters.All.Where(f => f != yours).Select(f => f.name).ToList();
            for (int i = players.Count; i < seatCount; i++)
            {
                var seat = new Seat { name = (names.Count > 0 ? names[(i - players.Count) % names.Count] : "PILOT") + " (BOT)", team = teamOf(i) };
                var bot = Instantiate(botPrefab, transform);
                bot.name = seat.name;
                bot.SetColor(teamColors ? CaptureTheFlag.TeamColor(seat.team) : seatColors[i % seatColors.Length]);
                bot.Health.team = seat.team;
                bot.Pilot.map = map;
                bot.Pilot.enemies = () => EnemiesOf(seat);
                bot.WreckGone += _ => Spawn(seat);
                seat.bot = bot;
                seat.health = bot.Health;
                seat.ship = bot.transform;
                seats.Add(seat);
            }
        }

        public void SpawnBots()
        {
            foreach (var seat in seats) if (seat.bot) Spawn(seat);
        }

        IEnumerable<Damageable> EnemiesOf(Seat seat) =>
            enemiesOf != null ? enemiesOf(seat) : seats.Where(s => s != seat && s.health && s.team != seat.team).Select(s => s.health);

        void Spawn(Seat seat)
        {
            if (!this || !map || !seat.bot) return; // a wreck from a bot cleared away (Play Again) has no one to bring back
            var pose = spawnAt != null ? spawnAt(seat) : AroundStart();
            seat.bot.PlaceAt(pose.position, pose.position + pose.rotation * Vector3.forward * 100f);
        }

        /// <summary>The bots' pilots off (travelling, counting down) or on.</summary>
        public void Hold(bool hold)
        {
            foreach (var seat in seats) if (seat.bot) seat.bot.Pilot.enabled = !hold;
        }

        /// <summary>Send the bots away and free the players' seats.</summary>
        public void Clear()
        {
            foreach (var seat in seats)
            {
                if (seat.bot) Destroy(seat.bot.gameObject);
                else if (seat.health) seat.health.team = -1;
            }
            seats.Clear();
            spawnAt = null;
            enemiesOf = null;
        }

        // --- Spawn points ------------------------------------------------------------------------

        /// <summary>A team's next spawn point (any spawn point in free for all); without any, each team on its own side of the start.</summary>
        public Pose SpawnPoint(int team, bool byTeam)
        {
            Transform[] spots = !byTeam ? map.teamASpawns.Concat(map.teamBSpawns).ToArray()
                              : team == 0 ? map.teamASpawns : map.teamBSpawns;
            spots = spots.Where(s => s).ToArray();
            spawnTurn++;
            if (spots.Length > 0)
            {
                var spot = spots[spawnTurn % spots.Length];
                return new Pose(spot.position, ArenaMap.Level(spot.forward));
            }
            float side = team % 2 == 0 ? -1f : 1f;
            Vector3 start = map.PlayerStartPosition + map.PlayerStartRotation * new Vector3((spawnTurn % 3 - 1) * 40f, 0f, side < 0 ? 0f : 600f);
            return new Pose(start, team % 2 == 0 ? map.PlayerStartRotation : map.PlayerStartRotation * Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>A little ahead of a spawn point and spread out, so bots don't sit on top of each other.</summary>
        public Pose Spread(Pose pose)
        {
            Vector3 spot = pose.position + pose.rotation * new Vector3(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(-20f, 40f), UnityEngine.Random.Range(60f, 160f));
            if (!map.Contains(spot)) spot = pose.position; // a narrow map (the ring tube): the spawn point itself
            return new Pose(spot, pose.rotation);
        }

        /// <summary>A fresh spot ahead of the map's start (Training).</summary>
        Pose AroundStart()
        {
            Vector3 ahead = Quaternion.AngleAxis(UnityEngine.Random.Range(-80f, 80f), Vector3.up) * (map.PlayerStartRotation * Vector3.forward);
            Vector3 spot = map.PlayerStartPosition + ahead * UnityEngine.Random.Range(150f, 450f) + Vector3.up * UnityEngine.Random.Range(30f, 120f);
            spot.y = Mathf.Max(spot.y, ArenaMap.GroundBelow(spot).y + 25f); // never inside a dune or mesa
            return new Pose(spot, Quaternion.LookRotation(ahead, Vector3.up));
        }
    }
}
