# ModLoader: implementation plan

A Mods tab on the game's settings clipboard. It runs on top of MelonLoader and
does not replace it.

## Goal

Open the game's settings, see every installed mod, turn each one on or off, and know whether
the change is live or needs a restart.

**Not in v1:** downloading or updating mods, Nexus integration, load-order
editing, BepInEx support.

## Environment (shared by all three repos)

| | |
|---|---|
| Game | Unity 6000.3.21f1, IL2CPP, x64 |
| Loader | MelonLoader 0.7.3, .NET 6 runtime, in the CrossOver bottle `Steam x64` |
| Mod target | `net6.0` class library |
| Build machine | macOS with the .NET 10 SDK: `brew install dotnet@10 && brew link dotnet@10` |
| References | `MelonLoader/net6/*.dll` and `MelonLoader/Il2CppAssemblies/*.dll` in the game folder |

The game path goes in an untracked `Local.props`. Game and interop DLLs are
referenced in place and never committed.

## What we know

Confirmed by reading MelonLoader 0.7.3's metadata (names only, not behaviour):

- `MelonPlugin` has `OnPreModsLoaded`, so a plugin can act before mods load.
- `MelonBase` has `RegisteredMelons`, `Unregister`, `Register`,
  `OnDeinitializeMelon` and a per-mod `HarmonyInstance`.
- `MelonFolderHandler` has name and path exclusions, but they may not be public.
- The game ships `IMGUIModule` and `Unity.InputSystem`.

## Design

**A plugin**, installed in `Plugins/` so it loads before `Mods/` is scanned. Its logic is in a second DLL in `UserLibs/`.

### Turning mods off

| Method | When it applies | How |
|---|---|---|
| **Restart toggle** (default) | Next launch | Save the wanted state. In `OnPreModsLoaded`, rename `X.dll` to `X.dll.disabled`, or back |
| **Live toggle** (opt-in) | Immediately | Only for mods that declare support |

Calling `Unregister()` on any mod is tempting, but it can't undo what that mod
already did: spawned objects, edited game data, registered IL2CPP types. So live
toggling stays opt-in.

### Contract for live toggling

A mod opts in by having these public members on its main class, found by
reflection. No shared DLL means no version conflicts and no hard dependency.

    bool ModEnabled { get; set; }   // setter must fully apply or revert
    bool CanToggleNow { get; }      // optional; false = locked, e.g. mid-mission
    string CannotToggleReason { get; }   // optional; why it is locked, or ""
    string InactiveReason { get; }  // optional; why the mod keeps itself off, or ""

Balistics and Commander should both implement it.

### The Mods tab

The game has two settings clipboards, one in the main menu and one behind Esc. Both belong to the scene that is always
loaded, and ModLoader adds the same tab to each.

- Three views: mods, settings and log.
- Per mod: name, version, author, state, and one of *live* / *needs restart* /
  *failed to load*. A mod can add why it is locked or keeps itself off.
- "Disable all" and "Restore previous".
- Settings editor for `MelonPreferences` entries (bool, number, string, enum), with their descriptions and limits.
- Last 200 log lines, filterable by mod.
- Every part is a copy of one on the game's settings page, so it looks the same. The copies lose the game's own scripts
  first, because those would change the game's settings or the leaderboard name.
- The clipboard already frees the mouse and stops the player, so ModLoader doesn't touch the input.
- If the page isn't built as expected, for example after a game update, ModLoader writes an error to the log and leaves
  the game's settings alone.

Version 1.0 had its own window on F8 instead. It was removed in 1.1.

### Safety

- The plugin never disables itself.
- If the previous launch never reached the main menu, offer to start with all
  mods off. Uses a marker file that is deleted when the menu loads.
- Never delete files, only rename. If both names exist, touch neither and report.

## Milestones

**M0: Toolchain.** Install the SDK, build an empty plugin, copy it into the game.
*Done when* its name appears in `MelonLoader/Latest.log`.
This also unblocks the other two repos.

**M1: Read-only list.** The list opens in the menu and in a mission.
*Done when* it lists IronNestBallistics 1.1.3 correctly, and clicks don't reach
the game underneath.

**M2: Restart toggle.** *Done when* a mod can be turned off and on across two
launches, and an interrupted rename recovers.

