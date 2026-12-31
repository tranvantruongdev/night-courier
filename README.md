# Night Courier

*A Survivor.io-style night ride where you can't stop pedalling.* At midnight the delivery-drone network of
Neon Ward glitched, and now the Swarm chases anything that stops moving. Kai, a night-shift courier on a
fixed-gear bike, has to ride until dawn.

> **Status (Dec 2026): feature-complete, release pending.** A full 10-minute shift plays in Unity 6.3 LTS on two
> maps (Market Street, Harbor Ring), each ending in a boss whose defeat wins the shift: six weapons and six
> passives with four evolutions, level-up cards, elites to draft behind, Splitter and Zapper drones and scripted
> events. Between shifts, coins buy upgrades and bikes in the Garage, and a Codex fills in as you find things.
> English, Vietnamese and Japanese. The 81 game tests and 54 template tests pass with `dotnet test`, and a PlayMode smoke test plays
> the real game on autopilot (garage, ride, level-up, crash, results, a 300-drone stress ride and the boss);
> the screenshots below come from it. CI builds a signed Android APK/AAB and a Windows zip; no public build yet.

<p>
  <img src="docs/night-courier.gif" width="270" alt="A full build shredding the swarm on Harbor Ring behind a white elite, then the yellow Freight Hauler charging">
  <img src="docs/screenshots/riding.png" width="270" alt="Market Street at night: the bike's headlight on a big white elite drone ahead, an orange splitter and a magenta orb nearby">
  <img src="docs/screenshots/level-up.png" width="270" alt="Level up: three cards, High Beam evolution, Gear Ratio level 1 to 2, Energy Gel new">
</p>

*The GIF and screenshots are recorded by PlayMode tests (`TrailerCapture`, `SmokeTests`). The 19-second
[trailer](docs/night-courier-trailer.mp4) comes from the same capture (`Tools/make-trailer.ps1`).*
**Case study:** [momentum as the twist, 300 drones without physics, tuning with a bot](docs/case-study.md).

| | |
|---|---|
| **Inspired by** | Survivor.io and Vampire Survivors (auto-attack, XP, pick 1 of 3 level-ups, weapon evolutions) |
| **Twist** | Momentum: the bike never stops. Speed raises damage and gives dodges; tight turns and braking cost speed |
| **My role** | Solo project, code written with Claude Code. Art is original SVG made with AI help (`ArtSource/`); sound is generated in code |
| **Engine** | Unity 6.3 LTS (URP 2D), C#. Built from [unity-mobile-template](https://github.com/tranvantruongdev/unity-mobile-template) |

## How it plays

- **Drag anywhere** to steer: the joystick appears under your thumb. A light push cruises at 4 u/s, a full
  push reaches 6 u/s. Pull back to brake while the bike swings round; speed never drops below 1.5 u/s.
- Turning is rate-limited (160°/s at cruise, slower at speed), and a full-rate turn lowers your speed.
- **Speed bonus:** damage × (1 + speed/max × 0.5). Above 70% of max speed the gauge turns gold and half of
  the hits miss you.
- Scouts are fast and weak, haulers slow and heavy; from 1:30 splitters burst into two scouts, and from 2:00
  zappers hang back and fire slow magenta orbs. A hit costs HP and gives 0.5 s of invulnerability.
- Weapons fire on their own: the **Headlight** burns drones in a cone ahead, **Spoke Cards** orbit the bike,
  the **Bell** knocks back everything around, the **Chain Whip** lashes the side you turn toward,
  **Tyre Spikes** drop behind you and last longer the faster you ride, and the **Pannier Drone** fires homing
  shots. Drones drop parcels; collect XP to level up and pick 1 of 3 cards (items you own come up more often).
- **Drafting:** every minute from 1:00, an elite appears ahead of you and rides your way, a little slower. Tuck in
  right behind it for 1.5 s and you get +30% speed for 2 s.
- **Bosses at 10:00:** the Dispatcher on Market Street fans out orbs; the Freight Hauler on Harbor Ring charges
  in straight lines, and its slipstream during a charge drafts from further back (6 u) and fills sooner (0.6 s).
  Beat Market Street to open Harbor Ring.
