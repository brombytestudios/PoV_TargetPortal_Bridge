# PoV TargetPortal Bridge

Client plugin that makes TargetPortal treat ores and bars the same way Valheim portals do under Path of Valheiman.

## Features

- The rule itself (craft option "Ore Portals" plus the boss of the biome) stays PoV's. TargetPortal already asks for it when its setting "Ignore item teleport restrictions" is `Default`. This plugin only adds what bypasses TargetPortal:
- **Tooltip**: PoV's "Not teleportable" line on ore and bars shows the real state.
- **Message**: when a TargetPortal trip is refused because of ore, the reason is shown instead of the generic message.
- **Toll and craft tasks**: PoV's ore portal toll and its "carry ore through a portal" craft tasks apply to TargetPortal trips too, using the portal the player walked through.
- **Diagnostics**: once per start, all non-teleportable items with PoV's boss assignment are written to the log.
- Each part can be switched off. Works only through reflection and Harmony; nothing in PoV's rule is replaced.

## Requirements

- Valheim with BepInEx.
- Path of Valheiman (hard dependency) and TargetPortal (soft dependency).
- TargetPortal setting "Ignore item teleport restrictions" should be `Default` for PoV's rule to be applied.

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime. TargetPortal is a separate mod; this plugin ships none of its code and is not affiliated with or endorsed by its author.

## Installation

Put the DLL into `BepInEx/plugins/PoV_TargetPortal_Bridge/`.

Client only.

## Configuration

`BepInEx/config/senfdeckel.povtargetportal.cfg`:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| General | Tooltip | true | Show on ore and bars whether they may go through a portal |
| General | Reason message | true | Say why TargetPortal refused a trip because of ore |
| General | Ore portal toll with TargetPortal | true | Apply PoV's ore portal toll to TargetPortal trips |
| General | Craft tasks with TargetPortal | true | Count PoV's ore transport craft tasks on TargetPortal trips |
| General | Log ore list | true | Log every refused item once per start |

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-PoVTargetPortal.ps1`. The script expects a local Valheim dedicated server with BepInEx and PoV next to the Tools folder; adjust the paths to build elsewhere. A test project is in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.
