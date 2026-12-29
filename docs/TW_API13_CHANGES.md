# AnoMech Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/anomek/AnoMech> (remote `upstream`, default branch `master`). The fork is remote `origin`.
- Base: `edfe74f0d4ae069a4f0e045ab50cee7ac64b60bb`, tag `v0.5.2.0` ("Bump AnoMech to v0.5.2.0", 2026-11-28).
- Evidence: upstream has no Dalamud API 13 revision. Its first commit (`1632aea`, 2026-05-01, the SamplePlugin template) already declares `Dalamud.NET.Sdk/15.0.0`, and every later `AnoMech/AnoMech.csproj` does too, on `net10.0`. This branch is therefore a backport of a current upstream release, not a pin.
- Reference: remote `reference`, <https://github.com/GMO517/AnoMech-tc> branch `master`, a GitHub fork of upstream. Its merge base with upstream is `32fa92a55da61b14c4127d2252881593a849ebc7` ("Provoke and tank swap support", 2026-11-27); its port commit `29ad50717b5091224e7e755f04a4b4e46e099224` is taken here unchanged. Between that merge base and the base above, upstream only adds `5c6023d` ("Run auto-restart always with new seed") and the version bump, and the port commit applied to the base without conflict. The reference's later commits (Traditional Chinese interface, rename to AnoMech-tc, README notice) are not taken.
- Other Taiwan API 13 ports seen and not used: `Knucklesssss/AnoMech-TW` (older base, 0.4.4.0), `sobad2010/AsuMech` and `YS6720/AnoMechTC` (not GitHub forks of upstream, own numbering).
- Submodules: none.

## Changes

- Port commit from the reference (`2115546`, cherry-picked with `-x` from `29ad507`, author YanShou Su). Its message lists each item; in short:
  - `AnoMech/AnoMech.csproj`, `AnoMech.Relay/AnoMech.Relay.csproj`, `AnoMech.Relay.Host/AnoMech.Relay.Host.csproj`, `tests/*/*.csproj`: `Dalamud.NET.Sdk/13.0.0` and `net9.0`; the test project leaves out `Scenarios/Umad/**`.
  - `AnoMech/AnoMech.json`: drops `MinimumDalamudVersion` 15.0.3.5 and the `umad`, `dmu`, `kefka` tags. `AnoMech/packages.lock.json` regenerated for SDK 13.
  - `AnoMech/Core/Compat/`: `SpawnPackets.cs` and `PacketDispatcherCompat.cs` supply the spawn packet structs and the `HandleActorControlPacket` / `HandleSpawn*Packet` calls the Taiwan ClientStructs lacks, resolved by signature and a no-op when unresolved; `SignatureReport.cs` logs every signature's result at startup; `ShuffleExtensions.cs` adds the .NET 10 `Shuffle`; `GaugeCompat.cs` writes the Black Mage and Summoner gauge bits the older structs lack.
  - `AnoMech/Plugin.cs`: back to `IDalamudPlugin` (API 13 has no `IAsyncDalamudPlugin`), `ushort` territory and duty events, leaves the instance and restores on the framework thread when unloading.
  - `AnoMech/Core/Native/Implementations/Pointers/*.cs`: every `[Signature]` fallible; `GameMainPointers.LoadZone` uses a 7.3 signature with six parameters; `GetEventObjectByIndex` uses a pattern unique on 7.3; two struct offsets in `HandleMapEffectSnapshotPacket` wildcarded; `HandleBattleTalkPacket` left unresolved on 7.3.
  - `AnoMech/Core/Native/Implementations/*.cs` and `Interop/*.cs`: raw offsets for fields the older ClientStructs lacks; `ZoneControl.cs` calls the six-parameter `LoadZone`, skips when it is unresolved, and reads and writes the weather force flag by offset; `LayoutInstanceDiagnostics` keeps only `IsActive`.
  - `AnoMech/Core/SimObjects/ISimPartyMember.cs`, `SimEnemy.cs`, the tests' `TestRelay`: C# 14 `extension` blocks and `field` rewritten for C# 13.
  - `AnoMech/Core/UserActions/Jobs/*StateHandler.cs`: Black Mage and Summoner gauges through `GaugeCompat`.
  - `AnoMech/Scenarios/ScenarioCatalog.cs`: the nine Dancing Mad (Umad) scenarios unlisted, since that ultimate is 7.51 content with no sheet rows, actions or VFX on the 7.3 client. Their code stays for the multiplayer protocol. This removes them from the menu, the only player-visible feature change.
  - `AnoMech/Windows/*.cs`: debug windows rewritten for the older structs; `IconColor` settings removed.
  - `tests/AnoMech.Tests/**`: Umad tests marked `Ignore`.
