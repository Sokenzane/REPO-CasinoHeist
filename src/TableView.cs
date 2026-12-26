using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CasinoHeist
{
    [DefaultExecutionOrder(30000)]
    internal sealed partial class Casino
    {
        bool overview;
        float blend;
        Camera activeCamera;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;
        readonly WaitForEndOfFrame endFrame = new WaitForEndOfFrame();

        IEnumerator Start()
        {
            while (true)
            {
                yield return endFrame;
                RestoreView();
            }
        }
        void RestoreView()
        {
            if (activeCamera)
            {
                activeCamera.transform.SetPositionAndRotation(savedPosition, savedRotation);
                activeCamera.fieldOfView = savedFov;
            }
            activeCamera = null;
        }
        void OnDisable() => RestoreView();
        void LateUpdate()
        {
            MoveView();
            DrawHud();
        }
        void MoveView()
        {
            if (Visit == null || !down || Seat < 0 || ending || !PlayerAvatar.instance || PlayerAvatar.instance.deadSet)
            {
                blend = 0;
                RestoreView();
                return;
            }
            blend = Mathf.MoveTowards(blend, overview ? 1 : 0, Time.unscaledDeltaTime * 2.7f);
            if (blend <= 0) return;
            var cam = Camera.main;
            if (!cam) return;
            activeCamera = cam;
            savedPosition = cam.transform.position;
            savedRotation = cam.transform.rotation;
            savedFov = cam.fieldOfView;
            float t = Mathf.SmoothStep(0, 1, blend);
            // Both ends stay on the players' side. Rise before moving behind adjacent seats.
            Vector3 end = Visit.Basement + new Vector3(0, 2.38f, -2.24f);
            var position = Vector3.Lerp(savedPosition, end, t);
            position.y = Mathf.Lerp(savedPosition.y, end.y, 1 - (1 - t) * (1 - t));
            cam.transform.SetPositionAndRotation(position, Quaternion.Slerp(savedRotation, Quaternion.Euler(27.5f, 0, 0), t));
            float fov = Mathf.Max(72, Camera.HorizontalToVerticalFieldOfView(86, cam.aspect));
            cam.fieldOfView = Mathf.Lerp(savedFov, fov, t);
        }

        static string Result(Hand h) => OutcomeName(h.Result) + " " + RoundSummary.Cash((long)h.Paid - h.Stake);
        static string Faces(List<int> cards) => string.Join(" ", cards.Select(Blackjack.Label));
        static string[] ShortResult => Lang.French ? ShortResultFr : ShortResultEn;
        static readonly string[] ShortResultEn = { "-", "WIN", "LOSE", "PUSH", "BUST", "BJ", "LEFT" };
        static readonly string[] ShortResultFr = { "-", "GAGNÉ", "PERDU", "NUL", "SAUTÉ", "BJ", "PARTI" };
        static string OutcomeName(Outcome o) => !Lang.French ? o.ToString().ToUpperInvariant() : o switch
        {
            Outcome.Win => "GAGNÉ", Outcome.Lose => "PERDU", Outcome.Push => "ÉGALITÉ", Outcome.Bust => "SAUTÉ",
            Outcome.Blackjack => "BLACKJACK", Outcome.Left => "PARTI", _ => "-",
        };
        static Color Tone(long net) => net > 0 ? Hud.Good : net < 0 ? Hud.Low : Hud.Ink;

        void DrawHud()
        {
            if (Visit == null || ending || !PlayerAvatar.instance || Hud.MenuOpen || down && DevCommand.MenuOpen) { hud.Hide(); return; }
            hud.Begin(transform);
            bool panel = down && Seat >= 0 && (prompts.Guide || prompts.Cost > 0);
            if (panel) SeatPanel();
            else
            {
                if (down) TableOverlay();
                Verdict();
                Closing();
                bool tipping = Time.time < tipUntil;
                if (tipping) hud.Text(tip, 0, down && Seat >= 0 && overview ? -205 : Hud.First, Hud.Main, Hud.Low, Hud.Side.Center, 1 + .18f * Hud.Pop(tipAt));
                else if (down && Table.CanAccuse(Seat))
                    hud.Text(Lang.T($"Press {Hud.Key(ModConfig.AccuseKey.Value)} to call out the dealer", $"Appuie sur {Hud.Key(ModConfig.AccuseKey.Value)} pour dénoncer le croupier"),
                        0, overview ? -205 : Hud.First, Hud.Main, Hud.Ink, Hud.Side.Center, 1 + .18f * Hud.Pop(accuseAt));
                else if (!down || Seat < 0 || !overview) hud.Prompt(prompt, note, true);
                if (down && !Table.Window) accuseAt = Time.unscaledTime;
                if (!down) hud.Ring(hold);
            }
            hud.End();
        }

        static string LastRound => "<color=#FF8C38>" + Lang.T("No more rounds on this floor. Come back at the next shop.", "Plus de manches à cet étage. Reviens au prochain magasin.") + "</color>";
        int closedRound = -1;
        // Say it once, to everyone downstairs, when the last round of the floor ends.
        void Closing()
        {
            var s = Table;
            if (s.Left != 0 || s.Phase != Phase.Results || s.Round == closedRound || !down || Time.time < tipUntil) return;
            closedRound = s.Round;
            Tip(Lang.T("Last round played: the table is closed for this floor", "Dernière manche jouée : la table est fermée pour cet étage"), 5);
        }
        float accuseAt;
        int verdictShown = -1;
        // Announce an accusation once, to everyone at the table.
        void Verdict()
        {
            var s = Table;
            int key = s.Verdict == 0 ? -1 : s.Round * 4 + s.Verdict;
            if (key == verdictShown) return;
            verdictShown = key;
            if (key < 0 || !down) return;
            var who = Avatar(s.Seats[s.Accuser - 1].Owner);
            string name = who ? Hud.Plain(who.playerName) : Lang.T("Seat ", "Place ") + s.Accuser;
            Tip(s.Verdict == 1
                ? Lang.T($"{name} caught the dealer cheating!  {RoundSummary.Cash(s.Bonus)} bonus, swap undone",
                    $"{name} a pris le croupier en train de tricher !  Prime {RoundSummary.Cash(s.Bonus)}, échange annulé")
                : Lang.T($"The dealer was clean.  {RoundSummary.Cash(s.Bonus)} fine for {name}'s accusation",
                    $"Le croupier était honnête.  Amende {RoundSummary.Cash(s.Bonus)} pour la dénonciation de {name}"), 5);
        }

        // A seat column always means the same stool, even after its owner changes.
        void Ledger()
        {
            var s = Table;
            if (s.History.Count == 0) return;
            const float w = 372, line = 25;
            bool final = s.ShowingFinal;
            int n = s.Seats.Length;
            int rows = 2 + s.History.Count + (final ? 3 + s.Seats.Count(h => h.FinalBet > 0) : 0);
            float x = Hud.HalfWidth - w - 28;
            float y = 322;
            used.Add(new Rect(x, y - rows * line + line / 2, w, rows * line));
            void Cell(float left, float width, string value, Color color, Hud.Side side = Hud.Side.Left)
            {
                float natural = hud.Width(value, 22);
                hud.Text(value, x + left + (side == Hud.Side.Right ? width : 0), y, natural > width ? Mathf.Max(13, 22 * width / natural) : 22, color, side);
            }
            if (final)
            {
                Cell(0, w, Lang.T("Round ", "Manche ") + s.Round, Hud.Dim);
                y -= line;
                Cell(0, w, Lang.T("Dealer", "Croupier"), Hud.Ink);
                Cell(76, 180, Faces(s.Dealer), Hud.Ink);
                Cell(w - 110, 110, Blackjack.Total(s.Dealer), Hud.Ink, Hud.Side.Right);
                y -= line;
                for (int i = 0; i < n; i++)
                {
                    var h = s.Seats[i];
                    if (h.FinalBet == 0) continue;
                    Cell(0, 72, Lang.T("Seat ", "Place ") + (i + 1), Hud.Ink);
                    Cell(76, 180, Faces(h.Cards) + "   " + Blackjack.Total(h.Cards), Hud.Ink);
                    Cell(w - 110, 110, Result(h), Tone((long)h.Paid - h.Stake), Hud.Side.Right);
                    y -= line;
                }
                y -= line;
            }
            float col = (w - 108) / n;
            Cell(0, w, Lang.T("Last rounds", "Dernières manches"), Hud.Dim);
            y -= line;
            for (int i = 0; i < n; i++) Cell(43 + i * col, col, Lang.T("Seat ", "Pl. ") + (i + 1), Hud.Dim);
            Cell(w - 64, 64, Lang.T("Team", "Équipe"), Hud.Dim, Hud.Side.Right);
            foreach (var row in s.History)
            {
                y -= line;
                Cell(0, 38, "#" + row.Round, Hud.Dim);
                for (int i = 0; i < n; i++)
                {
                    var result = row.Results[i];
                    var color = result == Outcome.Empty ? Hud.Dim : result == Outcome.Push ? Hud.Ink :
                        result == Outcome.Lose || result == Outcome.Bust || result == Outcome.Left ? Hud.Low : Hud.Good;
                    Cell(43 + i * col, col - 4, ShortResult[(int)result], color);
                }
                Cell(w - 64, 64, RoundSummary.Cash(row.TeamNet), Tone(row.TeamNet), Hud.Side.Right);
            }
        }

        readonly List<Rect> used = new List<Rect>();
        const float Floor = -368;   // table labels stay above the status lines

        void FloatLabel(Camera cam, Vector3 position, string text, Color color, float size)
        {
            Vector3 p = cam.WorldToViewportPoint(position);
            if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) return;
            float half = Hud.HalfWidth;
            string[] rows = text.Split('\n');
            float w = rows.Max(t => hud.Width(t, size)) + 10, h = rows.Length * size;
            var r = new Rect((p.x * 2 - 1) * half - w / 2, (p.y - .5f) * 1080 - h / 2, w, h);
            r.x = Mathf.Clamp(r.x, -half, half - w);
            r.y = Mathf.Max(r.y, Floor);
            for (int i = 0; i < used.Count; i++)
            {
                if (!used[i].Overlaps(r)) continue;
                if (i == 0 && Table.History.Count > 0 && used[i].x - w - 4 > -half)
                    r.x = used[i].x - w - 4;
                else r.y = used[i].yMax + 2;
                i = -1;
            }
            if (r.yMax > 540) return;
            used.Add(r);
            for (int i = 0; i < rows.Length; i++)
                hud.Text(rows[i], r.center.x, r.yMax - (i + .5f) * size, size, color);
        }
        void Scores()
        {
            var cam = Camera.main;
            if (!cam) return;
            used.Clear();
            Ledger();
            const float size = Hud.Main;
            var s = Table;
            if (s.Dealer.Count > 0)
            {
                int score = Blackjack.Score(s.Dealer);
                string suffix = score > 21 ? Lang.T("  bust", "  sauté") : score == 21 && s.Dealer.Count == 2 ? "  blackjack" : "";
                FloatLabel(cam, Visit.Basement + new Vector3(0, 1.05f, .283f), Lang.T("Dealer  ", "Croupier  ") + Blackjack.Total(s.Dealer) + suffix, Hud.Ink, size);
            }
            for (int i = 0; i < s.Seats.Length; i++)
            {
                var h = s.Seats[i];
                if (h.Stake == 0 && h.Bet == 0) continue;
                float a = Layout.Angle(i, s.Seats.Length);
                var point = Visit.Basement + Layout.Spot(a);
                // Keep side-seat captions upright, just outside the steeply rotated plates.
                if (overview && i == Seat && s.Phase == Phase.Playing && i == s.Turn && Mathf.Abs(a) > .6f)
                {
                    var available = Controls.Options(s, i);
                    // FloatLabel moves collisions upward, so place the lowest plate first.
                    for (int j = 0; j < 3; j++)
                    {
                        int action = a < 0 ? Controls.Double - j : Controls.Hit + j;
                        if (!available.Contains(action)) continue;
                        var offset = new Vector3((action - Controls.Stand) * .148f, .023f, -.49f);
                        FloatLabel(cam, point + Layout.Facing(a) * offset, Controls.Names[action],
                            selected == action ? Hud.Yellow : Hud.Ink, size - 2);
                    }
                }
                if (h.Cards.Count > 0)
                {
                    string label = Blackjack.Total(h.Cards);
                    if (s.ShowingFinal) label += "\n" + Result(h);
                    else if (h.Score > 21) label += Lang.T("  bust", "  sauté");
                    else if (h.Natural) label += "  blackjack";
                    FloatLabel(cam, point + Layout.Facing(a) * new Vector3(0, .18f, .222f), label, h.Score > 21 ? Hud.Low : i == s.Turn ? Hud.Yellow : Hud.Ink, size);
                }
                if (h.Bet > 0) FloatLabel(cam, point + Vector3.up * .085f, "$" + h.Bet + "K" + (s.Phase == Phase.Betting && h.Confirmed ? Lang.T(" ready", " prêt") : ""), Hud.Ink, size - 4);
            }
        }
        /// <summary>How to play, or the warning before a bet is lost, over the darkened room.</summary>
        void SeatPanel()
        {
            string enter = Hud.Key(Lang.T("Enter", "Entrée")), escape = Hud.Key(Lang.T("Esc", "Échap"));
            if (!prompts.Guide)
            {
                hud.Veil(new Color(0, 0, 0, .55f));
                hud.Text(Lang.T($"Leave the table and lose your ${prompts.Cost}K bet?", $"Quitter la table et perdre ta mise de ${prompts.Cost}K ?"), 0, 20, 34, Hud.Low);
                hud.Text(Lang.T($"{enter} leave    {escape} stay", $"{enter} partir    {escape} rester"), 0, -20, Hud.Main, Hud.Ink);
                return;
            }
            hud.Veil(new Color(0, 0, 0, .72f));
            float y = 212;
            void Row(string text, float gap, Color color, float size = 26) { hud.Text(text, 0, y, size, color); y -= gap; }
            string One(int i) => Hud.Key(i.ToString());
            Row(Lang.T("How to play", "Comment jouer"), 58, Hud.Ink, 44);
            Row(Lang.T("Get closer to 21 than the dealer without going over.", "Approche-toi plus de 21 que le croupier, sans dépasser."), 32, Hud.Ink);
            Row(Lang.T("You bet the team's shop money, and the dealer may cheat.", "Tu mises l'argent de l'équipe, et le croupier peut tricher."), 32, Hud.Low);
            string g = Hud.Key(ModConfig.AccuseKey.Value);
            Row(Lang.T($"If he sneezes or pulls a magic trick, {g} calls him out. Right: bonus. Wrong: fine.", $"S'il éternue ou fait un tour de magie, {g} le dénonce. Vu juste : prime. Erreur : amende."), 54, Hud.Ink);
            Row(Lang.T($"{One(1)} to {One(5)} pick a chip, then {enter} to confirm your bet", $"{One(1)} à {One(5)} pour choisir un jeton, puis {enter} pour valider ta mise"), 32, Hud.Ink);
            Row(Lang.T($"{One(1)} hit: draw a card", $"{One(1)} carte : en tirer une"), 32, Hud.Ink);
            Row(Lang.T($"{One(2)} stand: keep your total", $"{One(2)} rester : garder ton total"), 32, Hud.Ink);
            Row(Lang.T($"{One(3)} double: bet again and draw one last card", $"{One(3)} doubler : remiser et tirer une dernière carte"), 54, Hud.Ink);
            string help = Hud.Key(ModConfig.HelpKey.Value);
            Row(Lang.T($"{enter} close    {help} open this again", $"{enter} fermer    {help} revoir cette aide"), 32, Hud.Ink, Hud.Small);
        }

        void TableOverlay()
        {
            Scores();
            int me = Seat;
            var s = Table;
            var mine = me < 0 ? null : s.Seats[me];
            bool betting = s.Phase == Phase.Betting, urgent = false;
            int free = s.Money - (betting ? s.Seats.Sum(h => h.Bet) : 0);
            string title = "", keys = "";
            var tone = Hud.Ink;
            if (s.Phase == Phase.Dealing) title = Lang.T("Dealing", "Distribution");
            if (s.Phase == Phase.Reveal || s.Phase == Phase.Dealer) title = Lang.T("Dealer's turn", "Au croupier");
            if (betting)
            {
                title = s.Left == 0 ? Lang.T("Table closed", "Table fermée") : $"{Lang.T("Ready", "Prêts")} {s.Seats.Count(h => h.Confirmed)} / {s.Seats.Count(h => h.Owner != 0)}";
                if (s.Seconds > 0) { title += "    " + Mathf.CeilToInt(s.Seconds) + " s"; urgent = s.Seconds <= 5; }
                if (s.Left != 0 && mine != null)
                    keys = mine.Confirmed ? Lang.T("Bet locked, waiting for the others", "Mise verrouillée, on attend les autres") :
                        $"{Hud.Key("1")} $1K  {Hud.Key("2")} $2K  {Hud.Key("3")} $5K  {Hud.Key("4")} $10K  {Hud.Key("5")} " + Lang.T("all-in", "tapis") +
                        (overview ? "" : "  " + Hud.Key(Lang.T("Enter", "Entrée")) + Lang.T(" confirm", " valider"));
            }
            if (s.Turn >= 0)
            {
                bool my = me == s.Turn;
                var player = Avatar(s.Seats[s.Turn].Owner);
                title = (my ? Lang.T("Your turn", "À toi") : player ? Hud.Plain(player.playerName) + Lang.T(" plays", " joue") : Lang.T("Seat ", "Place ") + (s.Turn + 1)) + "    " + Mathf.CeilToInt(s.Seconds) + " s";
                urgent = my && s.Seconds <= 5;
                if (my)
                {
                    tone = Hud.Yellow;
                    keys = $"{Hud.Key("1")} " + Lang.T("hit", "carte") + $"  {Hud.Key("2")} " + Lang.T("stand", "rester") +
                        (!mine.AllIn && mine.Cards.Count == 2 && s.Money >= mine.Bet ? $"  {Hud.Key("3")} " + Lang.T("double", "doubler") : "");
                }
            }
            if (s.Phase == Phase.Results)
            {
                long net = s.History[0].TeamNet;
                title = Lang.T("Round ", "Manche ") + s.Round + "    " + RoundSummary.Cash(net) + Lang.T(" for the team", " pour l'équipe");
                tone = Tone(net);
                if (s.Left == 0)
                {
                    title += Lang.T("    Table closed", "    Table fermée");
                    if (mine != null) keys = LastRound;
                }
                else if (mine != null) keys = Lang.T($"{Hud.Key("1")} to {Hud.Key("5")} pick a chip for the next round", $"{Hud.Key("1")} à {Hud.Key("5")} pour choisir un jeton et rejouer");
            }
            if (betting && s.Left == 0 && mine != null) keys = LastRound;
            float y = me < 0 ? -446 : keys == "" ? -418 : -390;
            hud.Text(title, 0, y, Hud.Main, urgent ? Hud.Low : tone);
            string balance = (mine != null && s.Phase != Phase.Results ? Lang.T("Bet $", "Mise $") + mine.Bet + "K    " : "") + Lang.T("Free $", "Libre $") + Mathf.Max(0, free) + "K" +
                (s.Left < 0 ? "" : s.Left == 1 ? Lang.T("    <color=#FF8C38>last round</color>", "    <color=#FF8C38>dernière manche</color>") : "    " + s.Left + Lang.T(" rounds left", " manches restantes")) + (s.Half ? Lang.T("    +$500 held", "    +$500 en attente") : "");
            hud.Text(balance, 0, y - 28, Hud.Small, Hud.Ink);
            if (me < 0) return;
            bool sideCaption = me == s.Turn && s.Phase == Phase.Playing && selected >= Controls.Hit &&
                selected <= Controls.Double && Mathf.Abs(Layout.Angle(me, s.Seats.Length)) > .6f;
            if (overview && !sideCaption && selected >= 0 && set != null && set.HasHighlight)
            {
                var cam = Camera.main;
                if (cam)
                {
                    var p = cam.WorldToViewportPoint(set.HighlightPoint);
                    float left = Mathf.Clamp((p.x * 2 - 1) * Hud.HalfWidth, 60 - Hud.HalfWidth, Hud.HalfWidth - 60);
                    hud.Text(Controls.Names[selected], left, Mathf.Clamp((p.y - .5f) * 1080 + 29, Floor + 14, 520), Hud.Small, Hud.Yellow);
                }
            }
            if (keys != "") hud.Text(keys, 0, y - 56, Hud.Small, Hud.Ink);
            hud.Text((overview ? prompt : Hud.Interact + Lang.T(" leave", " partir")) + "    " + Hud.Key(ModConfig.CameraKey.Value) + (overview ? Lang.T(" first person", " 1re personne") : Lang.T(" table view", " vue table")) +
                "    " + Hud.Key(ModConfig.HelpKey.Value) + Lang.T(" help", " aide"), 0, keys == "" ? y - 56 : y - 84, Hud.Note, Hud.Dim);
        }
    }
}
