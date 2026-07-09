# Car-Go — Game Design & Scope

This document defines *what the game is*. The companion
[`IMPLEMENTATION_PLAN.md`](IMPLEMENTATION_PLAN.md) covers *how we build it*.

---

## 1. Audience

**Ages 4–8.** This is a wide developmental range and it drives almost every design choice:

| | Age ~4 | Age ~8 |
|---|---|---|
| Reading | Little to none | Simple sentences |
| Motor skills | Developing; struggles to coordinate two inputs | Can steer + use pedals |
| Attention | Very short; needs constant reward | Can pursue a short goal |
| Frustration tolerance | Very low | Low–moderate |

**Consequence:** we design for the *middle* and add **assists** so the youngest can play,
plus a light **"Little kid / Big kid" toggle** that adjusts steering sensitivity, whether
pedals are required, and guidance strength. We do **not** rely on reading anywhere in the
core loop.

### Parent-friendly guarantees
- No chat, no ads, no in-app purchases, no external links reachable by a child.
- No scary content, no real "violence" (bumps are bouncy and silly).
- Easy, deliberate exit (a child shouldn't be able to quit by mashing, and shouldn't be
  trapped either) — e.g. hold-to-quit, or a parent-gated exit.

---

## 2. Core gameplay loop

**Gentle errands.** The child drives around a small friendly town. A cheerful guide (arrow
+ friendly voice/sound) points to the next thing to do. Completing it triggers a
celebration and a small reward. Repeat, at the child's own pace.

```
   ┌─────────────────────────────────────────────────┐
   │  See where to go (big arrow + breadcrumb + voice) │
   │                      ↓                            │
   │  Drive there (forgiving, can't fail)              │
   │                      ↓                            │
   │  Do the simple thing (drive into the glowing spot)│
   │                      ↓                            │
   │  CELEBRATE 🎉 (confetti, cheer, honk, + a sticker) │
   │                      ↓                            │
   │  Next errand appears (or free-roam)               │
   └─────────────────────────────────────────────────┘
```

There is always something inviting to do, but **never a penalty for ignoring it**. A child
who just wants to drive around and honk at cows is having a perfectly good time.

### Errand types (first version — three of them)
1. **Delivery** — "Take the box to the yellow house." Drive into the pickup glow, then the
   dropoff glow. Box visibly rides on/in the car.
2. **Give a ride** — A character waits at a bus-stop glow. Drive up, they hop in, drive them
   to their glowing destination (the park, the school).
3. **Find & honk** — Hidden friendly animals around town. Drive near one and honk to "find"
   it. Collect them like a scavenger hunt.

All three reuse the **same underlying mechanic**: *drive to a glowing spot, something happy
happens.* This keeps the build small and the game legible to a 4-year-old.

### The reward
A **sticker book / garage**. Each completed errand or found animal earns a sticker or a car
part. It's a gentle collection meta-goal — motivating without pressure. (Nice, not MVP-critical.)

---

## 3. Controls & steering wheel

**Supported input, auto-detected, all interchangeable:**
- **Steering wheel + pedals** (Logitech G920/G29, Thrustmaster T150/T300, and generic wheels)
- **Gamepad** (Xbox controller, etc.)
- **Keyboard** (arrows / WASD) — the guaranteed fallback and dev default

### Two driving modes
| Mode | Who | How it works |
|---|---|---|
| **Easy Drive** (default) | Little kids | Car cruises forward on its own. Child only **steers**. A big button or *either* pedal = "stop/go." No reverse needed for the core loop (auto-reposition if they wedge in). |
| **Pedal Drive** | Bigger kids | Accelerator + brake pedals (or triggers) control speed; wheel steers. |

### Steering-wheel design rules (important for this age)
- **Force feedback is gentle or OFF by default.** A real FFB wheel can jerk hard enough to
  startle or hurt a small child. If we do FFB, it's a soft self-centering spring, opt-in.
- **Steering smoothing + deadzone.** Kids oversteer wildly; we filter input so the car
  responds gently and returns toward center.
- **Sensitivity presets** tied to the Little/Big kid toggle.
- **Calibration screen** with pictures (wheels report axes differently) — "turn the wheel all
  the way left… now right… now press the go pedal." Store the mapping.
