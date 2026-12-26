using System;
using System.Collections.Generic;
using System.Linq;

namespace CasinoHeist
{
    internal enum Move { Open, Sit, Leave, Bet, Confirm, Hit, Stand, Double, PushCover, Accuse }
    internal enum Phase { Betting, Dealing, Playing, Reveal, Dealer, Results }

    internal enum Outcome : byte { Empty, Win, Lose, Push, Bust, Blackjack, Left }

    internal sealed class RoundSummary
    {
        public int Round;
        public Outcome[] Results;
        public long TeamNet;
        public static string Cash(long k) => (k < 0 ? "-" : k > 0 ? "+" : "") + "$" + Math.Abs(k) + "K";
    }

    internal sealed class Hand
    {
        public int Owner, Bet, Paid, FinalBet;
        public int Stake => FinalBet > 0 ? FinalBet : Bet;
        public bool AllIn, Confirmed, Doubled, Forfeited;
        public List<int> Cards = new List<int>();
        public int Score => Blackjack.Score(Cards);
        public Outcome Result => Stake == 0 ? Outcome.Empty : Forfeited ? Outcome.Left : Score > 21 ? Outcome.Bust :
            Paid == Stake ? Outcome.Push : Paid == 0 ? Outcome.Lose : Natural ? Outcome.Blackjack : Outcome.Win;
        public bool Natural => Cards.Count == 2 && Score == 21;
        public void ReleaseBet()
        {
            Bet = 0;
            Confirmed = AllIn = Doubled = false;
        }
        public void Clear()
        {
            ReleaseBet();
            Paid = FinalBet = 0;
            Forfeited = false;
            Cards.Clear();
        }
    }

    // Only public information goes into a View. The shoe and the hole card stay on the host.
    internal sealed class View
    {
        public Phase Phase;
        public Hand[] Seats;
        public const int HistoryLimit = 5;
        public readonly List<RoundSummary> History = new List<RoundSummary>();
        public bool ShowingFinal => Phase == Phase.Results || (Phase == Phase.Betting && Dealer.Count > 0);
        public bool CanBet => Left != 0 && (Phase == Phase.Betting || Phase == Phase.Results);
        public List<int> Dealer = new List<int>();
        public int Turn = -1, Left, Money, Round, Revision;
        public float Seconds;
        public bool Tell, Half;
        // Diversion: the dealer pointed behind the players this round (a real swap or a bluff).
        // Window: a seated bettor may accuse him. Accuser is a seat number plus one.
        // Verdict: 0 none, 1 caught cheating, 2 he was clean. Bonus is what the team got (+) or paid (-).
        public bool Diverted, Window;
        public int Accuser, Bonus;
        public byte Verdict;
        public const float AccuseAfterResults = 5;
        public bool CanAccuse(int seat) => Window && Accuser == 0 && seat >= 0 && seat < Seats.Length &&
            Seats[seat].Owner != 0 && Seats[seat].Stake > 0 && !Seats[seat].Forfeited;
        public int LeaveCost(int seat) => seat >= 0 && Phase != Phase.Results && Seats[seat].Confirmed ? Seats[seat].Bet : 0;
        public int Find(int actor) => Array.FindIndex(Seats, h => h.Owner == actor);
    }

    internal sealed class Blackjack
    {
        public static readonly int[] Chips = { 1, 2, 5, 10, -1 };
        public static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        public static string Label(int c) => c < 0 ? "?" : Ranks[c % 13] + "SHDC"[c / 13];
        public static int Score(IEnumerable<int> cards)
        {
            int sum = 0;
            bool ace = false;
            foreach (int c in cards)
            {
                if (c < 0) continue;
                ace |= c % 13 == 0;
                sum += Math.Min(c % 13 + 1, 10);
            }
            return ace && sum <= 11 ? sum + 10 : sum;
        }

