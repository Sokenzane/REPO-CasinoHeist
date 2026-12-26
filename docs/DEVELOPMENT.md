# Casino Heist development

[Build](#build) · [Assets](#assets) · [Game integration](#game-integration) · [Table rules](#table-rules) · [Network](#network) · [Verification](#verification)

## Build

Run from the CasinoHeist project root with the .NET 8 SDK. The project targets netstandard2.1 and uses Krafs.Publicizer 2.3.0 on Assembly-CSharp. Override `REPOManagedDir` and `BepInExCoreDir` on the MSBuild command line for a different local build.

```powershell
dotnet build CasinoHeist.csproj -c Release
dotnet run --project tests/Rules.csproj -c Release
.\scripts\build.ps1
.\scripts\package.ps1
python tests/verify.py
```

The build script installs only in Taxman Dev. Use `-BuildOnly` to skip installation. It preserves the first `mods.yml.bak-casino` and appends the local entry if absent. Updates replace changed files through staging and patch the Casino Heist version in mods.yml. For a future version bump, review the existing entry separately. Packaging builds without touching the profile and uses a six-file allowlist.

The current Black Market manifest specifies BepInExPack 5.4.2100 and has no REPOLib line. Casino Heist uses that pack minimum plus the requested REPOLib at the installed Taxman Dev version, Zehs-REPOLib-4.5.2. The website field stays empty until a project URL exists.

## Assets

Use a Python environment with bpy 5.3.1 and NumPy. From the project root run the following with that interpreter.

```powershell
python -B tools/blender/bake.py dealer
python -B tools/blender/bake.py room
python -B tools/blender/render_astra.py
```

`model.py` builds the scene in metres. Blender +Y faces the dealer and +Z points up. The exporter swaps Y and Z and reverses triangle winding. Pivot-relative positions, normals, texture coordinates and triangle indices go into BMV1. Each BMA1 holds bottom-up RGB pixels combining Cycles diffuse colour and ambient occlusion. The room uses 1024 x 1024. The dealer uses 2048 x 2048 with four pixels of bake padding. The bake batches by node and pigment. The renderer reads the exported files and stages sample hands, studio lights and the icon separately. The shared brand directory was absent, so the local Black Market icon supplied the plinth, hazard band and S stamp reference.

The room includes a centred BUST STOP marquee, a stocked bar, wall decorations and warm accent lights. The atlas uses trilinear filtering, anisotropy and a negative mip bias. Compare [overview](preview/overview.png), [room](preview/room.png), [cheat](preview/cheat.png), [diversion](preview/divert.png) and [gloat](preview/gloat.png) with the running game. The poses illustrate the intended motion.

For a dealer-only pass, bake the dealer and run `python -B tools/blender/render_astra.py --dealer`. This leaves the icon and hatch previews intact. The preview loader reads the BMA1 dimensions and the exported vertex normals. It rotates each limb from the downward rest axis and scales only along its length. The poses sample SceneSet targets in Blender coordinates. See the [turnaround](preview/dealer.png), [face](preview/face.png), [hands](preview/hands.png), [deal](preview/deal.png), [sulk](preview/sulk.png) and [blackjack reaction](preview/surprise.png).

`dealer.py` builds the head, clothing, articulated arms and hands. Each mechanical hand is a single rigid rig node with three segmented fingers, hinge pins, a thumb and replaceable pads. The two casts have different bends for gripping and dealing. The hinge pins are modelled details. Only the wrists animate within the hand assemblies. The rig uses nine exported nodes. Hips is at the origin. Chest and Head pivot at (0, 0, 0.78) and (0, -0.05, 1.37) in Blender. UpperArm, ForeArm and Hand on each side share X at +/-0.402 and Y at zero. Their Z origins are 1.274, 0.844 and 0.414 m, with downward rest lengths of 0.43, 0.43 and 0.30 m. Shoulder, elbow and wrist transforms track the shoe and card target. The forearm stretches during extended reaches. The room export contains one stool, one seat marking and five chip types. Runtime copies, text, collider shapes, four suit silhouettes and the folded corner add geometry beyond the source count. Warm point lights, programmatic audio and TextMeshPro labels are created locally. The previews are Blender renders, so compare colour, scale, lighting and rig motion in game.

The [idle chip](preview/grip.png) is attached to HandL during the slide. The wrist translates parallel to the felt. HandL rests 0.956 m above the floor. In Unity hand-local space the chip mount is (0.054, -0.267, 0.115) m, with a -90 degree rotation about X. The pressure shoe bears on the chip and the thumb jaw touches its outer inlay. A quarter turn maps the chip base to 0.841 m. During sweeps and reactions the chip stays at the last slide position. The rack ends at X = -0.83 m. SceneSet constrains joint positions after animation blending and permits a [long deal](preview/far.png) in front of the rack. See also the [sweep](preview/sweep.png).

Run `python tests/clearance.py` after baking. It bounds exported vertices using the allowed joint intervals, axial scaling and radial distances, then reads the idle wrist and grip offsets from SceneSet and compares the shoe, thumb jaw and felt heights to the baked chip. Keep the joint intervals aligned with SceneSet when editing the animation.

## Game integration

Help is local to the persistent Casino component. ShowHowToPlay uses a three-value picker and HelpKey uses KeyChoices. The four-second warning uses unscaled time. A walk attempt returns a locked player to the stool and never repeats the confirmation automatically. The local guide does not pause host timers.

Controls.Options keeps fixed chips navigable even at zero funds. Controls.Affordable checks available money on activation, and the host validates the request. Confirmation, turn and the existing all-in reservation still restrict the menu. Controls.Select takes horizontal and vertical steps separately. The first row of choices in the list follows local X under Layout.Facing for every stool. Confirm and Leave are separate single-button rows above and below it. Horizontal movement clamps. The stored control ID preserves the column across gaps and falls back to the nearest available choice. The overview uses 27.5 degrees of pitch and a minimum vertical FOV of 72 degrees. Side captions are projected bottom first so overlap handling keeps them in plate order. The movement prefix refreshes SemiFunc.InputDisableMovement while seated in overview. After accepting a move the host calls PlayerAvatar.ChatMessageSend on the actor with en-US when Table.SpeakActions is enabled. The game uses ChatMessageSpeak locally in solo and ChatMessageSendRPC with MasterAndOwnerOnlyRPC in multiplayer.

The third-person camera interpolates in LateUpdate within the player side of the basement. Its original pose and FOV are restored at frame end and on teardown. CameraKey selects the local shortcut. First person uses the game camera for interaction. Both views project card and stake anchors to screen space for fixed-size, shadowed scores. The host sends confirmation flags in each hand. Older 1.0.0 builds use an incompatible snapshot.

The shoulder used to be in world coordinates while elbow and wrist were room-local. Convert it back before calculating direction and scale. The table labels, inputs and cards share a rotation derived from stool to spot. The lamp hangs off axis. Rebuild only the room export with the room bake command and refresh the table previews with the render command plus --table.

Inspected the installed managed assembly with Mono.Cecil, including the IL of the following methods. ILSpy installation failed during NuGet TLS negotiation. The profile already supplied Cecil.

- `SemiFunc.RunIsShop` checks the current level. A generated level and live shop, stats, round, game and network managers gate play. Spawn search waits 1.5 seconds and retries up to five times.
- `SemiFunc.StatSetRunCurrency` calls `PunManager.SetRunStatSet`. On the host this writes the run stat and sends the game's SetRunStatRPC. `ExtractionPoint.StateActive` reads run currency and multiplies by 1,000. The cached ShopManager total is used in stock selection. The mod leaves stock alone and calls `CurrencyUI.FetchCurrency` after writes and client snapshots.
- `PlayerAvatar.SpawnRPC` requires the master and changes spawn data. Travel instead calls the local grabber's `ReleaseObject(-1, .65f)` and `OverrideGrabDisable`, fades and positions the owner's controller, avatar, bodies, visual position and interpolation state. Ordinary game replication carries movement. The built-in out-of-bounds test checks below Y = -100. The hatch search avoids floors below -65.
- The floor search estimates bounds from shop item volumes, level points, extraction and truck anchors. It checks a flat 1.4 m square, 2 m of clearance, proximity to a wall, sight to an anchor and distance from extraction and the estimated truck route. Main aisle avoidance is geometric. If no suitable spot appears, the visit skips the room. FixedSpot takes the first passing candidate. REPOGambling was absent. The filter looks for gambling, dirtygames, casino, slotmachine and pokerroom in object ancestry and excludes large matching collider bounds. Check the actual prefix in a combined game.
- The hatch overlays the existing floor. The opening is a dark inset with a light. Cover movement is a synchronized slide, triggered by proximity or interaction. The room is 30 m below the first hatch. A developer re-roll moves the return point and hint while preserving the occupied room. Seating moves the local player onto a cushion collider with a short renewed crouch override. Movement releases the seat.
- Harmony prefixes on `TruckScreenText.ShopCompleted` and `RunManager.ChangeLevel` finish dealt hands by standing, send an ending snapshot and return the local player before teardown. Live transition order and forced disconnections require testing.

## Table rules

`Blackjack.cs` depends only on the base class library. The wallet delegates read the live balance before each debit and credit. Bets are reservations until the deal. All-in reserves the uncommitted balance at selection time. If spending at the shop invalidates the combined stakes, the host clears the reservations. In BUST STOP, Enter or the centre plate sends Confirm with the displayed amount. The host checks that amount, locks the pick and counts every occupied seat. An unconfirmed departure releases the reservation. A confirmed voluntary departure charges the locked stake immediately before the deal. Both recheck readiness. ConfirmTimeout defaults to zero. A positive timeout starts on the first confirmation. Timeout and host force-deal clear tentative bets and use only confirmed stakes. Each hand has a single turn timer and disconnects auto-stand. A voluntary exit during play keeps the original debit, suppresses the payout and records LEFT. The host rejects a leave amount that differs from the current lock.

Six decks use card numbers 0 through 51, grouped by suit in spades, hearts, diamonds and clubs order. The cut is checked between rounds at fewer than 78 cards. A forced draw uses the chosen card even if all its copies have gone. Natural blackjack proceeds directly to reveal if the dealer has it. When a cheat is queued, the host compares complete compulsory dealer draws against possible hole-card swaps. It accepts a switch only when a net house loss becomes a net house profit. It cannot retroactively create dealer blackjack. The developer command guarantees an attempt, so some rounds have no legal switch.

Settlement leaves the host in Results with no timer. Seat changes and rejected requests preserve the cards, payouts and dealer hand. FinalBet preserves the settled stake separately from live Bet reservations. The next valid selection opens betting. Only a new deal clears the hands. The results chip row sits over the idle action plates so the cards remain visible. At the round cap the final table stays visible through the end of the visit.

Pay records one newest-first summary per round. Each entry contains the round number, signed team net in whole thousands and one outcome byte per configured seat. Team net sums amounts paid minus final stakes including doubles. It excludes unrelated wallet changes. History is capped at five entries per visit and travels in every CHS, including heartbeats. During Results the existing hand fields supply the detailed HUD and table. The client never reconstructs history from local events.

Settlement counts half-thousands. An odd natural payout leaves $500 on the team ledger until a second such payout during the visit. The HUD shows this amount. The game's integer balance cannot represent a final unpaired $500, which expires on shop exit. Only full thousands can be spent.

## Network

Photon event 162 uses protocol 6 and reliable messages. Protocol 6 adds the diversion, accusation window, accuser seat, verdict and bonus to the table view, and the Accuse action. CHS includes the forfeited flag per seat, the LEFT outcome in history, the phase start on the Photon clock for dealer reactions and the settled stake for each hand. CHS contains the visit ID, sequence, hatch, basement, hint, cover, opening and exit state plus a binary table view. Only the current master can send accepted snapshots. The host publishes changes and a heartbeat every two seconds. The private shoe uses a seed independent of the public visit ID. The host keeps the hole card outside the view and sends -1 until reveal.

CHA carries the visit, round, action, argument, sender sequence and observed table revision. Identity comes from Photon. The host checks seat distance, ownership, round and move validity. Turn requests also check the revision. The look direction and hold duration are local controls. Clients move their own avatar. Host migration during a live hand is unsupported.

## Verification

The standalone test runner exercises the engine and binary view without Unity. The Python verifier checks the installed profile against its backup, ZIP entries against the project, PNG dimensions, embedded assets, geometry, dealer rest extents, normals and triangle budget. Neither runs the game. See [the handoff](ASTRA_REPORT_8.md) for the live test plan.