- **Graceful fallback:** if a wheel is unplugged mid-play, seamlessly accept keyboard/gamepad.

### Anti-frustration driving physics
- Speed is **capped** low and comfortable.
- The car **cannot flip or roll**; if it gets airborne or tips, it **auto-rights**.
- Collisions are **bouncy and harmless** — no damage, no getting wedged. If stuck, the car
  gently **auto-repositions** back onto the road after a few seconds.
- Gentle **auto-steer nudge** (optional/assist mode) helps keep the car roughly on the road.

---

## 4. The world (first version)

- **One small town/island**, walled or naturally bounded (water/hedges) so a child can't
  drive off into an empty void.
- Built from a low-poly asset kit: roads, a handful of houses, trees, a park, a pond, some
  friendly animals and characters. Bright, saturated, cartoon-cheerful.
- **A few landmarks** kids can recognize and be directed to by *look* (the yellow house, the
  big red barn, the blue slide) — no map-reading required.
- Ambient life: birds, a slow-moving train or tractor, waving characters — makes it feel
  alive without adding difficulty.

---

## 5. Feel, feedback & audio

Feedback is the whole game for a 4-year-old. Every action gets a happy response:
- **Engine + honk** sounds (honking is a toy in itself — make it satisfying).
- **Celebration** on completing an errand: confetti burst, a cheer/jingle, the sticker
  flying into the book.
- **Guidance audio:** a friendly voice or clear sound cue for "go here!" and "you did it!"
- **Gentle background music**, low and loopable; a mute/volume control parents can reach.
- Soft bumps and boings on collision — silly, never alarming.

---

## 6. UI (kid-proof)

- **Big, iconic buttons.** Picture-based, minimal text. A non-reader must be able to start
  playing and change the important settings.
- **Front screen:** one giant "PLAY" (a car driving off). Little/Big kid toggle as two
  obvious pictures. Volume. That's about it for kids.
- **Parent settings** behind a simple gate (e.g. "hold both buttons" or a tiny math/shape
  gate a 4-year-old won't pass): volume, mode defaults, wheel calibration, quit.
- **Pause = friendly**, not a menu wall. Big resume button.

---

## 7. Scope: MVP vs. later

### ✅ MVP — "is it fun?" (build this first, keep it small)
- One small town.
- One car, arcade-forgiving physics, Easy Drive + Pedal Drive.
- Steering wheel **and** keyboard input, with auto-detect and calibration.
- **Three errand types**, ~5–6 placed instances, plus free-roam.
- Objective guidance (arrow + breadcrumb trail + audio cue).
- Celebration feedback + a basic sticker counter.
- Core audio (engine, honk, cheer, music).
- Kid-proof front screen, pause, and a parent-gated exit.
- Save progress + settings.

### 🌱 Later (only after the core is fun and playtested)
- More towns / a bigger island; unlockable areas.
- **Car customization** (paint shop, hats, horns) — hugely appealing to this age.
- More errand variety; simple seasonal/day-night; weather.
- Named characters with personality and voice.
- Full sticker book / garage meta-progression.
- Friendly racing and mini-activities (car wash, ramps) as optional stops.
- Accessibility options; colorblind-friendly guidance; single-hand play.
- Richer force-feedback (self-centering) if the hardware path proves out.
- Localization; a proper installer; distribution (itch.io / Microsoft Store).

### ❌ Explicit non-goals (for now)
- Realistic simulation physics, damage, fuel.
- Online / multiplayer / accounts.
- Anything requiring reading to progress.
- Broad hardware certification — we target a couple of real wheels we can test on.

---

## 8. Open questions to settle before/while building

1. **Force feedback:** ship with none in v1 (simplest, safe), or attempt a gentle centering
   spring? *Recommendation: none in MVP, revisit as a stretch.*
2. **Voice guidance:** recorded human voice, TTS, or just musical/sound cues? *Recommendation:
   sound cues + minimal recorded words for MVP.*
3. **Which real wheel(s)** do you own / want to guarantee? We should test on actual hardware
   early — this is the biggest technical unknown.
4. **Name** and mascot/car character (gives the game personality and a face for the box).
