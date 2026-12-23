# ModLoader

The rules shared by all Iron Nest mods are in `../CLAUDE.md`. Setup and commands are in [README.md](README.md), and
the design is in [PLAN.md](PLAN.md).

## Specific to this mod

- An in-game panel for turning mods on and off. It runs on top of MelonLoader and doesn't replace it.
- It is a `MelonPlugin` and deploys to `Plugins/`, because plugins start before the `Mods` folder is scanned.
- Never delete a mod file, only rename it. If `X.dll` and `X.dll.disabled` both exist, touch neither and report it.
- It must never disable itself.
- Balistics and Commander implement the live-toggle contract in `PLAN.md`. Changing it means changing them too.
