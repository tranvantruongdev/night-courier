# Night Courier: case study

A Survivor.io-style night ride, built in Unity 6.3 from my own
[mobile template](https://github.com/tranvantruongdev/unity-mobile-template). The twist: the bike never stops, and
speed is both your damage and your dodge. This page covers the three parts I care
most about, then the smaller things and the numbers.

Solo project, code written with Claude Code.

## 1. Momentum as the core twist

`BikeMotor` (pure C#) keeps speed between 1.5 and 6 u/s on the starting bike. A light touch cruises, a full push accelerates, pulling
the stick back brakes while the bike swings round. Turning is rate-limited (160°/s at cruise, slower at speed), and
a full-rate turn lowers the target speed, so a tight line costs momentum you have to plan for.

Speed then feeds everything:

- **Damage** × (1 + speed / top speed × 0.5), applied to every weapon hit.
- **Dodge**: above 70% of top speed, half the hits miss. The gauge turns gold so you can see it.
- **Drafting**: every minute an elite appears ahead and rides your way, a little slower. Stay within 1.2 u behind it
  for 1.5 s and you get +30% speed for 2 s. Map 2's boss, the Freight Hauler, charges in straight lines; its
  slipstream during a charge gives the same burst, from further back (6 u) and sooner (0.6 s) because a charge
  outruns the bike, so the fight rewards riding close behind it.
- **Better Brakes** is the one passive that keeps the speed bonus while you brake.

A test once hid a bug here. It slowed the charge to cruising speed and stretched it to 10 s, so it passed, while in
the game a charge lasted 1.2 s and the slipstream needed 1.5 s: it could never fill. The Hauler got the longer,
quicker slipstream described above, and the test now rides one real charge.

## 2. 300 drones without a physics engine

Drones are not simulated as GameObjects. `Swarm` keeps them in parallel arrays (position, HP, kind, heading, timer) and moves
them in one loop: seek the bike, then push overlapping drones apart. The neighbour search goes through
`SpatialGrid`: 2-unit cells hashed into a fixed table and counting-sorted, so a rebuild is O(n) with no allocation
and a query looks at a few cells instead of every drone.

- **Correctness**: a test compares 200 random grid queries with a brute-force scan, using a table of 64 buckets to force
  hash collisions. Collisions may add candidates; they must never lose one.
- **Garbage**: a dotnet test steps rides of 100, 300 and 500 drones, taking every level-up card that comes,
  and asserts 0 bytes allocated per step (`GC.GetAllocatedBytesForCurrentThread`). Shots, spikes, orbs, parcels and
  kill flashes all live in fixed-size buffers. Another test rides a whole shift on both maps, with the shipped waves,
  events and bosses, and asserts the same.
- **Drawing**: two pooled SpriteRenderers per alive drone (hull and shadow; above 150 drones only
  the big ones keep a shadow), placed in a single loop; no `Update()` per drone.
- **A trap avoided**: queries pad their radius by the largest drone. Adding the 1.6-unit boss to that pad would have
  doubled every drone's query radius all game long. The boss is left out of the pad; weapons widen theirs only
  while a boss is alive.

Desktop baseline (dotnet, one 1/120 s step, across runs): 0.05–0.15 ms at 100 drones, 0.2–0.7 ms at 300 and
0.4–1.6 ms at 500. The spread between runs is large, so these are a floor check, not the target. The target is a
phone, which I have not measured yet.

## 3. Tuning with a bot, and what it found

`RideBot` steers toward the emptiest of 16 directions and picks up parcels on the way. It never aims, so it is a
pessimistic player. The tests ride it through the first two minutes of seeded shifts: seeds 1–7 for pacing,
seeds 1–5 against a bike that only rides straight. What that found:

- **The starting weapon was too weak.** At 14 dps over 3 units the bot made 8 kills in 80 s and never
  levelled up: an approaching scout crossed the beam before it burned down. 24 dps over 3.5 units fixed it.
- **Pacing is a median, not a seed.** The first level-up should come after about 20 s. One seed's spawn layout moves
  that by tens of seconds, so the guard is the median over seven seeds (24.5 s in Unity's EditMode runner) and the median level at 2:00.
- **Same seed, different ride.** A seed reached level 5 in `dotnet test` and level 3 in Unity's EditMode runner:
  float maths differs between .NET and Mono, and two minutes of simulation amplify it. Rides are deterministic
  within one runtime; tests shared by both runners compare medians.

## Smaller things

- **Vector art.** Every sprite is an SVG in `ArtSource/`, exported to PNG (145 sprites); of the world art, only the headlight
  beam is still drawn in code.
- **English, Vietnamese and Japanese.** Every label goes through one hook; a dotnet test scans the UI code's
  text calls and fails if one it finds has no translation. Japanese glyphs are in the static M PLUS Rounded 1c atlas; a
  dynamic fallback is added at startup, without touching TextMeshPro's assets on disk.
- **Recorded by tests.** The PlayMode smoke test plays the real game on autopilot (garage, routes, ride, level-up,
  crash, results, a 300-drone stress ride and a boss) and saves screenshots in three aspect ratios. The
  trailer is another PlayMode test with `Time.captureFramerate`, turned into MP4 and GIF by ffmpeg.

## Numbers

| | |
|---|---|
| Tests | 81 game + 54 template (dotnet) · 123 EditMode (Unity 6000.3.25f1) · PlayMode smoke test |
| Garbage per simulation step | 0 B at 100 / 300 / 500 drones and over a whole shift on both maps (dotnet test) |
| Frame time on a phone | Not measured yet |
| Android APK | 34.6 MB, down from 46.3 MB: IL2CPP optimised for size, High managed stripping, R8, unused engine modules and packages removed, a font that shipped twice now ships once. Local ARM64 debug-key builds; the speed cost of optimising for size is not measured |
| Content | 2 maps, 2 bosses, 6 weapons, 6 passives, 4 evolutions, 3 bikes, 3 languages |
