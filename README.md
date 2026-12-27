# ModLoader

Turns mods on and off inside IRON NEST: Heavy Turret Simulator. It adds a Mods tab to the game's settings clipboard, and
runs on top of MelonLoader.
[PLAN.md](PLAN.md) has the design.

## Using it

Open the settings and click the Mods tab, next to Controls. In the main menu, that is the settings clipboard on the desk.
During a mission, press Esc and choose the settings there.

| View | What it does |
|---|---|
| Mods | "Next launch" turns a mod on or off after a restart. "Now" appears on mods that can switch while the game runs. "Disable all" remembers what was on, and "Restore previous" brings it back |
| Settings | Changes the settings that mods keep in MelonLoader's preferences. They are saved as soon as you change them. In a text box, press Enter or click somewhere else to save. Esc drops the change and closes the clipboard |
| Log | Shows the last 200 log lines, for all mods or one |

While any mod is running, ModLoader keeps your scores off the leaderboards, both the game's own and Steam's. A run you
started with mods stays off them, even if you turn the mods off and continue it later. A mod that you switched off with
"Now" still counts as running. To get scores again, turn your mods off for the next launch and start a new run. ModLoader
itself doesn't count. Achievements and campaign progress work as usual.

At each start, ModLoader asks GitHub whether there is a newer version, and says so on the Mods tab. It downloads nothing
and sends nothing about you or your mods, but GitHub sees your IP address, as any website does. To turn this off, clear
"Check for updates" under ModLoader in the Settings view.

If the Mods tab is missing after a game update, rename a mod in the `Mods` folder from `X.dll` to `X.dll.disabled` to turn
it off.

If the game closes before it reaches the main menu, ModLoader asks at the next launch whether to start with all mods
off. With no answer in 20 seconds, it turns them off.

To turn a mod off, ModLoader renames `X.dll` to `X.dll.disabled`. It never deletes a mod. If both names exist, it
leaves them alone and says so in the list. Your choices are in `UserData/ModLoader/choices.json`.

## Let your mod switch live

Add this to the main class of your mod. ModLoader finds the properties by name, so you don't need a reference to it.

```csharp
public bool ModEnabled { get; set; }   // the setter must fully apply the mod, or fully undo it
public bool CanToggleNow { get; }      // optional; return false while switching isn't safe
public string CannotToggleReason { get; }   // optional; why it isn't safe now, for example "A shell is in flight."
```

A mod that loads but keeps itself off can say why, with or without the properties above:

```csharp
public string InactiveReason { get; }  // optional; for example "IronNestBallistics is loaded."
```

Write both reasons as short sentences, and return "" when there is nothing to say.

## Make your settings easy to understand

The Settings view shows what you pass to MelonLoader's `CreateEntry`:

| Argument | Effect |
|---|---|
| `display_name` | The name of the setting |
| `description` | Smaller text below it. If a change needs a restart, say so here |
| `validator: new ValueRange<int>(1, 5)` | Up to 20 whole numbers become arrows. Longer ranges and decimals keep the text box, show the limits, and refuse other values |
| `is_hidden: true` | Leaves the setting out |

`tests/ToggleTestMod` is a small working example.

## Installer scripts

`installer/` holds `Install ModLoader.bat` and `Uninstall ModLoader.bat`. Put both at the top of the release zip, beside the
folders with the DLLs. The install script finds the game through Steam, downloads MelonLoader 0.7.3 if it is missing
and copies the DLLs. It checks the download against the SHA-256 in the script, so change both when MelonLoader moves on.
The other mod has the same two scripts apart from the names at the top, so fix bugs in both.

Wine can't run the download or the hash check (it has no `curl` or `tar`, and its `certutil` prints nothing).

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

The self-test clicks and types in the game's UI and then quits. It leaves your mouse alone and runs behind other windows,
so you can keep working. Only one copy of the game can run at a time.

Run it on a copy of the game, so the real install stays as it is. The copy shares its saves with the real install. The
test stays in the main menu, which doesn't write campaign progress. Take the game first, as `../agent-tooling/README.md` describes, and release it
afterwards. In zsh:

```bash
bottle="$HOME/Library/Application Support/CrossOver/Bottles/Steam x64/drive_c"
game="$bottle/Program Files (x86)/Steam/steamapps/common/Iron Nest Heavy Turret Simulator"
copy="$bottle/ModLoaderTest"                   # must not exist yet
cp -Rc "$game" "$copy"                         # an APFS clone, which takes almost no space
[ -f "$copy/version.dll.off" ] && mv "$copy/version.dll.off" "$copy/version.dll"
printf 2950790 > "$copy/steam_appid.txt"       # stops Steam from starting the real install instead
dotnet build
cp tests/ToggleTestMod/bin/Debug/net6.0/ToggleTestMod.dll "$copy/Mods"
dotnet build src/ModLoader.Mod -t:Deploy -p:SelfTest=true -p:GameDir="$copy"
mkdir -p "$copy/UserData/ModLoader"
printf change > "$copy/UserData/ModLoader/selftest.txt"          # the scenario
"/Applications/CrossOver Preview.app/Contents/SharedSupport/CrossOver/bin/wine" --bottle "Steam x64" \
    'C:\ModLoaderTest\Iron Nest Heavy Turret Simulator.exe'
```

