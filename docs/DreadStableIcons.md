# Dread Mod panel: optional local osu! Stable icons

The Mod panel can use six optional local PNGs. It keeps its original Slay the Spire 2
panel art and existing Hard Rock tile. Without a matching file the corresponding
tile displays its acronym instead.

Put the files in `pippi-stable-mod-icons` under Slay the Spire 2's Godot user-data
directory (`user://pippi-stable-mod-icons/`), not the mod folder. Restart the game
to reload the optional assets. The mod reads only these exact filenames and never
downloads them:

| Mod | Exact local filename |
|---|---|
| HD | `selection-mod-hidden.png` |
| DT | `selection-mod-doubletime.png` |
| NC | `selection-mod-nightcore.png` |
| FL | `selection-mod-flashlight.png` |
| SD | `selection-mod-suddendeath.png` |
| PF | `selection-mod-perfect.png` |

The corresponding 68 × 66 PNGs are documented in the [official osu! skinning wiki](https://osu.ppy.sh/wiki/en/Skinning/Interface#mod-icons)
and [its source directory](https://github.com/ppy/osu-wiki/tree/master/wiki/Skinning/Interface/img).
osu! imagery is owned by ppy Pty Ltd; these files are not supplied by Pippi.
Do not add them to the project, PCK, or public download. See [the official default
skin terms](https://osu.ppy.sh/community/forums/topics/129191) for the scope of the template licence.
