# Ashbound

**Ashbound** is a 3D survival & co-op adventure built with Unity across 4 biome islands (Emerald Cove & Twin Peaks, Desert Oasis, Arctic Snow, and Volcanic Obsidian Atoll).

## Players — Download & Auto-Update
- Download the latest Windows 64-bit build from [GitHub Releases](https://github.com/mst-02/ashbound/releases/latest) (`Ashbound_Standalone_Win64.zip`).
- Extract anywhere and launch `Ashbound.exe`.
- On launch, the Main Menu automatically checks GitHub for new updates and lets you download & apply updates in-game with one click.

## Developer — Publishing a New Update
Run `publish-update.ps1` from PowerShell in the project root:

```powershell
.\publish-update.ps1 -Version "1.0.1" -Notes "Bug fixes and new features"
```

This script automatically:
1. Bumps `bundleVersion` in `ProjectSettings/ProjectSettings.asset` and `version.json`.
2. Builds `Builds/AshboundWin64/Ashbound.exe` via Unity (`AshboundValidator.RunFullValidationAndBuildQA`).
3. Packages `Builds/Ashbound_Standalone_Win64.zip`.
4. Commits, tags `v<Version>`, and pushes `main` to GitHub.
5. Creates the GitHub Release and uploads `Ashbound_Standalone_Win64.zip` so all players receive the update automatically.
