# Game Design (Prototype)

Date: 2026-12-17
Status: Agreed. Updated 2026-12-18 with measurements and a first playtest, see [`04-technical-design.md`](04-technical-design.md), section 7. Scope and success criteria: [`02-prototype-scope.md`](02-prototype-scope.md). Research behind the decisions: [`01-competitor-research.md`](01-competitor-research.md).

## 1. Intent

A portrait, one-handed logic puzzle on a hex grid: rotate the pieces so that energy flows from the sources to every rune stone. The prototype must prove that the core is fun ("aha" moments, not filling-in) and feel polished enough for a portfolio.

**Audience:** relaxation players who enjoy tap-to-rotate puzzles, and logic-puzzle fans who want real deduction.

**Goals**
- A core that makes the player think: small certain deductions that eventually stall and require reasoning about the whole network.
- Instant, readable feedback: it is always visible what is connected.
- A distinct look: magical-looking energy lines, not flat strokes.

**Non-goals (prototype):** ads, purchases, hints, story, level select, replaying solved levels, scoring, online features, landscape orientation.

**Anti-goals (failure even if it works):**
- Levels that can be solved by filling in from the edges without ever thinking.
- Long runs of easy levels.
- Punishing mistakes (move limits, lost progress).
- Information that only colour carries.
- Visual noise that hides the network.

## 2. Approaches considered

| Decision | Options | Chosen | Why |
|---|---|---|---|
| Grid | square / hex | **Hex** | Hex is the intended grid; a square prototype would test a different game. Hex gives 13 piece shapes instead of 5. |
| Win rule | all runes lit / no open ends | **No open ends** | More constraints, more deduction everywhere; the whole board lights up. Confirmed by a playtest. |
| Progression | level select / rolling unlock / linear | **Linear** | Replaying solved logic puzzles has little value. Where testers get stuck is useful data. |
| Orientation | portrait + landscape / portrait | **Portrait** | One-handed play; levels fit one aspect ratio family. |

## 3. Board and controls

