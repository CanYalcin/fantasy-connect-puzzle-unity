# Phase 1 – Competitor & Reference Research: Summary

Date: 2026-12-17
Status: Complete. Phase 2 (mechanic brainstorming) not started.

Tags:
- **[Agreed]**: Design lesson we agreed on.
- **[Note]**: To be evaluated later, not a decision.
- **[Assumption]**: Unverified inference.

---

## 1. Method and limits

- Google Play detail pages could not be read automatically (they render client-side). Raw player reviews were not visible.
- Review sentiment comes from secondary sources: Gamebrain, press reviews and App Store listings. Marlvel.ai is an AI-generated summary and was treated as low confidence.
- Three games were playtested first-hand (Energy, Lazors, Circuit Forge). These notes are the most reliable data in this document.
- Job-market and revenue-model research was not done. It is deferred to a later phase.

## 2. Market context

- Puzzle was the only major mobile genre that grew in 2025 (AppMagic: ~$8.2B revenue, downloads +9.9%).
- In Jan–Nov 2026, while the overall market shrank, puzzle grew 15% and its share rose to 20.7%.
- The growth is driven by match-3, merge and sort. Logic/connect puzzles are not reported separately, so this is not direct evidence for our niche.

## 3. Game classification

### Direct competitors (rotate pieces → build a connection)

| Game | Strengths | Weaknesses |
|---|---|---|
| **Energy: Anti-Stress Loops** (Infinity Games) | 10M+ installs. The real proof that the genre works. Simple, beautiful visuals. | An ad after every level, subscription pushes. Does not work offline. Difficulty fluctuates erratically. |
| **Infinity Loop** (Infinity Games) | "Zen" feel | Repetition, too easy, ads |
| **Circuit Forge: Connect Puzzle** (`com.aacreations.circuitforge`) | Original reference for this project. Decent visuals. 3 stars require the minimum number of moves. | Too easy. Dark scenes reduce readability. Does not create a desire for long sessions. |
| **Pipe/Plumber clones** | Crowd the market | Heavy ads. Players uninstall because of them. |

### Indirect competitors

- **Flow Free:** A single simple rule that has lasted for years. Each spin-off adds one rule change. Ads are the top complaint here too.
- **Lazors:** Light routing with mirror, splitter glass and absorbing blocks. Free with IAP; ads only for hints.
- **Railbound:** Premium ($4.99). Apple Design Award (Interaction). Weaknesses: no hints, difficulty spikes.
- **Hook:** Minimalist, built on an ordering constraint. No ads. Criticized for being short.

### Mechanic and design references

