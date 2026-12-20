# CircuitPuzzle (working title)

An Android-first, grid-based logic puzzle with a fantasy theme: rotate the pieces to route energy from a source to every rune.

This repository holds the **prototype** and the design work behind it. It is a portfolio project about game design, code structure and working process.

<img src="docs/media/play.gif" width="270" alt="Two levels being solved by rotating hexagonal stone pieces until every rune is lit">

**Play it on Android:** [download the APK](../../releases) (Android 8 or newer)

## Status

The prototype is feature-complete and currently undergoing playtesting. It contains 30 curated levels across two worlds, with a menu, settings, English and Turkish localization, sound and music. World 1 introduces single-source routing; World 2 adds a second energy source, short circuits and bridges. The look of the stone changes every few levels:

![Six solved levels, each in a different stone](docs/media/stones.png)

Built with Unity 6.7, C# and URP 2D. Tested on a Redmi Note 8 Pro and a Redmi Note 12 Pro.

## How the levels were made

The levels come from a generator. Every batch was measured, chosen and played on a phone:

1. **Generate.** A tree grows from each source over the hex grid, and runes go on its ends. Then the pieces are scrambled.
2. **Solve.** An exact solver throws away every board with more than one solution. On full 7 × 11 boards that is about 28%.
3. **Rate.** The solver reasons in the same steps a player does, from "only one way fits here" to "what if". It also counts near misses: arrangements that look almost solved but are not.
4. **Choose.** An editor window lists the candidates, hardest first. There they are picked, edited and put in order.

![The level window: search settings and candidates on the left, the solved board in the middle, its rating and the playing order on the right](docs/media/level-window.png)

Playtests changed the rules of this process twice:

- One generated level took about 15 minutes and six attempts, although the solver rated it like one that took two minutes. Near misses explained the difference, so they became part of the rating.
- One tester lit every rune with two pieces left over and found that the most annoying part of the game. It was possible in 8 of the 30 levels. It can be checked exactly, so those levels were replaced and such boards are now ruled out.

The details and all measurements are in the [technical design](docs/04-technical-design.md).

## Code

- `Game.Core` holds the rules and `Game.LevelTools` the solver and generator. Both compile without any reference to Unity.
- 194 automated tests. They compare the solver with full enumeration on small boards and hold every shipped level to exactly one solution and to the difficulty limits.
- 60 frames per second on a Redmi Note 8 Pro: 2 late frames among 59,624 in 17 minutes of constant tapping on a 72-piece board, without the phone warming up.
- Even frames on fast screens: on a 120 Hz phone, 5–10% of the frames came 8 ms early or late. The game now asks Android for a 60 Hz screen while it is open, which leaves at most one uneven frame among 2,600. Drawing 120 frames would work too, but needs about 60% more processor time. The [measurements](docs/04-technical-design.md#8-performance) compare both.

## Documents

- [`01-competitor-research.md`](docs/01-competitor-research.md): competitor and reference research, playtest findings and the design lessons drawn from them
- [`02-prototype-scope.md`](docs/02-prototype-scope.md): what the prototype contains, what it leaves out, and how its success is judged
- [`03-game-design.md`](docs/03-game-design.md): rules, pieces, screen flow, feel, teaching, the level plan and how the game is produced
- [`04-technical-design.md`](docs/04-technical-design.md): architecture, solver and generator, the measurements behind them, performance and testing
- [`plans/`](docs/plans): how the work is cut into slices

## AI-assisted development

I use Claude Code as an AI development assistant for most of the research, implementation, documentation and test development. I own the game design and technical decisions, direct the development process, review proposed changes and validate the results through testing on real devices.

## Credits

- Music: "Crystal Cave (song18)" by cynicmusic and "Underwater Theme" by CleytonKauffman, both CC0. The third track and all sound effects are made by code for this game.
- Fonts: Cinzel (SIL Open Font License) and Aileron (CC0).

## License

Copyright © 2026 Muhammed Can Yalçın. All rights reserved.

The source code and content are published for portfolio review only. No license is granted to use, copy, modify or distribute them. The APK in [Releases](../../releases) may be installed and played for evaluation. The music and fonts listed under Credits keep their own licenses.
