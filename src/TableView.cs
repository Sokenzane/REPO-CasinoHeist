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
        static readonly Color Mint = new Color(.53f, .94f, .74f), Coral = new Color(1, .58f, .45f);
        static Color Tone(long net) => net > 0 ? Mint : net < 0 ? Coral : Color.white;

        // A seat column always means the same stool, even after its owner changes.
        void Ledger()
        {
            var s = Table;
            if (s.History.Count == 0) return;
            bool final = s.ShowingFinal;
            float w = Mathf.Clamp(Screen.width * .245f, 320, 416);
            float line = Mathf.Clamp(Screen.height * .022f, 16, 24);
            int n = s.Seats.Length;
            int rows = 2 + s.History.Count + (final ? 3 + s.Seats.Count(h => h.FinalBet > 0) : 0);
            float height = rows * line + 14;
            float x = Screen.width - w - 12;
            float y = Mathf.Max(6, Mathf.Min(Screen.height * .19f, Screen.height * .83f - height));
            Panel(x, y, w, height);
            used.Add(new Rect(x, y, w, height));
            y += 7;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = false, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset() };
            void Cell(float left, float width, string value, Color color, bool bold = false)
            {
                style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                style.fontSize = Mathf.RoundToInt(line * .73f);
                float natural = style.CalcSize(new GUIContent(value)).x;
                if (natural > width) style.fontSize = Mathf.Max(8, Mathf.FloorToInt(style.fontSize * width / natural));
                style.normal.textColor = color;
                GUI.Label(new Rect(x + left, y, width, line), value, style);
            }
            if (final)
            {
                Cell(10, w - 20, Lang.T("ROUND ", "MANCHE ") + s.Round + Lang.T("    /    FINAL HANDS", "    /    MAINS FINALES"), Gold, true);
                y += line;
                Cell(10, w - 20, Lang.T("Dealer    ", "Croupier    ") + Faces(s.Dealer) + "    /    " + Blackjack.Total(s.Dealer), Color.white, true);
                y += line;
                for (int i = 0; i < n; i++)
                {
                    var h = s.Seats[i];
                    if (h.FinalBet == 0) continue;
                    Cell(10, w * .55f - 14, $"{Lang.T("S", "P")}{i + 1}    " + Faces(h.Cards) + "   /   " + Blackjack.Total(h.Cards), Color.white);
                    Cell(w * .55f, w * .45f - 7, Result(h), Tone((long)h.Paid - h.Stake), true);
                    y += line;
                }
                y += line;
            }
            Cell(10, w - 20, Lang.T("LAST FIVE    /    BY SEAT", "CINQ DERNIÈRES    /    PAR PLACE"), Gold, true);
            y += line;
            float col = (w - 108) / n;
            Cell(10, 34, Lang.T("Rnd", "Man."), Gold);
            for (int i = 0; i < n; i++) Cell(43 + i * col, col, Lang.T("S", "P") + (i + 1), Gold);
            Cell(w - 64, 60, Lang.T("Team", "Équipe"), Gold);
            foreach (var row in s.History)
            {
                y += line;
                Cell(10, 32, "#" + row.Round, Color.white);
                for (int i = 0; i < n; i++)
                {
                    var result = row.Results[i];
                    var color = result == Outcome.Empty ? Color.gray : result == Outcome.Push ? Color.white :
                        result == Outcome.Lose || result == Outcome.Bust || result == Outcome.Left ? Coral : Mint;
                    Cell(43 + i * col, col - 2, ShortResult[(int)result], color);
                }
                Cell(w - 64, 60, RoundSummary.Cash(row.TeamNet), Tone(row.TeamNet), true);
            }
        }

        readonly List<Rect> used = new List<Rect>();
        GUIStyle floating;
        void FloatLabel(Camera cam, Vector3 position, string text, Color color, int size)
        {
            Vector3 p = cam.WorldToViewportPoint(position);
            if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) return;
            floating ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = false };
            floating.fontSize = size;
            Vector2 bounds = floating.CalcSize(new GUIContent(text)) + new Vector2(12, 4);
            var r = new Rect(Screen.width * p.x - bounds.x / 2, Screen.height * (1 - p.y) - bounds.y / 2, bounds.x, bounds.y);
            r.x = Mathf.Clamp(r.x, 0, Screen.width - r.width);
            r.y = Mathf.Min(r.y, Screen.height * .84f - r.height);
            for (int i = 0; i < used.Count; i++)
            {
                if (!used[i].Overlaps(r)) continue;
                if (i == 0 && Table.History.Count > 0 && used[i].x > r.width + 4)
                    r.x = used[i].x - r.width - 4;
                else r.y = used[i].y - r.height - 2;
                i = -1;
            }
            if (r.y < 0) return;
            used.Add(r);
            var old = GUI.color;
            GUI.color = new Color(.025f, .03f, .043f, .84f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
            floating.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 1, r.y + 2, r.width, r.height), text, floating);
            floating.normal.textColor = color;
            GUI.Label(r, text, floating);
        }
        void Scores()
        {
            var cam = Camera.main;
            if (!cam) return;
            used.Clear();
            Ledger();
            int size = Mathf.Clamp(Screen.height / 46, 16, 30);
            var s = Table;
            if (s.Dealer.Count > 0)
            {
                int score = Blackjack.Score(s.Dealer);
                string suffix = score > 21 ? Lang.T("  BUST", "  SAUTÉ") : score == 21 && s.Dealer.Count == 2 ? "  BLACKJACK" : "";
                FloatLabel(cam, Visit.Basement + new Vector3(0, 1.05f, .283f), Lang.T("Dealer  ", "Croupier  ") + Blackjack.Total(s.Dealer) + suffix, Gold, size);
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
                            selected == action ? Gold : Color.white, size - 2);
                    }
                }
                if (h.Cards.Count > 0)
                {
                    string label = Blackjack.Total(h.Cards);
                    if (s.ShowingFinal) label += "\n" + Result(h);
                    else if (h.Score > 21) label += Lang.T("  BUST", "  SAUTÉ");
                    else if (h.Natural) label += "  BLACKJACK";
                    FloatLabel(cam, point + Layout.Facing(a) * new Vector3(0, .18f, .222f), label, h.Score > 21 ? new Color(1, .48f, .36f) : i == s.Turn ? Gold : Color.white, size);
                }
                if (h.Bet > 0) FloatLabel(cam, point + Vector3.up * .085f, "$" + h.Bet + "K" + (s.Phase == Phase.Betting && h.Confirmed ? Lang.T(" READY", " PRÊT") : ""), Gold, size - 3);
            }
        }
        void SeatPanel()
        {
            bool guide = prompts.Guide;
            float w = Mathf.Min(Screen.width - 16, guide ? 530 : 440);
            float h = guide ? 301 : 105;
            float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
            Panel(x, y, w, h);
            void Row(float offset, string text, Color color) => Line(x + 10, y + offset, w - 20, text, color, true);
            if (!guide)
            {
                Row(8, Lang.T($"Leave the table? Your ${prompts.Cost}K bet is lost.", $"Quitter la table ? Ta mise de ${prompts.Cost}K est perdue."), Coral);
                Row(38, Lang.T("Choose Leave again or press Enter within 4 seconds.", "Choisis Partir à nouveau ou Entrée sous 4 secondes."), Gold);
                Row(66, Lang.T("Esc, another action or waiting cancels.", "Échap, une autre action ou l'attente annule."), Color.white);
                return;
            }
            Row(9, Lang.T("BUST STOP     /     HOW TO PLAY", "BUST STOP     /     COMMENT JOUER"), Gold);
            Row(42, Lang.T("Follow the ace to the hatch. Hold E to open it.", "Suis l'as jusqu'à la trappe. Maintiens E pour l'ouvrir."), Color.white);
            Row(67, Lang.T("Press E to climb down, then E at a free stool.", "E pour descendre, puis E sur un tabouret libre."), Color.white);
            Row(100, Lang.T("You bet the team's shop money. The dealer may cheat.", "Tu mises l'argent de l'équipe. Le croupier peut tricher."), Gold);
            Row(127, Lang.T("Choose a chip with 1-5, then CONFIRM with Enter.", "Choisis un jeton avec 1-5, puis VALIDER avec Entrée."), Color.white);
            Row(152, Lang.T("Get closer to 21 than the dealer without going over.", "Approche-toi plus de 21 que le croupier sans dépasser."), Color.white);
            Row(177, Lang.T("1  HIT draws a card.    2  STAND keeps your total.", "1  CARTE : en tirer une.    2  RESTER : garder ton total."), Color.white);
            Row(202, Lang.T("3  DOUBLE bets again and draws one last card.", "3  DOUBLER : remiser et tirer une dernière carte."), Color.white);
            Row(235, Lang.T("Arrows + Enter/E select    /    ", "Flèches + Entrée/E : choisir    /    ") + ModConfig.CameraKey.Value + Lang.T(" changes view", " : change la vue"), Gold);
            Row(263, Lang.T("Enter, E or Esc closes    /    ", "Entrée, E ou Échap : fermer    /    ") + ModConfig.HelpKey.Value + Lang.T(" reopens", " : rouvrir"), Gold);
        }

        void TableOverlay()
        {
            if (Event.current.type != EventType.Repaint) return;
            Scores();
            int me = Seat;
            var s = Table;
            var mine = me < 0 ? null : s.Seats[me];
            bool betting = s.Phase == Phase.Betting;
            int free = s.Money - (betting ? s.Seats.Sum(h => h.Bet) : 0);
            string title = s.Phase.ToString().ToUpperInvariant();
            string keys = "";
            if (betting)
            {
                title = s.Left == 0 ? Lang.T("TABLE CLOSED", "TABLE FERMÉE") : $"{Lang.T("READY", "PRÊTS")}   {s.Seats.Count(h => h.Confirmed)} / {s.Seats.Count(h => h.Owner != 0)}";
                if (s.Seconds > 0) title += "     AFK " + Mathf.CeilToInt(s.Seconds) + "s";
                if (s.Left != 0 && mine != null)
                    keys = mine.Confirmed ? Lang.T("Bet locked   /   Waiting for players", "Mise verrouillée   /   En attente des joueurs") : Lang.T("1-5   $1K / $2K / $5K / $10K / All-in", "1-5   $1K / $2K / $5K / $10K / Tapis") + (overview ? Lang.T("      Arrows   Select", "      Flèches   Choisir") : Lang.T("      Enter   Confirm", "      Entrée   Valider"));
            }
            if (s.Turn >= 0)
            {
                var player = Avatar(s.Seats[s.Turn].Owner);
                title = (me == s.Turn ? Lang.T("YOUR TURN", "À TOI") : player ? player.playerName + Lang.T(" plays", " joue") : Lang.T("Seat ", "Place ") + (s.Turn + 1)) + "    " + Mathf.CeilToInt(s.Seconds) + "s";
                if (me == s.Turn) keys = Lang.T("1   Hit      2   Stand", "1   Carte      2   Rester") + (!mine.AllIn && mine.Cards.Count == 2 && s.Money >= mine.Bet ? Lang.T("      3   Double", "      3   Doubler") : "");
            }
            if (s.Phase == Phase.Results)
            {
                title = Lang.T("ROUND ", "MANCHE ") + s.Round + "    " + RoundSummary.Cash(s.History[0].TeamNet) + Lang.T(" team", " équipe");
                if (s.Left == 0) title += Lang.T("   CLOSED", "   FERMÉE");
                else if (mine != null) keys = Lang.T("1-5   Pick a chip for the next round", "1-5   Choisis un jeton pour la prochaine manche");
            }
            float w = Mathf.Min(660, Screen.width * .95f), x = (Screen.width - w) / 2;
            float y = Screen.height * .856f;
            float height = me < 0 ? 38 : keys == "" ? 62 : 86;
            y = Mathf.Min(y, Screen.height - height - 6);
            Panel(x, y, w, height);
            Line(x + 15, y + 6, w * .42f, title, Gold);
            string balance = (mine != null && s.Phase != Phase.Results ? Lang.T("Bet $", "Mise $") + mine.Bet + "K      " : "") + Lang.T("Free $", "Libre $") + Mathf.Max(0, free) + "K     " + (s.Left < 0 ? Lang.T("Unlimited", "Illimité") : s.Left + Lang.T(" rounds left", " manches restantes")) + (s.Half ? Lang.T("   +$500 held", "   +$500 en attente") : "");
            Line(x + w * .42f, y + 6, w * .57f, balance, Color.white, true);
            if (me < 0) return;
            if (prompts.Guide || prompts.Cost > 0)
            {
                SeatPanel();
                return;
            }
            bool sideCaption = me == s.Turn && s.Phase == Phase.Playing && selected >= Controls.Hit &&
                selected <= Controls.Double && Mathf.Abs(Layout.Angle(me, s.Seats.Length)) > .6f;
            if (overview && !sideCaption && selected >= 0 && set != null && set.HasHighlight)
            {
                var cam = Camera.main;
                if (cam)
                {
                    var p = cam.WorldToViewportPoint(set.HighlightPoint);
                    float left = Mathf.Clamp(p.x * Screen.width - 52, 0, Screen.width - 104);
                    float top = Mathf.Clamp((1 - p.y) * Screen.height - 43, 0, y - 32);
                    Panel(left, top, 104, 28);
                    Line(left, top + 1, 104, Controls.Names[selected], Gold, true);
                }
            }
            if (keys != "") Line(x, y + 30, w, keys, Color.white, true);
            Line(x, y + height - 29, w, ModConfig.CameraKey.Value + (overview ? Lang.T("   First person", "   1re personne") : Lang.T("   Table view", "   Vue table")) + "     " + ModConfig.HelpKey.Value + Lang.T("   Help     ", "   Aide     ") + prompt, Gold, true);
        }
    }
}