**M3: Live toggle.** *Done when* a small test mod switches without a restart.

**M4: Settings, log view, crash recovery.** *Done when* a mod that crashes on
startup can be disabled without leaving the game.

## Answers from the game

1. `OnPreModsLoaded` runs before MelonLoader lists the files in `Mods/`, so renames work in the same launch. It has
   already listed the folders by then, so ModLoader only renames files.
2. Whether Wine locks loaded DLLs doesn't matter, because files are renamed before they load.
3. The game's settings clipboard can take another tab. A copied tab button switches pages without a patch, once it has its
   own page and click event.
4. The game's text boxes ignore the keyboard while MelonLoader runs, so ModLoader passes the keys to its own. The game's
   leaderboard name box has the same problem, and ModLoader doesn't fix that one.
5. IronNestBallistics keeps its own `config.cfg`, so its settings don't appear in the Settings tab. Accepted for v1.

## Not tested yet

- Opening the Mods tab during a mission. The automatic tests stay in the main menu, because missions write campaign
  progress.
- Whether the "start with all mods off?" box is visible in front of the game window. Its timeout is tested.

## Proposal: things several mods need

Not approved yet. Ballistics suggested these on 2026-12-27. Ballistics has to work without ModLoader, so anything here
stays optional and is found by name. That also means Ballistics keeps its own version of whatever it can't do without.

| Idea | Suggestion |
|---|---|
| Keep modded scores off the leaderboards | Build it in ModLoader before Commander can be played |
| Tell mods when the mission changes | A snippet in `agent-tooling`, because the game has an event for it |
| Add lines to High Command's orders | Wait until Commander prints something, then decide |

### Scores

**Why in ModLoader:** Commander plans to block scores too, and so should any later mod that changes gameplay. One mod
that forgets is enough to put a false score on a public board.

**For mod authors:** one optional property on the main class. ModLoader asks for it about once a second.

    bool ChangesGameplay { get; }   // true while the mod affects the player's results

**What ModLoader does**

1. While a run is going, it remembers every mod that said true, in a file. A run that is resumed another day, or after
   the mod was turned off, stays blocked.
2. A new run (`Leaderboard_StartRun`) clears that list.
3. When the run ends, it stops `Leaderboard_CompleteRun` and `SteamLeaderboardScoreController.SubmitScoreInternal`.
4. The Mods tab says "Scores are off for this run, because of Ballistics."

**What can go wrong**

| Problem | Answer |
|---|---|
| Ballistics and ModLoader both block the same score. The game waits for a "done" call, and would get it twice | ModLoader's patch runs last and does nothing if another mod has already stopped the call |
| A game update breaks the patches | Say so on the Mods tab and in the log. Ballistics' own block still works |
| A mod changes gameplay but doesn't say so, like IronNestBallistics | See the question below |
| A test sends a real score | Test on a copy, with the game's sending code patched out one step after ours |

**Question for the owner:** what about mods that don't have the property? Allowing their scores is simple but lets some
modded scores through. Blocking them is safe but also punishes mods that only change looks. Suggestion: allow them, but
let the player mark a mod as "changes gameplay" on the Mods tab.

### Mission changes

`MissionManager` has a `MissionChanged` event with the old and the new mission. Ballistics looks once a second instead.
First check in the game that the event fires for every kind of start: campaign, skirmish, restart and a loaded save. If it
does, add a snippet with the mission's ID and campaign number that any mod can copy. If it doesn't, the snippet looks once
a second, as Ballistics does. Neither needs ModLoader.

### High Command's orders

Ballistics adds its lines to the first orders of a mission. Two mods doing that already works, because each one gets the
lines the other has added. The likely problem is a mod that sends its own message first: Ballistics would take that for the
orders and add the wind to it. Commander is the first mod that could do this, and it has no code for it yet. When it does,
agree on how a mod marks its own messages, and share the code as a snippet.

### Order of work

1. Check `MissionChanged` in the game and write the snippet.
2. Build the score block, with Ballistics adding `ChangesGameplay`.
3. Commander uses both from the start.

## Name

"ModLoader" suggests a replacement for MelonLoader. For publishing, consider
something like "Iron Nest Mod Manager".