- **Garage:** coins from each shift buy upgrades and two more bikes (Racer: faster, Cargo: tougher); tap a bike to
  see its speed, HP and turning before you buy it.

## Run it

1. Install Unity 6000.3.25f1 from Unity Hub. Git must be installed too: Unity fetches UniTask from GitHub.
2. Open the folder, then `Assets/_Project/Scenes/Boot.unity`, set the Game view to 9:16 and press Play.

The `dotnet test` commands below need only the .NET 10 SDK, not Unity.
[CI runs them on every push to main](https://github.com/tranvantruongdev/night-courier/actions/workflows/core-tests.yml).

## How it's built

**APK size:** 34.7 MB, down from 46.3 MB (IL2CPP optimised for size, High managed stripping, R8, unused engine modules and packages removed, a font that shipped twice now ships once). Measured on local ARM64 builds signed with the debug key.

```
Assets/_Game/Scripts/Core/      rules in pure C# (no UnityEngine): BikeMotor, Swarm, SpatialGrid, Arsenal, Ride, RideBot
Assets/_Game/Scripts/Runtime/   Unity side: RideController, bike and swarm views, joystick, HUD, sprite access
Assets/_Game/Editor/            builds the font asset and UI theme (menu "Night Courier > Build UI Assets")
Assets/_Game/Tests/EditMode/    the same tests run in Unity and with dotnet
Assets/_Game/Tests/PlayMode/    smoke test: boot → title → autopilot ride → crash → results → 300-drone ride
Assets/_Project/                shared template: boot flow, saves, audio, haptics, UI, game feel
```

- **No physics engine for enemies.** Drones live in parallel arrays (positions, HP, kind) and move in one
  loop. Separation goes through a **spatial grid**: 2-unit cells hashed into a fixed table and
  counting-sorted, so a rebuild is O(n) with no allocation. A test checks 200 random queries against a
  brute-force scan with forced hash collisions.
- **0 B of garbage per step**, checked by a dotnet test at 100, 300 and 500 drones and over a whole shift on both maps. Desktop: about 0.15, 0.7
  and 1.5 ms per 1/120 s simulation step. Not measured on a phone yet; dev builds have Stress
  100/300/500 buttons for that.
- **Drawing:** two pooled SpriteRenderers per alive drone (hull and shadow; above 150 drones only the big ones keep a shadow), positioned in a single loop; no `Update()` per drone.
- **Deterministic:** same seed and same inputs give the same ride (within one runtime: dotnet and Unity's Mono
  round floating-point maths differently, so a seed plays out differently between them). An autopilot (steer toward the emptiest
  of 16 directions) outlives a straight ride on every tested seed.

```bash
dotnet test Tools/GameTests/NightCourier.Core.Tests.csproj   # ride rules and swarm budget, ~20 s
dotnet test Tools/CoreTests/Template.Core.Tests.csproj       # template core
```

In Unity (headless, Windows):

```bash
powershell -ExecutionPolicy Bypass -File Tools/run-unity-tests.ps1                                    # 123 EditMode tests
powershell -ExecutionPolicy Bypass -File Tools/run-unity-tests.ps1 -TestPlatform PlayMode -Graphics   # smoke test + screenshots in Logs/screenshots
```

Release setup (signing keystore, Unity login and itch.io secrets for CI) is the template's:
`Tools/setup-release-secrets.ps1`, then tag `v*`.

## Credits

Code written with Claude Code. The rules are covered by dotnet and Unity EditMode tests, and a PlayMode test plays the game.
Libraries: UniTask (MIT), PrimeTween (its own licence), Newtonsoft JSON (MIT).
Font: [M PLUS Rounded 1c](https://fonts.google.com/specimen/M+PLUS+Rounded+1c) for the UI (SIL Open Font License,
see `Assets/_Game/Fonts/OFL-MPLUSRounded1c.txt`). Texts in English, Vietnamese and Japanese (`strings.csv`).

MIT licence (code). See [LICENSE](LICENSE). Third-party work: [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).
