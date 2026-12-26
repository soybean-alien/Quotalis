# Changelog

Quotalis for Linux. Format: [Keep a Changelog](https://keepachangelog.com), versions: [SemVer](https://semver.org).

## [Unreleased]

### Added
- Routine changes no longer count as uncommitted work (same rules as the Windows app): numbers, dates or colours only in documents and images, spacing or line endings only, files marked `linguist-generated`, and files whose last three commits share one subject. The repository lines show only real changes; "clean" means nothing real is left.
- The saved state of each Codex log keeps the reasoning effort of the newest turn (same change as the Windows app; nothing new is shown).

### Fixed
- **Claude Opus 5.6 and Fable 5.2 are priced** at Anthropic's list rates, so today, week, month and lifetime include them; before, they counted as $0. Past days are corrected too.
- Sonnet 5.5's cache reads use Anthropic's $0.10 per million tokens, not $0.20. Sonnet 5.6 is priced as well.

## [0.1.2]

### Changed
- On Omarchy's bar the tools take turns every 7 seconds: Claude, Codex, Hermes when it's on, then today's cost. All of them stay in the tooltip, and installing over an older version moves the old 30 second interval to 7.

### Fixed
- The last character on Omarchy's bar no longer loses its right edge at fractional display scales.

## [0.1.1]

### Changed
- The screen is more compact, 43 columns instead of 76: the word "resets" is gone, with shorter bars and tighter spacing.
- The window the bar's click opens now fits its text, with the same margin on all four sides, on Hyprland 0.55 or later.

## [0.1.0]

### Added
- First Linux version: service, terminal screen, Omarchy bar and Waybar modules, setup and removal, tarball and `PKGBUILD`.
