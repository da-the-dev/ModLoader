# ModLoader

A MelonLoader mod for IRON NEST: Heavy Turret Simulator. [PLAN.md](PLAN.md) has the design and milestones.

## Setup

1. Install the .NET 10 SDK. On macOS: `brew install dotnet@10 && brew link dotnet@10`.
2. Install MelonLoader 0.7.3 in the game and start the game once. That first start generates the
   assemblies this mod compiles against.
3. Copy `Local.props.example` to `Local.props` and set `GameDir` to the game folder.
4. Run `dotnet tool restore` and `dotnet restore`.

## Commands

```bash
dotnet format --verify-no-changes    # style check; drop the flag to fix the files
dotnet build                         # compile, type checks and analyzers
dotnet test                          # unit tests
dotnet build src/ModLoader.Mod -t:Deploy # build and copy the mod into the game
```

For a coverage report in `coverage/index.html`:

```bash
rm -rf TestResults coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
dotnet reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

The tests cover `ModLoader.Core` and run without the game. To check that the mod loads, deploy it, start the
game and look for its startup line in `<GameDir>/MelonLoader/Latest.log`.

## Layout

| Folder | Contents |
|---|---|
| `src/ModLoader.Core` | Logic with no Unity or game types |
| `src/ModLoader.Mod` | Entry point, Harmony patches and Unity calls |
| `tests/ModLoader.Tests` | xUnit tests for Core |
