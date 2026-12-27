# ModLoader

The rules shared by all Iron Nest mods are in `../CLAUDE.md`. Setup and commands are in [README.md](README.md), and
the design is in [PLAN.md](PLAN.md).

## Specific to this mod

- A Mods tab on the game's settings clipboard. It runs on top of MelonLoader and doesn't replace it.
- The tab is made of copies of the game's own UI parts. Remove the game's scripts from a copy before it becomes active,
  or it changes the game's settings.
- Run the in-game self-test on a copy of the game, as the README describes.
- It is a `MelonPlugin` and deploys to `Plugins/`, because plugins load before the `Mods` folder is scanned.
- Never delete a mod file, only rename it. If `X.dll` and `X.dll.disabled` both exist, touch neither and report it.
- It must never disable itself.
- Ballistics and Commander implement the live-toggle contract in `PLAN.md`. Changing it means changing them too.
