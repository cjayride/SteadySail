# Steady Sail

**Sail with your pack. Flip a capsized hull in seconds. Stop fighting physics every time you hoist the sail.**

Steady Sail turns Valheim boats into something you can actually live on—stable when you adjust sail height, recoverable when they flip, and built for bringing **tamed animals on deck without the circus act**.

![Wolves riding the deck together](https://i.ibb.co/998WkpCh/wolves1.jpg)

## Bring tames aboard (and ashore) without the pain

Vanilla sailing with wolves, lox, or your favorite thrall-pet is misery. Steady Sail gives you **one hotkey workflow** that feels intentional instead of accidental.

- **U** — look at **one** tame: mark **board with you** or **let ashore when you leave** (press **U** again to cancel). Warps onto the **open deck**, not posts or hull interior.
- **Y** — toggle **Follow / Stay** on **all** tamed animals (including boars).
- **E** — **Pet** only (no Follow/Stay on E).
- On deck: **Stay** pins them; **Follow** lets them walk the deck but not jump or walk overboard.
- **Stay nearby** (config): Stay does not dash for the pen gate—wanders close to the Stay spot.
- Sparkle VFX so you always know who is tagged for board or shore.
- **Tall boats and mod hulls** (Holk, Balrond Shipyard Karve / Knarr / Snekke / Drakkar / Holk / Ashlands Drakkar) get **deck snap** so warps land on real deck colliders.

![Marked tame ready to come ashore when you leave](https://i.ibb.co/Myc9701m/pet-ashore.jpg)

*Your fleet. Your pack. One key.*

## Capsizing? Not a run-ender anymore

Upside-down longship moments should be funny once—not a resource sink.

- **Auto-right** flips inverted hulls back upright (configurable).
- **Press E (Use)** on a capsized boat nearby to **right it on demand**.
- **Blocks upside-down hull tick damage** so you are not punished while you recover.

Combined with **sail settle**—damped roll and a cap on upward speed while the sail moves—you get boats that behave when you actually sail them, not only when they are parked.

## Hammer safety

Breaking a ship with the hammer shows **“Are you sure you want to break this ship?”** with **Yes / No** so one mis-click does not delete your flagship.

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
| `Stay nearby` | `true` | Stay stops door-dash; wander near Stay point. |
| `Stay wander range` | `3.5` | Meters a Stay tame may wander. |
| `Follow stay for all tames` | `true` | Y Follow/Stay on boars and other pet-only tames. |
| `Follow stay hotkey` | `Y` | Follow/Stay toggle while looking at a tame. |
| `Keep stay tames on ships` | `true` | Pin stay-mode tames to the deck. |
| `Enable ship transfer` | `true` | U boarding and let-ashore. |
| `Ship transfer hotkey` | `U` | Board / let ashore (one tame at a time). |
| `Ship transfer range` | `24` | Legacy hover range (compatibility). |
| `Follow transfer range` | `10` | Legacy follow range (compatibility). |
| `Deck snap` | `true` | Warp onto deck / off hull (tall boats). |
| `Deck snap hull range` | `48` | Legacy hull-range key (compatibility). |
| `Confirm hammer break` | `true` | Yes/No popup before hammering a ship apart. |

## Installation

Install **Steady Sail** on both the **client and dedicated server** (server enforces tame deck behavior for everyone).

**Requires:** [BepInEx for Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

Works with vanilla hulls and **Balrond Shipyard** boats.

---

**cjayride** — [Discord](https://discord.gg/cjayride)