- `AnoMech/Windows/ActorControlDebug.cs` (`98e4cc6`): `Enumerable.Reverse(args)` instead of `args.Reverse()`, which binds to the void `MemoryExtensions.Reverse(Span<T>)` on this toolchain and broke the Debug build (and so the test project). The window is `#if DEBUG`, so Release was unaffected.
- `AGENTS.md`: Taiwan section prepended above upstream's own guide. `docs/TW_API13_CHANGES.md`: this record.
- Traditional Chinese (Taiwan) interface localization: added `AnoMech/Loc.cs`, embedded `AnoMech/Localization/zh-TW.json` (554 catalog entries) in `AnoMech/AnoMech.csproj`, recorded the string audit in `docs/zh-TW-inventory.tsv`, called `Loc.Init`/`Loc.Dispose` in `Plugin.cs`, and wrapped the player-facing text with `Loc.T`/`Loc.F` in the windows (`Windows/{MainWindow,ConfigWindow,MultiplayerUi,PartyPanelWindow}.cs`), the command help, the chat, toast and failure messages (`Core/Game`, `Core/EnemyActions`, `Core/Map`, `RunController.cs`, `Multiplayer/MultiplayerManager*.cs`), the start-blocked reasons and the safety-stop dialog (`Core/Native/Implementations/ZoneControl.Guard.cs`), and the scenario settings panels, conflict messages and failure reasons under `Scenarios/` (Ucob, Uwu, Tea, Dsr, Top, Fru). It shows Chinese only while Dalamud's `UiLanguage` is `tw`. Duty, scenario, strat and waymark names stay English where they are saved or used as ImGui IDs (`IScenario.FullName`, `LastSelectedScenario`) and are translated where drawn (`IScenario.LocalizedDisplayName`/`LocalizedFullName`, `Loc.T(zone.Name)`); duty names come from the catalog with the Taiwan `ContentFinderCondition` cells cited, with no Lumina read. `static readonly` label arrays and `const` labels became properties or locals so a language switch shows at once, and the death and failure reasons of `EnemyAction.DeathExplanation` and `EnforceArenaBoundary` are translated where they are used. The party presets' job names come from the `ClassJob` sheet. Strat and community names (NAUR, LPDU, JP · Mana, Tuufless, role and phase tags) and the `MECHANIC FAILED` banner (drawn in the Latin-only TrumpGothic68 game font) stay English; the lobby summary the host sends the peers, exception text and the diagnostic reasons of the zone guard stay English. Hard-coded where the catalog cannot reach: `Punchline` and `Description` in `AnoMech/AnoMech.json`.
- Cross-vendor review of the localization (Codex `gpt-6.2-sol`): 63 of its 72 suggestions applied (Taiwan names for the FRU spells, Dark High Jump, Dynamis 潛能量高漲, Everlasting Light 無盡光之鎖, Hello World 近端/遠端 tethers, Searing Wind 灼熱, the DSR P3 north stack point as 北側集合, and wording fixes); 9 left out because they add explanation the English lacks. Player terms unified: host 房主 (verb 建立房間), ban 禁止加入. The Near/Far options keep 近/遠, since the TOP P2 and P5 options share one catalog key.

## Branch `tea-scenarios`

Features upstream lacks, so they stay off `api13`:

