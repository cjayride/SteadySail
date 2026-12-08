# Steady Sail — 2.1.1

## Goal
Fix game-load Harmony `AmbiguousMatchException` on `BaseAI.SetPatrolPoint`.

## Acceptance
- `PatchAll` no longer fails on `SetPatrolPoint`
- Stay nearby still snaps on both `SetPatrolPoint()` and `SetPatrolPoint(Vector3)`
- Version 2.1.1 DLL + Thunderstore zip in `/dist`

## Status
Complete.

## Cause
`StayResetOnPatrol` used `[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.SetPatrolPoint))]` with no args.
Valheim `BaseAI` has:
- `SetPatrolPoint()`
- `SetPatrolPoint(Vector3 point)`

Harmony `AccessTools.DeclaredMethod` then throws `AmbiguousMatchException` in `Plugin.Awake`.

## Files
- `src/TameStay.cs` — patch both overloads
- Version bump 2.1.0 → 2.1.1 in Plugin, csproj, manifest, pack.ps1, changelogs

## Build
`dotnet build -c Release` succeeded (1 existing CS0618 warning in TameOnShip.cs).
DLL FileVersion 2.1.1.0

## Output
- `D:\AI-Agent-Projects\cjaycraft\Cjayride.SteadySail\bin\Release\net481\Cjayride.SteadySail.dll`
- `D:\AI-Agent-Projects\cjaycraft\Cjayride.SteadySail\dist\cjayride-SteadySail-2.1.1.zip` (flat: CHANGELOG.md, Cjayride.SteadySail.dll, icon.png, manifest.json, README.md)

## Next
Replace 2.1.0 in the Gale profile / modpack when testing.
