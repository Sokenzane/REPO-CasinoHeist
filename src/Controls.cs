using System.Collections.Generic;
using System.Linq;

namespace CasinoHeist
{
    internal enum HelpMode { FirstTimeEachSession, Always, Never }

    internal sealed class SeatPrompts
    {
        bool seen;
        float deadline;
        public bool Guide;
        public int Cost { get; private set; }
        public void Sit(HelpMode mode)
        {
            Reset();
            Guide = mode == HelpMode.Always || (!seen && mode == HelpMode.FirstTimeEachSession);
            seen = true;
        }
        public void Reset() { Guide = false; Cost = 0; }
        public void Update(int cost, float now)
        {
            if (cost != Cost || now >= deadline) Cost = 0;
        }
        public bool Leave(int cost, float now)
        {
            Update(cost, now);
            if (Cost == cost) { Reset(); return true; }
            Guide = false;
            Cost = cost;
            deadline = now + 4;
            return false;
        }
    }

    internal static class Controls
    {
        public const int Confirm = 5, Hit = 6, Stand = 7, Double = 8, Leave = 9, Help = 10;
        public static readonly string[] Names = { "$1K", "$2K", "$5K", "$10K", "All-in", "Confirm", "Hit", "Stand", "Double", "Leave", "Help" };
        public static List<int> Options(View s, int seat)
        {
            var result = new List<int>();
            var h = s.Seats[seat];
            bool fresh = s.Phase == Phase.Results;
            if (s.CanBet && (fresh || !h.Confirmed))
            {
                long funds = s.Money;
                if (!fresh) funds -= s.Seats.Where(x => x != h).Sum(x => (long)x.Bet);
                // Every chip stays reachable with the arrows, even when the team can't cover it:
                // otherwise a broke team is stuck on LEAVE with no idea why. Affordable() says no on press.
                for (int i = 0; i < 4; i++) result.Add(i);
                if (fresh || !s.Seats.Any(x => x != h && x.AllIn)) result.Add(4);
                if (!fresh && h.Bet > 0) result.Add(Confirm);
            }
            if (s.Phase == Phase.Playing && s.Turn == seat)
            {
                result.Add(Hit);
                result.Add(Stand);
                if (!h.AllIn && h.Cards.Count == 2 && s.Money >= h.Bet) result.Add(Double);
            }
            result.Add(Leave);
            return result;
        }
        /// <summary>Whether the team can cover this chip right now (the host checks again).</summary>
        public static bool Affordable(View s, int seat, int chip)
        {
            var h = s.Seats[seat];
            long funds = s.Money;
            if (s.Phase != Phase.Results) funds -= s.Seats.Where(x => x != h).Sum(x => (long)x.Bet);
            return chip == 4 ? funds > 0 : Blackjack.Chips[chip] <= funds;
        }
        // Options are ordered in the seated player's local X direction, then Confirm and Leave.
        public static int Select(List<int> options, int current, int horizontal, int vertical, ref int column)
        {
            bool confirm = options.Contains(Confirm);
            int width = options.Count - (confirm ? 2 : 1);
            if (!options.Contains(current)) current = confirm ? Confirm : options[0];
            if (width == 0)
                return vertical < 0 && confirm ? Confirm : vertical > 0 ? Leave : current;

            int index = options.IndexOf(current);
            if (index < width)
            {
                if (horizontal != 0 && index + horizontal >= 0 && index + horizontal < width)
                    index += horizontal;
                column = options[index];
                if (vertical > 0) return Leave;
                if (vertical < 0 && confirm) return Confirm;
                return column;
            }
            if ((current == Confirm && vertical > 0) || (current == Leave && vertical < 0))
            {
                // A wallet change can remove the remembered chip while on another row.
                int nearest = options[0];
                for (int i = 1; i < width; i++)
                    if (System.Math.Abs(options[i] - column) < System.Math.Abs(nearest - column))
                        nearest = options[i];
                return column = nearest;
            }
            return current;
        }
        public static string Speech(Move move, int amount, bool alternate)
        {
            switch (move)
            {
                case Move.Bet:
                    switch (amount)
                    {
                        case 1: return "One K.";
                        case 2: return "Two K.";
                        case 5: return "Five K.";
                        case 10: return "Ten K.";
                        case -1: return alternate ? "All in!" : "Everything!";
                    }
                    break;
                case Move.Confirm: return alternate ? "Deal me in!" : "Ready.";
                case Move.Hit: return alternate ? "Hit me!" : "One more!";
                case Move.Stand: return alternate ? "Stand." : "I'll stay.";
                case Move.Double: return alternate ? "Double down!" : "Double it!";
                case Move.Leave: return alternate ? "I'm out." : "Cash me out.";
            }
            return null;
        }
    }
}
