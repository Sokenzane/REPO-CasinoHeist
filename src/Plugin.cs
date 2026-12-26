using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CasinoHeist
{
    [BepInPlugin("Sokenzane.CasinoHeist", "CasinoHeist", "1.3.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            var go = new GameObject("CasinoHeist.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Casino>();
            go.AddComponent<DevMenu>();
            var patch = new Harmony("Sokenzane.CasinoHeist");
            patch.Patch(AccessTools.Method(typeof(PlayerController), "Update"), prefix: new HarmonyMethod(typeof(Plugin), nameof(SeatInput)));
            foreach (var target in new[]{AccessTools.Method(typeof(TruckScreenText),"ShopCompleted"),
                                         AccessTools.Method(typeof(RunManager),"ChangeLevel")})
                patch.Patch(target, prefix: new HarmonyMethod(typeof(Plugin), nameof(BeforeExit)));
            Log.LogInfo("Casino Heist 1.3.0 loaded.");
        }
        static void SeatInput()
        {
            if (Casino.Instance && Casino.Instance.LockMovement && InputManager.instance) SemiFunc.InputDisableMovement();
        }
        static void BeforeExit() => Casino.Instance?.CloseShop();
    }

    internal enum Cover { Rug, Box, None }
    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, FixedSpot, HintCard, CheatTells, DevMenuEnabled, SpeakActions, Accusations;
        internal static ConfigEntry<string> DevMenuKey, CameraKey, HelpKey, AccuseKey;
        internal static ConfigEntry<string> ShowHowToPlay;
        internal static ConfigEntry<Cover> CoverObject;
        internal static ConfigEntry<int> PlayerSeats, HandsPerShop, ConfirmTimeout, TurnTimer, CheatChance, BluffChance, AccuseReward, AccuseFine;
        public static void Bind(ConfigFile f)
        {
            ConfigEntry<int> Number(string section, string name, int value, int min, int max, string description)
                => f.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
            ShowHowToPlay = f.Bind("Help", "ShowHowToPlay", nameof(HelpMode.FirstTimeEachSession),
                new ConfigDescription("Automatically show the guide on the first sit per launch, every sit, or never.",
                    new AcceptableValueList<string>(System.Enum.GetNames(typeof(HelpMode)))));
            HelpKey = f.Bind("Help", "HelpKey", "H", KeyChoices.Describe("Open the guide while seated, even when automatic help is off."));
            Enabled = f.Bind("General", "Enabled", true, "Enable Casino Heist in the shop.");
            FixedSpot = f.Bind("Trapdoor", "FixedSpot", false, "Use the first safe location on each visit.");
            HintCard = f.Bind("Trapdoor", "HintCard", true, "Leave an ace pointing at the hatch.");
            CoverObject = f.Bind("Trapdoor", "CoverObject", Cover.Rug, "What hides the hatch.");
            PlayerSeats = Number("Table", "PlayerSeats", 4, 1, 6, "Number of playable seats.");
            HandsPerShop = Number("Table", "HandsPerShop", 10, 0, 1000, "Round limit per visit. Zero allows unlimited play.");
            ConfirmTimeout = Number("Table", "ConfirmTimeout", 0, 0, 300, "Seconds after first confirmation before dealing only confirmed bets. Zero disables.");
            SpeakActions = f.Bind("Table", "SpeakActions", true, "Host sends accepted actions through avatar chat speech.");
            CameraKey = f.Bind("Table", "CameraKey", "V", new ConfigDescription("Switch between table and first-person view.", new AcceptableValueList<string>("V", "B", "N", "M", "C", "F4", "F5", "F12", "Home", "Insert")));
            TurnTimer = Number("Table", "TurnTimer", 20, 1, 300, "Seconds per hand before an automatic stand.");
            CheatChance = Number("Dealer", "CheatChance", 5, 0, 100, "Chance in percent of trying to swap the hole card.");
            CheatTells = f.Bind("Dealer", "CheatTells", true, "Show and play clues when the dealer cheats.");
            BluffChance = Number("Dealer", "BluffChance", 3, 0, 100, "Chance in percent that the dealer fakes a diversion without cheating. It never makes real cheating more frequent.");
            Accusations = f.Bind("Dealer", "Accusations", true, "Let a seated player call out the dealer after a diversion.");
            AccuseKey = f.Bind("Dealer", "AccuseKey", "G", new ConfigDescription("Call out the dealer after a diversion.",
                new AcceptableValueList<string>("G", "T", "Y", "J", "K", "L", "X", "Z", "Backquote")));
            AccuseReward = Number("Dealer", "AccuseReward", 1, 0, 10, "Bonus for catching a real cheat, in multiples of the accuser's bet.");
            AccuseFine = Number("Dealer", "AccuseFine", 1, 0, 10, "Fine for a wrong accusation, in multiples of the accuser's bet (at least $1K, never more than the team has).");
            DevMenuEnabled = f.Bind("Dev", "DevMenuEnabled", false, "Enable host test controls.");
            DevMenuKey = f.Bind("Dev", "DevMenuKey", "F11", KeyChoices.Describe("Toggle the test menu."));
        }
    }
}