- TEA regions, in all five scenarios. `TW` comes last, so upstream's own strat stays the default, and in P4's two Fate Calibrations `Tuufless`; the Final Word has only `TW`. The `TW` region has the `Caviar` waymarks, the others upstream's `PF Trines`, with no choice between them (`TeaZone.OfferedWaymarks`):
  - `TW` holds 1211, 斷絕 34 固定 and, in the three P4 scenarios, `Caviar`. That is what the Taiwan party finder plays by [a Bahamut round-up](https://forum.gamer.com.tw/C.php?bsn=17608&snA=30348) (P1無視 1211 / SEP改 / 時停腦死 34固定 / P4魚子醬) and by the descriptions of the Taiwan clears a YouTube search finds (2026-12-30, up to four searches of 25): 40 videos from 30 channels name 1211 and none 1256, 31 from 22 name 34 固定, 31 from 23 name 魚子醬 in P4. [One clear](https://www.youtube.com/watch?v=Otsh-H4K2Kg) links the guide for each part.
  - `NA` holds `1256` and `NAUR`: [a Primal guide](https://ultistrats.com/guides/tea/) plays 1256, and [NAUR](https://naurffxiv.com/ultimate/tea) is a North American community whose cheat sheet has the same Wormhole lanes, tower order and tank and healer sides as `NAUR` here, and whose page gives the `PF Trines` waymarks (which marked player takes which side was not checked). `JP` holds `Tuufless`, whose [guide](https://ffxiv.tuufless.com/elemental/tea/) is for Elemental, a Japanese data centre, though in English.
  - Not added, each named by few of those clears: 斷絕 KOM (4), 斷絕 雲玩家改 (1; [the odd numbers take Brute Justice's side](https://www.youtube.com/watch?v=5SKS9mPynfA), after Caviar's guide), Tuufless (2) and ぬけまる in P4 (1). What KOM and ぬけまる's P4 do is not checked.
- `Scenarios/Tea/I1LimitCut/TeaI1LimitCut1211Ai.cs`: the 1211 strat for TEA Limit Cut. The lines the pairs stop on match [Nukemaru's guide](https://www.youtube.com/watch?v=AMdtMyvbPNs) at 24:13, the one Taiwan clears link: the second blast for 1 and 2, the fourth for 3 and 4, the sixth for 5 and 6, the seventh for 7 and 8.
- `Scenarios/Tea/P4FateCalibrationAlpha`, `P4FateCalibrationBeta` and `FateProjection.cs`: TEA P4's two Fate Calibrations, solo only (no `IMultiplayerReplayable`). Mechanics and ids follow BossMod's TEA module and the Action sheet, cactbot for the two orders' ids. No P4 replay was available:
  - The images' and projections' timings, the projections' walks, weather, BGM, arena map effects and how far apart the march's two ends may be are figures from [Simulant](https://github.com/lancepokaiwang/Simulant)'s Traditional Chinese edition (GPL-3.0; numbers only, no code), which read them off one Taiwan combat log. β has two mirrored futures: one is that log's, the other its mirror image. The projections run at 6y/s: that log's arrivals on the second α leg, the second β leg and the β walk fit it from one shared departure each, bar the one projection that skips a β leg. α's orders, 4.1s apart, agree between that log, BossMod and cactbot.
  - What is random comes from [an analysis of P4](https://k.sina.cn/article_1649185463_624c92b702000q2ha.html) and [a walkthrough](https://na.finalfantasyxiv.com/lodestone/character/6463428/blog/4599872/): any image gives α's first order, one of the middle two the second; the projections' spots and sentences are random; the projections obey the first order and break the second, which strikes only Defamation's and the three without a sentence.
  - α has two strats, which differ only in the sides across from the safe image: `Caviar` (Shared Sentence east, Aggravated Assault west, as two Taiwan clears play it) and `Tuufless` (the reverse). In both, bots obey Ordained Motion by jumping on the spot (`AiManager.Jump`); the jump's five packets (times, heights, flags, speed byte) are the medians of 429 other players' jumps in the user's own replays, and what the client does with them is read off its move controller (gravity -30, 0.3s behind the packets, heights as limits). The player also obeys it by having moved within the last 0.3s, so landing between two jumps does not fail; how the server treats a landing is UNVERIFIED, though that log has four players pass who had jumped 0.6 to 1.0s before the order. β has `Caviar` and `Tuufless` (that guide's spots). `Caviar`'s spots are off [Caviar's P4 guide](https://www.bilibili.com/video/BV1DD4y1t7LZ) at 11:40 to 14:20, scaled by waymarks A and C, to about 1y: the light beacon at the edge past A and the dark one at the edge on B (the user's own pull of 2026-12-25 has both within 1.2y), the far tether's dark by our 3 and the lights and near dark by our 4 (the guide's own 3 and 4 are swapped), the five stacked at the edge past A, the two stacks 7.2y north and south. For the spread the guide only leaves the middle to a healer: the user has H1 take it, and the other seven keep `Tuufless`'s ring.
  - The forced march, 20y at 5y/s from 1s after the orders until they run out, is measured off [a Taiwan clear](https://www.youtube.com/watch?v=V0Fvq75kLLs), scaled by the same player's own run right after it. It is walked, not slid: the client's forced-move controller holds the order's own id (2148) with a speed taken from the status. The player goes through that controller's position mode (`ForcedMove.Walk`, `HandleForcedWalkPacket`), read off the Taiwan client; UNVERIFIED in game.
  - The `Caviar` waymarks are the ones Taiwan's Caviar parties place, from that clear and the same combat log.
  - β's party tethers and their two statuses (1123, 1124, without a timer) go out with the march's orders, light end to dark, and the statuses go 7.0s later, just before the verdict: read off one β pull in the user's own combat log (2026-12-25). That the fight's drawn tether goes with the statuses is UNVERIFIED. The same log's α gives the party neither tether nor sentence status in that part.
  - Still `UNVERIFIED`: damage delays, and the ActorControl that makes the projections translucent.
- `Scenarios/Tea/P4FinalWord`: the Final Word through both Optical Sights, what Chinese players call 0.5測, solo only:
  - Timings are one clean pull in the user's own combat log (2026-12-25), 1s later here; BossMod's TEA module and cactbot's timeline agree. The same pull has the march begin 1s after the orders and cover 20y at 5y/s, as β's does.
  - Random: the fates, which order comes first, whether the stack or the spread comes first, and the two stack marks. The second order is always the opposite of the first, and the second Optical Sight the other kind ([Caviar's P4 guide](https://www.bilibili.com/video/BV1DD4y1t7LZ), [an illustrated guide](https://gl.ffsusu.com/jy/shenshen/p4a.html)).
  - The one strat, `Caviar`, takes its spots off that guide's diagrams at 2:17, 4:13 and 4:20, scaled by waymarks A and C; the log's light beacon stood on the same spot, and two Taiwan clears show the same strat in their macros. The guide leaves two marks on one side to the players: here one marked player crosses, the ranged damage dealer first ([a Taiwan clear's macro](https://www.youtube.com/watch?v=Otsh-H4K2Kg)). Which healer takes the middle is a choice.
  - A stack kills with fewer than three. The log has three live, the guides ask for three to five, and Caviar says two can live with enough mitigation. β still asks for four.
- `ForcedMarch.cs` and `TeaP4.cs`: the march and the orders' check, moved out of β and α to be shared. New for β too: a beacon dead when the orders begin kills its followers (both guides). The fight does it at the beacon's death.
- `SimCharacter.LoseHealth`: in every scenario a hit now takes its flytext's share of 100,000 off the party member's HP bar, never below 5%, and 20% comes back every 3s in place of healers. For show: what kills is still `DamageCheck`'s call.
- `Wormhole`, TEA P3, is shown as 斷絕, and has a second strat, 34 固定 (`TeaP3WormholeFixedThreeFourAi`). Up to 0.5.2.9 it was called `Caviar`, wrongly: Caviar's own Wormhole puts the odd numbers on Brute Justice's side and the tanks south.
  - It is [Nukemaru's guide](https://www.youtube.com/watch?v=3wtfeXognIY) at 11:05: odd numbers west and even ones east whichever side Brute Justice takes, 3 south-west, 4 south-east, the wormholes 5 and 6, 7 and 8, 1 and 2; for the Enumerations tanks north, healers south, the two marked split by D1 > D2 > D3 > D4 from north to south. [A Taiwan clear](https://www.youtube.com/watch?v=Otsh-H4K2Kg) shows the same numbers in its macro (7:40) and the north and south Enumerations (8:05).
  - 24 pulls in the user's own combat logs (2026-12-19 to 26) agree, 11 with Brute Justice north-east and 13 north-west: Super Jump lands on the south-west player in 10 of the 11 (the other on the west edge) and on the south-east one in all 13.
  - It differs from upstream's `NAUR` only in the Enumerations, whose spots are off the same guide's diagram at 14:46, scaled by the arena's red dots (13y west and north of the centre). The diagram has D4 north and D2 south, against the priority written beside it; the written one is used. Up to the first 0.5.2.10 builds the spots came from Caviar's diagram, turned round.
- `IBattleCharaProxy.Appearance`: reads a human character's gear and customize bytes, for projections that look like their player.
- FRU region `TW`, in two scenarios; the others keep NA and JP:
  - `FruZone.OfferedWaymarks` gives the region the `JP · Mana` waymarks alone, whose colours and numbers its strats read; the other regions start on `Inner Circle` and offer both. A layout the user picks is remembered per zone and default, so a pick under one default leaves the other alone.
  - `P3Apocalypse`: 安基 (`FruP3ApocalypseTwSafeSpotAi`, the region's default) and 啟基 (`FruP3ApocalypseTwLightAi`), both as the user named them, Taiwan parties mostly playing the first. They are upstream's `JP · Mana` but for the spoke each group reads off its markers, tanks and healers D, 4, A, 1 and damage dealers B, 2, C, 3: 安基 reads the first safe spoke, 啟基 the first light and then its neighbour against the roll, which is what `JP · Mana` already does. Six of the eight patterns come out the same; lights on 1 and 3 rolling anticlockwise and on 2 and 4 rolling clockwise swap the two groups' sides. Both are defined, and compared over the patterns, in [Nukemaru's guide](https://www.youtube.com/watch?v=4gWtS7GWiFQ) at 13:15 and 22:50; [Simulant](https://github.com/lancepokaiwang/Simulant)'s Taiwan defaults (`FruStrategy.cs`) and [FRU-Sim-zh-TW](https://github.com/jerrysimon/FRU-Sim-zh-TW) agree on the sides, the swaps, the priority and the off tank baiting.
  - `P4CrystallizeTime`: `FruP4CrystallizeTimeTwAi` is `JP · Mana` with the Y return: MT and ST ahead on the left and right, the other six ahead of the middle, facing the second Tidal Light's origin. The spots are off [Nukemaru's P4 guide](https://www.youtube.com/watch?v=nX2kfaMnCiU) at 14:10, scaled by waymark A; Simulant and FRU-Sim-zh-TW stand within about 4y of them. Its first spread example, at 14:30, is the one `JP · Mana` already plays. Bots use knockback immunity 2s before Return ends, so it holds the first Hallowed Wings and is gone by the second (same guide, 15:08).
  - The Y puts some of the same players in front of both wings, so with this strat only, the second wing on Magic Vulnerability Up is survivable with 30% mitigation, 40% for the tank in front: that guide's figures (13:50), UNVERIFIED in a log. It is asked only of a human, and only with the mitigation setting on.
- 48 entries in `Localization/zh-TW.json` for the above.

## Build and package

`$DALAMUD_HOME` (machine-local environment variable) points at the Taiwan Dalamud API 13 injector directory. The commands pass it explicitly as `DalamudLibPath`.

Build command, run from the repository root:

```bash
dotnet restore AnoMech/AnoMech.csproj "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build AnoMech/AnoMech.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
python tools/run_tests.py
```

`tools/run_tests.py` is ours: it splits `AnoMech.Tests` over processes, each with its own `TestResults/scenario-runs/shard-<n>/`. `AnoMech.csproj` and `tests/Directory.Build.props` turn the optimizer on in Debug for it; Release packages are unchanged.

Last verified build: 2026-12-30, commit `4568d89` on `tea-scenarios`, 0.5.2.10, deployed for the in-game check and not published; the published one is 0.5.2.9, commit `c6911ef`:

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 0.5.2.0 in the DLL; the published manifest carries the one `scripts/build_plugins.py` in the home repo stamps from `twPatch` (0.5.2.10 at patch 10).
- Package: `AnoMech/bin/Release/AnoMech/latest.zip`.
- Tests: `AnoMech.Tests` 1327 passed, 1 failed (FRU P3 Ultimate Relativity on seed 1592446355), 51 skipped (the Umad tests) at `4568d89`, and the 9 TEA strats at 600 seeds each. FRU P3 Ultimate Relativity rolls random seeds and fails on some (310456797, 1294746717), on `api13` too, so a run can show 1 failure.
- Signature scan (`scripts/sigscan.py` in the home repo, Taiwan `ffxiv_dx11.exe`): 45 patterns, 44 found. Missing: `HandleBattleTalkPacket` (`AnoMech/Core/Native/Implementations/Pointers/PacketDispatcherPointers.cs`), fallible and nullable, so BattleTalk lines are skipped. `HandleMapEffectSnapshotPacket` matches twice, as upstream expects (two identical bodies).

## Runtime verification

Confirmed in game: β's tethers between the players, from the march's orders to the verdict (0.5.2.7, 2026-12-25); β's `Caviar` spots and the north and south Enumerations of 斷絕 (0.5.2.8, 2026-12-26); FRU's `TW` region, reported OK as a whole: its waymarks, 安基 and 啟基, and the Y return (0.5.2.9, 2026-12-30); nothing else item by item. The user has run TEA P4's scenarios in the Taiwan client (2026-12-23 and 24) and reported what looked wrong: no arrows to the projections, a march too fast and then dragged instead of walked, bots stepping forward for Ordained Motion. Each is changed in 0.5.2.4, and the unnatural jump they reported there in 0.5.2.5; no second look at either is reported yet.

Pending for `tea-scenarios`, from before 0.5.2.8:

- α and β: arrows from each player to their projection, translucent projections, floor and weather, the Caviar waymarks.
- β: the march is walked by bots and by the player, who has control again right after it; three images jump.
- α: bots jump on the spot for Ordained Motion. 0.5.2.4 sent an apex of 1y, which the client held the jump under; the user reported it as unnatural.
- α: a jump that lands just before Ordained Motion still obeys it.
- Any scenario: a survived hit lowers the HP bar, which fills again.

Pending for TEA's regions, new in 0.5.2.10:

- All five scenarios show region buttons, `TW` last; `NA` (1256, `NAUR`) or `JP` (`Tuufless`) is selected at first, and the Final Word has `TW` alone. The strat of 斷絕 under `TW` reads 34 固定（ぬけまる）.
- The waymarks change to `Caviar` on picking `TW` and back to `PF Trines` on leaving it, and no region shows a waymark row. FRU under `TW` has `JP · Mana` and no row; its other regions keep the choice.
- 斷絕 34 固定: for the Enumerations the marked south player stands outside the healers, and the two unmarked step out about 8y east and west.

Pending for the Final Word, new in 0.5.2.6:

- The four fates' icons on the party, then the orders' in their place; the white or black sword of each order.
- The march is walked by bots and by the player, who has control again before the second order.
- The stack and spread marks over the party, and the Reprobations' effects.

Pending in the Taiwan client:

- Load and unload AnoMech; the startup `SignatureReport` in the Dalamud log lists only `HandleBattleTalkPacket` as missing.
- In an inn, start a scenario of each ultimate (UCoB, UwU, TEA, DSR, TOP, FRU): the zone loads, the party and boss spawn, casts, VFX, tethers and the HUD show, and resetting or leaving restores the inn.
- Black Mage and Summoner gauges while playing those jobs in a scenario.
- Weather changes during a scenario (the force flag is written by offset).
- Multiplayer with another AnoMech client, if used.
- Dancing Mad is absent from the scenario list.
- With Dalamud language set to `tw`, open `/anomech` and verify the main window (scenario list with the six ultimate duty names, status line, Start, Stop and Leave buttons, Setup and Scenario settings sections with each ultimate's option labels and compass directions), the Settings window, the multiplayer setup screen, the party panel, the tooltips, `/xlhelp` entries for `/anomech` and `/ano`, and the chat lines of a run (`[AnoMech]` Starting, a death, Mechanic failed, Run failed); the `MECHANIC FAILED` banner stays English by design. Then switch Dalamud to English and verify all of these revert to English, and that the selected scenario is still restored after a restart.

## Rebase policy

Upstream stays on API 15, so no upstream revision is API 13. To move to a newer upstream release, branch from its tag, cherry-pick the port commit and the later local commits, rebuild against the Taiwan Dalamud, rerun the tests and `scripts/sigscan.py`, and fix what the newer upstream adds on top of the API 15 surface (new ClientStructs members, C# 14 syntax, new signatures). A newer reference port of the same upstream release can replace the cherry-picked port commit. Set `twPatch` back to 1 when the upstream version changes.
