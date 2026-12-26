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
        public const int Confirm = 5, Hit = 6, Stand = 7, Double = 8, Leave = 9, Help = 10, Accuse = 11;
        public static string[] Names => Lang.French ? NamesFr : NamesEn;
        static readonly string[] NamesEn = { "$1K", "$2K", "$5K", "$10K", "All-in", "Confirm", "Hit", "Stand", "Double", "Leave", "Help", "Accuse" };
        static readonly string[] NamesFr = { "$1K", "$2K", "$5K", "$10K", "Tapis", "Valider", "Carte", "Rester", "Doubler", "Partir", "Aide", "Dénoncer" };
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
                        case 1: return Lang.T("One K.", "Un K.");
                        case 2: return Lang.T("Two K.", "Deux K.");
                        case 5: return Lang.T("Five K.", "Cinq K.");
                        case 10: return Lang.T("Ten K.", "Dix K.");
                        case -1: return alternate ? Lang.T("All in!", "Tapis !") : Lang.T("Everything!", "Tout !");
                    }
                    break;
                case Move.Confirm: return alternate ? Lang.T("Deal me in!", "Distribue !") : Lang.T("Ready.", "Prêt.");
                case Move.Hit: return alternate ? Lang.T("Hit me!", "Carte !") : Lang.T("One more!", "Encore une !");
                case Move.Stand: return alternate ? Lang.T("Stand.", "Je reste.") : Lang.T("I'll stay.", "Ça me va.");
                case Move.Double: return alternate ? Lang.T("Double down!", "Je double !") : Lang.T("Double it!", "Double !");
                case Move.Accuse: return alternate ? Lang.T("Cheater!", "Tricheur !") : Lang.T("I saw that!", "Je t'ai vu !");
                case Move.Leave: return alternate ? Lang.T("I'm out.", "Je me retire.") : Lang.T("Cash me out.", "Je passe à la caisse.");
            }
            return null;
        }
    }
}
