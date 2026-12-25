using System.Collections.Generic;
using System.Globalization;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>What a ski jump's board says: the upper field and the running line, for a jump that the log (SkiJumpLog) tells of. No engine.</summary>
    public static class SkiJumpWords
    {
        /// <summary>On the start gate.</summary>
        public const string Gate = "SKI JUMP";

        private const string IdleTop = "GO BIG!";
        private const string Between = " * ";

        // A bail gets a kind word, another one each time
        private static readonly string[] Kind = { "SHAKE IT OFF!", "SO CLOSE!", "UP YOU GET!", "THE SNOW IS SOFT HERE!", "NEXT ONE IS YOURS!" };

        /// <summary>A number with its thousands apart: 12,450.</summary>
        public static string Number(int value) => value.ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>"123 M". Kept once made: the board counts them many times a second.</summary>
        public static string Metres(int metres)
        {
            if (metres < 0 || metres >= Counted.Length) return metres.ToString(CultureInfo.InvariantCulture) + " M";
            return Counted[metres] ?? (Counted[metres] = metres.ToString(CultureInfo.InvariantCulture) + " M");
        }

        private static readonly string[] Counted = new string[400];

        /// <summary>The upper field: an invitation, the metres while they count, then the points.</summary>
        public static string Top(SkiJumpLog log)
        {
            switch (log.State)
            {
                case SkiJumpState.Flying: return Metres(log.Metres);
                case SkiJumpState.Landed: return log.Points > 0 ? Number(log.Points) : Metres(log.Metres);
                case SkiJumpState.Bailed: return "0";
                default: return IdleTop;
            }
        }

        /// <summary>The running line. What does not go in any more is left out from the end.</summary>
        public static string Line(SkiJumpLog log)
        {
            var said = new List<string>(8);
            switch (log.State)
            {
                case SkiJumpState.Flying:
                    said.Add("FLY!");
                    said.Add("FLY!");
                    said.Add("FLY!");
                    break;
                case SkiJumpState.Landed:
                    if (log.Trick.Kind == LastTrickKind.Air) said.Add(string.IsNullOrEmpty(log.Trick.Name) ? "BIG AIR" : log.Trick.Name.ToUpperInvariant());
                    else said.Add(log.Metres >= 60 ? "BIG AIR" : "NICE AIR");
                    if (log.Points > 0) said.Add(Number(log.Points) + " POINTS");
                    said.Add(Metres(log.Metres));
                    if (log.Trick.Smooth) said.Add("SMOOTH");
                    if (log.IsBest) said.Add("NEW BEST OF THE RUN!");
                    else AddBest(log, said);
                    if (log.Trick.Kind == LastTrickKind.Air && log.Trick.Grade == LandingGrade.Stomp) said.Add("STOMPED!");
                    if (log.Trick.Kind != LastTrickKind.Air) said.Add("SPIN AND GRAB FOR MORE POINTS!");
                    if (log.Metres >= SkiJumpLayout.KPoint) said.Add("PAST THE RED LINE!");
                    else if (log.IsLongest && log.Jumps > 1) said.Add("YOUR LONGEST SO FAR!");
                    break;
                case SkiJumpState.Bailed:
                    said.Add(Kind[(log.Trick.Serial & int.MaxValue) % Kind.Length]);
                    said.Add(Metres(log.Metres) + " AND A SNOW BATH");
                    AddBest(log, said);
                    break;
                default:
                    said.Add("BIG AIR, BIG POINTS!");
                    if (log.BestPoints > 0) said.Add("BEST OF THE RUN " + Number(log.BestPoints) + ": BEAT IT!");
                    else said.Add("TUCK IN, JUMP AT THE EDGE, SPIN AND GRAB!");
                    break;
            }

            string line = string.Join(Between, said);
            while (said.Count > 1 && SkiJumpFont.Width(line) > SkiJumpScreen.MaxLine)
            {
                said.RemoveAt(said.Count - 1);
                line = string.Join(Between, said);
            }
            return line;
        }

        private static void AddBest(SkiJumpLog log, List<string> said)
        {
            if (log.BestPoints > 0) said.Add("BEST OF THE RUN " + Number(log.BestPoints));
        }
    }
}
