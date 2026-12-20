using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CasinoHeist
{
    internal sealed class DevMenu : MonoBehaviour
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
            if (kb.enterKey.wasPressedThisFrame) status = Casino.Instance.DebugAction(index, card);
        }
        // Rows 0-3 work anywhere in a run (for quick tests); the rest need the shop.
        string[] Rows => new[]{"Win level, go to shop","Give team $1K","Give team $10K","Give team $100K",
            "Go to hatch","Go to table","Open hatch","Re-roll hatch",
            "Force next card   <  "+Blackjack.Label(card)+"  >","Force next cheat attempt",
            "Reset round limit","Print shoe to log","Force deal (confirmed only)"};
        void OnGUI()
        {
            if (!IsOpen) return;
            var rows = Rows;
            float x = Screen.width - 354;
            float h = 140 + rows.Length * 27;
            Casino.Panel(x, 68, 335, h);
            Casino.Line(x + 14, 78, 306, "CASINO HEIST    /    HOST", Color.yellow);
            for (int i = 0; i < rows.Length; i++)
                Casino.Line(x + 14, 113 + i * 27, 306, (i == index ? ">  " : "    ") + rows[i], i == index ? Color.yellow : Color.white);
            Casino.Line(x + 14, 68 + h - 65, 307, "Arrows to select, Enter to run", Color.gray);
            Casino.Line(x + 14, 68 + h - 37, 307, status, Color.cyan);
        }
    }

    internal sealed partial class Casino
    {
        internal string DebugAction(int i, int card)
        {
            if (!Host) return "Host only.";
            switch (i)
            {
                case 0: return SkipToShop();
                case 1: return GiveMoney(1);
                case 2: return GiveMoney(10);
                case 3: return GiveMoney(100);
            }
            if (!Shop || Game == null || Visit == null || ending) return "Wait for a shop and a clear spot.";
            switch (i)
            {
                case 4: Travel(false); break;
                case 5: Travel(true, true); break;
                case 6: Visit.Open = Visit.Pushed = dirty = true; break;
                case 7:
                    if (!Placement.Pick(Visit, false)) return "No other clear floor.";
                    Visit.Pushed = Visit.Open = false;
                    dirty = true;
                    break;
                case 8: Game.Forced = card; return "Next draw   " + Blackjack.Label(card);
                case 9: Game.ForceCheat = true; return "Queued for next deal.";
                case 10: Game.ResetLimit(); break;
                case 12: return Game.ForceDeal() ? "Dealt confirmed bets." : "No confirmed bets ready.";
                case 11: Plugin.Log.LogInfo("Shoe, top first   " + string.Join(" ", Game.Shoe.Select(Blackjack.Label))); break;
            }
            return "Done.";
        }
        /// <summary>Dev: end the current level as a success and load the shop (same path as a finished level).</summary>
        string SkipToShop()
        {
            var run = RunManager.instance;
            if (!run || !GameManager.instance) return "No run loaded.";
            if (SemiFunc.RunIsShop()) return "Already in the shop.";
            try
            {
                if (SemiFunc.RunIsLevel()) run.ChangeLevel(true, false);
                else if (SemiFunc.RunIsLobby()) run.ChangeLevel(false, false, RunManager.ChangeLevelType.Shop);
                else return "Start a run first.";
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Skip to shop failed: " + e);
                return "Failed, see the log.";
            }
            Plugin.Log.LogInfo("[dev] Skipped to the shop.");
            return "Loading the shop...";
        }
        /// <summary>Dev: add shop money (thousands). Works in levels, the truck and the shop.</summary>
        string GiveMoney(int k)
        {
            if (!RunManager.instance || !StatsManager.instance || !PunManager.instance) return "No run loaded.";
            if (Shop && Game != null && Visit != null && !ending) Game.Grant(k);
            else
            {
                SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + k);
                Refresh();
            }
            Plugin.Log.LogInfo($"[dev] +${k}K, team now ${SemiFunc.StatGetRunCurrency()}K.");
            return $"+${k}K   team ${SemiFunc.StatGetRunCurrency()}K";
        }
        static readonly Color Gold = new Color(1, .8f, .42f);
        internal static void Panel(float x, float y, float w, float h)
        {
            var c = GUI.color;
            GUI.color = new Color(.045f, .055f, .076f, .93f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Gold;
            GUI.DrawTexture(new Rect(x, y, w, 2), Texture2D.whiteTexture);
            GUI.color = c;
        }
        internal static void Line(float x, float y, float w, string text, Color color, bool center = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, 25), text, style);
        }
        void OnGUI()
        {
            if (Visit == null || ending) return;
            if (down && !DevMenu.Instance.IsOpen) TableOverlay();
            string message = Time.time < tipUntil ? tip : prompt;
            float mid = Screen.width * .5f;
            if (message != "" && (!down || Seat < 0 || Time.time < tipUntil))
            {
                float y = Screen.height * (down ? .69f : .72f);
                Panel(mid - 187, y, 374, 37);
                Line(mid - 184, y + 6, 368, message, Gold, true);
            }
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
