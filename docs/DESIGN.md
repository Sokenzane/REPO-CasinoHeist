# Casino Heist — design doc (draft 3, 2026-12-20)

Updated after the first playtest. [Room](#5-the-basement-and-the-table) | [Rules](#6-rules) | [Multiplayer](#7-multiplayer) | [Config](#8-config-sections)
Draft 2 follows Sokenzane's answers: shop money only (no link with Black Market), 4 player seats at the
table (config 1 to 6), bets 1K / 2K / 5K / 10K / All-in, a dealer who can cheat, a new dealer made by Astra,
trapdoor in a new place each visit.

## 1. Pitch

Somewhere in the shop there is a trapdoor, half hidden. Open it, climb down, and you are in a
cramped basement with a blackjack table and a dealer who never blinks. The team bets its shop
money. Win, and the shop gets cheaper. Lose, and you walk back up poorer.

## 2. Mod identity (same conventions as the other Sokenzane mods)

| Item | Value |
|---|---|
| Thunderstore name | `CasinoHeist` (team Sokenzane) |
| BepInEx GUID | `Sokenzane.CasinoHeist` |
| Plugin folder | `BepInEx/plugins/Sokenzane-CasinoHeist/` (+ mods.yml entry in Taxman Dev) |
| Dependencies | BepInEx 5, REPOLib (same as the others) |
| Photon event | **162** (156 Taxman, 158 Cursed, 160 Black Market are taken) |
| Dev menu key | **F11** (F6 Taxman dev, F7 BM dev, F8 Taxman board, F9 Hub, F10 Cursed) |
| Dev Hub | `CasinoHeist.DevHubEntry` + `DevMenu.Instance/IsOpen` |
| Docs | README + CHANGELOG + docs/DEVELOPMENT.md, public text in English |
| Who needs it | Everyone (host runs the game, clients need it to see the room) |
| Other Sokenzane mods | No link. Works alone. |

## 3. Money

Bets use the **shop money** (the team's run currency, the $K shown in the shop). Host changes it
with `SemiFunc.StatSetRunCurrency` (in thousands, the call Taxman already uses for rewards),
clients refresh the display with `CurrencyUI.instance.FetchCurrency()` after each snapshot.

- A bet is taken from the team money **when the round starts** (all hands at once), and winnings
  are added back when the round is settled. The shop counter moves visibly both times.
- **To verify in game:** that the shop's own purchase check and the clients' display follow the
  host change in the shop scene, not only on level change.

## 4. Getting there: the trapdoor

- **New place every visit.** The host picks one spot from floor candidates in the shop each visit
  (behind shelves, under stairs, near walls, never in the main aisle, the truck path or the
  extraction zone). Found at load by downward raycasts on a grid over the shop bounds, kept if there
  is 1.4 x 1.4 m of flat free floor and 2 m of headroom, the way Black Market finds its vendor
  spot. Random pick seeded per visit. Config `FixedSpot` keeps the first one found, as a fallback.
- **Look.** A 1 x 1 m wooden hatch flush with the floor: plank seams, iron hinges, a ring handle.
  Partly covered by a crumpled rug or a cardboard box the team can push away.
- **Hint.** An ace of spades on the floor a few metres away, pointing roughly toward it. Config
  `HintCard` on/off.
- **Opening.** Look at the ring + hold E 1 s: the hatch swings open (synced), warm light below,
  chips clinking.
- **Down / up.** The basement is a room built by the mod about 30 m **under the shop**. Look at
  the open hatch + E: short fade, you're at the foot of the ladder. Ladder + E brings you back up
  next to the hatch. Items held are dropped at the hatch, so nothing from the shop is lost down
  there.
- **Safety.** When the shop ends, anyone still downstairs is moved back up first.
- **Other casino mods.** REPOGambling (DirtyGames, very popular) also spawns casino rooms in the
  shop. Our hatch must avoid its rooms: skip candidates inside any object whose name contains its
  room prefix (to find when testing with it installed). Both mods should work side by side.

## 5. The basement and the table

- Room about 6 x 5 m, 2.6 m high. One bare bulb over the table, pipes, damp concrete, a BUST STOP marquee centred behind the dealer, a bar, dartboard and posters.
- Half-moon table: the dealer behind it and **4 player seats** in front by default, so a full
  team plays at once (validated by Sokenzane). Config `PlayerSeats` from 1 to 6: with fewer, the extra
  stools are pushed back and their spots stay empty; with 5 or 6, the mod adds stool copies along
  the rail and squeezes the spots (no new art needed). 1 seat = one player at a time, the others
  watch.
- Sitting opens a table view. V toggles first person. Scores and bets float above the felt.
- Sitting: look at a free stool + E. Use Left/Right within a row and Up/Down between rows, preserving the column. Betting rows are Confirm, chips and Leave. Turn rows are Hit/Stand/Double and Leave. Press Enter/E to activate. V switches to first person for aiming or walking away.
- Dealer: a new character by Astra (see brief). Animated with the same simple rig approach as the
  Lock Keeper: deal, flip, sweep chips, idle, a snicker when someone busts, a sly glance when he
  cheats.

## 6. Rules

- 6-deck shoe, reshuffled every shop visit and when under 25 % left.
- Dealer stands on all 17s and peeks for blackjack on an ace or ten.
- Blackjack pays 3:2, a win 1:1, a push returns the bet.
- Options: **Hit, Stand, Double** (on the first two cards, if the team has the money). No split,
  no insurance in v1.

### Round flow (up to 4 hands at once by default)

1. **Bets.** Each seated player picks a chip and confirms it with Enter or the CONFIRM plate.
   The deal waits for every occupied seat. Only confirmed hands play on host force-deal or optional timeout.
2. **Deal.** The host takes all bets from the team money, deals two cards to each hand and two to
   the dealer (one face down).
3. **Play.** Hands play one after the other, left to right. Each player has 20 s, then auto-stand.
   Everyone sees every card.
4. **Dealer** reveals and draws, then each hand is settled on its own. Final hands, scores and payouts stay visible through departures and new reservations until the next deal. Everyone sees the last five outcomes.

### Bet sizes

| Chip | Amount |
|---|---|
| 1K / 2K / 5K / 10K | fixed amounts |
| All-in | everything the team has that isn't already bet this round |

- A bet is refused if the team doesn't have the money left after the other bets of the round.
- Only one All-in per round (the first player to choose it). It can't be doubled.
- `HandsPerShop` (default 10 rounds per visit, 0 = no limit) so the shop doesn't become an hour
  at the table.

### The crooked dealer (Sokenzane liked it)

`CheatChance` (default 5 %): at the start of a round the host may let the dealer cheat. When he
does, the dealer's hole card is swapped for a better one if that turns a loss into a win for the
house. It's hidden, but there are tells: he glances to the side, a faint card-slide sound, and the
card shown face-up had a tiny bent corner. Config `CheatTells` on/off, `CheatChance` 0 = always fair.

Diversion and accusation (1.3.0, acts redone in 1.4.0): a real swap is played as a diversion (3.4 s),
one of two acts picked per round from the round number (same on every client): a fake sneeze into the
right elbow ("Ah... ah... ACHOO!", head shake, sniff) or a magic trick (chip pulled from behind the ear,
shown and tossed, "Ta-da!", little bow). Meanwhile his left hand covers the hole card. `BluffChance` (3 %)
plays the same show without a swap, drawn after the cheat roll so real cheats stay as rare as before.
Only real swaps show the card leaving the left cuff, the card back in the sleeve and the bent corner.
From the end of the diversion until 5 s after the results, a seated player with a stake this round can
press G (or the ACCUSE plate). The first accusation locks. Right: the honest dealer line is restored,
hands are paid again, bonus = accuser's stake x `AccuseReward`, and he no longer cheats or bluffs this
visit. Wrong: fine = accuser's stake x `AccuseFine`, at least $1K, capped at the team's money.
REPOGambling does something similar with forced win/loss chances, so players know the idea.

## 7. Multiplayer

- **The host decides everything**: shuffle, deal, bets against team money, money changes, cheats,
  results. Clients only send requests.
- Photon event **162**, two message kinds like Black Market:
  - `CHS` host -> all: snapshot (protocol version, visit id, hatch position + open flag, seat
    owners, phase + timer, each hand's bet and cards, dealer cards with the hole card hidden until
    reveal, whose turn, rounds left, sequence number). Sent on change and every 2 s.
  - `CHA` client -> host: action (open hatch, sit, leave, set bet, confirm, hit, stand, double),
    checked by the host (seated? your turn? enough money? rounds left?).
- H opens the guide while seated. A voluntary exit with a locked bet requires confirmation within four seconds. The host charges a pre-deal exit immediately or records an active hand as LEFT with no payout. A player who disconnects mid-hand auto-stands. A seat freed by leaving the room is freed for the
  next round.
- Teleport down/up moves the local player's own avatar. To check: which game call moves a player
  so others see it at the new place.
- Late joiners get the next snapshot. Unmodded clients see nothing and can't go down.
- Room and table are built locally on every client from the snapshot, like the Black Market vendor.

## 8. Config sections

1. General: Enabled.
2. Trapdoor: FixedSpot, HintCard, CoverObject (Rug / Box / None).
3. Table: PlayerSeats (4, from 1 to 6), HandsPerShop (10), ConfirmTimeout (0, disabled), CameraKey (V), SpeakActions (on), TurnTimer (20 s).
4. Dealer: CheatChance (5 %), CheatTells (on).
5. Dev: DevMenuEnabled, DevMenuKey (F11).
6. Help includes ShowHowToPlay (FirstTimeEachSession, Always, Never) and HelpKey (H).

## 9. Dev menu (F11, in Dev Hub)

Teleport me to the hatch / to the table, open hatch, re-roll hatch spot, force next card,
force a cheat next round, give $10K shop money, reset rounds left, print shoe, force confirmed hands to deal.

## 10. Build plan

1. Trapdoor spot finder + placeholder boxes + teleport, tested in the shop with 2 players.
2. Blackjack engine (pure C#, tested offline) + seats + network.
3. Cards, chips, HUD, then Astra's models baked with the existing Blender pipeline
   (BMV1 mesh + BMA1 atlas, like `bake_astra.py`).
4. README, CHANGELOG, icon (same 3D brand style), AI disclosure for the Astra models.

## 11. 3D brief for Astra

Claude can't reach Astra. Sokenzane hands `docs/ASTRA_BRIEF.md` to Codex.