        public readonly View State;
        readonly Random rng;
        readonly Func<int> read;
        readonly Action<int> write;
        readonly int betTime, turnTime, limit, chance, bluff, reward, fine;
        readonly bool tells, accusations;
        public bool ForceCheat, ForceBluff;
        // Real swap this round, and the dealer line he would have played without it.
        bool real;
        List<int> honest;
        bool halfBefore;
        /// <summary>Caught cheating: he plays straight for the rest of the visit.</summary>
        public bool Caught { get; private set; }
        public int Forced = -1;
        public readonly List<int> Shoe = new List<int>();
        readonly List<int> house = new List<int>();
        readonly Queue<int> order = new Queue<int>();
        bool crooked;
        public Blackjack(int seats, int rounds, int betting, int turn, int cheat, bool show,
            Func<int> balance, Action<int> set, Random random, int bluffs = 0, bool accuse = false, int bonus = 1, int penalty = 1)
        {
            State = new View
            {
                Seats = Enumerable.Range(0, seats).Select(_ => new Hand()).ToArray(),
                Left = rounds == 0 ? -1 : rounds,
                Money = balance()
            };
            read = balance;
            write = set;
            limit = State.Left;
            betTime = betting;
            turnTime = turn;
            chance = cheat;
            tells = show;
            bluff = bluffs;
            accusations = accuse;
            reward = bonus;
            fine = penalty;
            rng = random;
            Shuffle();
        }

        void Shuffle()
        {
            Shoe.Clear();
            for (int i = 0; i < 312; i++)
            {
                int j = rng.Next(i + 1);
                Shoe.Add(i % 52);
                (Shoe[i], Shoe[j]) = (Shoe[j], Shoe[i]);
            }
        }

        int Draw()
        {
            if (Shoe.Count == 0) Shuffle();
            if (Forced >= 0)
            {
                int c = Forced;
                Forced = -1;
                Shoe.Remove(c);
                return c;
            }
            int top = Shoe[0];
            Shoe.RemoveAt(0);
            return top;
        }

        void Change(long delta)
        {
            write((int)Math.Min(int.MaxValue, Math.Max(0, read() + delta)));
            State.Money = read();
        }
        public void ResetLimit() { State.Left = limit; State.Revision++; }
        public void Grant(int k = 10) { Change(k); State.Revision++; }
        public bool Act(int actor, Move move, int arg = 0)
        {
            if (actor <= 0 || !Apply(actor, move, arg)) return false;
            State.Revision++;
            return true;
        }

        public bool Disconnect(int actor)
        {
            int seat = State.Find(actor);
            if (actor <= 0 || seat < 0) return false;
            Vacate(seat);
            State.Revision++;
            return true;
        }

        void Vacate(int index)
        {
            var h = State.Seats[index];
            h.Owner = 0;
            if (State.Phase == Phase.Betting)
            {
                h.ReleaseBet();
                CheckReady();
            }
            else if (index == State.Turn) Next();
        }

        bool Apply(int actor, Move move, int arg)
        {
            var s = State;
            int index = s.Find(actor);
            bool betting = s.Phase == Phase.Betting;
            if (move == Move.Sit)
            {
                if (!s.CanBet || index >= 0 || arg < 0 || arg >= s.Seats.Length || s.Seats[arg].Owner != 0) return false;
                s.Seats[arg].Owner = actor;
                return true;
            }
            if (index < 0) return false;
            var h = s.Seats[index];
            if (move == Move.Leave)
            {
                // Never accept a silent exit if the stake changed in flight.
                int cost = s.LeaveCost(index);
                if (arg != cost) return false;
                if (cost > 0)
                {
                    if (betting) Change(-cost);
                    else h.Forfeited = true; // Already debited at the deal.
                }
                Vacate(index);
                return true;
            }
            if (move == Move.Accuse)
            {
                if (!accusations || !s.CanAccuse(index)) return false;
                s.Accuser = index + 1;
                s.Window = false;
                if (s.Phase == Phase.Results) Resolve();
                return true;
            }
            if (s.CanBet)
            {
                if (betting && h.Confirmed) return false;
                if (move == Move.Confirm)
                {
                    if (!betting || h.Bet <= 0 || arg != h.Bet) return false;
                    h.Confirmed = true;
                    CheckReady();
                    return true;
                }
                if (move != Move.Bet || !Chips.Contains(arg)) return false;
                // Settled hands are display-only and no longer reserve funds.
                long available = read();
                if (betting)
                {
                    available -= s.Seats.Where(a => a != h).Sum(a => (long)a.Bet);
                    if (arg == -1 && s.Seats.Any(a => a != h && a.AllIn)) return false;
                }
                int stake = arg == -1 ? (int)Math.Max(0, available) : arg;
                if (stake <= 0 || stake > available) return false;
                if (!betting)
                {
                    foreach (var old in s.Seats) old.ReleaseBet();
                    s.Phase = Phase.Betting;
                    s.Window = false;
                    s.Seconds = 0;
                }
                h.AllIn = arg == -1;
                h.Bet = stake;

                return true;
            }
            if (s.Phase != Phase.Playing || s.Turn != index) return false;
            if (move == Move.Double)
            {
                if (h.AllIn || h.Cards.Count != 2 || read() < h.Bet) return false;
                Change(-h.Bet);
                h.Bet *= 2;
                h.Doubled = true;
            }
            else if (move != Move.Hit && move != Move.Stand) return false;
            if (move != Move.Stand) h.Cards.Add(Draw());
            if (move != Move.Hit || h.Score >= 21) Next();
            return true;
        }

