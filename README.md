# CircuitPuzzle (working title)

An Android-first, grid-based logic puzzle with a fantasy theme: rotate the pieces to route energy from a source to every target.

This repository holds the **prototype** and the design work behind it. It is a portfolio project about game design, code structure and working process.

## Status

All 30 levels are playable on a phone. World 1 has one energy; world 2 adds a second one, short circuits and bridges. The levels come from a generator, and a solver checks and rates them. Next: menu, settings and two languages.

## Documents

- [`01-competitor-research.md`](docs/01-competitor-research.md): competitor and reference research, playtest findings and the design lessons drawn from them
- [`02-prototype-scope.md`](docs/02-prototype-scope.md): what the prototype contains, what it leaves out, and how its success is judged
- [`03-game-design.md`](docs/03-game-design.md): rules, pieces, screen flow, feel, teaching, the level plan and how the game is produced
- [`04-technical-design.md`](docs/04-technical-design.md): architecture, solver and generator, the measurements behind them, performance and testing
- [`plans/`](docs/plans): how the work is cut into slices

## AI-assisted development

I develop this project with Claude Code. It does most of the research, writing, code and tests, and proposes many of the solutions. I own the game design and the technical decisions, direct the process, review the work and test on real devices.

## License

Copyright © 2026 Muhammed Can Yalçın. All rights reserved.

The source code and content are published for portfolio review only. No license is granted to use, copy, modify or distribute them.
