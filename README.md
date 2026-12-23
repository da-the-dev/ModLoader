# ModLoader

An in-game panel for turning mods on and off in IRON NEST: Heavy Turret Simulator. It runs on top of MelonLoader.
[PLAN.md](PLAN.md) has the design.

## Using the panel

Press F8. The game stops reacting to the mouse and keyboard until you close the panel.

| Tab | What it does |
|---|---|
| Mods | "Next launch" turns a mod on or off after a restart. "Now" appears on mods that can switch while the game runs. "Disable all" remembers what was on, and "Restore previous" brings it back |
| Settings | Changes the settings that mods keep in MelonLoader's preferences, including the panel's own key. Click a value to type, and press Enter to save it |
| Log | Shows the last 200 log lines, for all mods or one |

If the game closes before it reaches the main menu, ModLoader asks at the next launch whether to start with all mods
off. With no answer in 20 seconds, it turns them off.

To turn a mod off, ModLoader renames `X.dll` to `X.dll.disabled`. It never deletes a mod. If both names exist, it
leaves them alone and says so in the panel. Your choices are in `UserData/ModLoader/choices.json`.

## Let your mod switch live

Add this to the main class of your mod. ModLoader finds the properties by name, so you don't need a reference to it.

```csharp
public bool ModEnabled { get; set; }   // the setter must fully apply the mod, or fully undo it
public bool CanToggleNow { get; }      // optional; return false while switching isn't safe
```

`tests/ToggleTestMod` is a small working example.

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

### Tests inside the game

The self-test presses real keys and clicks real buttons, so it needs the game window in front. It uses
IronNestBallistics 1.1.3 as the mod to switch. Back up the game folder's `Mods` and `UserData` first.

1. Run `dotnet build` and copy `ToggleTestMod.dll` from `tests/ToggleTestMod/bin/Debug/net6.0` to the game's `Mods`.
2. Run `dotnet build src/ModLoader.Mod -t:Deploy -p:SelfTest=true`.
3. Write a scenario name to `UserData/ModLoader/selftest.txt` and start the game. It quits when the test ends.
4. Look for `SELFTEST` lines in `MelonLoader/Latest.log`. Screenshots are in `UserData/ModLoader`.

Run the scenarios in this order, because each one checks what the launch before it set up:

| Scenario | Checks |
|---|---|
| `panel` | The list, live switching, settings, log, and giving the input back. Plans to turn Ballistics off |
| `disabled` | Ballistics is off. Plans to turn it on again |
| `enabled` | Ballistics is back. Tries "Disable all" and "Restore previous" |
| `recovered` | Copy `CrashTestMod.dll` to `Mods` first and start the game twice. The first launch crashes, and the second starts with mods off |
| `many` | Copy ten more mod files to `Mods` first, so the list scrolls. Rows that are out of view ignore clicks |

Wait about ten seconds between launches, or Steam ignores the second one. Afterwards remove both test mods and
`selftest.txt`, and deploy again without `-p:SelfTest=true`.

## Unity calls that fail in this game

The game is built without parts of Unity, and MelonLoader can't always put them back. These compile and then fail
while the game runs:

| Call | What happens | Used here instead |
|---|---|---|
| Text in Unity's default font | Nothing is drawn, and there is no error | The game's own `LiberationSans`, see `PanelFont` |
| `GUILayout`, `GUI.TextField`, `GUI.BeginScrollView` | Exception | `Controls`, `TextBox` and `ScrollArea` |
| `GUI.Button` | Never reports a click when there are several buttons | `Controls.Button` |
| `UnityEngine.Input` | Exception, because the game uses the newer Input System | `Keyboard.current` |
| `MessageBoxTimeout` under Wine | Ignores the time limit | Our own timer in `SafeStart` |

A `?` type in the Mod project can also fail the build with error CS0656. Copy `NullableAttributes.cs` to fix it.

## Layout

| Folder | Contents |
|---|---|
| `src/ModLoader.Core` | Logic with no Unity or game types |
| `src/ModLoader.Mod` | Entry point and Unity calls |
| `src/ModLoader.Mod/Ui` | The panel |
| `src/ModLoader.Mod/SelfTest` | Tests that run inside the game. Left out of normal builds |
| `tests/ModLoader.Tests` | xUnit tests for Core |
| `tests/ToggleTestMod`, `tests/CrashTestMod` | Mods for testing ModLoader in the game. Never release them |
