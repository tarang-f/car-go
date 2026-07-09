# Car-Go 🚗

A gentle 3D driving game for young children (ages **4–8**), built for **Windows** with
**steering-wheel** support and a keyboard/gamepad fallback.

> **Working title.** "Car-Go" is a placeholder — the kid-facing name can change later.

## The one-line pitch

Drive a friendly little car around a colorful low-poly town, doing gentle errands —
deliver a package, give a character a ride, find the hidden animals — with **no timers,
no losing, and no way to get stuck**.

## Design pillars

1. **No-fail, no-pressure.** There is no "game over." The worst outcome is a friendly
   "let's try again." Frustration makes kids quit.
2. **A 4-year-old can play it.** Minimal reading. Big buttons, icons, color, and voice.
   Immediate happy feedback (confetti, cheers, honks) for every small success.
3. **The wheel feels good.** Steering is smooth and forgiving; the car can't flip or spin
   out. An "easy drive" mode lets little kids *just steer* while the car cruises.
4. **Small and finishable.** One town, one car, three errand types for the first version.
   Depth comes later, only after the core is fun.

## Status

📋 **Planning.** This repository currently holds the design and implementation plan.
No game code yet.

## Where to read next

| Document | What's in it |
|---|---|
| [`docs/GAME_DESIGN.md`](docs/GAME_DESIGN.md) | Scope, gameplay, controls, content list, MVP vs. later |
| [`docs/IMPLEMENTATION_PLAN.md`](docs/IMPLEMENTATION_PLAN.md) | Engine choice, architecture, phased roadmap, risks |
| [`docs/ASSETS.md`](docs/ASSETS.md) | Concrete free/cheap art & audio sources and licenses |

## Key decisions so far

| Decision | Choice | Notes |
|---|---|---|
| Platform | Windows (native `.exe`) | Steering-wheel support is the driver of this choice |
| Engine | **Unity** (C#) | Best steering-wheel/force-feedback support; you already know C# |
| Perspective | 3D, behind-the-car | Most natural feel with a physical wheel |
| Core loop | Gentle errands & missions | Free-roam and mini-activities can layer on later |
| Art & audio | Ready-made asset packs (Kenney, CC0) | ~$0 cost, consistent low-poly look |
| Audience | Ages 4–8 | Wide range — design for the middle, with assists |

*These are a starting point, not set in stone. This is a living plan.*
