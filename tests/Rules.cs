using System;
using System.Linq;
using CasinoHeist;
using static CasinoHeist.Move;

int money = 20, count = 0;
// Report any failure on the console and exit with code 1, so no Windows crash dialog pops up
// (over the game) and the caller sees the failure in its output.
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    Console.Error.WriteLine("FAILED: " + e.ExceptionObject);
    Environment.Exit(1);
};
void Check(bool ok)
{
    count++;
    if (ok) return;
    Console.Error.WriteLine($"FAILED: check {count}\n{Environment.StackTrace}");
    Environment.Exit(1);
}
Blackjack Game(int n = 1, int limit = 0, int timeout = 0)
{
    var t = new Blackjack(n, limit, timeout, 20, 0, true, () => money, x => money = x, new Random(162));
    for (int i = 1; i <= n; i++) Check(t.Act(i, Sit, i - 1));
    return t;
}
void Stack(Blackjack t, params int[] cards)
{
    t.Shoe.InsertRange(0, cards);
    foreach (var h in t.State.Seats.Where(h => h.Bet > 0)) Check(t.Act(h.Owner, Confirm, h.Bet));
    while (t.State.Phase == Phase.Dealing) t.Tick(1);
}
Check(Blackjack.Score(new[] { 0, 13, 8 }) == 21);
var g = Game(3, 1);
Check(g.Shoe.GroupBy(x => x).Count(x => x.Count() == 6) == 52);
Check(!g.Act(4, Bet, 2) && !g.Act(2, Bet, 3) && !g.Act(1, Sit, 1));
Check(g.Act(1, Bet, 10) && g.Act(2, Bet, -1) && !g.Act(3, Bet, 1));
Check(g.Act(1, Bet, 5) && !g.Act(3, Bet, -1));
Check(money == 20);
Check(g.Act(3, Leave));
Stack(g, 9, 7, 9, 6, 8, 7);
Check(money == 5 && g.State.Dealer[1] == -1 && !g.Act(2, Hit));
var copy = Wire.Read(Wire.Pack(g.State));
Check(copy.Dealer.SequenceEqual(new[] { 9, -1 }) && copy.Seats[1].AllIn && copy.Turn == 0 && copy.Left == 0);
try { Wire.Read(Wire.Pack(copy).Take(12).ToArray()); Check(false); }
catch (System.IO.EndOfStreamException) { Check(true); }
Check(g.Disconnect(1) && g.State.Turn == 1 && !g.Act(2, Move.Double));
g.Tick(21);
Check(g.State.Phase == Phase.Reveal);
g.Finish();
Check(money == 5 && g.State.Left == 0);
g.Tick(6);
Check(!g.Act(2, Bet, 1));
Check(g.State.Phase == Phase.Results && g.State.History.Single().TeamNet == -15);
Check(g.State.History[0].Results.SequenceEqual(new[] { Outcome.Lose, Outcome.Lose, Outcome.Empty }));
money = 10;
g = Game();
for (int i = 0; i < 2; i++)
{
    Check(g.Act(1, Bet, 1));
    Stack(g, 0, 9, 12, 8);
    g.Finish();
    g.Tick(6);
}
Check(money == 13 && !g.State.Half);
Check(g.State.History.All(row => row.Results[0] == Outcome.Blackjack));
Check(g.State.History.Select(row => row.TeamNet).SequenceEqual(new long[] { 2, 1 }));
Check(g.Act(1, Bet, 2));
Stack(g, 9, 0, 8, 9);
Check(g.State.Phase == Phase.Reveal);
g.Finish();
Check(money == 11);
g.Tick(6);
Check(g.Act(1, Bet, 5));
Stack(g, 4, 0, 5, 5, 9);
Check(g.Act(1, Move.Double) && money == 1);
g.Finish();
Check(money == 21 && g.State.Dealer.Count == 2);
g.Tick(6);
Check(g.Act(1, Bet, 10));
money = 4;
Check(g.Act(1, Confirm, g.State.Seats[0].Bet));
Check(money == 4 && g.State.Seats[0].Bet == 0 && g.State.Phase == Phase.Betting);
Check(g.Act(1, Bet, 2));
g.ForceCheat = true;
Stack(g, 9, 9, 7, 6, 8);
Check(g.Act(1, Stand) && g.State.Tell && g.State.Dealer[1] == -1);
g.Finish();
Check(money == 2 && g.State.Dealer[1] == 8);
g.Tick(6);
Check(g.Act(1, Bet, 2));
Stack(g, 9, 9, 7, 7);
g.Finish();
Check(money == 2);
g.Tick(6);
Check(g.Act(1, Bet, 1));
Stack(g, 9, 9, 8, 7, 5);
Check(g.Act(1, Hit));
g.Finish();
Check(money == 1);
Check(g.State.History[0].Results[0] == Outcome.Bust && g.State.History[0].TeamNet == -1);
g = Game();
Check(g.Act(1, Bet, 1));
g.Shoe.RemoveRange(0, 235);
g.Forced = 51;
Check(g.Act(1, Confirm, g.State.Seats[0].Bet));
g.Tick(1);
Check(g.State.Seats[0].Cards.Single() == 51 && g.Shoe.Count == 311);
g.Finish();
money = 5;
g = Game(2);
Check(g.Act(1, Bet, 2) && g.Act(2, Bet, 2));
Stack(g, 4, 0, 9, 5, 12, 8);
Check(!g.Act(1, Move.Double) && money == 1);
Check(g.Act(1, Stand));
g.Finish();
Check(money == 6 && g.State.Seats[1].Paid == 5);
g.Tick(6);
Check(g.Act(2, Bet, 1) && g.Act(2, Leave));
g.Tick(13);
Check(g.State.Phase == Phase.Betting && g.State.Seconds == 0 && money == 6);
g = Game();
Check(g.Act(1, Bet, 2));
Stack(g, 0, 0, 9, 10);
g.Finish();
Check(money == 6 && g.State.Seats[0].Paid == 2);
Check(g.State.History[0].Results[0] == Outcome.Push && g.State.History[0].TeamNet == 0);
g = Game(3);
Check(g.Act(3, Leave) && g.Act(1, Bet, 2) && g.Act(1, Confirm, 2));
Check(!g.Act(1, Bet, 1) && !g.Act(2, Confirm, 0));
Check(Wire.Read(Wire.Pack(g.State)).Seats[0].Confirmed);
g.Tick(600);
Check(g.State.Phase == Phase.Betting && g.Act(3, Sit, 2));
Check(g.Act(2, Bet, 1) && g.Act(2, Confirm, 1) && g.State.Phase == Phase.Betting);
Check(g.Act(3, Leave) && money == 3);
money = 10;
foreach (int timeout in new[] { 0, 120 })
{
    g = Game(2, 0, timeout);
    Check(!g.ForceDeal() && g.Act(1, Bet, 1) && g.Act(2, Bet, 2) && g.Act(1, Confirm, 1));
    int balance = money;
    g.Tick(119);
    Check(g.State.Phase == Phase.Betting);
    if (timeout == 0) Check(g.ForceDeal()); else g.Tick(2);
    Check(g.State.Phase == Phase.Dealing && money == balance - 1 && g.State.Seats[1].Bet == 0);
}
Check(Blackjack.Total(new() { 0, 5 }) == "7/17" && Blackjack.Total(new() { 9, -1 }) == "10");
money = 10;
g = Game(2);
Check(g.Act(2, Leave) && g.Act(1, Bet, 2));
Stack(g, 9, 9, 8, 7);
g.Finish();
var settled = Wire.Pack(g.State);
g.Tick(7200);
Check(!g.Act(1, Bet, 99) && !g.Act(1, Confirm, 2) && !g.ForceDeal());
Check(settled.SequenceEqual(Wire.Pack(g.State)));
Check(g.Act(1, Leave) && g.Act(4, Sit, 0));
var guest = Wire.Read(Wire.Pack(g.State));
Check(guest.Phase == Phase.Results && guest.Seats[0].Cards.SequenceEqual(new[] { 9, 8 }) &&
      guest.Dealer.SequenceEqual(new[] { 9, 7 }) && guest.Seats[0].Paid == 4);
