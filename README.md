# LoD Hero Preferences Analyzer

A lightweight Windows utility for analyzing hero preferences from LoD replay filenames.

## Usage

1. Select the Warcraft III folder.
2. Click **Calculate my preferences**.
3. Click **Copy results** to share the complete text.

The app recursively scans `.w3g` filenames under `Replay` and all its subfolders,
including archives, matching `Replay_YYYY_MM_DD_HHMM_Hero Name_LoD_Version.w3g`.
Every catalog hero is listed, including heroes with zero games, sorted by count
(alphabetically on ties). Unknown names found in replays are preserved. NoHero,
Observer, DM and unrelated files are ignored. The percentage is the share of
matching replays, not verified completed matches. Each matching file is counted
once; duplicate copies in different folders are counted separately. Directory
links are skipped to avoid scanning outside the replay tree or following cycles.

- `[+]` — skins available
- `[−]` — no skins available (red)
- `[?]` — unknown hero or unreviewed skin status

Markers survive copying as plain text. The app does not know which skins a player owns.

## Updates

The installed version is displayed in the window title. On startup, the app checks
GitHub for a newer published stable release (tags such as `v1.0.0`). If one exists,
it offers to open the release page in your browser. Updates are never downloaded
or installed automatically. Failed checks are silent, and do not block analysis.

## Data

`data/heroes.json` maps stable hero IDs to display names and alternative names.
It contains all 119 active heroes from the October 2026 InitHeroes table, matched
by rawcode to the November 28 OrcAbilityStrings data. The class name and most
frequent proper name (first on a tie) are used; Space Orc uses Firecry, retaining
Firefly as a legacy alias. Names can be corrected or added independently of the app.
A fixed public GitHub URL is checked on startup; cached or bundled data works offline.

`data/skins.json` records 88 hero IDs with skins from the two December 2026
skin initialization functions. Comments, Dota-only entries and extra cosmetic
bonuses are excluded. Bag Bear and Lone Druid remain separate heroes.
The manually maintained reviewed ID list distinguishes no skins from unknown status
if new heroes are added later. Rebuild the app after changes to the skin catalog.

No replay contents, player identities, local folder paths or statistics are sent
over the network. The only requests are to the public hero-name catalog and the
public GitHub latest-release endpoint. Local settings
and the cached catalog are stored under `%LOCALAPPDATA%/LoDHeroPreferencesAnalyzer`.

## Build

Requires the .NET 10 SDK. On Windows:

```powershell
dotnet run --project tests/ReplayAnalyzer.Tests.csproj
dotnet publish src/LoDHeroPreferencesAnalyzer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o artifacts
```

Both Windows x64 variants have no console window. GitHub Actions builds both EXEs, packages each in its own ZIP archive, and uploads the two ZIPs together as a workflow artifact:

- `LoDHeroAnalyzer-Standalone.zip`: contains `LoDHeroAnalyzer-Standalone.exe` with the .NET runtime included.
- `LoDHeroAnalyzer.zip`: contains `LoDHeroAnalyzer.exe`, which requires the .NET 10 Desktop Runtime (x64).

Extract the desired ZIP before running the EXE.

Pushing a version tag such as `v1.0.0` runs the tests and builds both variants. The workflow creates a GitHub Release if needed, or uploads the ZIP archives to the existing release without changing its title or description. Re-running publication replaces assets with matching names.

MIT License.
