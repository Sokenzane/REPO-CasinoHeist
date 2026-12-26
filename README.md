<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-CasinoHeist/main/icon.png" alt="" width="160">
</p>

# Casino Heist

**Adds a secret blackjack table under the shop. You're betting the whole team's money, and the dealer sometimes cheats.**

Somewhere in the shop, an ace of spades points to a trapdoor. Downstairs at **BUST STOP**, an old dealer in a green visor keeps four empty stools.

Ask your crew before you go all-in. **Everyone needs the mod** to see the room and play.

## How to play

1. Follow the point of the ace to an iron ring beside a rug or box, and push the cover aside.
2. Hold **E** on the ring for one second, look into the opening and press **E** again.
3. Look at a free stool and press **E** to sit.
4. Pick a chip, then press **Enter** to confirm your bet.
5. On your turn, choose HIT, STAND or DOUBLE within 20 seconds.

Press **H** while seated to reopen the guide.

<details>
<summary>The full guide, step by step</summary>

The guide opens the first time you sit after launching the game. Press Enter, E or Esc to close it. Press **H** while seated to reopen it, or move right from Leave to the **?** plate in table view. The game keeps running while you read.

1. Follow the point of the ace. Look for an iron ring peeking out beside a rug or box. Walk into the cover or press Interact to push it aside.
2. Hold Interact (E by default) on the ring for one second. Look into the opening and press E again. Anything you're holding drops upstairs.
3. Look at a free stool and press E. Use Left and Right along the chips or actions. Up from a chip goes to CONFIRM once you have a bet. Down from chips or actions goes to LEAVE. Return with the opposite arrow to resume at the same column. Press Enter or E to use the highlighted control. Press V for first person to aim at chips and plates. Keyboard shortcuts work in either view.
4. You can browse chips even at $0. Picking one the team cannot cover shows a message and leaves your bet unchanged. Pick an affordable chip. The highlight moves to CONFIRM. Press Enter to lock it in or Down to change chips. You can change your pick until you confirm. The dealer waits for everyone seated, including anyone who sits down during betting. If you want to watch, leave your seat.
5. Play goes from left to right. Choose HIT, STAND or DOUBLE. Each hand has 20 seconds before it stands automatically. A double costs another stake and gives you exactly one more card.
6. Choose Leave in table view. In first person, look away from the controls and press E or walk away. Leaving before CONFIRM is free. Once locked in, press Enter or choose Leave again within four seconds to forfeit the displayed stake. Walking away brings you back to the stool for this choice. Wait, press Esc or take another action to cancel. A forfeited hand shows LEFT and pays nothing. Press E at the ladder to go back up.

</details>

<details>
<summary>Keyboard shortcuts</summary>

| Keyboard shortcut | While seated |
|---|---|
| 1 through 5 during betting | $1K, $2K, $5K, $10K, All-in |
| Arrows, then Enter or E | Choose and use a highlighted table control |
| Enter in first person during betting | Confirm your bet |
| H | Open the guide |
| G after the dealer's sneeze or magic trick | Call out the dealer |
| V | Switch between the table and first person |
| 1, 2, 3 on your turn | Hit, Stand, Double |

</details>

<details>
<summary>Reading the table, the dealer and his tricks</summary>

The lines at the bottom show your options, your bet and the unreserved balance. Look above the cards for totals and results. A soft 7/17 counts the ace as 1 or 11. Only the visible dealer card counts before the reveal.

After settlement, the cards and totals stay on the felt. The list on the right shows the dealer's hand, each played seat's cards, total and net win or loss. Even if everyone leaves or picks new bets, those hands stay until the next deal. To start again, press 1 through 5 or pick a chip from the row over the action plates.

**Last five** shows the newest round first. S1 to S6 refer to stools, even if players move. BJ means blackjack and a dash means the seat sat out. The Team column shows the change in spendable shop money from that round alone. Everyone gets the same history, including late joiners. It resets at the next shop.

Look for the gold tooth and the S badge on the green visor. The dealer slides a chip across the felt with a three-fingered mechanical hand. Watch the dealer when he wins, busts or sees a blackjack. If you suspect a switch, keep an eye on his sleeve.

The dealer uses six decks, checks for blackjack on an ace or ten-value card and stands on every 17. Aces count as 1 or 11. No splits or insurance.

Watch the dealer when the last hand finishes. If he suddenly sneezes into his elbow, or pulls a chip from behind his ear for a little magic trick, watch his other hand: he may be switching his hidden card, or just bluffing. Press **G** or pick the ACCUSE plate, left of LEAVE, any time until five seconds after the results. A card sliding out of his left cuff, a card back in his sleeve or a bent corner only happens when he really cheats.

If you're right, the swap is undone, the round is paid as if he had played fair, the house adds a bonus equal to your bet, and he plays straight for the rest of the visit. If he was clean, the team pays a fine equal to your bet (at least $1K, never more than the team has). Only a seated player with a bet in that round can accuse, and only the first accusation counts.

</details>

## The money

