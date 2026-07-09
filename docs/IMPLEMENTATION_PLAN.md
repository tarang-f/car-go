# Car-Go — Implementation Plan

*How we build the game described in [`GAME_DESIGN.md`](GAME_DESIGN.md).*

---

## 1. Engine choice: Unity (C#)

**Decision: build in Unity with C#.** You already know C#, and Unity is the strongest engine
for the one thing that makes this project unusual — **steering wheels and force feedback**.

### Why Unity fits this project
- **You know C# already** — the biggest downside of Unity for a beginner (a heavier, less
  gentle on-ramp) mostly disappears. You'll learn *gamedev/Unity concepts*, not a new language.
- **Best-in-class wheel & force-feedback support.** Mature paths exist: the **Logitech G SDK**
  (G920/G29/G27, including FFB), plus DirectInput/SDL plugins for other wheels. This is exactly
  where Godot is weak, and exactly what we care about.
- **Rich vehicle/physics resources**, Cinemachine for cameras, a big tutorial ecosystem, and a
  mature Windows build pipeline.
- **Imports Kenney asset packs** (use the **FBX/OBJ** versions — Unity imports those natively).

### The trade-off we're accepting
| | Unity (chosen) | Godot 4 (alternative) |
|---|---|---|
| Language | ✅ C# — you know it | GDScript / C# |
| Wheel axes + **force feedback** | ✅ Mature (Logitech SDK, DirectInput/SDL) | ⚠️ Axes OK; FFB not first-class |
| Learning curve **for you** | ✅ Fine (C# known) | Also fine, lighter editor |
| Cost / licensing | Free tier; account + license terms | ✅ Free, no strings |
| Editor weight | Heavier | Lighter |

The main costs of Unity — account/licensing and a heavier editor — are minor here. **Verdict:
Unity.** (If you ever want to drop the licensing/account entirely and FFB stops mattering,
Godot remains a clean fallback; the phased plan below ports directly.)

**Version:** Unity **6 (current LTS)**, **3D URP** template — URP gives a crisp, bright,
low-poly cartoon look cheaply and is well-suited to this art style.

---

## 2. Technical approach & architecture

### Car physics: arcade, *not* simulation
For 4–8-year-olds, predictability beats realism. Unity ships `WheelCollider` for realistic
vehicle physics, but it's twitchy, fiddly to tune, and can flip. **We build a custom arcade
controller** instead:

- A `Rigidbody` with **hand-tuned, constrained** motion (drive/turn forces in `FixedUpdate`).
- **Speed-capped**, gentle acceleration curves.
- **Roll/pitch locked or auto-righted** (freeze rotation on X/Z, or auto-upright) so it can
  never end up on its roof.
- **Forgiving collisions** (bouncy physics material, no damage) + **auto-reposition** if wedged.
- Steering runs through a **smoothing/deadzone filter** shared by all input devices.

This controller is the heart of "feel" — expect real tuning time, ideally with a kid in the room.

### Input abstraction (the key architectural idea)
Wrap every device behind **one input layer** that outputs a normalized intent —
`struct DriveIntent { float Steer; /*-1..1*/ float Throttle; /*0..1*/ float Brake; bool Honk; }`.
The car controller never knows whether that came from a wheel, a gamepad, or the keyboard.

- **Keyboard & gamepad:** Unity's **Input System** package (action maps → normalized intent).
- **Steering wheels:** two options behind the same interface —
  - *Generic path:* read the wheel as an **HID device via the Input System**; axis numbers vary
    by model, so a **calibration step** maps physical axes → intents.
  - *Logitech path:* the **Logitech G SDK** for guaranteed detection + **force feedback** on
    Logitech wheels.
- **Auto-detect + hot-swap:** if a wheel connects/disconnects mid-play, switch sources without
  interrupting the child. Keyboard is the guaranteed fallback.

Keeping this layer clean means FFB, new wheels, or new control schemes are additive later.

### Scene & code structure (Unity)
```
Bootstrap scene  → persistent "Systems" (DontDestroyOnLoad singletons)
├─ InputService (MonoBehaviour)   → DriveIntent + device detection + calibration data
├─ SaveService                    → JSON in Application.persistentDataPath (stickers, settings)
├─ AudioService                   → AudioMixer buses: music / sfx / honk / celebration
└─ GameManager                    → mode (Little/Big), scene flow

World scene (per town)
├─ Environment      (Kenney FBX prefabs: roads, houses, nature)
├─ Car (prefab)
│  ├─ Rigidbody + Colliders + Mesh (Kenney car)
│  ├─ CarController.cs             (consumes InputService.DriveIntent in FixedUpdate)
│  └─ Cinemachine target          (smooth, collision-aware chase cam via a CinemachineCamera)
├─ ObjectiveManager.cs            (state machine over the errand list)
│  └─ Errand prefabs              (trigger colliders: pickup/dropoff glows, passengers, animals)
└─ GuidanceArrow / BreadcrumbTrail (points to current target)

UI  (Canvas / uGUI — big image buttons)
├─ FrontScreen     (giant PLAY, Little/Big toggle, volume)
├─ HUD             (sticker count, honk)
├─ PauseScreen     (friendly, one big Resume)
└─ ParentSettings  (gated: wheel calibration, mode, volume, quit)
```

**Design-data as ScriptableObjects.** Errand definitions, car tuning presets, and Little/Big
kid profiles fit naturally as `ScriptableObject` assets — easy to author and tweak without
touching code.

### Objectives as a tiny state machine
`ObjectiveManager` holds an ordered/loose list of errands. Each errand is a small prefab with
**trigger colliders** (drive into the glow → `OnTriggerEnter` → advance). One shared mechanic,
three flavors (delivery / ride / find-&-honk). Guidance points at the current errand's target.

### Save data
`JsonUtility` (or Newtonsoft) → JSON in `Application.persistentDataPath`: unlocked stickers,
chosen mode, audio volumes, wheel calibration. No accounts, nothing online.

### Distribution
Unity **Build Settings → Windows (Mono, x86_64)** → standalone `.exe`. Later, wrap with a
friendly installer (e.g. Inno Setup) and/or publish to itch.io. **Test the built player on real
hardware with the real wheel** — the editor and a build can differ for input and FFB.

---

## 3. Phased roadmap

Each phase ends in **something you can run**. Phases are ordered to **kill the biggest unknowns
first** — namely "does the steering wheel feel good?" and "do actual kids enjoy it?"

> ⏱️ Ranges assume **part-time, evenings-and-weekends**. Knowing C# already trims the learning
> tax, but Unity/gamedev concepts are still new — treat these as relative sizing, not promises.

### Phase 0 — Foundations & the input spike *(~3–7 days)*
**Goal: prove you can read your steering wheel in Unity.**
- New Unity 6 project (3D URP); add the **Input System** and **Cinemachine** packages; set up Git
  (with a Unity `.gitignore`) and the folder structure.
- **Input spike:** a bare scene that prints every axis/button as you move the wheel and pedals.
  Decide the wheel path — Input System HID vs. **Logitech G SDK** — on *your* hardware. If you
  want FFB later, confirm the SDK can talk to your wheel now.
- ✅ *Exit:* the wheel's inputs show up as numbers you understand. **This de-risks the whole
  project** — if the wheel is fussy, we learn it now, cheaply.

### Phase 1 — Vertical slice: it drives *(~1–2 weeks)*
**Goal: a car you can drive with the wheel, in an empty scene, that feels good.**
- Custom arcade `CarController` (Rigidbody) + normalized `InputService` (wheel **and** keyboard).
- **Cinemachine** chase camera.
- Steering smoothing/deadzone; speed cap; can't-flip / auto-right.
- Easy Drive (auto-throttle) toggle.
- ✅ *Exit:* driving a placeholder car on a flat plane already feels fun and forgiving. **Get a
  kid to drive it.** If steering feel isn't right, fix it here before building anything else.

### Phase 2 — A world + one full errand *(~2–4 weeks)*
**Goal: one complete errand, start to celebration, in a real little town.**
- Import a Kenney town (FBX); block out a small drivable area with roads and a few landmarks.
- `ObjectiveManager` + **one** errand type (Delivery) end-to-end: glow spots, trigger colliders,
  box rides the car, completion event.
- Guidance arrow/breadcrumb to the current target.
- First celebration: confetti (Particle System) + a cheer sound.
- ✅ *Exit:* a child can be pointed to a box, drive it to a house, and get a 🎉. The core loop exists.

### Phase 3 — Full MVP content & polish *(~3–6 weeks)*
**Goal: the MVP from the design doc.**
- Add the other two errand types (Give a Ride, Find & Honk) — reuse the mechanic.
- Place ~5–6 errands; enable free-roam.
- Kid-proof **front screen**, friendly **pause**, **parent-gated** settings/exit (uGUI).
- **Wheel calibration** screen; Little/Big kid toggle wired to sensitivity + pedal-required.
- Audio pass: engine, honk, celebration jingles, background music, AudioMixer volume control.
- Sticker counter + **save/load**.
- ✅ *Exit:* a self-contained game a child can start, play, and enjoy unattended-ish.

### Phase 4 — Playtest, harden, package *(~2–4 weeks, ongoing)*
**Goal: it survives contact with real children and runs off a `.exe`.**
- **Playtest with real kids across the 4–8 range.** Watch where they get confused, stuck, or
  bored. This *will* rewrite some assumptions — that's the point.
- Fix the frustration points; tune assists.
- Build the Windows player; **test on real hardware with the real wheel** (input *and* any FFB).
- Optional: installer, itch.io page.
- ✅ *Exit:* v1 you'd hand to a 5-year-old.

**Rough MVP total: ~2–3½ months part-time.** Then iterate on the "Later" list.

---

## 4. Risks & how we defuse them

| Risk | Likelihood | Defusal |
|---|---|---|
| **Steering wheel feels wrong / fussy** | Med | Input spike in **Phase 0**; tune feel in **Phase 1** before building content. Test on real hardware. |
| **It's not actually fun for the age group** | Med | Playtest with a real kid at the end of Phase 1 and every phase after. Cheap, brutal, essential. |
| **Scope creep** (more towns, cars, features) | High | MVP is fenced: one town, one car, three errands. The "Later" list is a parking lot, not a to-do. |
| **Force feedback rabbit hole** | Low–Med | FFB is **out of MVP**. Unity makes it a realistic *stretch* (Logitech SDK); ship with none first. |
| **Unity/gamedev learning curve** | Low–Med | C# is known; phases front-load small, self-contained wins. Lean on me + Unity Learn. |
| **Wheel driver variance across models** | Med | Calibration screen + normalized input layer; guarantee keyboard fallback; target 1–2 wheels you can test. |
| **WheelCollider tuning sink** | Med | Avoid it — custom arcade Rigidbody controller by design (predictable and kid-forgiving). |
| **Parent-safety gaps** (accidental quit/settings) | Low–Med | Parent-gated exit/settings from Phase 3; no network, no purchases by design. |

---

## 5. What to learn / set up (Unity starter checklist)

You know C#, so this is about **Unity/gamedev concepts**, not the language:
- **GameObjects, Components, Prefabs, Scenes**, and the Inspector workflow.
- **MonoBehaviour lifecycle**: `Awake`/`Start`/`Update` vs. **`FixedUpdate`** (do physics there).
- **Rigidbody physics** + colliders + **`OnTriggerEnter`/`OnCollisionEnter`**; physics materials.
- The **Input System** package (action maps, bindings, reading HID wheel axes); the **Logitech G
  SDK** if you want guaranteed wheel detection + force feedback.
- **Cinemachine** for the chase camera.
- **ScriptableObjects** for errand/tuning/profile data.
- **Particle System** for confetti; **AudioSource/AudioMixer** for sound.
- **uGUI Canvas** for big-button, image-first UI.
- **Importing FBX** (Kenney) models & materials; basic URP materials.
- **Building** a Windows standalone player.

Good resources: **Unity Learn → "Create with Code"** (C#-first), plus the Input System and
Cinemachine docs. (Asset sources are listed in [`ASSETS.md`](ASSETS.md).)

---

## 6. Immediate next steps

1. ✅ **Engine confirmed: Unity (C#).**
2. Tell me **which wheel(s)** you have or want to target (Logitech G920/G29? Thrustmaster?
   generic?), so Phase 0 aims at real hardware and we pick the wheel path (Logitech SDK vs. HID).
3. When you're ready, I can scaffold the **Phase 0/1 Unity project**: folder structure, the
   `InputService` + `DriveIntent` layer, a calibration/axis-print spike, and a drivable arcade
   car with a Cinemachine chase cam — the fastest path to *feeling* the wheel work.
