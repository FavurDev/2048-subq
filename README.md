# Favur 2048 — Streak Fever

[![CI](https://github.com/FavurDev/2048-subq/actions/workflows/ci.yml/badge.svg)](https://github.com/FavurDev/2048-subq/actions/workflows/ci.yml)

A Windows desktop 2048 game built with **Favur** and **Subquadratic Subq Savant 1.5**, using C# and .NET 10.

![Favur 2048 showing the Streak Fever multiplier and merge animation](visual-proof/03-merge-feedback.png)

Slide, merge, and chase a streak. **Streak Fever** increases your score multiplier with consecutive merging moves, up to **4×**. A move without a merge cools the streak down.

- Animated tile movement, merges, score feedback, and achievement toasts.
- Undo, persistent high scores, and a game-over overlay.
- A standalone WinForms interface drawn with GDI+; no downloaded art or runtime network access.
- A separate, platform-neutral game model with tests for both the core and desktop application.

## Run it

On Windows with the **.NET 10 SDK** installed:

```powershell
git clone https://github.com/FavurDev/2048-subq.git
cd 2048-subq
dotnet run --project src/The2048.App/The2048.App.csproj --configuration Release
```

| Control | Action |
| --- | --- |
| Arrow keys | Move tiles |
| U or Ctrl+Z | Undo |
| R | Restart after game over |
| Escape | Quit |

## Verified run

The finished project was evaluated in a clean Windows Sandbox:

| Measurement | Result |
| --- | --- |
| Tests | **374 / 374 passed** |
| Whole-project line coverage | **82.10%** |
| Favur Evals score | **61.4243 / 100** |

[View the published evaluation, evidence, and replay](https://evals.favur.dev/runs/the2048__actual-2048-subq).

```powershell
dotnet test The2048.sln --configuration Release
dotnet test The2048.sln --configuration Release --collect "XPlat Code Coverage" --results-directory reports/coverage
```

The GitHub Actions workflow builds and tests on Windows and uploads coverage reports.

## Build a standalone executable

```powershell
dotnet publish src/The2048.App/The2048.App.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true --output dist/win-x64
```

Launch `dist/win-x64/The2048.App.exe` on Windows. The application is Windows-only; the core library targets platform-neutral .NET 10.

## Explore the project

- [Core game logic](src/The2048.Core)
- [Windows application](src/The2048.App)
- [Tests](tests)
- [Visual proof](visual-proof/README.md)
- [Full implementation and verification notes](docs/IMPLEMENTATION.md)
- [Statement of work](sow.md) and [specification](spec.md)
- [Development changelog](CHANGELOG.md)

This showcase preserves the run's 19 original development commits. The original evaluated project is identified by run `the2048/actual-2048-subq` and source commit `83a004f`.