        void CheckReady()
        {
            if (!State.Seats.Any(h => h.Confirmed)) State.Seconds = 0;
            else if (State.Seats.All(h => h.Owner == 0 || h.Confirmed)) Start();
            else if (State.Seconds <= 0) State.Seconds = betTime;
        }

        public bool ForceDeal()
        {
            if (State.Phase != Phase.Betting || State.Left == 0 || !State.Seats.Any(h => h.Confirmed)) return false;
            foreach (var h in State.Seats) if (!h.Confirmed) h.ReleaseBet();
            State.Revision++;
            Start();
            return State.Phase == Phase.Dealing;
        }

        public static string Total(List<int> cards)
        {
            int low = cards.Where(c => c >= 0).Sum(c => Math.Min(c % 13 + 1, 10));
            int best = Score(cards);
            return best == low ? best.ToString() : $"{low}/{best}";
        }

        bool Start()
        {
            var s = State;
            long stakes = s.Seats.Sum(h => (long)h.Bet);
            if (stakes > read() || stakes == 0)
            {
                // A shop purchase can occur after reservations but before the deal.
                foreach (var h in s.Seats) h.ReleaseBet();
                s.Seconds = 0;
                return true;
            }
            if (Shoe.Count < 78) Shuffle();
            Change(-stakes);
            // Reserve new bets independently of the face-up cards, until money actually moves.
            house.Clear();
            s.Dealer.Clear();
            s.Tell = s.Diverted = s.Window = false;
            s.Accuser = s.Bonus = 0;
            s.Verdict = 0;
            real = false;
            honest = null;
            foreach (var hand in s.Seats)
            {
                hand.FinalBet = hand.Paid = 0;
                hand.Forfeited = false;
                hand.Cards.Clear();
            }
            s.Round++;
            if (s.Left > 0) s.Left--;
            // Same draw as before: diversions never make the real cheat more frequent.
            crooked = (ForceCheat || rng.Next(100) < chance) && !Caught;
            ForceCheat = false;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < s.Seats.Length; i++)
                    if (s.Seats[i].Bet > 0) order.Enqueue(i);
                order.Enqueue(-1);
            }
            s.Phase = Phase.Dealing;
            s.Seconds = .25f;
            return true;
        }

        void Next()
        {
            var s = State;
            while (++s.Turn < s.Seats.Length)
            {
                var h = s.Seats[s.Turn];
                if (h.Bet == 0 || h.Owner == 0 || h.Score >= 21 || Score(house) == 21) continue;
                s.Phase = Phase.Playing;
                s.Seconds = turnTime;
                return;
            }
            s.Turn = -1;
            s.Phase = Phase.Reveal;
            real = crooked && Swap();
            // A bluff is the same show without a swap, so that a diversion is never proof.
            bool divert = tells && !Caught && (real || ForceBluff || (bluff > 0 && rng.Next(100) < bluff));
            ForceBluff = false;
            s.Tell = real && tells;
            s.Diverted = divert;
            s.Seconds = divert ? 2.1f : .65f;
        }

        // Compare both full dealer lines, including compulsory draws. A swap must
        // change a net house loss into a net house win without creating a late natural.
        bool Swap()
        {
            long Profit(int swap)
            {
                var test = new List<int> { house[0], swap < 0 ? house[1] : Shoe[swap] };
                if (Score(test) == 21) return 0;
                for (int i = 0; Score(test) < 17 && i < Shoe.Count; i++)
                    test.Add(i == swap ? house[1] : Shoe[i]);
                return State.Seats.Sum(h => 2L * h.Bet - ReturnHalves(h, test));
            }
            if (Profit(-1) >= 0) return false;
            for (int i = 0; i < Shoe.Count; i++)
            {
                if (Profit(i) <= 0) continue;
                // Keep the line he would have played, to undo the swap if he is caught.
                honest = new List<int> { house[0], house[1] };
                for (int k = 0; Score(honest) < 17 && Score(honest) != 21 && k < Shoe.Count; k++) honest.Add(Shoe[k]);
                if (honest.Count == 2 && Score(honest) == 21) honest = null;
                (house[1], Shoe[i]) = (Shoe[i], house[1]);
                return true;
            }
            return false;
        }

        static long ReturnHalves(Hand h, List<int> dealer)
        {
            if (h.Forfeited) return 0;
            int d = Score(dealer);
            if (h.Score > 21) return 0;
            if (dealer.Count == 2 && d == 21) return h.Natural ? 2L * h.Bet : 0;
            if (h.Natural) return 5L * h.Bet;
            if (d > 21 || h.Score > d) return 4L * h.Bet;
            return h.Score == d ? 2L * h.Bet : 0;
        }

        void Pay()
        {
            var s = State;
            halfBefore = s.Half;
            long total = 0;
            foreach (var h in s.Seats)
            {
                long halves = ReturnHalves(h, house) + (s.Half ? 1 : 0);
                h.FinalBet = h.Bet;
                h.Paid = (int)Math.Min(int.MaxValue, halves / 2);
                total += h.Paid;
                s.Half = halves % 2 != 0;
            }
            s.Phase = Phase.Results;
            s.Seconds = 0;
            s.History.Insert(0, new RoundSummary
            {
                Round = s.Round,
                Results = s.Seats.Select(h => h.Result).ToArray(),
                TeamNet = total - s.Seats.Sum(h => (long)h.Bet)
            });
            if (s.History.Count > View.HistoryLimit) s.History.RemoveAt(View.HistoryLimit);
            if (total > 0) Change(total);
            if (s.Accuser != 0) Resolve();
            else if (s.Window) s.Seconds = View.AccuseAfterResults;
        }

        // Settle an accusation once the round is paid. Right: the swap is undone and the house pays
        // a bonus. Wrong: the team pays a fine, never more than it has.
        void Resolve()
        {
            var s = State;
            if (s.Verdict != 0 || s.Accuser == 0) return;
            var accuser = s.Seats[s.Accuser - 1];
            long stake = Math.Max(1, accuser.Stake);
            long delta = 0;
            if (real && honest != null)
            {
                house.Clear();
                house.AddRange(honest);
                s.Dealer = new List<int>(honest);
                long before = s.Seats.Sum(h => (long)h.Paid), after = 0;
                s.Half = halfBefore;
                foreach (var h in s.Seats)
                {
                    long halves = ReturnHalves(h, house) + (s.Half ? 1 : 0);
                    h.Paid = (int)Math.Min(int.MaxValue, halves / 2);
                    after += h.Paid;
                    s.Half = halves % 2 != 0;
                }
                long bonus = stake * reward;
                delta = after - before + bonus;
                s.Bonus = (int)Math.Min(int.MaxValue, bonus);
                s.Verdict = 1;
                Caught = true;
                s.History[0].Results = s.Seats.Select(h => h.Result).ToArray();
            }
            else
            {
                long penalty = fine <= 0 ? 0 : Math.Min(read(), Math.Max(1, stake * fine));
                delta = -penalty;
                s.Bonus = (int)-penalty;
                s.Verdict = 2;
            }
            s.History[0].TeamNet += delta;
            if (delta != 0) Change(delta);
            s.Window = false;
            s.Seconds = 0;
        }

        public void Tick(float dt)
        {
            var s = State;
            if (s.Money != read()) { s.Money = read(); s.Revision++; }
            if (s.Seconds <= 0 || (s.Seconds -= dt) > 0) return;
            s.Revision++;
            switch (s.Phase)
            {
                case Phase.Betting: ForceDeal(); break;
                case Phase.Dealing:
                    int seat = order.Dequeue();
                    if (seat >= 0) s.Seats[seat].Cards.Add(Draw());
                    else
                    {
                        house.Add(Draw());
                        s.Dealer.Add(house.Count == 2 ? -1 : house[0]);
                    }
                    s.Seconds = .39f;
                    if (order.Count == 0) Next();
                    break;
                case Phase.Playing: Next(); break;
                case Phase.Reveal:
                    s.Dealer[1] = house[1];
                    s.Phase = Phase.Dealer;
                    s.Seconds = .87f;
                    if (s.Diverted && accusations && s.Accuser == 0) s.Window = true;
                    break;
                case Phase.Results:
                    s.Window = false;
                    break;
                case Phase.Dealer:
                    if (Score(house) < 17)
                    {
                        house.Add(Draw());
                        s.Dealer.Add(house.Last());
                        s.Seconds = .8f;
                    }
                    else Pay();
                    break;
            }
        }

        public void Finish()
        {
            while (State.Phase != Phase.Betting && State.Phase != Phase.Results) Tick(10000);
        }
    }
}
