# SpectatorList-LabAPI

Modern **SCP: Secret Laboratory** (`LabAPI 1.1.7`) SpectatorList plugin built for 60-player servers with instant target switching, Overwatch stealth, optional Remote Admin staff hiding, personal `.speclist` HUD toggle, and automatic **HintServiceMeow** layering compatibility.

## Features

- **Instant Spectator Switch & Coroutine Refresh (`PlayerEvents.ChangedSpectator` + `Player.CurrentSpectators`)**: Updates immediately whenever a spectator switches targets, alongside a configurable background refresh loop with zero Harmony patches.
- **Personal Client Toggle (`.speclist`, aliases `.spectatorlist`, `.sl`)**: Lets players toggle their own SpectatorList HUD on or off for the session.
- **Overwatch & Staff Privacy**:
  - `ignore_overwatch: true` keeps staff in Overwatch or Filmmaker invisible in the spectator list.
  - `ignore_northwood_staff: true` hides Northwood staff / Global Moderators.
  - `ignore_remote_admin: false` optionally hides Remote Admin staff even outside Overwatch.
- **HintServiceMeow Coexistence (`use_hint_service_meow: true`)**: Soft-reflection integration re-probes at round start so either `HintServiceMeow-LabAPI` or later-loading `HintServiceMeow-Exiled` is detected cleanly, syncing `font_size` and `y_coordinate` live and sharing screen space with **RespawnTimer**, **ScpSwap**, **UltimateAFK**, and **HelpSense**.
- **Safe Rich-Text & Name Capping**: Strips `<` / `>` tags cleanly (falling back to `"Player"` if empty) and caps long spectator queues via `max_names_shown`.

## Compatibility
| Integration | Mechanism | Requirement |
|---|---|---|
| **HintServiceMeow** (`LabAPI` / `Exiled`) | Soft reflection (`PlayerDisplay`) | Optional |

## Installation

1. Download `SpectatorList.dll` from the latest GitHub Release.
2. Place it into `LabAPI/plugins/global/SpectatorList.dll`.
3. Config is generated at `LabAPI/configs/<port>/SpectatorList/config.yml`.

## Building locally (Windows)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs `bin\SpectatorList.dll` using the server's `SCPSL_Data\Managed` assemblies and `.NET Framework 4.8` `csc.exe`.
