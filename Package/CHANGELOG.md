# Changelog

## 1.1.2

- Alt+E **come aboard** snaps the tame onto the deck beside you (if within hull range). **Let ashore** snaps them off the hull to shore/water.

## 1.1.1

- Alt+Use (AltPlace+E) on a commandable tame: **Let ashore** when the pet is on deck, **Come aboard** when you are on the ship and the pet is not (within range). Temporarily overrides deck lock and sets Follow for boarding until they arrive or timeout.

## 1.1.0

- Auto-right inverted hulls and skip upside-down tick damage so a capsized boat does not sit there and die.
- Press Use (E) on an upside-down ship to right it.
- Tamed animals on Stay (and Follow while you are still on the same ship) will not walk, jump, or chase off the deck. Follow after you leave the ship still lets them get off.
- Hammering a ship asks "Are you sure you want to break this ship?" with Yes / No before it is destroyed.
- Compatible with Balrond Shipyard hulls (vanilla `Ship` plus child deck colliders / prefab names).

## 1.0.3

- Thunderstore republish: same 1.0.2 code; package zip uses flat layout (DLL + manifest at archive root).

## 1.0.2

- Re-checked against Valheim 1.0.21 (Steam build 26249040): `Ship.CustomFixedUpdate`, `m_hasSail`, `m_sailWasInPosition`, `m_body`, and `m_nview.IsOwner` still match.
- Idle boats skip damping: no per-frame `GetComponent`/`AddComponent`, and only the physics owner applies the settle.
- Config values are cached so the physics tick does not read BepInEx settings every FixedUpdate.

## 1.0.1

- Verified against Valheim 1.0.21 (Release build).
- BepInEx dependency set to `denikson-BepInExPack_Valheim-5.4.2360`.

## 1.0.0

- Changing the sail no longer rolls the boat or launches the hull.
- Settle seconds (default 0.4) and Max upward speed (default 1.5) are in the config.
