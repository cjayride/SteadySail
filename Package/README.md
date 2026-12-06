# Steady Sail

Keep boats stable, recoverable, and safe to live on.

## Features

- **Stable sail adjustments** — Dampens roll and caps upward speed when raising or lowering the sail.
- **Capsized hulls** — Auto-rights inverted ships, blocks upside-down hull tick damage, and lets you press **E** (Use) on an upside-down boat to flip it.
- **Tames on deck** — Stay pins animals on the ship. **U** marks nearby tames to board; they warp onto the deck when you climb aboard. **U** on the boat arms let-ashore; they teleport when **you** leave the ship. Follow lets them walk the deck toward you without falling off. Plain **E** is still Follow/Stay.
- **Hammer confirm** — Breaking a ship with the hammer asks **Are you sure you want to break this ship?** with Yes / No.

## Configuration

`BepInEx/config/cjayride.SteadySail.cfg`

| Setting | Default | Description |
|---|---:|---|
| `Settle seconds` | `0.4` | Roll damping after the sail reaches its new height. |
| `Max upward speed` | `1.5` | Upward speed cap while sail settle is active. |
| `Auto-right inverted ships` | `true` | Force an upside-down hull upright. |
| `Right ship with E` | `true` | Use (E) on an inverted ship to right it. |
| `Block upside-down hull damage` | `true` | Skip vanilla inverted-hull tick damage. |
| `Right-ship range` | `12` | Distance for the E right-ship action. |
| `Keep stay tames on ships` | `true` | Pin stay-mode tames to the deck. |
| `Enable ship transfer` | `true` | U boarding and let-ashore (not Follow/Stay). |
| `Ship transfer hotkey` | `U` | Keybind for boarding / let ashore. |
| `Ship transfer range` | `24` | Max distance when hovering a tame. |
| `Follow transfer range` | `10` | Nearby tames included when you board or mark with U. |
| `Deck snap` | `true` | Warp onto deck / off hull (tall boats). |
| `Deck snap hull range` | `48` | Legacy hull-range key (compatibility). |
| `Confirm hammer break` | `true` | Yes/No popup before hammering a ship apart. |

## Installation

Install **Steady Sail** on both the **client and dedicated server**.

Works with vanilla hulls and **Balrond Shipyard** boats (Karve / Knarr / Snekke / Drakkar / Holk / Ashlands Drakkar, including deck colliders and child pieces).
