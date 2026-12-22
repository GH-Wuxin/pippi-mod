# Pippi replay regression

## Multiplayer boss checks

Run `light-chirou-party-N` or `light-ppy-party-N` with N isolated processes, the same shared test directory, and one seat ID per process as described below. The last seat plays Pippi. Check every seat's report. The test covers shared full-combo recovery, incomplete charts, Block, spinner damage across seats, the displayed heal and the applied heal. For parties above four it also checks the compact rematch prompt and seat colors. This exercises the combat engine directly and skips matchmaking.

## Elite encounters and Dan Trial

Run `light-trial-party` in four concurrent headless processes with Steam disabled. Give each process its own fresh profile, log and `PIPPI_REPLAY_REPORT`. Set `PIPPI_PARTY_SEAT` to 1 through 4 and point all four copies of `PIPPI_PARTY_DIR` at the same new, empty directory. The directory carries packets and synchronization markers for one run. Seat 1 hosts, seat 3 holds Dan Trial, and seat 4 disconnects in the second act.

This exercises the native message bus and combat synchronization over a local file transport. It checks Rattle Oni's displayed and resolved attacks, a split vote, unanimous consent with a late gold pickup, rematch rewards and a disconnect during the next vote. The single-player suites are `light-r3-trial-yes` and `light-r3-trial-no`.

Use `light-rattle-drain-pair` and `light-rattle-drain-four` to check alternating cards from different seats. Run `normal-finale-revised-agentnew` with a rendering driver to save `agent.png` beside the report. Headless runs check the draw order and visibility of the live cutouts.

## Light V7

Run one suite per isolated, offline game process with a dedicated user directory and a matching build of ReplayCheck. Use the same release DLL, PCK and manifest for all suites. Keep Steam disabled. The local setting is captured at the start of a new run.

| Suites | Coverage |
| --- | --- |
| `light-charts-forms`, `normal-charts-forms`, `light-charts-english-forms`, `normal-charts-english-forms` | Registry, starting decks, descriptions before and after upgrade and loading each of 49 audio cues |
| `light-charts-0` through `light-charts-5` | Controlled resolution of 148 non-party cards. Run The Unforgiving and Score V2 separately because they change turns |
| `light-charts-guard`, `light-charts-costs`, `light-score-turns`, `normal-score-turns` | Enemy attacks, parries, hand discounts, glow and turn control |
| `light-charts-hits`, `light-charts-sequence`, `light-charts-pay`, `light-charts-payments` | Per-hit block events, extra hits, stacking, overlapping combos, resource payments, empty BPM meter and refunds |
| `light-charts-live`, `light-charts-cycle`, `light-charts-autoplay`, `light-charts-turns` | Native manual play, recovery, exhaust, automatic plays and cross-turn state |
| `light-charts-bonus`, `normal-charts-bonus` | Separate costs and Normal's temporary BPM and Combo bonuses |
| `light-chart-pair`, `light-network`, `light-catalog`, `assets` | Two simulated local seats, rule selection, catalog and resource checks |

Run `light_v7_motion_check.gd` with a rendering backend and a 1000 × 760 viewport. Its 516 frames cover the 32 new tracks and selected changed effects. It also checks registration, visible strokes and the number of active canvases.

## Earlier regression suites

Some earlier Light expectations refer to released versions. Check their rules against the V7 design before using them as balance requirements.

Run each of `normal-common-expansion`, `light-common-expansion`, `normal-uncommon-expansion` and `light-uncommon-expansion` in a fresh isolated session. These suites check solo pool membership, descriptions and controlled plays of the 15 Commons and 10 Uncommons. They do not measure how often cards are offered by rewards.

Use a suite ending in `-score-turns` to test Score V2. Prefix it with `light-` for Light. Both modes exercise native hand exhaustion, Dark Embrace, upgrades, Mod Form keywords, replay, actual bonus turns, Nightcore and Bancho DT. The test also sets the ppy forced-action flag briefly to check that the credit survives the override.

Use a suite ending in `-december-cards` for the eight card changes. Prefix it with `light-` for Light. The `summit-story-clean` suite reads the entire summit dialogue and checks the no-damage farewell. `summit-story-auto` skips halfway and checks an Auto finisher. Both exercise the vote decision and use a controlled final phase. In a rendered run the Auto suite sends the click to the isolated Godot viewport and captures the skip button and farewell.

The `encounter-settings-final-skip` and `encounter-settings-keep` suites exercise the five exclusions, both pairs of mutually exclusive controls, host packet serialization, save restoration, encounter generation, and the Act 3 exit. Run each in a fresh isolated profile with the development build. The first expects the Architect. The second follows the dialogue into Act 4 and checks BanchoBot and ppy. Both simulate the lobby packet in one process.

This opt-in test mod runs a seeded Dread fight with native card plays, duplicates, targeting, card choices and a full turn transition. It exits with a nonzero code on a failed assertion.

Build with `dotnet build ReplayCheck.csproj -c Release -p:GameDir="<isolated game directory>"` against the Pippi build under test. The test copy needs BaseLib and Pippi under its `mods` directory. Set `BaseLibDir` if BaseLib is located elsewhere.