- **Hex grid, flat side up, portrait.** Board size at most about **7 columns × 11 rows**, so that each cell stays at least 48 dp wide on a ~360 dp-wide phone (Android's minimum touch target).
- **Board shapes may be irregular:** cells can be empty. Empty cells hold nothing and have no connections. They make a level easier, so they belong in easy levels.
- **Tap a piece:** it rotates 60° clockwise. No counter-clockwise rotation and no second gesture.
- **Input buffering:** taps during a rotation animation queue up and are never lost.
- **Everything rotates** (pieces, sources, runes) unless it is a fixed piece.
- **Fixed pieces** look different (e.g. a stone rim). Tapping one makes it shake with a lock sound; it does not rotate.
- **Tap budget for level design:** most pieces need 1–3 taps to reach their solution orientation; pieces needing 4–5 taps are rare.

## 4. Pieces

A piece has connections on some of its 6 sides. Shapes in the prototype (7 of the 13 possible, plus the bridge):

| Connections | Shapes |
|---|---|
| 1 | End (runes and sources use this shape too, or more connections for sources) |
| 2 | Sharp curve (adjacent sides), wide curve (one side skipped), straight (opposite sides) |
| 3 | Y (every other side), fork (two adjacent sides plus one opposite the first) |
| 4 | One four-way shape (three adjacent sides plus one opposite the middle of them) |
| Bridge | Two straight channels crossing at 60° **without connecting** |

The fork and four-way shapes were chosen by measurement: with other shapes, up to 79% of random boards could be filled in from the border without thinking; with these, 8%.

## 5. Energy rules

- Two neighbouring pieces are **connected** when both have a connection on their shared side.
- A **bridge** is two separate channels: energy entering one channel leaves only through the opposite side of the same channel.
- **Sources** have a type. World 1 has one type; world 2 has two (working names: sun and moon).
- **Channels are neutral.** A channel takes the type of the source that reaches it.
- **Runes** have a type and light only when reached by their own type. A rune reached by the other type stays dark and flickers.
- **Short circuit:** when the two networks touch, each piece (or bridge channel) takes the type of its nearest source. Sparks appear where the two types meet. A piece that both reach at the same distance stays dark, with a spark on it. The rest of the board keeps its light, so brief contacts while rotating do not make it flicker.
- **Open end:** a connection facing an empty cell, the board edge, or a neighbour without a matching connection.

**Win condition:**
1. No open ends anywhere.
2. No short circuits.
3. Every piece is powered (no isolated sub-networks).
4. Every rune is lit by its own type.

**Why this rule.** The first playable build could also end a level as soon as every rune was lit. In a playtest on 2026-12-18, three levels were played under each rule. Both were equally fun, and no dark piece was left over under the second rule either, so the two hardly differ on such boards. "No open ends" stays because it is clearer: the player knows that every piece is used. Having to ask "is this piece needed at all?" would add difficulty without adding fun. The other rule was removed from the code.

Players never need a "no loops" rule. Levels are cut from trees, and the pieces of a tree cannot form a loop on a solved board.

## 6. Screen flow

```
First launch ──► Level 1 (no menu)
Menu: the next level, dimmed ──► tap anywhere ──► level ──► win ──► tap anywhere ──► next level
After level 30 ──► results
Level screen:  [Restart]  N  [Settings]
                     board
                     [Menu]
Settings: sound, music, vibration, language
```

- **The menu** shows the level that comes next behind the title. Progression is strictly linear: level N+1 unlocks when level N is solved. World 2 starts after level 18.
- **Settings** is at the top right on every screen and turns into a cross while its window is open. A tap anywhere around the window closes it as well. A control never changes its place.
- **Menu** is at the bottom in the middle, the easiest place to reach: pressing it by accident costs nothing, because the level waits as it was. The level shrinks back behind the title, the way in reversed.
- **Restart** returns the level to its starting rotations. It is at the top left, away from the fingers, because it is rarely needed and throws work away. It asks nothing. An offer to undo it was tried and dropped: in this place nobody presses it by accident.
- **Android's back button** goes one step back: out of the settings, from the level to the menu, out of the game.
- **Time stands still** in the menu and in the settings.
- **Results** show the time and taps for each level, so testers can share a screenshot.
- **Win:** the board lights up, a short celebration plays (under 2 s), then a tap anywhere continues, so the player can look at the solved board.

## 7. Save

- The next unsolved level.
- The current rotations of the level in progress, restored on return.
- Time and taps per level.
- Settings.
- Local only; nothing is sent anywhere.

## 8. Feedback and feel

| Event | Feedback |
|---|---|
| Rotate | ~0.12 s eased turn, rotate sound |
| Connection made | energy travels outward from the source as a fast wave; channels "wake up" |
| Connection broken | affected channels dim immediately |
| Rune lit | it lights up with the wave of energy; no sound |
| Short circuit | soft light and rings; no sound |
| Win | light wave across the whole board, bells and a warm chord, light haptic; the player can go on after 1.2 s |
| Fixed piece tapped | shake, lock sound |

The phone vibrates only at the end of a level, so that it means something. All timings are starting values for tuning.

## 9. Visual style

- **Magical energy lines:** channels are a line image with a soft glow and gentle edges, plus a cheap animated shimmer along the line. **Not** flat strokes. Unpowered channels are dim; powered ones show the magical look in their type's colour.
- **Performance:** effects are baked into sprites plus a cheap shimmer. No full-screen bloom, no heavy particles.
- **Rune stone:** the board is made of matte carved stone in front of a plain dark gradient. A first version with a patterned wall, light edges on the lines and stronger colours tired the eyes. The stone changes along the levels: basalt (1–5), moss stone (6–10), sea stone (11–15), iron stone (16–18), amethyst (19–24), obsidian (25–30). A tester was bored by one colour for a whole world.
- **Colours:** in world 1 the energy changes colour with the stone, from ember orange over green and turquoise to gold. In world 2 the sun is always gold and the moon always silver-blue. Dark lines keep a contrast of at least 2.5 to their stone, lit ones at least 3; a test checks every stone.
- **Soft light, no hard cartoon shapes:** energy glows, and where the two energies meet, soft light from both sides runs into a white core with spreading rings.
- **Never colour alone:** sun and moon runes and sources carry different symbols, so the two types are distinguishable without colour.
- **Readability before decoration:** source, target and connection must be recognisable at a glance.
- **Fonts:** Cinzel (SIL Open Font License) in capitals for titles and buttons, Aileron (CC0) for tables.

## 10. Audio

- **Music:** soft, light and magical. It changes with the stones: *Crystal Cave* (levels 1–10), *Underwater Theme* (11–18), *Night Runes* (19–30). It stays well below the effects. Sources and licences are listed next to the files.
- **Effects:** a turning stone in three variants, a fixed stone, the end of a level, a button. All are made by code from the same wood, stone and bell tones.
- **One tap, one sound.** Flowing energy, a melody of lit runes and the meeting of the two energies had sounds of their own. Each was nice alone, but together with the stone they were a tiring chaos.

## 11. Teaching (no text)

- **Level 1:** a tap-hint animation, first over the source until it faces the right way (it can be turned like any piece), then over the dark piece it leads to, until energy flows in and changes its colour. The rest is up to the player.
- **Fixed pieces:** discovered by tapping (shake and lock sound).
- **Two energies, short circuit, bridge:** each is taught by a level that can only be solved by understanding that rule.

## 12. Level plan (30 levels)

| Level | Role |
|---|---|
| **World 1 – Core** | |
| 1 | *First Light*: tiny, one rune (teaching) |
| 2 | *Branching*: first 3-connection piece |
| 3–4 | Medium |
| 5 | Breather, symmetric |
| 6 | Fixed pieces appear |
| 7–8 | Medium, then *Stall* (hard: local deduction stops) |
| 9 | Breather |
| 10–12 | Hard, medium, hard |
| 13 | Breather, symmetric |
| 14–17 | Hard, large hard, medium, very hard |
| 18 | Large finale |
| **World 2 – Two energies** | |
| 19 | *Twin Dawn*: two sources, two runes, networks cannot touch |
| 20 | *Short Circuit*: the obvious route touches the other network |
| 21–22 | Medium, hard |
| 23 | *Crossing*: the only solution goes over a bridge |
| 24–25 | Medium with bridges, hard |
| 26 | Breather |
| 27–29 | Hard, very hard, medium |
| 30 | Finale |

**Rules:**
- Each mechanic is introduced in at most 2 levels.
- At most 1 easy level in a row.
- Boards grow from small to the 7 × 11 maximum. Level 16 is a pause between two large ones.
- When every rune is lit and nothing sparks, the level is solved. No level lets a player light all of them with pieces left over.
- About a third of the levels have a rotationally symmetric solution, including every breather. Players who notice can copy part of the solution, so most of the hardest levels stay asymmetric.
- Hard levels may require a what-if: assume one direction, follow it, see if it breaks. One well-chosen assumption must be enough.
- World 2: one or two bridges in a level, because they make boards easier. *Crossing* needs a bridge that carries both energies.
- Breathers are small boards. In the first playtest of world 1, size decided how long a level took, not symmetry.
- Difficulty labels are provisional; they are corrected by the solver's difficulty rating and playtests on a phone.

**World 1 as built.** All from the generator, chosen by eye; tests keep the rules above. Taps are the fewest that solve the level.

| Level | Name | Pieces | Hardest step | Near misses per piece | Taps | Fixed |
|---|---|---|---|---|---|---|
| 1 | FirstLight | 5 | Certain | 4.8 | 10 | – |
| 2 | Branching | 10 | Partial | 6.2 | 9 | – |
| 3 | Ripple | 15 | Partial | 4.7 | 26 | – |
| 4 | Crossroads | 25 | Network | 7.1 | 46 | – |
| 5 | Pinwheel (symmetric) | 19 | Certain | 3.9 | 27 | – |
| 6 | Anchor | 30 | Partial | 5.0 | 31 | 3 |
| 7 | Thicket | 35 | Network | 6.9 | 55 | – |
| 8 | Stall | 37 | What-if | 8.5 | 73 | – |
| 9 | Mirror (symmetric) | 33 | Certain | 5.8 | 52 | – |
| 10 | Lattice | 42 | What-if | 9.4 | 85 | – |
| 11 | Whirl (symmetric) | 37 | Network | 8.0 | 70 | – |
| 12 | Rampart | 48 | What-if | 9.1 | 72 | 4 |
| 13 | Reflection (symmetric) | 45 | Certain | 6.1 | 69 | – |
| 14 | Ivy | 54 | What-if | 8.7 | 95 | – |
| 15 | Citadel | 63 | What-if | 9.3 | 88 | 5 |
| 16 | Butterfly (symmetric) | 37 | Network | 6.2 | 61 | – |
| 17 | Labyrinth | 70 | What-if | 15.2 | 110 | – |
| 18 | HighSun (symmetric) | 73 | Network | 11.0 | 126 | – |

**World 2 as built:**

| Level | Name | Pieces | Hardest step | Near misses per piece | Taps | Fixed | Bridges |
|---|---|---|---|---|---|---|---|
| 19 | TwinDawn | 10 | Certain | 5.6 | 20 | – | – |
| 20 | ShortCircuit | 20 | Network | 7.7 | 29 | – | – |
| 21 | Eclipse | 30 | Network | 7.6 | 52 | – | – |
| 22 | Tides | 42 | What-if | 7.3 | 62 | – | – |
| 23 | Crossing | 20 | Certain | 7.9 | 39 | – | 1 |
| 24 | Overpass | 36 | Network | 6.4 | 57 | – | 2 |
| 25 | Undertow | 42 | What-if | 7.8 | 62 | – | 1 |
| 26 | Orbit (symmetric) | 22 | Certain | 6.7 | 43 | – | – |
| 27 | Causeway | 48 | What-if | 7.8 | 70 | 3 | 1 |
| 28 | Nocturne | 63 | What-if | 13.5 | 106 | – | – |
| 29 | Viaduct | 42 | Network | 8.2 | 53 | 3 | 2 |
| 30 | Equinox (symmetric) | 72 | Network | 8.2 | 129 | – | 2 |

On the smallest screen that matters (360 × 640 dp) the pieces of the largest board are 55 × 47 dp, close enough to the 48 dp that a touch target needs.

## 13. Settings and languages

- Settings: music, sound effects, haptics (on/off each); language (English / Turkish, default from the device language).
- Player-facing text is minimal: menu items, settings labels, level label, end screen.

## 14. Level tools (design side)

- **Level editor:** place pieces, sources, runes, fixed pieces, empty cells; set the solution orientation.
- **Solver/validator:** confirms a level has exactly one solution and rates difficulty by the kind of reasoning needed and by the number of "near misses": arrangements that look almost solved.
- **Generator:** grows a random tree from the source(s), symmetric if wanted, puts runes at the leaves, scrambles rotations. Output is curated by hand.
- **Time box:** one pull request for the solver (uniqueness check and difficulty rating), one for the generator (tree, scramble, keep only unique-solution candidates). If the tools fall short after these two, the user decides before more time is spent.
- **Good enough:** every one of the 30 levels passes the solver, and at least half started from generator output.

## 15. Production

| Area | Who | How |
|---|---|---|
| Art | Builder | Energy lines and glow generated in code (glow texture plus a shimmer shader); simple rune symbols drawn by the builder. Colours live in one palette asset, swappable without code changes. A short visual identity session with the user before the polish work settles colours and feel. More detailed art later, if needed, can come from the user's Stable Diffusion pipeline (model licence recorded). |
| Audio | User chooses | CC0 sounds researched together; parts of the user's own songs where they fit. The builder handles levels, loops and licence records. |
| Levels | Builder designs and curates | Using the generator and solver. The user plays every batch of ~10 levels and judges feel and "aha" moments. A simple Unity editor window with a "play this level" button lets the user adjust levels. |
| Devices | User tests | Main test phone: Redmi Note 8 Pro (~393 dp wide; performance budget and profiling target). Tester phones: Huawei Mate 20, Redmi Note 8. Any further device is requested from the user. |

## 16. Left to the builder

- Exact animation timings, haptic strength and sound levels (tuned by playtesting).
- Layout details of the main menu, settings and end screen, within the flow above.