Check(guest.History.Single().Results.SequenceEqual(new[] { Outcome.Win, Outcome.Empty }) && guest.History[0].TeamNet == 2);
money = 1;
Check(!g.Act(4, Bet, 2) && g.State.Phase == Phase.Results);
Check(g.Act(4, Bet, -1) && g.State.Seats[0].Bet == 1 && g.State.Dealer.Count == 2 &&
      g.State.Seats[0].Cards.Count == 2 && g.State.History.Count == 1);
Check(g.Act(4, Leave));
g.Tick(600);
var empty = Wire.Read(Wire.Pack(g.State));
Check(empty.Seats.All(h => h.Owner == 0 && h.Bet == 0) && empty.ShowingFinal && empty.Seats[0].FinalBet == 2);
Check(empty.Seats[0].Result == Outcome.Win && empty.Seats[0].Paid == 4 && empty.Dealer.Count == 2);
Check(g.Act(6, Sit, 1) && g.Act(6, Bet, 1) && g.Act(6, Confirm, 1));
Check(!g.State.ShowingFinal && g.State.Seats[0].Cards.Count == 0 && g.State.Dealer.Count == 0);
Check(Game().State.History.Count == 0);
money = 0;
var broke = Game();
var choices = Controls.Options(broke.State, 0);
int remembered = 3;
Check(choices.SequenceEqual(new[] { 0, 1, 2, 3, 4, 9 }));
Check(Controls.Select(choices, Controls.Leave, 0, -1, ref remembered) == 3);
for (int chip = 0; chip < 5; chip++)
    Check(!Controls.Affordable(broke.State, 0, chip) && !broke.Act(1, Bet, Blackjack.Chips[chip]));
