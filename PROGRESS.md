# Steady Sail — release 1.0.2

## Goal
- Confirm Harmony targets still match Valheim 1.0.21 (Steam build 26249040).
- Cut idle-boat work on the physics tick (FPS / lag), without changing sail-settle behavior.

## Acceptance
- Release build against current `VALHEIM_INSTALL` succeeds.
- `Ship.CustomFixedUpdate`, `m_hasSail`, `m_sailWasInPosition`, `m_body`, `m_nview` compile.
- Idle owned boats return after cheap field checks; non-owners skip entirely.
- Thunderstore zip in `dist/`.

## Status
- Completed: compile + pack succeeded.

## Changes
- Version 1.0.2 in csproj, Plugin.cs, manifest, pack.ps1, changelogs.
- Removed per-ship `SailSettle` MonoBehaviour (`GetComponent`/`AddComponent` every FixedUpdate).
- Physics postfix: early-out on no sail, null body, non-owner, or expired settle.
- Cached settle seconds and upward cap on config change.

## Commands
- `dotnet build Cjayride.SteadySail.csproj -c Release` — success, 0 warnings.
- `pack.ps1` — DLL + `dist/cjayride-SteadySail-1.0.2.zip`.

## Output
- DLL: `D:\AI-Agent-Projects\cjaycraft\Cjayride.SteadySail\bin\Release\net481\Cjayride.SteadySail.dll`
- Zip: `D:\AI-Agent-Projects\cjaycraft\Cjayride.SteadySail\dist\cjayride-SteadySail-1.0.2.zip`

## Next
- In-game: raise/lower sail on karve/longship; hull should still settle without roll/launch.
