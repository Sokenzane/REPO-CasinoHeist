# Casino Heist changelog

[1.4.0](#140) | [1.3.2](#132) | [1.3.1](#131) | [1.3.0](#130) | [1.2.5](#125) | [1.2.4](#124) | [1.2.3](#123) | [1.2.2](#122) | [1.2.1](#121) | [1.2.0](#120) | [1.1.0](#110) | [1.0.0](#100)

## 1.4.0

- New cheating acts, picked at random each time: a fake sneeze into his elbow ("Ah... ah... ACHOO!"), or a magic trick where he pulls a chip from behind his ear and tosses it ("Ta-da!"). Either way his other hand covers the hidden card. He no longer points behind you.
- When the floor's rounds are used up, a red CLOSED sign lies on the table, the marquee dims, and the screen says there are no more rounds on this floor. Stools say "Table closed" instead of "Seat unavailable", and the hatch warns you before you climb down. The counter says "last round" during the last one.
- Same rules and network as 1.3.x: plays with 1.3.0 and later.

## 1.3.2

- Sounds are back to the loudness they had before 1.3.1, with the game's volume sliders at their default 75%. They still follow the sliders.

## 1.3.1

- The mod's sounds now follow the game's sound effects and master volume.

## 1.3.0

- **Call out the dealer.** When he cheats, he now points behind you with a "look over there!", keeps a hand on his hidden card and whistles. Press **G** (or the new ACCUSE plate next to LEAVE) until five seconds after the results.
- Right: the swap is undone, the round is paid again as if he had played fair, and the house adds a bonus equal to your bet. He stops cheating for the rest of the visit.
- Wrong: sometimes he does the whole show without cheating. Then the team pays a fine equal to your bet (at least $1K, never more than the team has).
- Only real cheats leave the old clues: a card sliding out of his left cuff, a card back sticking out of his sleeve and the bent corner.
- He doesn't cheat more often than before. New settings: `BluffChance` (3 %), `Accusations`, `AccuseKey`, `AccuseReward` and `AccuseFine`.
- New test command: force a bluff.
- Network change: everyone needs 1.3.0.

## 1.2.5

- The hatch no longer appears where a door swings.
- With [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0, the test commands are lines of its **F9** menu. Without it, the mod's own test menu works as before.

## 1.2.4

- New first line and introduction on the mod page. The mod itself is the same as 1.2.3.

## 1.2.3

- New on-screen texts: the game's own font, no more boxes, and the keys in yellow.
- Holding the key on the hatch ring fills a ring around the crosshair.
- Your turn is announced in yellow and turns orange for the last five seconds.
- Shorter How to play page. It and the warning before you lose a bet now darken the room behind them.
- No network change: plays with 1.1.0 and later.

## 1.2.2

- The dealer cheats less often by default: `CheatChance` is now 5 % (was 10 %). An existing config file keeps its old value; change it in REPOConfig or delete the line to get the new default. Only the host's setting counts.
- No network change: plays with 1.1.0 and later.

## 1.2.1

- The test menu has the same look as the other Sokenzane mods: same place, same layout, only the accent colour changes. Values and ON / OFF states line up on the right, and the panel scales with the screen height.
- The test menu lists the last commands used, across all the Sokenzane test menus.
- The numpad Enter key works in the test menu.
- No network change: plays with 1.1.0 and 1.2.0.

## 1.2.0

- French translation. New `Language` setting (Auto, English, French) in General: Auto follows the game's language. Your own screen only, applied right away; the words on the table change at your next visit.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- Spoken actions at the table use the host's language.
- No network change: plays with 1.1.0.

## 1.1.0

- New icon.
- A short guide opens when you first sit down. Reopen it with H or the ? plate. You can change the shortcut and how often the guide appears.
- Leaving with a locked bet now asks first. Confirm within four seconds to give up your stake. A forfeited hand shows LEFT and play continues for everyone else.
- Everyone in the lobby needs 1.1.0.

## 1.0.0

First release.

- A hidden trapdoor in the shop, at a new spot every visit, leads to BUST STOP: a basement card room with a blackjack table and a dealer with mechanical hands.
- Team blackjack with the shop money: 1 to 6 seats (4 by default), $1K / $2K / $5K / $10K / All-in chips, hit, stand and double, everyone confirms before the deal, 10 rounds per shop by default.
- Table view with arrow-key play, or first person with V. Floating totals and results, and a history of the last five rounds.
- Avatars call out their moves through game chat (can be turned off).
- The dealer reacts when he wins or loses, and sometimes cheats. Watch his sleeve.
- The host runs the game. Everyone in the lobby needs the mod.
- Optional F11 test menu for hosts, also listed in the Sokenzane Dev Hub (F9).
- Made with generative AI (OpenAI GPT-6.3 Astra and Anthropic Claude), see the README.
