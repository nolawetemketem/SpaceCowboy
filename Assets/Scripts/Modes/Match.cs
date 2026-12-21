using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>One match of Dogfight or Capture the Flag: the pilots and their teams, the clock, the score and who wins.</summary>
    public class Match : MonoBehaviour
    {
        public const int CapturesToWin = 3;

        /// <summary>A seat's score.</summary>
        public class Pilot
        {
            public Roster.Seat seat;
            public string name => seat.name;
            public int team => seat.team;
            public bool you => seat.you;
            public Damageable health => seat.health;
            public int kills, deaths, captures;
        }

        public MatchSetup Setup { get; private set; }
        public bool Over { get; private set; }
        /// <summary>The match has ended: the heading (like "YOU WIN!") and everyone's results.</summary>
        public event Action<string, ResultsPanel.Table> Ended;

        readonly List<Pilot> pilots = new();
        readonly List<Pilot> humans = new();
        Pilot you; // player 1
        Roster roster;
        IReadOnlyList<Hud> huds;
        CaptureTheFlag flags;
        float secondsLeft;
        int shownSeconds = -1; // the clock's text is only rebuilt when the whole second changes
        bool suddenDeath;

        public static Match Create(MatchSetup setup, ArenaMap map, IReadOnlyList<FighterMovement> players, IReadOnlyList<Hud> huds, CaptureTheFlag flags, Roster roster)
        {
            var match = new GameObject("Match").AddComponent<Match>();
            match.Setup = setup;
            match.roster = roster;
            match.huds = huds;
            match.flags = flags;
            match.secondsLeft = MatchSetup.Minutes * 60f;
            match.Seat(map, players);
            if (flags) flags.Captured += match.OnCapture;
            Damageable.AnyDied += match.OnDeath;
            match.ShowScore();
            return match;
        }

        // --- Seats ---------------------------------------------------------------------------------

        void Seat(ArenaMap map, IReadOnlyList<FighterMovement> players)
        {
            bool teams = Setup.Teams;
            roster.Fill(map, players, Setup.fighter, Setup.Seats,
                seat => !teams ? seat : Setup.size == TeamSize.OneVsOne ? seat : seat < 3 ? 0 : 1, teams);
            roster.spawnAt = seat => roster.Spread(roster.SpawnPoint(seat.team, teams));
            foreach (var seat in roster.Seats) pilots.Add(new Pilot { seat = seat });
            humans.AddRange(pilots.Where(p => p.seat.player >= 0));
            you = humans[0];
            roster.SpawnBots();
        }

        /// <summary>Where a local player starts and comes back.</summary>
        public Pose SpawnOf(int player) => roster.SpawnPoint(humans[player].team, Setup.Teams);

        // --- Scoring -------------------------------------------------------------------------------

        void OnDeath(Damageable victim, GameObject source)
        {
            if (Over) return;
            var dead = pilots.FirstOrDefault(p => p.health == victim);
            if (dead == null) return;
            dead.deaths++;
            var killer = source ? pilots.FirstOrDefault(p => p.health && source.transform.IsChildOf(p.seat.ship)) : null;
            if (killer != null && killer != dead && (killer.team != dead.team || !Setup.Teams)) killer.kills++;
            ShowScore();
        }

        void OnCapture(int team)
        {
            if (Over) return;
            if (team == you.team) you.captures++;
            if (suddenDeath || flags.ScoreOf(team) >= CapturesToWin) Finish();
            else ShowScore();
        }

        int TeamKills(int team) => pilots.Where(p => p.team == team).Sum(p => p.kills);

        void ShowScore()
        {
            if (Setup.mode == GameMode.CaptureTheFlag) return; // the flag game shows its own score
            foreach (var me in humans)
            {
                var hud = huds[me.seat.player];
                if (Setup.Teams) hud.ShowScore(TeamKills(me.team), TeamKills(1 - me.team));
                else hud.ShowScore(me.kills, pilots.Where(p => p != me).Select(p => p.kills).DefaultIfEmpty(0).Max()); // your kills, then the best of the rest
            }
        }


        // --- The clock and the end -----------------------------------------------------------------

        void Update()
        {
            if (Over || suddenDeath) return;
            secondsLeft = Mathf.Max(0f, secondsLeft - Time.deltaTime);
            int whole = Mathf.CeilToInt(secondsLeft);
            if (whole != shownSeconds)
            {
                shownSeconds = whole;
                foreach (var hud in huds) hud.SetTimer($"{whole / 60}:{whole % 60:00}", secondsLeft < 30f ? Palette.Blush : Palette.Amber);
            }
            if (secondsLeft <= 0f) TimeUp();
        }

        void TimeUp()
        {
            if (Setup.mode == GameMode.CaptureTheFlag && flags && flags.ScoreOf(0) == flags.ScoreOf(1))
            {
                suddenDeath = true;
                foreach (var hud in huds) hud.SetTimer("0:00", Palette.Blush, blink: true); // sudden death: the next capture wins
                return;
            }
            Finish();
        }

        /// <summary>End now: work out who won and hand everyone's results to whoever's listening.</summary>
        public void Finish()
        {
            if (Over) return;
            Over = true;
            string heading;
            bool flagGame = Setup.mode == GameMode.CaptureTheFlag;
            if (Setup.Teams)
            {
                // Capture the flag counts captures; team dogfight counts kills.
                int a = flagGame ? flags.ScoreOf(0) : TeamKills(0), b = flagGame ? flags.ScoreOf(1) : TeamKills(1);
                int winner = a > b ? 0 : b > a ? 1 : -1;
                heading = winner < 0 ? "DRAW" : winner == you.team && you.you ? "YOUR TEAM WINS!" : $"{CaptureTheFlag.TeamName(winner)} WINS";
            }
            else
            {
                int best = pilots.Max(p => p.kills);
                var top = pilots.Where(p => p.kills == best).ToList();
                heading = top.Count > 1 ? "DRAW" : top[0].you ? "YOU WIN!" : $"{top[0].name} WINS";
            }

            // Teams are listed together (free for all is one list), best first.
            var results = new ResultsPanel.Table { columns = flagGame ? new[] { "KILLS", "DEATHS", "K/D", "FLAGS" } : new[] { "KILLS", "DEATHS", "K/D" } };
            foreach (var p in pilots.OrderBy(p => Setup.Teams ? p.team : 0).ThenByDescending(p => p.kills).ThenBy(p => p.deaths))
            {
                string kd = (p.deaths == 0 ? p.kills : (float)p.kills / p.deaths).ToString("0.00");
                var values = flagGame ? new[] { p.kills.ToString(), p.deaths.ToString(), kd, p.captures.ToString() }
                                      : new[] { p.kills.ToString(), p.deaths.ToString(), kd };
                results.lines.Add(new ResultsPanel.Line { pilot = p.name, team = Setup.Teams ? p.team : 0, values = values, you = p.you });
            }
            foreach (var hud in huds) hud.SetTimer("", Palette.Amber);
            Ended?.Invoke(heading, results);
        }

        void OnDestroy()
        {
            Damageable.AnyDied -= OnDeath;
            if (flags) flags.Captured -= OnCapture;
        }
    }
}
