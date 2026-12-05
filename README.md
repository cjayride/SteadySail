# Steady Sail

Keep boats stable, recoverable, and safe to live on.

## Features

- **Stable sail adjustments** — Dampens roll and caps upward speed when raising or lowering the sail.
- **Capsized hulls** — Auto-rights inverted ships, blocks upside-down hull tick damage, and lets you press **E** (Use) on an upside-down boat to flip it.
- **Tames on deck** — Animals on Stay will not walk, jump, or chase off a ship (wolves, OdinHorse, etc.). Follow only lets them leave after you leave the ship. **Alt+Use** (same Alt as building: AltPlace+E) on your tame: **let ashore** from deck or **come aboard** when you are on the boat.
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
| `Alt+Use ship transfer` | `true` | AltPlace+E embark/disembark when hovering your tame. |
| `Ship transfer range` | `24` | Max distance to the tame for Alt+E. |
| `Deck snap` | `true` | Warp onto deck / off hull (tall boats). |
| `Deck snap hull range` | `12` | Max horizontal distance from hull for boarding snap. |
| `Confirm hammer break` | `true` | Yes/No popup before hammering a ship apart. |

## Installation

Install **Steady Sail** on both the **client and dedicated server**.

Works with vanilla hulls and **Balrond Shipyard** boats (Karve / Knarr / Snekke / Drakkar / Holk / Ashlands Drakkar, including deck colliders and child pieces).