The copy's `Mods` folder also needs IronNestBallistics 1.1.3, turned on, because the test switches it. Remove other mods.
Look for `SELFTEST` lines in the copy's `MelonLoader/Latest.log`. Screenshots are in `UserData/ModLoader`. Delete the copy
afterwards.

Run the scenarios in this order, because each one checks what the launch before it set up:

| Scenario | Checks |
|---|---|
| `settings` | Editing settings, and the log. Changes a setting of ToggleTestMod |
| `change` | The mod list, live switching and the game's own tabs, on the Esc clipboard. Plans to turn IronNestBallistics off |
| `disabled` | IronNestBallistics is off and the setting was kept, on the main menu's clipboard. Plans to turn it on again |
| `enabled` | IronNestBallistics is back. Tries "Disable all" and "Restore previous". First add to `Mods`: ten more mod files, so the list scrolls, `ADamaged.dll` with the first half of a mod file, and any Windows library as `ANative.dll` |
| `scores` | Which scores would be sent. A guard stops them all, so nothing reaches a leaderboard. Run it with a mod, then with an empty `Mods` folder |
| `recovered` | Copy `CrashTestMod.dll` to `Mods` first and start the game twice. The first launch crashes, and the second starts with mods off |

`settings real` uses the real mouse and keyboard instead, and so does any other scenario with `real` after its name. Keep the
game in front and don't touch the mouse or keyboard. If another window comes to the front, results say `INTERRUPTED`.

`SelfTest=true dotnet format --verify-no-changes` includes the self-test in the style check.

## Unity calls that fail in this game

The game is built without parts of Unity, and MelonLoader can't always put them back. These compile and then fail
while the game runs:

| Call | What happens | Use instead |
|---|---|---|
| Text in Unity's default font | Nothing is drawn, and there is no error | One of the game's fonts, or a copy of one of its labels |
| `GUILayout`, `GUI.TextField`, `GUI.BeginScrollView` | Exception | Copies of the game's own UI, see `Parts` |
| `GUI.Button` | Never reports a click when there are several buttons | The same |
| `UnityEvent<bool>` with a C# listener | The listener always gets `true` | Ask the check box for its state, see `Parts.CheckBox` |
| Typing in the game's text boxes (`TMP_InputField`) | They ignore every key while MelonLoader runs, the game's own boxes too | Pass the keys on from `OnGUI`, see `TextBoxKeys` |
| A game field of type `Nullable<Guid>` | Throws when it is empty, and otherwise returns a wrong value. Other `Nullable` fields may do the same | Read it as `RunId` does |
| `UnityEngine.Input` | Exception, because the game uses the newer Input System | `Keyboard.current` |
| `MessageBoxTimeout` under Wine | Ignores the time limit | Our own timer in `SafeStart` |

A `?` type in the Mod project can also fail the build with error CS0656. Copy `NullableAttributes.cs` to fix it.

## Layout

| Folder | Contents |
|---|---|
| `src/ModLoader.Core` | Logic with no Unity or game types |
| `src/ModLoader.Mod` | Entry point and Unity calls |
| `src/ModLoader.Mod/Clipboard` | The Mods tab |
| `src/ModLoader.Mod/SelfTest` | Tests that run inside the game. Left out of normal builds |
| `tests/ModLoader.Tests` | xUnit tests for Core |
| `tests/ToggleTestMod`, `tests/CrashTestMod` | Mods for testing ModLoader in the game. Never release them |

## License

GNU General Public License, version 3. The text is in [LICENSE](LICENSE).

## Releases

Pushing a tag such as `v1.2.3`, matching the version in the code, builds the mod on GitHub and publishes a release with
checksums and a signed record of the build. Check a download with `gh attestation verify <file> --repo da-the-dev/ModLoader`.
Starting the Release workflow by hand builds the same files and releases nothing.

The build has no copy of the game. It compiles against stubs of the game's assemblies from the private
`ironnest-stubs` repo, which it reads with the `STUBS_KEY` secret.

The upload to Nexus Mods starts once these are set, and then waits for approval on the run's page. The first file on a
Nexus page has to be uploaded by hand, and its ID is under API Info in the page's Files tab.

```bash
gh variable set NEXUS_FILE_ID --repo da-the-dev/ModLoader
gh secret set NEXUSMODS_API_KEY --env nexus --repo da-the-dev/ModLoader
```
