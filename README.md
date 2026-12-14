# SpectatorList-LabAPI

Modern **SCP: Secret Laboratory** (`LabAPI 1.1.7`) SpectatorList plugin built for 60-player servers with Overwatch stealth, optional Remote Admin staff hiding, and automatic **HintServiceMeow** layering compatibility.

## Features

- **Native LabAPI 1.1.7 (`Player.CurrentSpectators`):** Clean event-driven + coroutine refresh loop with zero Harmony patches.
- **Overwatch & Staff Privacy:**
  - `ignore_overwatch: true` keeps staff in Overwatch or Filmmaker invisible in the spectator list.
  - `ignore_northwood_staff: true` hides Northwood staff / Global Moderators.
  - `ignore_remote_admin: false` optionally hides Remote Admin staff even outside Overwatch.
- **HintServiceMeow Coexistence (`use_hint_service_meow: true`):** Soft-reflection integration detects either `HintServiceMeow-Exiled` or `HintServiceMeow-LabAPI` at runtime so SpectatorList shares the screen cleanly with **RespawnTimer**, **ScpSwap**, and **AutoEvent**, falling back seamlessly to native LabAPI hints if HSM is absent.
- **Safe Rich-Text & Name Capping:** Sanitizes player names (`<` / `>`) and caps long spectator queues via `max_names_shown`.

## Installation

1. Download `SpectatorList.dll` from the latest GitHub Release.
2. Place it into `LabAPI/plugins/global/SpectatorList.dll`.
3. Config is generated at `LabAPI/configs/<port>/SpectatorList/config.yml`.

## Building locally (Windows)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs `bin\SpectatorList.dll` using the server's `SCPSL_Data\Managed` assemblies and `.NET Framework 4.8` `csc.exe`.