- **Draknek games** (Cosmic Express, A Monster's Expedition): Teach mechanics wordlessly, without the player noticing.
- **Linelight:** Minimal light aesthetic, gradual introduction of mechanics.
- **The Room:** Tactile feel and atmosphere. Too large in scope for us.
- **Mekorama:** Tiered level structure and a level editor.

No fantasy-themed rotate-and-connect game with a significant audience **was found** in our searches. This does not mean none exists.

## 4. Playtest findings

- **Energy:** The only game the playtester wanted to keep playing. Hard levels repeatedly produced "aha!" moments. Easy levels became boring when they came in a row. Ads were unbearable: roughly 30–40 s of play per 30–60 s of ads. No teaching needed, because the metaphor (energy, lamp, wire) explains itself.
- **Lazors:** Did not require real thinking across 40 levels and felt repetitive after 10–12. Visually clear. No ads except for hints. [Assumption] Harder levels may start later.
- **Circuit Forge:** Too easy across 20 levels. The minimum-moves rule discourages random rotation but punishes misclicks. Dark scenes left a poor impression.

### Corrected hypothesis

The initial hypothesis was "rotation-only puzzles stay shallow; depth comes from extra constraints". Playtesting refuted it: Energy achieved depth with rotation alone, while the constrained game (Lazors) did not.
**Conclusion: depth is determined by level design, not by the type of mechanic.**

## 5. Energy level analysis (inferred from screenshots)

**Hard level:**
- [Assumption] Most likely a hex grid, so 6 orientations per piece.
- Pieces that branch in 3–4 directions.
- A single source and ~25 lamps, with the source far away.
- Lamps are single-ended dead ends. They give the player firm anchor points for deduction.
- No symmetry.
- **Likely source of the "aha" moment:** small, certain deductions from the lamps colliding with the global requirement that the whole network connects to the source.

**Easy level:**
- Small square grid.
- 4-fold symmetry. Once one quadrant is solved, the rest can be copied.
- Almost no branching. The source is central and paths are short.

**Wi-fi icon nodes:** [Assumption] Most likely wireless energy relays.

## 6. Design lessons

1. **[Agreed] The theme must explain itself.** The player should recognize source, target and connection at a glance. Fantasy visuals must not break this clarity.
2. **[Agreed] Readability comes before aesthetics.** Avoid dark, overly detailed scenes.
3. **[Agreed] Mistakes should not be punished.** If move-count scoring is used, undo must be free or the limit must be lenient.
4. **[Agreed] Differentiation does not come from the number of mechanics first.** Priority order: core gameplay quality, level rhythm, a fair ad model, a readable fantasy identity.
5. **[Agreed, revised] Level rhythm:** At most 1–2 easy levels in a row. Easy levels should be short (~20–30 s) and offer visual satisfaction such as symmetry. Avoid long runs of easy levels.
6. **[Note] Difficulty knobs:** grid size, grid type (square or hex), branching degree of pieces, number of targets, source distance, symmetry. A wide difficulty range is possible without adding mechanics.
7. **[Note] Offline play:** An advantage over Energy. Ads are shown only when a connection is available.
8. **[Note] Ad model:** Rewarded ads only for hints (the Lazors and Circuit Forge model) did not bother the playtester. Revenue impact to be evaluated in a later phase.
9. **[Note] Art production cost:** Energy's look is thin lines, a gradient and glow, which is cheap to produce. A fantasy theme can be built with similar simplicity (e.g. glowing rune lines), without copying Energy's look.
10. **[Note] Mechanic idea for Phase 2:** Energy transfer through paired runes or portals (inspired by Energy's wi-fi nodes).

## 7. Sources

- Market: [Naavik](https://naavik.co/digest/how-niche-subgenres-are-reshaping-the-mobile-puzzle-market/), [AppMagic casual 2025](https://mobidictum.com/appmagic-casual-games-report-2025-summary/), [PocketGamer.biz 2026](https://www.pocketgamer.biz/the-mobile-games-market-in-2026-why-puzzle-is-growing-while-the-market-declines/)
- Circuit Forge: [Google Play](https://play.google.com/store/apps/details?id=com.aacreations.circuitforge)
- Energy / Infinity Loop: [Energy App Store](https://apps.apple.com/app/id1301967636), [Gamebrain Energy](https://gamebrain.co/game/energy-anti-stress-loops), [Infinity Loop App Store](https://apps.apple.com/us/app/id977028266), [Gamebrain Infinity Loop](https://gamebrain.co/game/infinity-loop-relaxing-puzzle)
- Pipe clones: [Plumber 3](https://gamebrain.co/game/plumber-3), [Water Pipes](https://gamebrain.co/game/water-pipes), [Pipe Puzzle](https://gamebrain.co/game/pipe-puzzle-line-connect)
- Flow Free: [Wikipedia](https://en.wikipedia.org/wiki/Flow_Free), [Gamebrain](https://gamebrain.co/game/flow-free)
- Lazors: [App Store](https://apps.apple.com/us/app/lazors/id386458926), [Common Sense Media](https://www.commonsensemedia.org/app-reviews/lazors)
- Railbound: [Pocket Gamer](https://www.pocketgamer.com/railbound/review), [148Apps](https://www.148apps.com/reviews/railbound-review), [TouchArcade](https://toucharcade.com/2022/09/06/railbound-download-out-now-iphone-android-pc-steam-ios-track-placement-puzzle-game), [Androidrank](https://www.androidrank.org/application/railbound/com.Afterburn.Railbound)
- Hook: [App Store](https://apps.apple.com/us/app/id956794130), [Switchaboo](https://switchaboo.com/hook-switch-review)
- References: [A Monster's Expedition](https://wikipedia.com/wiki/A_Monster%27s_Expedition), [Cosmic Express](https://store.steampowered.com/app/583270/Cosmic_Express/), [Linelight – GameSpot](https://gamespot.com/reviews/linelight-review/1900-6416609/), [The Room – MCV](https://mcvuk.com/fireproof-games-reveal-the-room-franchise-has-hit-11-5-million-sales/), [Mekorama](https://www.thexboxhub.com/mekorama-review-small-but-perfectly-formed/)
