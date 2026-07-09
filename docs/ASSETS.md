# Car-Go — Art & Audio Assets

Strategy: **ready-made asset packs** for a consistent low-poly cartoon look at ~$0. Prefer
**CC0** (public domain) sources so there are no attribution or licensing headaches, and keep a
credits screen anyway (it's kind, and required for the CC-BY items).

> **Unity import tip:** use the **FBX** (or OBJ) versions of model packs — Unity imports those
> natively. glTF needs an extra package, so avoid it unless necessary.

---

## Recommended sources

### 3D models — CC0 (no attribution required)
| Source | What to grab | License |
|---|---|---|
| **Kenney.nl** | *Car Kit*, *City Kit (Roads)*, *City Kit (Commercial)*, *City Kit (Suburban)*, *Nature Kit*, *Mini Characters* (passengers), *Kenney Fonts* | **CC0** |
| **Quaternius** (quaternius.com) | *Ultimate Vehicles*, *Animated Animals* (for Find-&-Honk), modular nature/buildings | **CC0** |

Kenney is the **backbone** — pick it first so scale and style stay consistent. Quaternius mixes
in well (same flat-shaded low-poly feel); just sanity-check scale when combining.

### Audio — sound effects
| Source | Use | License |
|---|---|---|
| **Kenney** audio packs (*UI Audio*, *Interface Sounds*, *Impact Sounds*, *Music Jingles*) | UI, honks, bumps, celebration stingers | **CC0** |
| **Freesound.org** | Engine loops, honk, ambience | Mixed — **filter to CC0**, check each |

### Music
| Source | Notes | License |
|---|---|---|
| **Kenney** *Music Jingles* | Short cheerful loops/stingers | **CC0** |
| **FreePD.com** | Public-domain background tracks | **CC0 / PD** |
| **Incompetech** (Kevin MacLeod) | Big library, very usable | **CC-BY** → must credit |

### Fonts (kid-friendly, rounded)
- **Kenney Fonts** (CC0), or **Google Fonts** — *Fredoka*, *Baloo 2*, *Nunito* (open licenses).
  Big, round, high-contrast reads best for young kids.

---

## License cheat-sheet

| License | Attribution? | Commercial use? | Notes |
|---|---|---|---|
| **CC0 / Public Domain** | No | Yes | Simplest — use freely. (Kenney, Quaternius, FreePD.) |
| **CC-BY** | **Yes** | Yes | Must credit the author (e.g. incompetech). Keep a credits screen. |
| **Unity Asset Store (Standard EULA)** | No | Usually yes | Fine in a build; can't redistribute the raw source assets. |

**Action:** keep a `CREDITS.md` (and an in-game credits screen) listing every source. Required
for CC-BY, courteous for CC0. Save each pack's license file alongside the assets.

---

## Placeholders first

Don't block gameplay on final art. Unity primitives (cubes/cylinders) are a perfectly good
stand-in car and town for **Phase 0–1** — prove the *driving feel* first, then drop in the
Kenney/Quaternius models in **Phase 2**. Swapping a placeholder mesh for a real one is cheap;
rebuilding the game because the feel was wrong is not.
