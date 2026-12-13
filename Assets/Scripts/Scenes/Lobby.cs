using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>The lobby before a match: each local player votes for one of a few maps (bots don't vote); players can join and leave until it ends.</summary>
    public class Lobby
    {
        public const float Countdown = 30f;
        const int Choices = 3;

        public readonly MatchSetup setup;
        /// <summary>The maps up for the vote (scene names).</summary>
        public readonly List<string> maps;
        /// <summary>Each player's vote (an index into maps, or -1).</summary>
        readonly List<int> votes;
        public float SecondsLeft { get; private set; } = Countdown;
        public int Players => votes.Count;
        public bool AllVoted => votes.All(v => v >= 0);

        /// <summary>The maps that can host this mode: every map but the simulator (capture the flag needs flags; races are on the race map only).</summary>
        public static List<string> MapsFor(GameMode mode, string trainingMap)
        {
            var all = Maps.All();
            if (mode == GameMode.Race) return all.Where(m => m == Maps.RaceMap).ToList();
            var fit = all.Where(m => m != trainingMap && (mode != GameMode.CaptureTheFlag || Maps.HasFlags(m))).ToList();
            if (fit.Count == 0) fit = all.Where(m => mode != GameMode.CaptureTheFlag || Maps.HasFlags(m)).ToList();
            return fit;
        }

        public Lobby(MatchSetup setup, string trainingMap, int players)
        {
            this.setup = setup;
            maps = MapsFor(setup.mode, trainingMap).OrderBy(_ => Random.value).Take(Choices).ToList();
            votes = Enumerable.Repeat(-1, Mathf.Max(1, players)).ToList();
        }

        public int VoteOf(int player) => votes[player];
        public int VotesFor(int map) => votes.Count(v => v == map);
        /// <summary>The players voting for a map, like "P1 P3".</summary>
        public string VotersFor(int map) => string.Join(" ", Enumerable.Range(0, votes.Count).Where(p => votes[p] == map).Select(p => $"P{p + 1}"));

        public void Vote(int player, int map) => votes[player] = map;
        /// <summary>A new player, last in line, who hasn't voted.</summary>
        public void Join() => votes.Add(-1);
        /// <summary>A player leaves; the ones after move up a place.</summary>
        public void Leave(int player) => votes.RemoveAt(player);

        /// <summary>Count down; true once everyone has voted or time's up.</summary>
        public bool Tick(float dt)
        {
            SecondsLeft = Mathf.Max(0f, SecondsLeft - dt);
            return maps.Count > 0 && (SecondsLeft <= 0f || AllVoted);
        }

        /// <summary>The map with the most votes (ties, or no votes, settled by chance).</summary>
        public string Winner()
        {
            int best = Enumerable.Range(0, maps.Count).Max(VotesFor);
            var top = Enumerable.Range(0, maps.Count).Where(i => VotesFor(i) == best).ToList();
            return maps[top[Random.Range(0, top.Count)]];
        }
    }
}
