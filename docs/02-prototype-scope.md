# Prototype Scope

Date: 2026-12-17
Status: Agreed. Not a GDD or technical design; those come next.

The prototype must prove that the core is fun, and look and feel polished enough for a portfolio.

## Core gameplay

- **Hex grid.** Tapping a piece rotates it 60° clockwise. Rotation must feel snappy.
- **Elements:** one or two energy sources, rune-stone targets, rotatable channel pieces.
- **Live energy flow:** energy flows instantly as pieces rotate, so it is always visible which pieces are connected. This is the most important feedback in the game.
- **Win rule ("no open ends"):** every connection of every piece matches its neighbour and every rune is lit. On completion the whole board lights up, followed by a short celebration (under 2 seconds) and the next level.
- **Tap budget:** most pieces need 1–3 taps. Pieces that can need 5 taps are rare.

## Mechanics in the prototype

- **Core:** a subset of hex piece shapes (1–4 connections) and fixed, non-rotatable pieces.
- **Two energy types:** two sources. Each rune needs one type, and the two networks must never touch.
- **Bridge:** two channels cross without connecting.

## Level structure (about 30 levels)

**World 1 – Core (about 18 levels).** Examples:
- *First Light:* 3 pieces, 1 rune. Teaches tapping. The only tutorial level.
- *Branching:* first T-shaped piece, 3 runes.
- *Symmetric breather:* short and visually satisfying.
- *Stall:* local deduction stops; only a player thinking about the whole network sees that a rune would be cut off.
- *Fixed-piece clues:* a few fixed pieces in the centre guide the solution.
- *Large finale:* a hard, dense board.

**World 2 – Two energies (about 12 levels).** Examples:
- *Twin Dawn:* two sources, two runes, the networks cannot touch. Teaches the colours.
- *Short Circuit:* the obvious route touches the other network and must be rerouted.
- *Crossing:* the only solution goes over a bridge.
- Mixed hard levels after that.

**Rhythm rules:**
- Each mechanic is introduced in at most 2 levels.
- At most 1–2 easy levels in a row. Easy levels are short (~20–30 s) and visually satisfying.

## Features

- **Screens:** main menu (Play, Settings), level screen, end-of-prototype screen, settings (sound, music, haptics, language). Linear progression with local save; no level select (see [`03-game-design.md`](03-game-design.md)).
- **Languages:** English and Turkish. Fonts must cover Turkish characters (ğ, ş, İ, ı), and Turkish casing rules (I/ı, İ/i) must not break text.
- **Font:** Aileron (CC0), reused from the author's previous project, where its Turkish and English coverage was verified. A separate display font for titles may come with the visual identity work.
- **Controls:** restart level. No undo, since there is no move limit and rotating again fixes a mistake.
- **Feel:** rotation animation, energy flow, rune-lighting sound, win sound, light haptics.
- **Magical line style:** channels are not flat strokes. They use a line image with a soft glow and gentle edges, plus a cheap animated shimmer along the line. Unpowered channels stay dim and "wake up" when energy flows. No full-screen effects or heavy particles.
- **Dev-build test switches:** win rule "no open ends" vs. "all runes lit only".
- **Editor tools (time-boxed):**
  - Level editor.
  - Solver/validator: checks for a unique solution and rates difficulty by counting points where local deduction stalls.
  - Basic generator: grows a random tree from the source, puts runes at its leaves and scrambles the pieces. Candidates are curated by hand.
- **Platforms:** Android build, tested on a real phone. Developed iOS-ready (no unabstracted platform code, safe areas, multiple aspect ratios). An iOS build is made only if a Mac is available. Without one, the portfolio says "iOS-ready, tested on Android".

## Deliberately out of scope

- Ads, in-app purchases, hint system.
- Further mechanics beyond the three above.
- Story, world map, achievements, daily puzzle.
- Runtime procedural levels.
- Cloud save and online features.
- Star or move-count scoring.
- Final art. The style is consistent but not final.

## Risks to watch

- **Rotation fatigue on hex:** 60° steps mean up to 5 taps per piece.
- **Mechanical solving:** the "no open ends" rule can turn large boards into edge-inward filling. "Aha" moments need deliberate stall points, measured by the solver.
- **Tool rabbit hole:** the solver and generator are interesting but never finished. They get a time box and a "good enough" definition before work starts.

## Success criteria

1. **Fun:** 3–5 testers who do not know the design play for 20+ minutes unprompted and report "aha" moments.
2. **Rule test:** a decision between "no open ends" and "all runes lit only".
3. **Hex touch:** the largest board is playable on the test phone without mis-tap complaints.
4. **Two colours:** testers tell which piece belongs to which network without effort.
5. **Tools:**
   - Every prototype level is verified to have a unique solution.
   - The difficulty rating roughly matches what testers feel.
   - At least half of the levels started from generator output.
6. **Performance:** stable 60 fps on the test phone.
7. **Portfolio:** README with a GIF; repository leak-scanned and ready to go public.
