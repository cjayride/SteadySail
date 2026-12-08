# Changelog

## 2.1.2

- Ship transfer toasts (U mark, cancel, board, ashore, out of range) use SeneaL UI side notices when SeneaL is loaded; otherwise center message as before.

## 2.1.1

- Fixed game-load crash: Harmony `AmbiguousMatchException` on `BaseAI.SetPatrolPoint` (two overloads). Stay nearby patches both.

## 2.1.0

- **U** — look at **one** tame: mark **board with you** or **let ashore when you leave**; press **U** again on that animal to **cancel**. **Ship transfer range** (default **24m**): out of range shows **not within range** and hides the U tooltip; boarding warp only for marked tames still in range.
- Deck warp lands on the **open deck** at your standing height (not hull interior, masts, or posts), with spacing so tames do not stack on you or each other.
- **Y** toggles **Follow / Stay** on **all** tamed animals (including boars). **E** is **Pet** only.
- **Stay nearby** (default on): on Stay, tames stop dashing for gates and wander within **Stay wander range** (default 3.5m).
- New or clarified config: **Follow stay hotkey**, **Follow stay for all tames**, **Stay nearby**, **Stay wander range**, **Ship transfer range**.

## 2.0.0

- **Ship transfer (hotkey U):** mark nearby tames on shore, warp onto deck when you board; let ashore when you leave (not when you step off alone). Follow on deck, full Stay freeze, sparkle VFX, config hotkey and follow range. Tall boats (Holk / Shipyard) supported.

## 1.2.5

- **U** marks nearby tames to board even if you have never pressed Follow/Stay. They warp when you climb aboard.

## 1.2.4

- Stay on a ship fully stops AI (no more running into bulkheads). Follow on deck is unchanged.

## 1.2.3

- One tame tooltip (removed duplicate). Sparkle VFX on board / let-ashore mark. Following tames can walk the deck toward you but cannot walk or jump off.

## 1.2.2

- Hotkey tooltip always on tames and helm. **U** on the boat marks let-ashore; they teleport when **you** leave. Warp no longer sets a bad ground body (ApplyGroundForce NRE).

## 1.2.1

- Do not warp tames while you are still on shore (that hop). Following tames warp onto the **ship deck** after you board. **U** on the boat brings them up or lets them ashore.

## 1.2.0

- Boarding snaps tames toward the open deck near you (flat deck, not mast/rail). Docked tames stay on the ship when you get off; use **U** to let them ashore. You can nudge them on deck.

## 1.1.9

- Following tames within 10m teleport onto the deck when you board, and ashore when you leave. You do not need to look at the animal. Hotkey **U** does the same from the helm.

## 1.1.8

- Come aboard always warps onto the deck beside you (tall boats like Holk). No more swimming under the hull when the side offset missed the deck.

## 1.1.7

- Default ship-transfer hotkey is **U** (not G / Guild, not Ctrl, not Alt+E, not Shift+E). Tooltip uses nearby-ship detection so Come aboard / Let ashore can show on custom boats.

## 1.1.6

- Default ship-transfer hotkey is **Left Alt+E** (was Control+E, which conflicts with crouch).

## 1.1.5

- Fixed ship-transfer tooltip and hotkey never appearing: better “on ship” detection (deck colliders, `GetLocalShip`, ray under feet) and hotkey runs after hover updates each frame. Transfer no longer requires “Keep stay tames on ships” to be enabled.

## 1.1.4

- Ship transfer uses its own config hotkey (default **Left Control+E**), shown in the tame tooltip. Shift+E / Alt+E no longer handle boarding and will not steal Follow/Stay.

## 1.1.3

- Let ashore / come aboard no longer uses vanilla Follow/Stay. The prompt uses the real **AltPlace+Use** key (Left Shift+E by default), not Left Alt.
- Let ashore warps farther off the hull (or beside you if you already left the boat) and keeps deck-lock off until they are actually ashore.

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
