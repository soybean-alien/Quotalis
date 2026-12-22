# Quotalis

Quotalis by soybean_alien. Public repo `soybean-alien/Quotalis`, history restarted as one commit at 0.10.2. Called **Claudex** until 0.7.0. The working folder is `Desktop\Quotalis`; the old `Desktop\Claudex` copy is deprecated, so don't work in it.

## Rename compatibility (keep these Claudex literals)
- The Nous wallet and its sign-in (`NousTokenStore`, DPAPI entropy `"Claudex Nous sign-in"`) were removed; nothing reads old Nous sign-ins any more.
- `LegacyNames` (Core): old `--claudex-…` arguments still work, `MoveFolder` brings over `%LOCALAPPDATA%\Claudex` and `%USERPROFILE%\.claudex` at startup, `OldName` names the old Run entry and folders. `LegacyClaudeStopHook.Argument` stays `--claudex-stop-hook`.
- The installer keeps Claudex's AppId and removes `Programs\Claudex`. Releases no longer attach a `Claudex-Setup-X.Y.Z.exe` copy (dropped after 0.7.1, once no Claudex installs were left), so a Claudex older than 0.7.0 can't self-update; install Quotalis fresh instead.

## License and credit
- Quotalis is **MIT**. Do not switch it to GPL-3.0.
- Never mention the project Quotalis started from, or its author, anywhere: README, notices, changelog, code, GitHub description or homepage (the user's decision, 12/22/2026).
- `LICENSE` reads `Copyright (c) 2026 soybean_alien` (the user's decision, 12/22/2026); keep it.
- Credit the user as "Quotalis by soybean_alien".

## Workflow
- Work locally for the whole session; track revisions only in CHANGELOG `[Unreleased]`. No commits, tags or pushes until the user asks, then one commit, tag and push for the batch.
- Every change gets a `CHANGELOG.md` entry (Keep a Changelog), a SemVer bump in `Directory.Build.props` and a `vX.Y.Z` tag.
- Releases feed the in-app updater. After the batch is pushed and tagged: `tools/build-release.ps1`, then `tools/publish-release.ps1` (a GitHub Release on the private repo with the installer and `SHA256SUMS`). Publishing is part of the batch only when the user asks.
- The `upstream` remote has `tagOpt --no-tags`, because its own `v0.x` tags collide with Quotalis versions. Merge fixes with `git fetch upstream; git merge upstream/main`.
- `CODEX_HANDOFF.md` (candid state for the next agent) and a short `AGENTS.md` pointing to it live in the root, gitignored. Keep the handoff current when work changes.
- Build and test: `run.cmd` (or `run.cmd -Demo`), `dotnet test --project tests/Quotalis.Tests`. Needs the .NET 10 SDK.
- The Claude status line argument is `--quotalis-statusline` (`--claudex-statusline` still works), which keeps it apart from other apps' `--claude-statusline`.
- Quotalis for Linux lives in `linux/` on `main`, self-contained, with its own version, changelog, Core copy and tests (`dotnet test linux/tests/Quotalis.Tests`). Tags are `linux-vX.Y.Z`, never `vX.Y.Z`. Its tarball is an extra asset on a Windows release, never a release of its own, so the updater is unaffected. See `docs/RELEASING.md`.
- UX: never show "~" before numbers; estimates are marked in words (e.g. "estimated" next to the reset time).
