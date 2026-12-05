# 01: Kindling's own Linux app id

**Status:** needs-triage

**Blocked by:** None (can start immediately)

Source: audit 5, finding 1 (2026-12-05). Parked by the owner as its own task; nothing changed yet.

## Problem

On Linux, Kindling registers its menu entry, icons, autostart entry and rewarm timer under the official build's names. Installed beside the official SCSKiller, the two overwrite each other's entries, and uninstalling one removes the other's.

## Where the official names are used (checked 2026-12-05 at 37da8f9)

The marker keys below are the official build's too, so each build takes the other's entries for its own.

- `MenuEntry.Linux.cs`: `AppId = "com.BlueHeisenberg.SCSKiller"`, marker key `X-SCSKiller-AppImage`.
- `LinuxStartup.Linux.cs`: `AppId = MenuEntry.AppId`, marker key `X-SCSKiller-Autostart`, the official Name and Comment.
- `RewarmService.Linux.cs`: unit name `scskiller-rewarm` (.service and .timer, Descriptions starting "SCSKiller:"), marker key `X-SCSKiller`, CLI `scskiller`.
- `build/publish-linux.sh`: `id=com.BlueHeisenberg.SCSKiller` (and the header comment), `StartupWMClass=SCSKiller.Ui`.
- `build/pack-linux.sh`: the id's .png and .desktop names, `--packId SCSKiller.App --packTitle SCSKiller --packAuthors "The SCSKiller authors"`, `'PackageId': 'SCSKiller.App'` in its check, `SCSKiller-x86_64.AppImage`. The package id is Velopack's install identity: say whether it changes.
- `build/check-linux-package.sh`: checks the official id (its `scskiller` CLI and `VkLayer_scskiller` checks are likely out of scope; say so).
- `ARCHITECTURE.md`: the Linux rows naming the id, units and keys.

## Decisions for the owner

- [ ] The new id (reverse-DNS from the fork's GitHub owner, for example `io.github.dkflint723.Kindling`) and Kindling's own marker keys and unit names.
- [ ] Moving entries an existing Kindling install already wrote under the official names: adopt and rename them, or leave them for the user to remove. An entry the official build wrote must never be touched.
- [ ] How it gets tested: no Linux desktop was used for these entries so far.

## Acceptance

- [ ] Kindling and the official build installed side by side keep separate menu entries, icons, autostart entries and rewarm timers.
- [ ] Uninstalling or turning off one leaves the other's entries in place.
- [ ] A check pins the id and marker keys so an upstream merge can't bring the official ones back.

## Comments