Bets come out of the shop balance and winnings go back into it. A win earns your stake again, a tie returns it and a two-card blackjack pays 3 to 2. Ten rounds per shop by default.

<details>
<summary>All-in, doubles, forfeits and cheating</summary>

- The team pays active bets together when the deal starts. Leaving after confirmation but before the deal costs the locked amount immediately. A purchase that leaves too little money cancels the pending bets. Winnings go back into the shop balance after the dealer plays.
- All-in reserves the money left after other bets. Only one person can take it per round. You can't double an all-in. Other hands can double on their first two cards if the team has enough left.
- A win earns your stake again. A tie returns your stake. A two-card blackjack pays 3 to 2. The shop counts whole thousands, so the table holds a spare $500 until the next half-thousand payout in the same visit. An unmatched $500 expires when you leave the shop.
- There are ten rounds per shop by default. The dealer sometimes swaps his hidden card if it turns a losing round into a win for the house. Set `CheatChance` to 0 for a fair game.
- Calling him out: right pays a bonus of your bet and undoes the swap, wrong costs a fine of your bet. Set `Accusations` to false to turn it off.

</details>

## Multiplayer

Everyone in the lobby needs Casino Heist 1.3.0 or newer. The host handles the shoe, bets, timers and payouts. Late joiners get the table on the next update. A disconnected player's hand stands. A player without the mod can't enter the room but still shares the shop balance.

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `CasinoHeist.dll` into `BepInEx/plugins/`.

## Configuration

Settings live in `BepInEx/config/Sokenzane.CasinoHeist.cfg` after the first launch. You can also use REPOConfig. The host sets the rules for each shop visit.

<details>
<summary>All settings</summary>

| Section | Setting | Default | Effect |
|---|---|---|---|
| General | Enabled | true | Turn the mod on. |
| Trapdoor | FixedSpot | false | Use the first clear spot instead of rolling a location. |
| Trapdoor | HintCard | true | Leave an ace on the shop floor. |
| Trapdoor | CoverObject | Rug | Choose Rug, Box or None. |
| Help | ShowHowToPlay | FirstTimeEachSession | Pick FirstTimeEachSession, Always or Never for automatic help. |
| Help | HelpKey | H | Reopen the guide even when automatic help is off. |
| Table | PlayerSeats | 4 | Allow 1 to 6 players at a time. |
| Table | HandsPerShop | 10 | Limit rounds per visit. Use 0 for unlimited play. |
| Table | SpeakActions | true | The host lets avatars call out accepted moves through game chat. |
| Table | CameraKey | V | Toggle first person while seated. |
| Table | ConfirmTimeout | 0 | Optional seconds after the first confirmation. Zero waits indefinitely. Try 120 for public games. |
| Table | TurnTimer | 20 | Seconds to play each hand. |
| Dealer | CheatChance | 5 | Percentage chance the dealer tries to cheat each round. |
| Dealer | CheatTells | true | Play the diversion and keep the clues. Off: no diversions, so no accusations. |
| Dealer | BluffChance | 3 | Percentage chance per round that he does the diversion without cheating. It never makes him cheat more. |
| Dealer | Accusations | true | Let seated players call him out after a diversion. |
| Dealer | AccuseKey | G | Key to call him out. |
| Dealer | AccuseReward | 1 | Bonus for catching him, in multiples of the accuser's bet. |
| Dealer | AccuseFine | 1 | Fine for a wrong accusation, in multiples of the accuser's bet. |
| Dev | DevMenuEnabled | false | Enable the host's test menu. |
| Dev | DevMenuKey | F11 | Pick a shortcut. |

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over. Spoken actions at the table use the host's language. The words printed on the table follow your setting at your next visit.

</details>

<details>
<summary>Developer menu (off by default)</summary>

Enable `DevMenuEnabled` and press F11 as host. The first commands work anywhere in a run: end the level and go straight to the shop, or give the team $1K, $10K or $100K. The table commands need the shop. With the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**), they are in its menu. Use Up and Down to select, Left and Right to choose a card, and Enter to run a command.

You can go to the hatch or table, open or move the hatch, force the next draw, force a cheat attempt or a bluff, deal confirmed hands, reset the round limit or print the shoe to the BepInEx log. Force deal and the optional timeout both skip unconfirmed bets. Money changes affect your run.

</details>

## Compatibility

Requires BepInEx and REPOLib. Runs independently of the other Sokenzane mods and uses Photon event 162. The hatch skips areas with gambling-room names it recognises. It hasn't been tested alongside REPOGambling yet.

## AI disclosure

This mod was made with the help of generative AI. The code, the 3D room and dealer (Blender scripts) and most of this README were made with **GPT-6.3 Astra**, OpenAI's model, run through Codex. The design document, the icon, a few fixes and the test menu additions were made with **Claude**, Anthropic's model. Both followed Sokenzane's ideas and direction. Sokenzane designed the mod, tested it in game and decides what goes into each release.

## Source and license

Source code: https://github.com/Sokenzane/REPO-CasinoHeist

Released under the MIT License (see LICENSE).

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/CasinoHeist/