Place the built `ReplayCheck.dll` and the supplied `ReplayCheck.json` together in `mods/ReplayCheck` of the test copy. Enable the test mod in its profile. Set Godot’s `application/config/custom_user_dir_name` to `PippiReplayCheck` with `application/config/use_custom_user_dir` enabled, and set `PIPPI_REPLAY_REPORT` to the absolute path of a fresh report. Launch the test copy with `--headless --force-steam=off --audio-driver Dummy`.

Run with `PIPPI_REPLAY_SUITE=victory` to exercise a normal killing blow, the SSH reward and persistent deck changes. The default suite covers in-combat mechanics and card descriptions.

Run with `PIPPI_REPLAY_SUITE=easy-stream` to check the EZ tooltip and Stream's per-hit Combo.

Run with `PIPPI_REPLAY_SUITE=tempo` to check BPM payments, Energy quotes, and FC.

The `light` suite plays through two fights to check BPM milestones, Energy and FC.
`light-rules` checks pp pricing and rewards. `light-catalog` checks all 125 cards in both forms
and reloads saves under opposite preferences. `light-network` sends a serialized begin-run message
through the host and client lobby code with different local settings.

With a Chinese test profile, `light-opening` and `classic-opening` check the starting
relic's hover tips, claim one of Neow's three gifts and check the first fight's status
text after obtaining Headphones. `light-custom-opening` checks Neow's All Star option.

`light-twins` and `classic-twins` enter the twin ancient room, claim one gift, and
check mode-specific effects and save data. `light-twins-mixed` checks per-player
options, 7k eligibility, and gift previews and tooltips for a Pippi and Ironclad party.
The merchant story check also verifies that a Defect shopper keeps the native
greeting while a Pippi exchange is active.

`assets` loads card art, combat powers, relics, multiplayer hands, character scenes and challenge icons.
Set `PIPPI_ASSET_LIST` to a newline-delimited list of exported resource paths for a full pack check.
`assets-skin` also checks an isolated profile containing a single valid `selection-mod-doubletime.png`
in its `pippi-stable-mod-icons` directory.

`light-approach-bug` and `normal-approach-bug` exercise the solo and paired
Approach Bug encounters. They check starting moves, the shell number, Strength,
attack previews, challenge follow-ups, eligible act pools and saved encounter
IDs. The Light pair uses Whitecar with NC. The normal pair uses Whitecar with DT.
`light-approach-bug-both` runs both cases sequentially in one isolated client.
These cases run at real-time speed and observe native FMOD instances, the
per-creature order and timing of the six percussion samples, playback on the
SFX bus and cleanup of the rolling sound. They work with muted output.
The optional frame directory captures the combat at half the render frame rate.
The harness selects encounters directly and deals controlled finishing damage.

`light-drums-both` plays the two drum beasts in a single isolated client.
Without MovieWriter it runs Light and normal, then checks each with Whitecar
and the corresponding speed modifier (NC or DT). It verifies damage previews,
actual damage, party Block, the surviving blue drum's behavior, branching,
encounter eligibility and per-beat playback. The two individual suites are
`light-drums` and `normal-drums`.

With MovieWriter, the same combined suite films Light in Overgrowth and
normal with Whitecar and DT in Underdocks. Use a muted isolated profile,
the Dummy driver and a nonzero SFX setting. Only the Godot file mix is
unmuted. The report records the clip frames and the separate FMOD one-shot
requests so general game sounds can be rendered alongside the direct audio.
The harness plays an opening Strike, advances turns and supplies lethal
damage at the end to show both defeat animations.

`light-drum-reference` records the native Bowlbugs and Exoskeletons under
the same camera and presentation settings. Use the same MovieWriter FPS
for comparison. Its report includes the actual visual node types and bone
counts when the runtime exposes them.

Run `drum_motion_check.gd` from the imported project in a headless editor
to sample the drum joints at 30, 60 and 120 Hz in both speed modes. The test
checks contact, ear placement, planted feet, return to idle and interruption
by death without launching the game.


### Multiplayer card views

Use an isolated profile. These checks create a real A10 combat, attach the native multiplayer choice indicator to one player, and play Community Rhythm Game through the normal action queue. For the observer cases the test omits the visual that represents another player's newly generated hand card. It borrows spare pool entries to ensure the next holder receives the exact view that flew away. It never moves a tested card to create the failure.

- Run `light-card-view-both` to check a reward first, reopen it, then draw a card during a second choice. The old build moves the first reward out of its slot and can take the new card away from the hand. The fixed build keeps both in their holders.
- Run `light-card-view-local-repeat` for four consecutive choices with the selected card displayed locally.
- Run `normal-card-view-local` to check that the regular Skill still uses its live play-pile view.
- For isolated single cases use `light-card-view-reward` or `light-card-view-hand`. Append `-slow` to disable the mod's fast solo presentation.

With rendering enabled and PIPPI_ACT4_FRAME_DIR set, the test saves the actual choice, hand and reward frames. The assertions inspect parentage, slot position, scale, visibility and portrait. These are single-client presentation checks. Keep multiplayer transport tests separate.