money = 7;
var menu = Game(2);
var options = Controls.Options(menu.State, 0);
Check(options.SequenceEqual(new[] { 0, 1, 2, 3, 4, 9 }) && !Controls.Affordable(menu.State, 0, 3));
options = new() { 0, 1, 2, 4, 9 }; // grid cases below with an unreachable chip
int column = 0;
int Grid(int current, int x, int y) => Controls.Select(options, current, x, y, ref column);
Check(Grid(0, -1, 0) == 0 && Grid(4, 1, 0) == 4);
Check(Grid(2, 1, 0) == 4 && Grid(4, -1, 0) == 2);
Check(Grid(2, 0, -1) == 2); // No stake, no Confirm.
Check(Grid(2, 0, 1) == 9 && Grid(9, -1, 0) == 9 && Grid(9, 0, -1) == 2);
options = new() { 0, 1, 2, 3, 4, 5, 9 };
for (int chip = 0; chip < 5; chip++)
{
    Check(Grid(chip, 0, 1) == 9 && Grid(9, 0, 1) == 9 && Grid(9, 0, -1) == chip);
    Check(Grid(chip, 0, -1) == 5 && Grid(5, 1, 0) == 5 && Grid(5, 0, 1) == chip);
}
Check(Grid(3, 0, 1) == 9);
options = new() { 0, 1, 9 };
Check(Grid(9, 0, -1) == 1);
options = new() { 5, 9 };
Check(Grid(5, 0, 1) == 9 && Grid(9, 0, -1) == 5);
options = new() { 9 };
Check(Grid(6, 0, -1) == 9 && Grid(9, 1, 0) == 9);
options = new() { 6, 7, 8, 9 };
Check(Grid(6, -1, 0) == 6 && Grid(6, 1, 0) == 7 && Grid(7, 1, 0) == 8);
Check(Grid(8, 0, 1) == 9 && Grid(9, 0, -1) == 8);
options.Remove(8);
Check(Grid(7, 1, 0) == 7 && Grid(7, 0, -1) == 7);
Check(Grid(7, 0, 1) == 9 && Grid(9, 0, -1) == 7);
Check(menu.Act(1, Bet, 5) && Controls.Options(menu.State, 0).Contains(Controls.Confirm));
Check(Controls.Options(menu.State, 1).SequenceEqual(new[] { 0, 1, 2, 3, 4, 9 }));
Check(Controls.Affordable(menu.State, 1, 1) && !Controls.Affordable(menu.State, 1, 3));
Check(menu.Act(1, Confirm, 5) && Controls.Options(menu.State, 0).SequenceEqual(new[] { 9 }));
Check(menu.Act(2, Bet, 2));
StackForMenu();
void StackForMenu()
{
    menu.Shoe.InsertRange(0, new[] { 4, 5, 9, 4, 5, 7 });
    Check(menu.Act(2, Confirm, 2));
    while (menu.State.Phase == Phase.Dealing) menu.Tick(1);
    Check(Controls.Options(menu.State, 0).SequenceEqual(new[] { 6, 7, 9 }));
    menu.Grant(10);
    Check(Controls.Options(menu.State, 0).SequenceEqual(new[] { 6, 7, 8, 9 }));
    Check(Controls.Options(menu.State, 1).SequenceEqual(new[] { 9 }));
}
foreach (var m in new[] { Bet, Confirm, Hit, Stand, Move.Double, Leave })
    Check(Controls.Speech(m, 5, false) != null && Controls.Speech(m, 5, true) != null);
