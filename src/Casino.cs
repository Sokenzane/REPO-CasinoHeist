using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CasinoHeist
{
    internal sealed partial class Casino : MonoBehaviour, IOnEventCallback
    {
        internal static Casino Instance;
        internal static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
        internal static bool Shop => RunManager.instance && GameManager.instance && SemiFunc.RunIsShop() &&
            LevelGenerator.Instance && LevelGenerator.Instance.Generated && ShopManager.instance &&
            RoundDirector.instance && PunManager.instance && StatsManager.instance && GameDirector.instance;
        static int Local => SemiFunc.IsMultiplayer() ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
        static PlayerAvatar Avatar(int id)
        {
            if (!SemiFunc.IsMultiplayer()) return id == 1 ? PlayerAvatar.instance : null;
            foreach (var a in SemiFunc.PlayerGetAll())
                if (a && a.photonView && a.photonView.Owner?.ActorNumber == id) return a;
            return null;
        }
        readonly SeatPrompts prompts = new SeatPrompts();
        internal Visit Visit;
        internal Blackjack Game;
        readonly Dictionary<int, int> last = new Dictionary<int, int>();
        RoundDirector session;
        SceneSet set;
        bool listening, ending, down, moving, dirty;
        float retry, broadcast, check, errorAt, hold, fade, tipUntil;
        int sentRevision = -1, serial, oldSeat = -1, attempts;
        Vector3 destination;
        string prompt = "", note = "", tip = "";
        float tipAt = -10;
        readonly Hud hud = new Hud();
        View Table => Visit.Table;
        int Seat => Table.Find(Local);
        Vector3 Pos => PlayerAvatar.instance.transform.position;
        Vector3 Stool(int i) => Visit.Basement + Layout.Seat(Layout.Angle(i, Table.Seats.Length));
        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
            RestoreView(); set?.Dispose();
            Instance = null;
        }
        public void OnEvent(EventData e)
        {
            if (!Shop || ending || !ModConfig.Enabled.Value || !SemiFunc.IsMultiplayer()) return;
            try { Net.Receive(this, e); }
            catch (Exception ex) { Error(ex); }
        }
        void Error(Exception e)
        {
            if (Time.unscaledTime < errorAt) return;
            errorAt = Time.unscaledTime + 5;
            Plugin.Log.LogWarning(e);
        }
        void Update()
        {
            try { Step(); }
            catch (Exception e) { Error(e); }
        }
        void Step()
        {
            if (!listening && GameManager.instance)
            {
                PhotonNetwork.AddCallbackTarget(this);
                listening = true;
            }
            if (!Shop || session != RoundDirector.instance)
            {
                if (Visit != null) Clear();
                session = Shop ? RoundDirector.instance : null;
                ending = false;
                retry = Time.time + 1.5f;
                attempts = 0;
                if (!session) return;
            }
            if (!ModConfig.Enabled.Value && Visit != null) CloseShop();
            if (ending || !ModConfig.Enabled.Value || !PlayerAvatar.instance || !PlayerController.instance) return;
            if (Host)
            {
                if (Visit == null && Time.time >= retry && attempts < 5) Begin();
                if (Game == null) return;
                Game.Tick(Time.deltaTime);
                if (Time.time >= check)
                {
                    check = Time.time + .35f;
                    for (int i = 0; i < Table.Seats.Length; i++)
                    {
                        int actor = Table.Seats[i].Owner;
                        if (actor == 0) continue;
                        var p = Avatar(actor);
                        if (!p || p.deadSet || p.isDisabled || (Table.LeaveCost(i) == 0 && Vector3.Distance(p.transform.position, Stool(i)) > 2.65f))
                            Game.Disconnect(actor);
                    }
                }
                if (Table.Revision != sentRevision || dirty || Time.time >= broadcast)
                {
                    Net.Publish(Visit);
                    broadcast = Time.time + 2;
                    sentRevision = Table.Revision;
                    dirty = false;
                }
            }
            if (Visit == null) return;
            if (!Host) Table.Seconds = Mathf.Max(0, Table.Seconds - Time.deltaTime);
            set ??= new SceneSet(Visit);
            set.Sync(Visit);
            if (fade > 0)
            {
                fade = Mathf.Max(0, fade - Time.unscaledDeltaTime);
                if (moving && fade <= .22f)
                {
                    moving = false;
                    Warp(destination);
                }
                return;
            }
            if (down && (Pos.y < Visit.Basement.y - 1 || Pos.y > Visit.Basement.y + 4)) Travel(false);
            if (Seat != oldSeat)
            {
                oldSeat = Seat; selected = -1; column = 0;
                overview = Seat >= 0;
                prompts.Reset();
                if (overview) prompts.Sit(Enum.TryParse(ModConfig.ShowHowToPlay.Value, out HelpMode mode) ? mode : HelpMode.FirstTimeEachSession);
                if (Seat >= 0 && down) Warp(Stool(Seat) + Vector3.up * .68f);
                if (prompts.Guide) return;
            }
            if (Seat >= 0)
            {
                prompts.Update(Table.LeaveCost(Seat), Time.unscaledTime);
                var offset = Pos - Stool(Seat);
                float horizontal = Vector3.ProjectOnPlane(offset, Vector3.up).magnitude;
                if (down && horizontal < .35f) PlayerController.instance.CrouchOverride(.12f);
                if ((!down || horizontal > .69f) && Time.time >= nextLeave)
                {
                    // Walking may open the warning, never confirm it by distance.
                    if (Table.LeaveCost(Seat) > 0)
                    {
                        Warp(Stool(Seat) + Vector3.up * .68f);
                        if (prompts.Cost == 0) RequestLeave();
                    }
                    else Send(Move.Leave);
                    nextLeave = Time.time + .5f;
                    return;
                }
            }
            set.Highlight(-1, -1, Table);
            InputStep();
        }
        float nextLeave, nextPush;
        void Begin()
        {
            attempts++;
            retry = Time.time + 3;
            var v = new Visit { Id = Guid.NewGuid().GetHashCode(), Cover = ModConfig.CoverObject.Value };
            if (!Placement.Pick(v, ModConfig.FixedSpot.Value))
            {
                Plugin.Log.LogWarning("No clear shop floor for the hatch. Attempt " + attempts);
                return;
            }
            v.Basement = v.Hatch + Vector3.down * 30;
            Game = new Blackjack(ModConfig.PlayerSeats.Value, ModConfig.HandsPerShop.Value, ModConfig.ConfirmTimeout.Value,
                ModConfig.TurnTimer.Value, ModConfig.CheatChance.Value, ModConfig.CheatTells.Value,
                SemiFunc.StatGetRunCurrency, SetBalance, new System.Random(Guid.NewGuid().GetHashCode()),
                ModConfig.BluffChance.Value, ModConfig.Accusations.Value, ModConfig.AccuseReward.Value, ModConfig.AccuseFine.Value);
            v.Table = Game.State;
            Visit = v;
            dirty = true;
            Plugin.Log.LogInfo($"Hatch at {v.Hatch}, basement at {v.Basement}.");
        }
        static void SetBalance(int amount)
        {
            if (!Host || !Shop) throw new InvalidOperationException("Shop is unavailable");
            SemiFunc.StatSetRunCurrency(amount);
            Refresh();
        }
        static void Refresh()
        {
            try { if (CurrencyUI.instance) CurrencyUI.instance.FetchCurrency(); }
            catch (Exception e) { Plugin.Log.LogDebug(e.Message); }
        }
        internal void Accept(Visit v)
        {
            if (Visit != null && (Visit.Id != v.Id || Visit.Seq >= v.Seq)) return;
            session = RoundDirector.instance;
            Visit = v;
            Refresh();
            if (v.Ending) CloseShop();
        }
        internal void CloseShop()
        {
            if (Visit == null || ending) return;
            ending = true;
            try
            {
                if (Host && Shop)
                {
                    Game?.Finish();
                    Visit.Ending = true;
                    Net.Publish(Visit);
                }
            }
            catch (Exception e) { Error(e); }
            finally { Clear(); }
        }
        void Clear()
        {
            try
            {
                if (down && PlayerAvatar.instance && PlayerController.instance && session == RoundDirector.instance)
                    Warp(Exit);
            }
            catch (Exception e) { Error(e); }
            RestoreView(); set?.Dispose();
            set = null;
            Visit = null;
            Game = null;
            down = moving = false;
            oldSeat = -1;
            prompts.Reset();
            fade = hold = 0;
            prompt = "";
            last.Clear();
        }
        internal void RemoteAction(int actor, int id, int round, Move move, int arg, int seq, int revision)
        {
            if (Visit == null || Game == null || Visit.Id != id || Table.Round != round ||
                (last.TryGetValue(actor, out int prev) && prev >= seq)) return;
            last[actor] = seq;
            if ((move == Move.Hit || move == Move.Stand || move == Move.Double) && revision != Table.Revision) return;
            Apply(actor, move, arg);
        }
        bool Apply(int actor, Move m, int arg)
        {
            var a = Avatar(actor);
            if (!a || a.isDisabled || a.deadSet || !Shop || !Host || ending) return false;
            var p = a.transform.position;
            if (m == Move.Open || m == Move.PushCover)
            {
                if (Vector3.Distance(p, Visit.Hatch) > 3 || Visit.Open) return false;
                Visit.Pushed = true;
                Visit.Open = m == Move.Open;
                return dirty = true;
            }
            if (m != Move.Leave)
            {
                int i = m == Move.Sit ? arg : Table.Find(actor);
                if (i < 0 || i >= Table.Seats.Length || Vector3.Distance(p, Stool(i)) > 2.55f) return false;
            }
            if (!Game.Act(actor, m, arg)) return false;
            if (ModConfig.SpeakActions.Value)
            {
                string line = Controls.Speech(m, arg, UnityEngine.Random.value < .5f);
                if (line != null) try { a.ChatMessageSend(line, Lang.SpeechLocale); }
                    catch (Exception e) { Error(e); }
            }
            return true;
        }
        bool RequestLeave()
        {
            int cost = Table.LeaveCost(Seat);
            if (!prompts.Leave(cost, Time.unscaledTime)) return false;
            Send(Move.Leave, cost);
            return true;
        }

        void Send(Move m, int arg = 0)
        {
            prompts.Reset();
            if (!Host) Net.Request(Visit, m, arg, ++serial);
            else if (!Apply(Local, m, arg)) Tip(Lang.T("That move isn't available.", "Ce coup n'est pas possible."));
        }
        internal void Tip(string text, float seconds = 2.6f) { tip = text; tipUntil = Time.time + seconds; tipAt = Time.unscaledTime; }

        Vector3 Exit => Visit.Hatch + new Vector3(.21f, .23f, -.33f);
        internal void Travel(bool toRoom, bool table = false)
        {
            if (moving || PlayerAvatar.instance.tumble && PlayerAvatar.instance.tumble.isTumbling) return;
            if (Seat >= 0 && !RequestLeave()) return;
            Release();
            destination = toRoom ? Visit.Basement + (table ? new Vector3(0, .22f, -1.96f) : Layout.Landing) : Exit;
            moving = true;
            fade = .44f;
            prompt = "";
        }
        static void Release()
        {
            var g = PhysGrabber.instance;
            if (!g) return;
            if (g.grabbed) g.ReleaseObject(-1, .65f);
            g.OverrideGrabDisable(.65f);
        }
        void Warp(Vector3 target)
        {
            Release();
            var a = PlayerAvatar.instance;
            var p = PlayerController.instance;
            bool room = target.y < Visit.Hatch.y - 15;
            var rot = room ? Quaternion.LookRotation(Vector3.ProjectOnPlane(Visit.Basement - target, Vector3.up)) : p.transform.rotation;
            p.transform.SetPositionAndRotation(target, rot);
            p.rb.position = target;
            p.rb.rotation = rot;
            if (!p.rb.isKinematic) p.rb.linearVelocity = Vector3.zero;
            p.Velocity = Vector3.zero;
            p.VelocityImpulse = Vector3.zero;
            a.transform.SetPositionAndRotation(target, rot);
            a.rb.position = target;
            a.rb.rotation = rot;
            if (!a.rb.isKinematic) a.rb.linearVelocity = Vector3.zero;
            a.clientPosition = a.clientPositionCurrent = target;
            a.clientRotation = a.clientRotationCurrent = rot;
            a.playerAvatarVisuals.visualPosition = target;
            a.FallDamageResetSet(1);
            down = room;
        }

        internal bool LockMovement => Visit != null && down && (overview || prompts.Guide || prompts.Cost > 0) && Seat >= 0;
        int selected = -1, column, lastStake = -1, lastTurn = -1;
        Phase lastPhase;
        void Navigate(Keyboard kb, int digit, bool press)
        {
            var h = Table.Seats[Seat];
            var options = Controls.Options(Table, Seat);
            if (lastPhase != Table.Phase || lastStake != h.Bet || lastTurn != Table.Turn)
                selected = options.Contains(Controls.Confirm) ? Controls.Confirm : options[0];
            lastPhase = Table.Phase;
            lastStake = h.Bet;
            lastTurn = Table.Turn;
            int horizontal = 0, vertical = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame) horizontal = -1;
                else if (kb.rightArrowKey.wasPressedThisFrame) horizontal = 1;
                else if (kb.upArrowKey.wasPressedThisFrame) vertical = -1;
                else if (kb.downArrowKey.wasPressedThisFrame) vertical = 1;
                press |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            }
            if (horizontal != 0 || vertical != 0 || digit >= 0) prompts.Reset();
            // HELP sits right of LEAVE and ACCUSE left of it, outside the grid.
            bool accuse = Table.CanAccuse(Seat);
            if (selected == Controls.Accuse && !accuse) selected = Controls.Leave;
            if (selected == Controls.Leave && horizontal > 0) selected = Controls.Help;
            else if (selected == Controls.Leave && horizontal < 0 && accuse) selected = Controls.Accuse;
            else if (selected == Controls.Accuse && horizontal > 0) selected = Controls.Leave;
            else if (selected == Controls.Accuse && vertical > 0) { }
            else if (selected != Controls.Help && selected != Controls.Accuse || horizontal < 0 || vertical < 0)
                selected = Controls.Select(options, selected == Controls.Help || selected == Controls.Accuse ? Controls.Leave : selected, horizontal, vertical, ref column);
            if (digit >= 0)
            {
                int shortcut = Table.CanBet ? digit : Controls.Hit + digit;
                if (shortcut > Controls.Double || !options.Contains(shortcut)) { Tip(Lang.T("That move isn't available.", "Ce coup n'est pas possible.")); return; }
                selected = column = shortcut;
                press = true;
            }
            set.Highlight(Seat, selected, Table);
            prompt = Hud.Key(Lang.T("Arrows", "Flèches")) + Lang.T(" choose    ", " choisir    ") + Hud.Key(Lang.T("Enter", "Entrée")) + " " + Controls.Names[selected];
            if (!press) return;
            if (selected < Controls.Confirm && !Controls.Affordable(Table, Seat, selected))
            { Tip(selected == 4 ? Lang.T("The team has no money to bet.", "L'équipe n'a pas d'argent à miser.") : Lang.T("The team can't cover ", "L'équipe ne peut pas couvrir ") + Controls.Names[selected] + "."); return; }
            if (selected < Controls.Confirm) Send(Move.Bet, Blackjack.Chips[selected]);
            else if (selected == Controls.Confirm) Send(Move.Confirm, h.Bet);
            else if (selected == Controls.Leave) RequestLeave();
            else if (selected == Controls.Help) prompts.Guide = true;
            else if (selected == Controls.Accuse) Accuse();
            else Send((Move)((int)Move.Hit + selected - Controls.Hit));
        }

        void Accuse()
        {
            if (Table.CanAccuse(Seat)) Send(Move.Accuse);
            else Tip(Table.Accuser != 0 ? Lang.T("Someone already called him out.", "Quelqu'un l'a déjà dénoncé.") :
                Lang.T("Nothing to call out right now.", "Rien à dénoncer pour l'instant."));
        }
        static Key AccuseKey => KeyChoices.Parse(ModConfig.AccuseKey.Value, Key.G);

        static string Press(string en, string fr) => Lang.T($"Press {Hud.Interact} " + en, $"Appuie sur {Hud.Interact} " + fr);

        void InputStep()
        {
            prompt = note = "";
            var cam = Camera.main;
            if (!cam || (ChatManager.instance && ChatManager.instance.chatActive) || DevCommand.MenuOpen || PlayerAvatar.instance.isDisabled || PlayerAvatar.instance.deadSet ||
                Time.timeScale == 0 || PlayerAvatar.instance.tumble && PlayerAvatar.instance.tumble.isTumbling)
            { hold = 0; return; }
            var kb = Keyboard.current;
            if (Seat >= 0 && kb != null)
            {
                bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                bool escape = kb.escapeKey.wasPressedThisFrame;
                bool help = kb[KeyChoices.Parse(ModConfig.HelpKey.Value, Key.H)].wasPressedThisFrame;
                if (prompts.Guide)
                {
                    if (enter || escape || help || kb.eKey.wasPressedThisFrame || SemiFunc.InputDown(InputKey.Interact))
                        prompts.Reset();
                    return;
                }
                if (help) { prompts.Reset(); prompts.Guide = true; return; }
                if (kb[AccuseKey].wasPressedThisFrame && (Table.Diverted || Table.Verdict != 0)) { Accuse(); return; }
                if (escape) { prompts.Reset(); return; }
                if (prompts.Cost > 0 && enter) { RequestLeave(); return; }
                if (kb[KeyChoices.Parse(ModConfig.CameraKey.Value, Key.V)].wasPressedThisFrame)
                {
                    prompts.Reset();
                    overview = !overview;
                }
            }
            var eye = cam.transform.position;
            bool Aim(Vector3 pos, float r, float range = 2.65f)
            {
                if (Seat >= 0 && overview) return false;
                Vector3 delta = pos - eye;
                float proj = Vector3.Dot(delta, cam.transform.forward);
                return proj > 0 && proj < range && (delta - proj * cam.transform.forward).sqrMagnitude < r * r;
            }
            bool press = SemiFunc.InputDown(InputKey.Interact);
            var hatch = Visit.Hatch;
            if (!down)
            {
                if (!Visit.Pushed && Visit.Cover != Cover.None && Time.time >= nextPush &&
                    Vector3.ProjectOnPlane(Pos - hatch - Vector3.left * .48f, Vector3.up).magnitude < .46f &&
                    Mathf.Abs(Pos.y - hatch.y) < 1.5f)
                { Send(Move.PushCover); nextPush = Time.time + .5f; }
                if (!Visit.Open && Aim(hatch + new Vector3(0, .08f, -.33f), .24f))
                {
                    hold = SemiFunc.InputHold(InputKey.Interact) ? hold + Time.deltaTime : 0;
                    prompt = Lang.T($"Hold {Hud.Interact} to lift the ring", $"Maintiens {Hud.Interact} pour soulever l'anneau");
                    if (hold >= 1) { Send(Move.Open); hold = 0; }
                }
                else
                {
                    hold = 0;
                    if (Visit.Open && Aim(hatch, .61f))
                    {
                        prompt = Press("to climb down", "pour descendre");
                        if (Table.Left == 0) note = Lang.T("The table is closed: no more rounds on this floor", "La table est fermée : plus de manches à cet étage");
                        if (press) Travel(true);
                    }
                    else if (!Visit.Pushed && Visit.Cover != Cover.None && Aim(hatch + Vector3.left * .49f, .41f))
                    { prompt = Press("to push it aside", "pour le pousser"); if (press) Send(Move.PushCover); }
                }
                return;
            }
            var b = Visit.Basement;
            if (Aim(b + Layout.Ladder + Vector3.up * 1.11f, .84f, 2.1f))
            {
                prompt = Press("to climb back up", "pour remonter");
                if (press) Travel(false);
                return;
            }
            int seat = Seat;
            if (seat < 0)
            {
                for (int i = 0; i < Table.Seats.Length; i++)
                    if (Aim(Stool(i) + Vector3.up * .45f, .34f, 2.2f))
                    {
                        bool ok = Table.Seats[i].Owner == 0 && Table.CanBet;
                        prompt = ok ? Press("to take seat ", "pour prendre la place ") + (i + 1) :
                            Table.Left == 0 ? Lang.T("Table closed", "Table fermée") : Lang.T("Seat unavailable", "Place indisponible");
                        if (Table.Left == 0) note = Lang.T("No more rounds on this floor. Come back at the next shop.", "Plus de manches à cet étage. Reviens au prochain magasin.");
                        if (press && ok) Send(Move.Sit, i);
                        break;
                    }
                return;
            }
            float a = Layout.Angle(seat, Table.Seats.Length);
            var spot = b + Layout.Spot(a);
            var facing = Layout.Facing(a);
            int digit = -1;
            for (int j = 0; kb != null && j < 5; j++)
                if (kb[(Key)((int)Key.Digit1 + j)].wasPressedThisFrame) digit = j;
            if (digit >= 0) prompts.Reset();
            if (overview) { Navigate(kb, digit, press); return; }
            if (Table.CanBet && (Table.Phase == Phase.Results || !Table.Seats[seat].Confirmed))
            {
                // A shortcut takes precedence even if another chip is under the reticle.
                if (digit >= 0) { Send(Move.Bet, Blackjack.Chips[digit]); return; }
                bool confirm = kb != null && kb.enterKey.wasPressedThisFrame;
                if (Table.Phase == Phase.Betting && (confirm || Aim(b + Layout.Deal, .195f, 3.2f)))
                {
                    prompt = Press("to confirm your bet", "pour valider ta mise");
                    if (press || confirm)
                    {
                        int stake = Table.Seats[seat].Bet;
                        if (stake > 0) Send(Move.Confirm, stake);
                        else Tip(Lang.T("Pick a chip first.", "Choisis d'abord un jeton."));
                    }
                    return;
                }
                for (int j = 0; j < 5; j++)
                {
                    if (!Aim(spot + facing * Layout.Chip(j, Table.Seats.Length, Table.ShowingFinal), .062f * Layout.ChipScale(Table.Seats.Length))) continue;
                    int chip = Blackjack.Chips[j];
                    prompt = Press("to bet ", "pour miser ") + (chip < 0 ? Lang.T("everything", "tout l'argent") : "$" + chip + "K");
                    if (press) Send(Move.Bet, chip);
                    return;
                }
            }
            if (Table.Turn == seat)
            {
                if (digit >= 0 && digit < 3) { Send((Move)((int)Move.Hit + digit)); return; }
                for (int j = 0; j < 3; j++)
                {
                    if (!Aim(spot + facing * new Vector3((j - 1) * .148f, .017f, -.168f), .075f)) continue;
                    var action = (Move)((int)Move.Hit + j);
                    prompt = Press(j == 0 ? "to hit" : j == 1 ? "to stand" : "to double",
                        j == 0 ? "pour tirer une carte" : j == 1 ? "pour rester" : "pour doubler");
                    if (press) Send(action);
                    return;
                }
            }
            if (press) RequestLeave();
        }
    }
}
