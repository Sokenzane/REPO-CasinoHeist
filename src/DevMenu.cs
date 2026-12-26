using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CasinoHeist
{
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance { get; private set; }
        public bool IsOpen { get; set; }
        int index, card;
        string status = "";
        void Awake() => Instance = this;
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !ModConfig.DevMenuEnabled.Value || !Casino.Host)
            { IsOpen = false; return; }
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.F11)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            int n = Rows.Length;
            if (kb.upArrowKey.wasPressedThisFrame) index = (index + n - 1) % n;
            if (kb.downArrowKey.wasPressedThisFrame) index = (index + 1) % n;
            if (kb.leftArrowKey.wasPressedThisFrame) card = (card + 51) % 52;
            if (kb.rightArrowKey.wasPressedThisFrame) card = (card + 1) % 52;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                DevPanel.Remember("Casino Heist", Rows[index] + (index == 8 ? "  " + Blackjack.Label(card) : ""));
                status = Casino.Instance.DebugAction(index, card);
            }
        }
        // Rows 0-3 work anywhere in a run (for quick tests); the rest need the shop.
        string[] Rows => Lang.French ? new[]{"Gagner le niveau, aller au magasin","Donner $1K à l'équipe","Donner $10K à l'équipe","Donner $100K à l'équipe",
            "Aller à la trappe","Aller à la table","Ouvrir la trappe","Déplacer la trappe",
            "Forcer la prochaine carte","Forcer la prochaine triche",
            "Remettre à zéro la limite de manches","Écrire le sabot dans le log","Forcer la donne (mises validées)","Forcer le prochain bluff (diversion sans triche)"}
            : new[]{"Win level, go to shop","Give team $1K","Give team $10K","Give team $100K",
            "Go to hatch","Go to table","Open hatch","Re-roll hatch",
            "Force next card","Force next cheat attempt",
            "Reset round limit","Print shoe to log","Force deal (confirmed only)","Force next bluff (diversion, no cheat)"};
        internal static readonly Color Accent = new Color(.37f, .83f, .65f); // table felt
        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            var rows = new DevPanel.Row[Rows.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = i == 8 ? DevPanel.Row.Choice(Rows[i], Blackjack.Label(card)) : Rows[i];
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Casino Heist", Accent, null, rows, index, null, status, null,
                Lang.T($"Up/Down: choose   Left/Right: card   Enter: run   {key}: close", $"Haut/Bas : choisir   Gauche/Droite : carte   Entrée : lancer   {key} : fermer"));
        }
    }

    internal sealed partial class Casino
    {
        /// <summary>In a shop with the basement set up.</summary>
        internal bool TableReady => Shop && Game != null && Visit != null && !ending;

        /// <summary>Dev: the table keeps the team's money while it runs, so extra money goes through it.</summary>
        internal bool GrantAtTable(int k)
        {
            if (!Host || !TableReady) return false;
            Game.Grant(k);
            return true;
        }

        internal string DebugAction(int i, int card)
        {
            if (!Host) return Lang.T("Host only.", "Hôte seulement.");
            switch (i)
            {
                case 0: return SkipToShop();
                case 1: return GiveMoney(1);
                case 2: return GiveMoney(10);
                case 3: return GiveMoney(100);
            }
            if (!TableReady) return Lang.T("Wait for a shop and a clear spot.", "Attends un magasin et un endroit dégagé.");
            switch (i)
            {
                case 4: Travel(false); break;
                case 5: Travel(true, true); break;
                case 6: Visit.Open = Visit.Pushed = dirty = true; break;
                case 7:
                    if (!Placement.Pick(Visit, false)) return Lang.T("No other clear floor.", "Pas d'autre sol dégagé.");
                    Visit.Pushed = Visit.Open = false;
                    dirty = true;
                    break;
                case 8: Game.Forced = card; return Lang.T("Next draw   ", "Prochaine carte   ") + Blackjack.Label(card);
                case 9: Game.ForceCheat = true; return Lang.T("Queued for next deal.", "Prévu pour la prochaine donne.");
                case 10: Game.ResetLimit(); break;
                case 12: return Game.ForceDeal() ? Lang.T("Dealt confirmed bets.", "Mises validées distribuées.") : Lang.T("No confirmed bets ready.", "Aucune mise validée prête.");
                case 13: Game.ForceBluff = true; return Game.Caught ? Lang.T("He was caught: no more diversions this visit.", "Il s'est fait prendre : plus de diversion pendant cette visite.") : Lang.T("Queued for next dealer turn.", "Prévu pour le prochain tour du croupier.");
                case 11: Plugin.Log.LogInfo("Shoe, top first   " + string.Join(" ", Game.Shoe.Select(Blackjack.Label))); break;
            }
            return Lang.T("Done.", "Fait.");
        }
        /// <summary>Dev: end the current level as a success and load the shop (same path as a finished level).</summary>
        string SkipToShop()
        {
            var run = RunManager.instance;
            if (!run || !GameManager.instance) return Lang.T("No run loaded.", "Aucune partie chargée.");
            if (SemiFunc.RunIsShop()) return Lang.T("Already in the shop.", "Déjà au magasin.");
            try
            {
                if (SemiFunc.RunIsLevel()) run.ChangeLevel(true, false);
                else if (SemiFunc.RunIsLobby()) run.ChangeLevel(false, false, RunManager.ChangeLevelType.Shop);
                else return Lang.T("Start a run first.", "Lance d'abord une partie.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Skip to shop failed: " + e);
                return Lang.T("Failed, see the log.", "Échec, voir le log.");
            }
            Plugin.Log.LogInfo("[dev] Skipped to the shop.");
            return Lang.T("Loading the shop...", "Chargement du magasin...");
        }
        /// <summary>Dev: add shop money (thousands). Works in levels, the truck and the shop.</summary>
        string GiveMoney(int k)
        {
            if (!RunManager.instance || !StatsManager.instance || !PunManager.instance) return Lang.T("No run loaded.", "Aucune partie chargée.");
            if (!GrantAtTable(k))
            {
                SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + k);
                Refresh();
            }
            Plugin.Log.LogInfo($"[dev] +${k}K, team now ${SemiFunc.StatGetRunCurrency()}K.");
            return $"+${k}K   {Lang.T("team", "équipe")} ${SemiFunc.StatGetRunCurrency()}K";
        }
        // Travel fade only. The rest of the display is in TableView.cs.
        void OnGUI()
        {
            if (Visit == null || ending) return;
            if (fade > 0)
            {
                var c = GUI.color;
                GUI.color = new Color(0, 0, 0, 1 - Mathf.Abs(.22f - fade) / .22f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = c;
            }
        }
    }
}
