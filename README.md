![PoV TargetPortal Bridge](https://cdn.hexium.gg/upload/3517/images/ac61269478af8340c648d17f.png)

# PoV TargetPortal Bridge

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

Client add-on for **Path of Valheiman** together with **TargetPortal**: ore and bars behave at TargetPortal portals the same way PoV makes them behave at Valheim's portals.

## Features

- The rule itself stays PoV's (the craft option "Ore Portals" plus the boss of the biome). TargetPortal already asks PoV when its setting "Ignore item teleport restrictions" is `Default`. This mod adds what TargetPortal bypasses:
- **Tooltip:** PoV's "Not teleportable" line on ore and bars shows the real state.
- **Message:** when a TargetPortal trip is refused because of ore, the reason is shown instead of the generic message.
- **Toll and craft tasks:** PoV's ore portal toll and its "carry ore through a portal" craft tasks count for TargetPortal trips too.
- **Diagnostics:** once per start, all non-teleportable items with PoV's boss assignment go to the log.
- Each part can be switched off. Nothing in PoV's rule is replaced.

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_TargetPortal_Bridge/`.

**Client only.** Set TargetPortal's "Ignore item teleport restrictions" to `Default` on the server, otherwise TargetPortal ignores PoV's rule.

## Configuration

`BepInEx/config/senfdeckel.povtargetportal.cfg`:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| General | Tooltip | true | Show on ore and bars whether they may go through a portal |
| General | Reason message | true | Say why TargetPortal refused a trip because of ore |
| General | Ore portal toll with TargetPortal | true | Apply PoV's ore portal toll to TargetPortal trips |
| General | Craft tasks with TargetPortal | true | Count PoV's ore transport craft tasks on TargetPortal trips |
| General | Log ore list | true | Log every refused item once per start |

## Compatibility

- Made for Path of Valheiman and TargetPortal 1.2.7. In use in our players' setup with PoV 7.0.2, 7.2.1 and 7.3.0 and, since 2026-12-09 (our Version 3.0.0), with **7.5.1**. Before that, a free test under 7.5.1 with one player (about 17 minutes) loaded 101 plugins on the client, none failed, and the log had no error lines from this mod. Its offline test suite passed against PoV 7.5.0 (46 cases, 0 wrong); read from the IL, the PoV code it uses is the same in 7.5.1.
- PoV 7 is not on Hexium yet, so this package lists only TargetPortal: install Path of Valheiman 7 yourself. PoV 6 is no longer supported; older versions listed PoV 6.0.16 as a dependency.
- 1.0.1 is the same code as 1.0.0; only the version number changed (compared in the IL). Everything above was run with 1.0.0.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr and [TargetPortal](https://valheim.hexium.gg/mods/Smoothbrain/TargetPortal) by Smoothbrain. This is an **unofficial add-on**, not affiliated with or endorsed by either author. It ships none of their code or graphics and hooks into them at runtime.
- Icon rendered with the author's own tools.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_TargetPortal_Bridge

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
