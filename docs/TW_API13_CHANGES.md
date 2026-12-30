# AnoMech Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/anomek/AnoMech> (remote `upstream`, default branch `master`). The fork is remote `origin`.
- Base: `75bbf5ed`, tag `v0.5.3.0`, the latest release. The ten later commits on upstream's `master` are left out: an unreleased rework of how scenarios roll.
- Upstream has no Dalamud API 13 revision: its first commit (`1632aea`, 2026-05-01) already declares `Dalamud.NET.Sdk/15.0.0` on `net10.0`. This branch is a backport of a current release, not a pin.
- The port is written here, from upstream's source, the official Dalamud and FFXIVClientStructs history, and the Taiwan client's own executable and sheets. It replaces the port of 0.5.2.0 that the releases up to 0.5.2.11 carry, and shares no commit with it.
- Submodules: none.
- This branch is upstream's release and the port, nothing else. The branch `tw` builds on it with the Chinese interface, the Taiwan strats and the job action fixes, and is the one published.

## API 13 port

Eight commits, `e2147282` to `225b9853`; the first seven don't build one by one. The rvas below are in the Taiwan 7.3 `ffxiv_dx11.exe`.

- `Dalamud.NET.Sdk/13.1.0`, `net9.0`, `packages.lock.json` regenerated, the relay image on `runtime:9.0`. `MinimumDalamudVersion` is 13.0.0.0.
- C# 13: upstream's `extension` blocks and `field` properties are written out.
- `Plugin.cs`: API 13 has no `IAsyncDalamudPlugin`, its territory and duty events pass a `ushort`, and title bar buttons have no icon colour. `Dispose` waits for upstream's `DisposeAsync`; `CanUnloadAsync` in the manifest has Dalamud call it off the framework thread, so an unload during a stay still leaves it.
- `Core/Native/Implementations/Client73/`: what the Taiwan FFXIVClientStructs lacks, under upstream's names, so code written for upstream compiles unchanged.
  - `PacketHandlers.cs`, `SpawnPackets.cs`: ActorControl `0xa73d80`, SpawnNpc `0xa71480`, SpawnPlayer `0xa71380`, SpawnObject `0xa84570`. ActorControl takes six arguments before the target, two fewer than the later client; the last two are dropped, and no scenario sets them.
  - `JobGauges.cs`: writable Black Mage and Summoner gauges. The bits are the same, but the Taiwan FFXIVClientStructs has them read-only.
  - `MissingMembers.cs`: `ILayoutInstance.IsActive` (Flags3 bit 4) and `IsPrimaryLoaded` (virtual 22), the weather's forced flags (+0x14, +0x15), `SoundManager.IsSndMaster` (+0x243).
- Signatures that missed or hit the wrong function: `LoadZone` `0x5d2fe0`, the MapEffect snapshot `0xb6b6b0` (two identical bodies, as upstream expects), BattleTalk `0xb68b70`, `GetEventObjectByIndex` `0x1635b50`, `CalculateUnscaledRadius` `0x88edc0`. That BattleTalk's text and duration come in upstream's order is inferred from the argument widths, UNVERIFIED.
- `UpdateParty`'s status list starts at +0x5C of a member (`0xa83a80`).
- `LoadZone` is fallible: without it a stay is refused before anything changes.
- Dancing Mad (Umad) is out of the scenario menu and the manifest's tags: it is 7.51 content the 7.3 client has no data for. Its scenarios stay in the catalog's list, which the tests and the multiplayer protocol use.
- The debug windows and the diagnostic log leave out the fields the Taiwan FFXIVClientStructs lacks.

## Build and package

`$DALAMUD_HOME` (machine-local environment variable) points at the Taiwan Dalamud API 13 injector directory. The commands pass it explicitly as `DalamudLibPath`.

Build command, run from the repository root:

```bash
dotnet restore AnoMech/AnoMech.csproj "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build AnoMech/AnoMech.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet test tests/AnoMech.Tests/AnoMech.Tests.csproj "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
```

Verified 2026-12-31:

- `DalamudApiLevel` 13, `AssemblyVersion` 0.5.3.0. Not published from this branch.
- Package: `AnoMech/bin/Release/AnoMech/latest.zip`.
- Tests: `AnoMech.Tests` 1618 passed, 0 failed, 78 skipped (Umad); `AnoMech.Relay.Tests` 67 passed.
- Signature scan (the home repo's `scripts/sigscan.py`): 46 patterns, 0 missing.
- `.github/workflows` are upstream's, for API 15 and .NET 10: they fail on this branch.

## Runtime verification

The user tried this build in the Taiwan client on 2026-12-31 and found no problem. The open checks are listed in the same file on `tw`.

## Rebase policy

Upstream stays on API 15, so no upstream revision is API 13. To move to a newer release:

1. Merge its tag into this branch and fix what it adds on the API 15 surface (new ClientStructs members, C# 14 syntax, new signatures).
2. Rebuild against the Taiwan Dalamud, rerun the tests and the signature scan, and update this file.
3. Merge this branch into `tw`, and `tw` into `other-ultimates`.

Merging keeps the pushed history, so no branch needs a forced push. Fixes to the port go here first and reach `tw` the same way.
