# Pippi replay regression

This opt-in test mod runs a seeded Dread fight with native card plays, duplicates, targeting, card choices and a full turn transition. It exits with a nonzero code on a failed assertion.

Build with `dotnet build ReplayCheck.csproj -c Release -p:GameDir="<isolated game directory>"` against the Pippi build under test. The test copy needs BaseLib and Pippi under its `mods` directory. Set `BaseLibDir` if BaseLib is located elsewhere.

Place the built `ReplayCheck.dll` and the supplied `ReplayCheck.json` together in `mods/ReplayCheck` of the test copy. Enable the test mod in its profile. Set Godot’s `application/config/custom_user_dir_name` to `PippiReplayCheck` with `application/config/use_custom_user_dir` enabled, and set `PIPPI_REPLAY_REPORT` to the absolute path of a fresh report. Launch the test copy with `--headless --force-steam=off --audio-driver Dummy`.

Run with `PIPPI_REPLAY_SUITE=victory` to exercise a normal killing blow, the SSH reward and persistent deck changes. The default suite covers in-combat mechanics and card descriptions.

Run with `PIPPI_REPLAY_SUITE=easy-stream` to check the EZ tooltip and Stream's per-hit Combo.

Run with `PIPPI_REPLAY_SUITE=tempo` to check BPM payments, Energy quotes, and FC.

The `light` suite plays through two fights to check BPM milestones, Energy and FC.
`light-rules` checks pp pricing and rewards. `light-catalog` checks all 93 cards in both forms
and reloads saves under opposite preferences. `light-network` sends a serialized begin-run message
through the host and client lobby code with different local settings.

With a Chinese test profile, `light-opening` and `classic-opening` check the starting
relic's hover tips, claim one of Neow's three gifts and check the first fight's status
text after obtaining Headphones. `light-custom-opening` checks Neow's All Star option.

`light-twins` and `classic-twins` enter the twin ancient room, claim one gift, and
check mode-specific effects and save data. `light-twins-mixed` checks per-player
options for a Pippi and Ironclad party in the same event synchronizer.

`assets` loads card art, combat powers, relics, multiplayer hands, character scenes and challenge icons.
Set `PIPPI_ASSET_LIST` to a newline-delimited list of exported resource paths for a full pack check.
`assets-skin` also checks an isolated profile containing a single valid `selection-mod-doubletime.png`
in its `pippi-stable-mod-icons` directory.