Check(Controls.Speech(Bet, -1, true) == "All in!" && Controls.Speech(Sit, 0, true) == null);
settled[settled.Length - 1] = 255;
try { Wire.Read(settled); Check(false); } catch (System.IO.InvalidDataException) { Check(true); }
var dialogs = new SeatPrompts();
dialogs.Sit(HelpMode.FirstTimeEachSession);
Check(dialogs.Guide);
dialogs.Reset();
dialogs.Sit(HelpMode.FirstTimeEachSession);
Check(!dialogs.Guide);
dialogs.Sit(HelpMode.Always);
Check(dialogs.Guide);
dialogs.Sit(HelpMode.Never);
Check(!dialogs.Guide && dialogs.Leave(0, 0));
Check(!dialogs.Leave(5, 1) && dialogs.Cost == 5 && dialogs.Leave(5, 4.9f));
Check(!dialogs.Leave(2, 6) && !dialogs.Leave(2, 10) && !dialogs.Leave(4, 11));
dialogs.Reset();
Check(!dialogs.Leave(4, 12));
dialogs.Update(0, 13);
Check(dialogs.Cost == 0);

money = 20;
g = Game(2);
Check(g.Act(1, Bet, 5) && g.Act(1, Leave) && money == 20);
Check(g.Act(1, Sit, 0) && g.Act(1, Bet, 5) && g.Act(1, Confirm, 5));
Check(!g.Act(1, Leave) && !g.Act(1, Leave, 2) && money == 20);
Check(g.Act(1, Leave, 5) && money == 15 && !g.Act(1, Leave, 5));
Check(g.State.Phase == Phase.Betting && g.State.Seconds == 0 && g.State.Find(1) < 0);
Check(g.Act(2, Bet, 1) && g.Act(2, Confirm, 1) && money == 14);
Check(g.Act(2, Leave, 1) && g.State.Phase == Phase.Dealing);
g.Finish();
Check(money == 14 && g.State.History.Single().Results[1] == Outcome.Left);
Check(g.Act(1, Sit, 0) && g.Act(1, Bet, 2));
Stack(g, 9, 9, 8, 6); // 19 beats 17 unless forfeited.
Check(g.State.Turn == 0 && g.Act(1, Leave, 2) && g.State.Turn == -1);
g.Finish();
var left = Wire.Read(Wire.Pack(g.State));
Check(money == 12 && left.History[0].TeamNet == -2 && left.History[0].Results[0] == Outcome.Left);
Check(left.Seats[0].Result == Outcome.Left && left.Seats[0].Paid == 0);
Check(g.Act(1, Sit, 0) && g.Act(1, Bet, 2));
Stack(g, 9, 9, 8, 6);
Check(g.Disconnect(1));
g.Finish();
Check(g.State.Seats[0].Result == Outcome.Win && money == 14);
g = Game(2);
Check(g.Act(1, Bet, 2) && g.Act(2, Bet, 1));
Stack(g, 4, 9, 9, 5, 8, 6, 9);
Check(g.Act(1, Move.Double) && g.State.Turn == 1 && g.State.LeaveCost(0) == 4);
Check(!g.Act(1, Leave, 2) && g.Act(1, Leave, 4) && g.State.Turn == 1);
Check(Wire.Read(Wire.Pack(g.State)).Seats[0].Forfeited);
Check(g.Act(2, Stand));
g.Finish();
Check(money == 11 && g.State.History.Single().TeamNet == -3);
Check(g.State.LeaveCost(1) == 0 && g.Act(2, Leave) && money == 11);
g = Game(2);
Check(g.Act(1, Bet, 1) && g.Act(1, Confirm, 1) && g.Act(2, Leave));
Check(g.State.Phase == Phase.Dealing && money == 10);
g.Finish();
// Removing the final confirmed reservation disarms the timeout. A
// replacement at the same stool must not inherit the forfeited bet.
money = 12;
g = Game(2, 0, 5);
Check(g.Act(1, Bet, -1) && g.Act(1, Confirm, 12) && g.State.Seconds == 5);
Check(g.Act(1, Leave, 12) && money == 0 && g.State.Seconds == 0);
g.Tick(30);
Check(g.State.Phase == Phase.Betting && g.State.Round == 0 && g.Act(3, Sit, 0));
Check(!g.State.Seats[0].Confirmed && g.State.Seats[0].Bet == 0);
Check(g.Act(2, Leave) && g.Act(3, Leave) && !g.ForceDeal());
money = 10;
g = Game(2);
Check(g.Act(1, Bet, 5) && g.Act(1, Confirm, 5) && g.Disconnect(1) && money == 10);
Check(g.Act(2, Bet, 5));
Stack(g, 9, 9, 8, 6);
Check(g.Act(2, Leave, 5) && g.State.Phase == Phase.Reveal);
g.Finish();
Check(money == 5 && g.State.History.Single().Results[1] == Outcome.Left);
var random = new Random(91);
for (int seats = 1; seats <= 6; seats++)
{
    money = 1000;
    g = Game(seats);
    for (int r = 0; r < 500; r++)
    {
        money = 1000;
        for (int i = 1; i <= seats; i++) Check(g.Act(i, Bet, 2));
        for (int i = 1; i <= seats; i++) Check(g.Act(i, Confirm, 2));
        Check(money == 1000 - 2 * seats);
        g.ForceCheat = random.Next(2) == 0;
        for (int i = 0; i < 100 && g.State.Phase != Phase.Results; i++)
        {
            var packet = Wire.Pack(g.State);
            var view = Wire.Read(packet);
            Check(packet.SequenceEqual(Wire.Pack(view)));
            if (view.Phase == Phase.Playing)
            {
                Check(view.Dealer[1] == -1);
                int who = g.State.Turn + 1;
                if (!g.Act(who, (Move)random.Next((int)Hit, (int)Move.Double + 1))) g.Act(who, Stand);
            }
            else g.Tick(2);
        }
        Check(g.State.Phase == Phase.Results && Blackjack.Score(g.State.Dealer) >= 17);
        Check(money == 1000 + g.State.Seats.Sum(h => h.Paid - h.Bet));
        g.Tick(600);
        var summary = Wire.Read(Wire.Pack(g.State));
        Check(summary.Phase == Phase.Results && summary.History.Count == Math.Min(5, r + 1));
        Check(summary.History.Select(h => h.Round).SequenceEqual(Enumerable.Range(0, summary.History.Count).Select(i => r + 1 - i)));
        Check(summary.History[0].TeamNet == money - 1000 && summary.History[0].Results.SequenceEqual(summary.Seats.Select(h => h.Result)));
        Check(Wire.Pack(summary).Length <= 1024);
    }
}
// Diversions and accusations.
Blackjack Accusing(int n, int cheat = 0, int bluff = 0, int seed = 162)
{
    var t = new Blackjack(n, 0, 0, 20, cheat, true, () => money, x => money = x, new Random(seed), bluff, true, 1, 1);
    for (int i = 1; i <= n; i++) Check(t.Act(i, Sit, i - 1));
    return t;
}
Check(Controls.Speech(Accuse, 0, false) != null && Controls.Speech(Accuse, 0, true) != null);
// A caught cheat: the swap is undone, the house pays a bonus, and he plays straight for the visit.
money = 20;
g = Accusing(2);
Check(g.Act(1, Bet, 2) && g.Act(2, Bet, 1));
g.ForceCheat = true;
Stack(g, 9, 9, 9, 7, 6, 2, 8);
Check(g.State.Turn == 0 && g.Act(1, Stand) && g.Act(2, Stand));
Check(g.State.Phase == Phase.Reveal && g.State.Diverted && g.State.Tell && !g.State.Window && g.State.Seconds == 3.4f);
Check(!g.State.CanAccuse(0) && !g.Act(1, Accuse));
g.Tick(3.5f);
Check(g.State.Phase == Phase.Dealer && g.State.Window && g.State.CanAccuse(0) && g.State.CanAccuse(1));
var mid = Wire.Read(Wire.Pack(g.State));
Check(mid.Window && mid.Diverted && mid.Tell && mid.Accuser == 0);
Check(!g.Act(3, Accuse) && g.Act(2, Accuse) && !g.Act(1, Accuse) && g.State.Accuser == 2);
g.Finish();
Check(g.State.Verdict == 1 && g.Caught && g.State.Bonus == 1 && !g.State.Window);
Check(g.State.Dealer.SequenceEqual(new[] { 9, 2, 8 }) && g.State.Seats[0].Paid == 4 && g.State.Seats[1].Paid == 2);
Check(money == 20 - 3 + 6 + 1 && g.State.History[0].TeamNet == 4);
Check(g.State.History[0].Results.SequenceEqual(new[] { Outcome.Win, Outcome.Win }));
var judged = Wire.Read(Wire.Pack(g.State));
Check(judged.Verdict == 1 && judged.Accuser == 2 && judged.Bonus == 1);
Check(g.Act(2, Leave));
for (int r = 0; r < 30; r++)
{
    Check(g.Act(1, Bet, 1));
    g.ForceCheat = true;
    g.ForceBluff = true;
    Stack(g, 9, 9, 9, 7, 6, 2, 8);
    while (g.State.Phase == Phase.Playing) g.Act(g.State.Turn + 1, Stand);
    g.Finish();
    Check(!g.State.Diverted && !g.State.Tell && g.State.Verdict == 0);
    g.Tick(10);
}
// A bluff: no swap, the accuser's team pays a fine of one bet.
money = 20;
g = Accusing(2);
Check(g.Act(1, Bet, 5) && g.Act(2, Bet, 1));
g.ForceBluff = true;
Stack(g, 9, 9, 9, 7, 6, 2, 8);
Check(g.Act(1, Stand) && g.Act(2, Stand) && g.State.Diverted && !g.State.Tell);
g.Finish();
Check(g.State.Phase == Phase.Results && g.State.Window && g.State.Seconds == View.AccuseAfterResults);
int before = money;
Check(g.Act(1, Accuse) && g.State.Verdict == 2 && g.State.Bonus == -5 && money == before - 5);
Check(!g.Caught && !g.Act(2, Accuse) && g.State.History[0].TeamNet == 12 - 6 - 5);
// The window shuts 5 s after the results, and a new bet shuts it too.
money = 20;
g = Accusing(1);
Check(g.Act(1, Bet, 2));
g.ForceBluff = true;
Stack(g, 9, 9, 9, 7, 6);
Check(g.Act(1, Stand));
g.Finish();
Check(g.State.CanAccuse(0));
g.Tick(4.9f);
Check(g.State.Window);
g.Tick(.2f);
Check(!g.State.Window && !g.Act(1, Accuse) && g.State.Verdict == 0);
Check(g.Act(1, Bet, 1));
g.ForceBluff = true;
Stack(g, 9, 9, 9, 7, 6);
Check(g.Act(1, Stand));
g.Finish();
Check(g.State.Window && g.Act(1, Bet, 1) && !g.State.Window && g.State.Seconds == 0 && !g.Act(1, Accuse));
// Only a seated player with a stake this round, not one who walked away from it.
money = 20;
g = Accusing(3);
Check(g.Act(1, Bet, 2) && g.Act(2, Bet, 2));
g.ForceBluff = true;
Stack(g, 9, 9, 9, 7, 6, 2, 8, 3);
Check(g.ForceDeal());
while (g.State.Phase == Phase.Dealing) g.Tick(1);
Check(g.Act(1, Leave, 2) && g.Act(2, Stand));
g.Tick(3.5f);
Check(g.State.Window && !g.State.CanAccuse(0) && !g.State.CanAccuse(2) && !g.Act(3, Accuse) && g.State.CanAccuse(1));
// The fine is at least $1K and never more than the team has.
money = 3;
g = Accusing(1);
Check(g.Act(1, Bet, -1));
g.ForceBluff = true;
Stack(g, 9, 9, 3, 7, 6, 8);
Check(g.Act(1, Stand));
g.Finish();
Check(money == 0 && g.State.Window && g.Act(1, Accuse) && money == 0 && g.State.Bonus == 0 && g.State.Verdict == 2);
// No accusations without the setting.
money = 20;
g = Game();
Check(g.Act(1, Bet, 2));
g.ForceBluff = true;
Stack(g, 9, 9, 9, 7, 6);
Check(g.Act(1, Stand) && g.State.Diverted);
g.Finish();
Check(!g.State.Window && !g.Act(1, Accuse));
// A broken verdict or accuser is refused on the wire.
var bad = Wire.Read(Wire.Pack(judged));
bad.Verdict = 3;
try { Wire.Read(Wire.Pack(bad)); Check(false); } catch (System.IO.InvalidDataException) { Check(true); }
bad.Verdict = 1; bad.Accuser = 9;
try { Wire.Read(Wire.Pack(bad)); Check(false); } catch (System.IO.InvalidDataException) { Check(true); }
// Rare by default: real swaps keep their old rate, bluffs add about 3 % of rounds.
int Rate(int bluff, out int swaps, out int shows)
{
    var t = Accusing(1, 5, bluff, 7);
    swaps = shows = 0;
    int rounds = 0;
    for (; rounds < 40000; rounds++)
    {
        money = 1000;
        Check(t.Act(1, Bet, 2) && t.Act(1, Confirm, 2));
        while (t.State.Phase != Phase.Results)
        {
            if (t.State.Phase == Phase.Playing) t.Act(1, Blackjack.Score(t.State.Seats[0].Cards) < 15 ? Hit : Stand);
            else t.Tick(10);
        }
        Check(!t.State.Tell || t.State.Diverted);
        if (t.State.Tell) swaps++;
        if (t.State.Diverted) shows++;
        t.Tick(10);
    }
    return rounds;
}
int total = Rate(3, out int realSwaps, out int diversions);
Rate(0, out int plainSwaps, out int plainShows);
Check(plainShows == plainSwaps && diversions < total * .08 && diversions > realSwaps);
Check(Math.Abs(realSwaps - plainSwaps) < total * .006 && realSwaps < total * .05);
Console.WriteLine($"Diversions {100.0 * diversions / total:0.0} % of rounds, real swaps {100.0 * realSwaps / total:0.0} % (without bluffs {100.0 * plainSwaps / total:0.0} %).");
Console.WriteLine($"{count} checks passed, including 3000 rounds.");
