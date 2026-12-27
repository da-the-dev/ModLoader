<div align="center">

<img src="docs/banner.jpg" alt="High Command to Iron Nest: ModLoader. Your mods, on the game's own clipboard. Runs on MelonLoader." width="100%">

[![Release](https://img.shields.io/github/v/release/da-the-dev/ModLoader?style=flat-square&color=8c2f26)](https://github.com/da-the-dev/ModLoader/releases/latest)
[![Test](https://github.com/da-the-dev/ModLoader/actions/workflows/test.yml/badge.svg)](https://github.com/da-the-dev/ModLoader/actions/workflows/test.yml)
[![MelonLoader 0.7.3](https://img.shields.io/badge/MelonLoader-0.7.3-b8914e?style=flat-square)](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-4a5240?style=flat-square)](LICENSE)

[Download](https://github.com/da-the-dev/ModLoader/releases/latest) · [Install](#install) · [Use it](#use-it) · [For mod authors](#for-mod-authors) · [For developers](#for-developers)

</div>

ModLoader adds a Mods tab to the settings clipboard in IRON NEST: Heavy Turret Simulator. There you can turn mods on and
off, change their settings and read the log without leaving the game. It runs on top of MelonLoader and doesn't replace
it.

| Your mods | Their settings |
|---|---|
| <img src="docs/mods.jpg" alt="The Mods tab, listing Ballistics and ModLoader with check boxes for the next launch and for now"> | <img src="docs/settings.jpg" alt="The settings of ModLoader and Ballistics, with a description under each one"> |

> [!IMPORTANT]
> While any mod is running, ModLoader keeps your scores off the leaderboards, both the game's own and Steam's.
> [More about scores](#scores).

## Install

Get the zip from the [latest release](https://github.com/da-the-dev/ModLoader/releases/latest).

On Windows:

1. Right-click the zip and choose Extract All.
2. Close the game, open the extracted folder and double-click `Install ModLoader.bat`. It's a text file, so you can open
   it in Notepad first to see what it does.
3. If the script says MelonLoader is missing, type `y` to download it. If it says the .NET 6 Runtime is missing, install
   it from the link it shows.
4. Start the game. The first start with MelonLoader can take a few minutes.

To install by hand (the only way on Mac or Linux), install MelonLoader 0.7.3, then copy `ModLoader.Mod.dll` into the
game's `Plugins` folder and `ModLoader.Core.dll` into `UserLibs`.

`Uninstall ModLoader.bat` in the game folder removes it. If some of your mods are turned off, it offers to turn them back
on.

> [!NOTE]
> ModLoader is tested on a Mac, running the game in CrossOver, and mostly in the main menu. On Windows it has been
> installed and started, but not played with. Reports are welcome.

## Use it

In the main menu, open the settings clipboard on the desk. During a mission, press Esc and choose the settings there. The
Mods tab is next to Controls, and it has three views:

| View | What it does |
|---|---|
| Mods | "Next launch" turns a mod on or off after a restart. "Now" appears on mods that can switch while the game runs. "Disable all" remembers what was on, and "Restore previous" brings it back |
| Settings | Changes the settings that mods keep in MelonLoader's preferences. They are saved as soon as you change them. In a text box, press Enter or click somewhere else to save. Esc drops the change and closes the clipboard |
| Log | Shows the last 200 log lines, for all mods or one |

### Scores

A run you started with mods stays off the leaderboards, even if you turn the mods off and continue it later. A mod that
you switched off with "Now" still counts as running, but ModLoader itself doesn't. To get scores again, turn your mods
off for the next launch and start a new run. Achievements and campaign progress work as usual.

### Updates

At each start, ModLoader asks GitHub whether there is a newer version, and says so on the Mods tab. It downloads nothing
and sends nothing about you or your mods, but GitHub sees your IP address, as any website does. To turn this off, clear
"Check for updates" under ModLoader in the Settings view.

### When something goes wrong

If the game closes before it reaches the main menu, ModLoader asks at the next launch whether to start with all mods
off. With no answer in 20 seconds, it turns them off.

If the Mods tab is missing after a game update, rename a mod in the `Mods` folder from `X.dll` to `X.dll.disabled` to turn
it off. ModLoader does the same when you turn a mod off, and it never deletes one. If both names exist, it leaves them
alone and says so in the list. Your choices are in `UserData/ModLoader/choices.json`.

## For mod authors

Everything here is optional, and none of it needs a reference to ModLoader.

### Let your mod switch live

Add this to the main class of your mod. ModLoader finds the properties by name.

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

`tests/ToggleTestMod` is a small working example.

### Make your settings easy to understand

The Settings view shows what you pass to MelonLoader's `CreateEntry`:

| Argument | Effect |
|---|---|
| `display_name` | The name of the setting |
| `description` | Smaller text below it. If a change needs a restart, say so here |
| `validator: new ValueRange<int>(1, 5)` | Up to 20 whole numbers become arrows. Longer ranges and decimals keep the text box, show the limits, and refuse other values |
| `is_hidden: true` | Leaves the setting out |

<details>
<summary><b>Unity calls that fail in this game</b></summary>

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

</details>

## For developers

[PLAN.md](PLAN.md) has the design and what is still untested.

<details>
<summary><b>Setup</b></summary>

1. Install the .NET 10 SDK. On macOS: `brew install dotnet@10 && brew link dotnet@10`.
2. Install MelonLoader 0.7.3 in the game and start the game once. That first start generates the
   assemblies this mod compiles against.
3. Copy `Local.props.example` to `Local.props` and set `GameDir` to the game folder.
4. Run `dotnet tool restore` and `dotnet restore`.

</details>

<details>
<summary><b>Commands</b></summary>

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

</details>

<details>
<summary><b>Tests inside the game</b></summary>

The self-test clicks and types in the game's UI and then quits. It leaves your mouse alone and runs behind other windows,
so you can keep working. Only one copy of the game can run at a time.

Run it on a copy of the game, so the real install stays as it is. The copy shares its saves with the real install. The
test stays in the main menu, which doesn't write campaign progress. Agents working on several mods here take turns with
the game, as `../agent-tooling/README.md` describes. That folder isn't in this repo.

In zsh:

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

</details>

<details>
<summary><b>Installer scripts</b></summary>

`installer/` holds `Install ModLoader.bat` and `Uninstall ModLoader.bat`. Put both at the top of the release zip, beside the
folders with the DLLs. The install script finds the game through Steam, downloads MelonLoader 0.7.3 if it is missing
and copies the DLLs. It checks the download against the SHA-256 in the script, so change both when MelonLoader moves on.
[Ballistics](https://github.com/da-the-dev/Ballistics) has the same two scripts, apart from the names at the top and an
offer to install ModLoader too, so fix shared bugs in both.

Wine can't run the download or the hash check (it has no `curl` or `tar`, and its `certutil` prints nothing).

</details>

<details>
<summary><b>Releases</b></summary>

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

</details>

<details>
<summary><b>Layout</b></summary>

| Folder | Contents |
|---|---|
| `src/ModLoader.Core` | Logic with no Unity or game types |
| `src/ModLoader.Mod` | Entry point and Unity calls |
| `src/ModLoader.Mod/Clipboard` | The Mods tab |
| `src/ModLoader.Mod/SelfTest` | Tests that run inside the game. Left out of normal builds |
| `tests/ModLoader.Tests` | xUnit tests for Core |
| `tests/ToggleTestMod`, `tests/CrashTestMod` | Mods for testing ModLoader in the game. Never release them |

</details>

## Thanks

The [MelonLoader](https://github.com/LavaGang/MelonLoader) team, whose loader this runs on.

[GNU General Public License, version 3](LICENSE).
