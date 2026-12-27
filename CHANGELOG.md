# Changelog

All notable changes to Quotalis (called Claudex before 0.7.0) are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.14.0] - 2026-12-27

### Added

- **Daily cost total.** The green totals above the usage graph now start with **Daily**, today's estimated API cost for Claude, Codex and Gemini together, followed by This week, This month and Lifetime, evenly spaced.

### Documentation

- The README's screenshots and animation show the four cost totals.

## [0.13.2] - 2026-12-26

### Fixed

- **Claude Opus 5.6 and Fable 5.2 are priced** at Anthropic's list rates, so today, week, month and lifetime include them; before, they counted as $0. Past days are corrected too.
- Sonnet 5.5's cache reads use Anthropic's $0.10 per million tokens, not $0.20. Sonnet 5.6 is priced as well.

### Documentation

- The picture for shared links shows the split view, Usage and GitHub side by side, with sample data.
- The README's screenshots and animation show the larger Usage title.

## [0.13.1] - 2026-12-25

### Changed

- **The Usage page's title matches the GitHub page's**: the same size, bold Inter and white.

### Documentation

- The README's description of the language panel gives GitHub's current figures: C# 96.8% and PowerShell 1.7%.
- The README opens with what Quotalis does and a table comparing it with checking each tool by itself.
- The README's title is green, and the picture for shared links matches the banner (Claude, Codex and Gemini).

## [0.13.0] - 2026-12-25

### Added

- **The GitHub page follows the session you open in the Claude app**, the moment you click it, not only once that session starts working. A session whose folder has no Git repository (a game mod, a utility, a new project) shows under its own name with its folder, and changes to the normal view by itself once the folder gets a repository.

### Fixed

- **A session working in the background no longer takes over the GitHub page** while you are in another session in the Claude app, and Claude and Codex working side by side no longer take turns on it.
- **A project you pick by hand stays** until you open a session of another project or work moves to another one.
- **Gemini shows in the pill's combined usage line**, beside Claude and Codex: on hover during the "Today" slide, and in the resting summary when nothing is starred. The cost under that line now counts Gemini too.

## [0.12.0] - 2026-12-25

### Added

- **Project names are coloured by where the latest version lives:** green is pushed to a public GitHub repository, blue to a private one, red has uncommitted changes, yellow is committed but not pushed, and purple has no remote and exists only on this PC. A name stays white when GitHub can't say whether a pushed repository is public. The tooltip and screen readers get the same in words. Public or private is asked through the GitHub CLI, one request for all projects, at most every 15 minutes or when a new project appears.
- **Split view:** the box with a line through it, left of the star, opens Usage and GitHub side by side in an island twice as wide, joined at a middle seam. The choice is remembered.
- **Every project in your projects folders is listed**, not only those an AI session has worked in: Quotalis looks once at the folders directly beside each followed project, for repositories with a `.gitignore` and a commit.

### Changed

- **The project list has two columns** in the same width, newest first from left to right, still scrolled with the wheel and without a scrollbar.
- **The selected project's name is three times bigger**; a long name shrinks to fit.
- **"Clean" is neon green with a black shadow, and uncommitted changes are hot pink**, in the list, the figures, the file names and the compact capsule.
- **The contribution graph shows the last 15 weeks**, at the bottom right, in four stages from black to white instead of five greens.
- **The Git page's heading is GitHub's mark and "GitHub" in bold Inter**, as tall as the buttons. The Git tab's icon is GitHub green, and the branch pill is bold cyan.

### Fixed

- A pushed branch without a tracking branch no longer says "Not published" or "local only".

## [0.11.0] - 2026-12-22

### Added

- **Routine changes no longer count as uncommitted work**, in every project. A changed file is routine when only numbers, dates (month names too) or colours changed in a document or image-like file (.md, .svg, .html, .txt, .csv, .xml: regenerated stats, cache stamps), when only spacing or line endings changed, when the repository marks it generated (`linguist-generated` in .gitattributes), or when its last three commits all carry one subject (a scheduled tool's "chore: sync ..."). Such files leave the red count, "Clean" and the tray summary, and appear in their own grey **Routine changes (N)** list under the uncommitted files, folded by default, with the reason on hover; the active project's detail line says "N routine changes hidden". Code and config files are never hidden for a changed number, untracked files and conflicts always count, and a git check that fails hides nothing.

## [0.10.3] - 2026-12-22

### Changed

- Retired the Codex Stop hook. Both installer paths clean up old registrations, and existing sessions can continue tracking usage silently through local files.
- Quotalis fetches OpenAI’s public Standard prices for unpriced Codex models, caches them locally and recalculates eligible usage history. Manual overrides take priority.

## [0.10.2] - 2026-12-22

### Added

- **Sign in with Google for Gemini plan usage**, in Settings, Modules, under "Gemini plan usage". The button starts Antigravity's own CLI sign-in (`agy login`), which opens Google's page in your browser; Quotalis watches for it to finish and reads plan usage straight away. Once signed in, the card names the account and offers Refresh now and Sign out (`agy logout`, which also clears the column's plan figures). Without `agy` installed, the card says so; token counts from Antigravity's logs work either way. Quotalis never sees the password or the token.

### Changed

- **The README is rewritten for what Quotalis is now**: Claude, Codex and Gemini side by side (with a table of where each tool's tokens, plan usage and sign-in come from), the 0.9 Git features (every project, every uncommitted file), the Google sign-in in Quotalis's privacy notes and quick start, current dependencies, and a note that the Linux edition still shows Hermes. New screenshots from the current build, and a **new demo GIF** (24 s): the capsule with Gemini taking its turn, hovering and pinning a day in the usage graph, the usage strip, the Today slide and the Git project list. MODULES and PRIVACY describe the Google sign-in.
- **New banner and social preview:** GEMINI takes Hermes's yellow circle, and the subtitle no longer mentions a wallet.
- **The repository's history starts fresh at 0.10.2**, as one commit, and LICENSE names soybean_alien. Dependabot's weekly update pull requests are switched off (`.github/dependabot.yml` removed); GitHub's security alerts still work.

### Removed

- The Hermes screenshots (`compact-featured-hermes.png`, `settings-hermes.png`).

## [0.10.1] - 2026-12-22

### Changed

- **Gemini joins the usage graph, and Hermes leaves Quotalis.** The day readout below the graph now has a yellow Gemini row with its fresh tokens and API equivalent, where Hermes's row was. Gemini's days colour the heatmap and the legend in yellow, and its tokens count in the day's total, the per-tool bars and the "most used" colour.
- **The week, month and lifetime totals are bold green**, the same green as each column's estimated API equivalent, instead of gold.
- Gemini takes Hermes's place as a module: it can be switched off, reordered and starred, and the compact capsule shows it like Claude and Codex ("Gemini 412k · 34%"), with its sparkle. A saved order, favorite or last-opened tab that named Hermes now opens Gemini, and the Today slide's yellow dot stands for Gemini.

### Removed

- **Hermes**, completely: its row in the day readout, its legend entry and heatmap colour, the Hermes card in Settings (local `state.db` or a server's export over SSH), the capsule's yellow Hermes dot and its demo data. Hermes's old days no longer show in the graph. The cached copy of a server's export (`hermes-usage.json` in `%LOCALAPPDATA%\Quotalis`) is deleted at startup; old Hermes settings are ignored. The Linux version is unchanged.

### Fixed

- Settings, the README and the docs described Hermes and the removed Nous wallet; they now describe Gemini.

## [0.10.0] - 2026-12-22

### Added

- **Gemini column for Google Antigravity**, in the yellow the Nous wallet had, beside Claude and Codex. The Usage page keeps its width: the three columns share it equally. It reads Antigravity's own transcripts (`%USERPROFILE%\.gemini\antigravity\brain\…\transcript.jsonl`) for fresh tokens, input, output, cache read, sessions and the estimated API equivalent in bold green, and its dollars join the week, month and lifetime totals. The header carries Google's Gemini sparkle in its own colours.
- **Model switches show as they happen.** Each turn is priced at its own model, and the column names the newest turn's model with its effort, as Antigravity's picker does: "Neon · High", "Hydrogen · Extra High", "Sonnet 5.5 · Low".
- **Gemini plan usage, live.** The 5-hour and weekly percentages (in yellow, with the Current and Weekly switch and reset countdowns) come from Antigravity's own CLI, `agy usage --json`, which shares the Antigravity app's Google sign-in. Quotalis runs it hidden at start, every 2 minutes and a few seconds after each new turn. Only the Gemini models' pool counts; the Claude and GPT models inside Antigravity have their own. The readings are also written to `gemini-plan.json` and `gemini-limit-log.jsonl` in `%USERPROFILE%\.quotalis`, as Codex's are, for Quotalis Mini. Without `agy` installed and signed in, the column says so and shows tokens and cost only.
- Built-in prices for Gemini 4 Neon, Carbon, Hydrogen and Helium (Google's list prices). Model names with an effort suffix (`-low` to `-xhigh`) price as their base model. The "-tiered" variants and the Orchestrator have no published price, so they stay unpriced.

## [0.9.2] - 2026-12-21

### Changed

- **Uncommitted file lists open by default.** Every project's "Uncommitted changes (N)" list starts unfolded; click the arrow to fold one away, and it stays folded while Quotalis runs. So open lists never push the GitHub graph off the page, the active project's list scrolls in place after about 7 files and the project list is 330 high; both scroll with the mouse wheel, without a scrollbar.

## [0.9.1] - 2026-12-21

### Added

- **Every uncommitted file, one click away.** Under the active project and each project in the Git list, a small "Uncommitted changes (N)" line with an arrow folds down the full list of changed paths, each with git's letter (M modified, A added, D deleted, R renamed, U conflict, ? untracked). Closed by default; a project you open stays open while Quotalis runs.

### Changed

- **Plan percentages and today's fresh tokens take their tool's colour:** orange for Claude, blue for Codex.
- **Today's estimated API equivalent is bold green** for both tools.
- **The Usage and Git tabs are taller** (Usage up to 900, Git's project list up to 500), so a pinned day's "sessions" and "Total" line at the bottom of Usage is no longer cut off.

### Removed

- The "Partly priced: some tokens have no list price." line under the week, month and lifetime totals. The note about imported Codex days stays.

## [0.9.0] - 2026-12-21

### Added

- **A project list that never runs out.** The Git tab lists every project Quotalis has followed that has commits, newest first, with no cap (it was 3). The list is kept in settings, so it survives restarts; a project drops off only when its folder is gone. It scrolls with the mouse wheel or touch and draws no scrollbar. Each row shows the branch, uncommitted changes, commits, what is left to push or pull, and branches not yet merged. Click a row to switch to it.
- **Commit counts for the active project**, under the sync line: "128 commits · 2 unmerged branches".
- **New projects are followed on their own.** Quotalis watches the folders that hold your projects (for example `Desktop\Projects`). When one of their subfolders has a top-level `.gitignore` and its first local commit, in either order, it becomes the active project in the Git tab.

### Changed

- **Worktrees count as their project.** A session in `.claude/worktrees/…` (or any `git worktree`) now shows and lists the main checkout, so worktree folders no longer crowd the list. Their branches show up as "unmerged" until merged. Submodules and worktrees of bare repositories keep their own entry.
- **The Git tab is as big as the Usage tab** (620 wide), and the GitHub contribution graph widens to fill it (41 weeks, was 26).
- **Uncommitted changes in red, "clean" in green**, for the active project's big figure and every row in the list.
- **The Usage tab shows Claude on the left and Codex on the right**, across the full width.
- **Dependencies:** Windows App SDK 2.7.2, Microsoft.Data.Sqlite 11.0.1, xunit.v3 4.0.4, xunit.runner.visualstudio 4.0.2, Microsoft.NET.Test.Sdk 18.13.0, TimeProvider.Testing 11.1.0, and `actions/setup-dotnet` 6.1.0 in CI. xunit 4 runs on Microsoft.Testing.Platform, which `global.json` now selects, so tests run with `dotnet test --project tests/Quotalis.Tests`.

### Removed

- **The Nous wallet**, completely: the Hermes column on the Usage tab, the Nous Portal sign-in, the low-balance warning and the wallet readings in the capsule and notifications. Hermes's token use (its heatmap colour and today's tokens) stays. A saved Nous sign-in file is no longer read.

### Fixed

- **Two white lines above and below the expanded island.** On a tall panel at 125-150 % display scaling the window's region reached its top and bottom edges, where Windows 11 paints its window border. The region now stays 4 DIP inside on every side, as it already did on the left and right.

## [0.8.3] - 2026-11-24

### Changed

- Dependencies brought up to date, in place of Dependabot's four separate pull requests: Windows App SDK 2.6.5 (was 1.8), Microsoft.Data.Sqlite 11.0.0, Microsoft.Extensions.TimeProvider.Testing 11.0.0 and Microsoft.NET.Test.Sdk 18.12.0. The Linux tree takes the same Sqlite and test package versions. Nothing visible changes.

## [0.8.2] - 2026-11-13

### Added

- **Claude's banked limit resets for Quotalis Mini.** When Quotalis reads plan usage from claude.ai, it also reads the "Limit resets" count from the Usage page's own request and writes the count, the weekly reset time and the reading time to `claude-resets.json` in the shared folder. Grant names and ids are not kept. Nothing new is shown in the app.

### Changed

- The README's AI disclosure names Claude Opus 5.5 and Claude Fable 5.2, since releases after 0.8.0 were not all made with Fable 5.2.

## [0.8.1] - 2026-11-11

### Added

- **Codex reasoning effort is kept with each Codex log's saved state.** Quotalis already reads the model from Codex's `turn_context` lines; it now keeps the effort of the newest turn beside it (`effort` in `file_cursors.state`), so other local tools can read it from Quotalis's database. Nothing new is shown in the app and no table changes.
- **Quotalis for Linux, as an optional download.** Its source is in `linux/` with its own version numbers and changelog (now 0.1.2, tag `linux-v0.1.2`). The Windows app and its updater don't change.

### Changed

- The banner and social preview say "Windows + Linux".
- The README matches public builds: the Nous wallet sign-in is described as coming soon (Quick start, Settings, privacy and limits), and the intro no longer mentions the old name.

## [0.8.0] - 2026-10-29

### Added

- **A "Today" slide in the capsule rotation.** Star the Usage tab and the compact capsule takes turns every 7 s: Claude, Codex, Hermes, then **Today** with the fresh tokens of all three together ("Today 4.2M tokens"). The slide appears whenever two or more AI tools are favorites, right after the last of them.

### Changed

- **Hermes has a yellow dot in the capsule**, in the logo slot where Claude and Codex show their marks. The Today slide shows one dot per tool in their colours.
- **The usage graph fills the panel and colours each day by the tool used most.** The 26 weeks now stretch to the same margin on the right as on the left, so the squares are bigger and easier to hover and click. Instead of three shades of purple, a day takes the colour of the tool with the most fresh tokens that day (Claude orange, Codex blue, Hermes yellow), and the legend names the three tools. Hermes claims any day it spent more than $1 from the Nous wallet, since its token counts alone would never lead a day. Hermes records $0 for Nous models, so Quotalis now logs what the wallet loses each day (drops between readings, top-ups ignored) in `.quotalis\hermes-spend.json`; days before this log started have no spend on record. The Git tab's GitHub calendar keeps its size.

## [0.7.3] - 2026-10-29

### Fixed

- **The Claude column no longer says "Couldn't read logs" after a start.** The first scan of `.claude\projects` followed linked folders (junctions and symlinks), and one Windows refuses to enter, such as a `memory` junction, failed the whole scan until your next Claude turn wrote a log. Linked folders are now skipped; the tools never keep their logs there, and skipping them also stops a linked folder's files being counted twice.

## [0.7.2] - 2026-10-29

### Changed

- **The Nous wallet is switched off until Quotalis has its own Nous Portal sign-in.** The sign-in borrowed Hermes's app name, which is fine for the author but not for everyone, so Settings no longer offers it and Quotalis reads no wallet. Settings and the Hermes column say "Nous wallet coming soon". Hermes's token use, sessions and model work as before.

### Removed

- **Releases no longer carry a `Claudex-Setup-X.Y.Z.exe` copy.** `tools/build-release.ps1` and `tools/publish-release.ps1` now build, checksum and upload only `Quotalis-Setup-X.Y.Z.exe`, the portable zip and `SHA256SUMS`. A copy still called Claudex can't update itself any more; install Quotalis fresh. The copy was also removed from the v0.7.1 release.

### Fixed

- **Release notes no longer start with a byte-order mark.** `tools/publish-release.ps1` reads `CHANGELOG.md` and writes the notes as UTF-8 without a BOM (Windows PowerShell's `Set-Content -Encoding utf8` added one, which kept the first heading from rendering on GitHub), and reads accented letters correctly. First used for the v0.7.1 release.

## [0.7.1] - 2026-10-27

### Changed

- **New icon, the "Gauge Q".** An original mark replaces the icon built from the Claude and OpenAI logos: on a dark graphite rounded square, a glass ring three quarters filled with a mint gauge arc, with a polished needle as the Q's tail. It is the app, tray, taskbar, desktop shortcut, Settings and installer icon. `tools/make-icon.ps1` draws every size from vectors (no glow or highlight and a thicker ring and needle at 32 px and below) and writes the installer's wizard images on graphite.
- **Brand files** in `design/brand/`: `quotalis-mark.svg` (the mark as SVG) and `quotalis-wordmark.svg` (the mark with the name). The six concepts it was picked from are in `design/icon-concepts/concepts.html`.
- **New banner and social preview** with the new mark, a mint glow behind the product, and a subtitle that matches 0.7.0 ("Claude, Codex and Hermes limits, plus your Git state").

## [0.7.0] - 2026-10-27

### Added

- **Your GitHub contributions in the Git tab.** A heatmap of soybean-alien's GitHub contribution calendar, the last 26 weeks, laid out like the usage heatmap but in GitHub's own dark-mode greens and its five levels, with the total and active days. Hover a day for "Oct 24: 3 contributions", click to keep it. Read through the signed-in GitHub CLI (`gh api graphql`, read-only) when Git opens, at most every 15 minutes; another signed-in account, no CLI or no sign-in shows a short note instead.

### Changed

- **Claudex is now Quotalis.** New name everywhere: the app, `Quotalis.exe`, the installer (`Quotalis-Setup-X.Y.Z.exe`), Start menu, tray, Settings, the code (`Quotalis`, `Quotalis.Core`, `Quotalis.Tests`) and the repository (`soybean-alien/Quotalis`). Updating from Claudex keeps everything:
  - **Settings, history and sign-ins move over** on the first start: `%LOCALAPPDATA%\Claudex` becomes `%LOCALAPPDATA%\Quotalis`, `%USERPROFILE%\.claudex` becomes `%USERPROFILE%\.quotalis` (claude.ai, ChatGPT and Nous sign-ins included). Files a hook already wrote under the new name are kept, and their older Claudex copies stay in the old folder instead of being deleted. Only the installed copy moves anything: a development build or demo run leaves Claudex's folders alone, and a `Quotalis` folder it made earlier is set aside (renamed `….before-claudex-<time>`, not deleted) when the installed copy moves the real one in.
  - **The installer upgrades Claudex in place** (same installer id): it installs to `Programs\Quotalis`, removes `Programs\Claudex` and its shortcuts and Run entry, and points the Claude Code status line and the Codex Stop hook at `Quotalis.exe`, also when the hook task isn't chosen (`--quotalis-hooks repoint` changes only entries that already exist, and renames the Codex hook's "Claudex usage check" label).
  - **Command-line arguments are `--quotalis-…`** (`--quotalis-statusline`, `--quotalis-codex-stop-hook`, `--quotalis-calibrate`, `--quotalis-hooks`, `--quotalis-import-codex-profile`); the `--claudex-…` names still work.
  - **"Start with Windows"** replaces Claudex's Run entry with Quotalis's.
  - **Releases carry the installer twice,** also as `Claudex-Setup-X.Y.Z.exe` (listed in `SHA256SUMS`), so a Claudex that hasn't updated yet still finds it.
  - The Claudex Mini Stream Deck plugin still reads `%USERPROFILE%\.claudex`; it needs its own update to read `.quotalis`.
- **The updater no longer needs the GitHub CLI.** It reads the latest release from GitHub's public API and downloads the installer from the release's own link, without an account, then checks its SHA-256 as before. Only while the repository is private (GitHub answers "not found" to anonymous requests) does it fall back to the signed-in GitHub CLI, as before. A used-up anonymous request limit gets its own message.

### Removed

- **Quotalis is now about AI usage limits and Git (version 0.7.0).** Music, Focus, Tasks, Calendar, System (hardware sensors), Awake, Home Cloud and the GitHub module are gone, with their Settings, tray items and code. What stays: Claude, Codex and Hermes in the Usage tab, the Git tab, the camera and microphone marks, auto-hide, the usage strip and the updater. Saved settings for the removed modules are ignored. The hardware sensor library (LibreHardwareMonitorLib and its MPL-2.0 dependencies) is no longer shipped.
  - **Upgrading during an Awake session:** Quotalis no longer puts the lid-close action back. If a session was running when you updated, set "When I close the lid" in Windows' power settings yourself. A leftover "Quotalis Awake Restore" scheduled task does nothing anymore and removes itself.
  - The island's unreachable drop-zone mode (Home Cloud's Drop state, its phases and timers) is gone from the state machine, with its tests.

### Documentation

- **ARCHITECTURE, STATUS, PERFORMANCE and DEVELOPMENT describe 0.7.0:** the removed modules, `--system-report` and the drop zone are gone; ARCHITECTURE gains a Hermes and Nous wallet section, and Secrets now says how the Nous sign-in is stored (DPAPI, not Credential Manager).

- **README rewritten for what Quotalis is today:** the Hermes column and Nous wallet, the usage strip, gold totals, usage by hour and peak hours, the in-app updater, every sign-in and what goes online. The "Claude Code alerts" feature, removed earlier, is no longer described. [docs/MODULES.md](docs/MODULES.md) gains a Hermes section and the current graph readout. The README media (hero GIF and screenshots) are regenerated by `tools/make-readme-media.py`, which now includes the Hermes shots and scales the taller three-column view to fit.

### Fixed

- **Settings, About** no longer says the update check is Quotalis's only network request; it lists what goes online and only when you switch it on.

### Build

- **`tools/privacy-scan.ps1` scans every path it is given** (before, only the first: a release scan of the publish folder and the zip skipped the zip), and matches personal strings as whole words only, so a short name inside another word (Brotli's word list in a .NET DLL spells "afterwardscurrently") is no longer a finding.

## [0.6.1] - 2026-10-25

### Fixed

- **Sign in to Nous Portal works while Hermes is off** (version 0.6.1): it turns the Hermes column on instead of staying greyed out, and turning Hermes on no longer resets a sign-in that is waiting for approval.

### Changed

- **New banner and social preview** with the Hermes column: Hermes yellow in the headline, "Claude, Codex and Hermes" in the subtitle.

## [0.6.0] - 2026-10-25

### Added

- **A third column for Hermes Agent (version 0.6.0), in yellow.** Turn on **Hermes** in Settings, Modules. The Usage panel widens to three columns: Claude, Codex and Hermes.
  - **The Nous wallet, draining instead of filling.** Where Claude and Codex show plan usage climbing, Hermes shows the credits left in your Nous Portal wallet: a yellow bar that is full after a top-up (or a plan renewal) and drains as Hermes spends. It turns amber below a threshold you choose (default $5) and red at $0, with a **Top up Nous wallet** button that opens the portal's top-up page. Hover the amount for plan credits, purchased credits and the renewal date.
  - **Sign in once in Settings.** Settings, Modules, "Hermes and the Nous wallet", **Sign in to Nous Portal** shows a code and opens Nous's own page; approve it there and the column fills. This is Nous's device sign-in, the one Hermes itself uses, and for now Claudex borrows Hermes's app name, so the page says "Connect Hermes". Sign out forgets it.
  - **Read every second while Hermes works, every 5 minutes when it is quiet, never while the PC is locked or asleep.** After 5 minutes without a balance change or Hermes activity the fast reads stop; the next sign of activity starts them again. Throttling and Nous's firewall challenges back off by themselves. Reading the balance is a free account read: it runs no model and spends no credits.
  - **Hermes's own numbers, once a minute.** Today's fresh tokens (input, cache write, output, cache read, reasoning), API calls, sessions, what Hermes spent today (actual when Nous reported it, otherwise marked "estimated by Hermes"), and the model Hermes used last, which can change at any time. They come from Hermes's records: a Hermes install on this PC (`%LOCALAPPDATA%\hermes\state.db`, read-only), or a server's export copied with Windows' OpenSSH and your own key (the export job is in `tools/hermes`). Numbers only: no message text, prompts, titles or chat ids are ever read.
  - **The heatmap counts Hermes's tokens; the gold totals do not count its money.** Hermes spends real credits, a different thing from the API list-price equivalent of Claude and Codex, so the week, month and lifetime totals stay Claude and Codex only. A hovered day shows Hermes's tokens on a yellow bar.
  - **The usage strip** shows the wallet and the model.
- **`tools/privacy-scan.ps1`** fails when personal data would leave this PC: this PC's user name and profile path, private keys and tokens, plus your own strings listed in `%USERPROFILE%\.claudex\privacy-scan-patterns.txt` (kept outside the repository). It scans every file Git would commit, or a publish folder or portable zip, and prints only the file and the pattern's name.

### Security

- **The Nous sign-in is encrypted for your Windows account** (DPAPI) in `%USERPROFILE%\.claudex\nous-signin.bin`. Nous grants its tokens permission to run models, so they are never logged or written anywhere else, and Claudex never calls a model with them. Nous's refresh tokens work once: the new one is saved before it is used.

## [0.5.16] - 2026-10-23

### Security

- **No local folder paths in the binaries.** The build maps the source folder to `/_/`, so the DLLs' embedded debug paths no longer contain the build machine's user name. 0.5.16 is the first release with the ChatGPT plan usage card; 0.5.15 was tagged but never published.

## [0.5.15] - 2026-10-23

### Added

- **ChatGPT plan usage in Settings, Modules.** Sign in with ChatGPT through Codex's local app-server and see the shared Work and Codex five-hour and weekly usage and reset times. The card shows every limit bucket returned for the account. It refreshes after Codex activity and every 2 minutes, and offers Refresh now and Sign out. Codex keeps the sign-in in a separate profile under `%USERPROFILE%\.claudex\chatgpt-signin`; Claudex retains percentages and reset times only. The island's Codex plan bar and the files used by Claudex Mini use this live reading when available, with local Codex logs as a fallback.

### Build

- **`tools/build-release.ps1` builds the installer in a temporary folder outside OneDrive** and copies it into `artifacts` afterwards. Inno Setup failed with "EndUpdateResource failed (110)" when OneDrive or antivirus opened the new `Setup.exe` in the synced folder while its icons were being written.

## [0.5.14] - 2026-10-22

### Added

- **Claude plan usage from claude.ai, with a one-time sign-in.** Settings, Modules, "Claude plan usage", **Sign in to claude.ai** opens claude.ai's own sign-in page in a small window, which closes itself once you're signed in. Claudex then reads your 5-hour and weekly usage the way claude.ai's own Usage page does: a few seconds after Claude Code writes a reply (at most every 15 seconds while it keeps writing), every 2 minutes otherwise, and less often while claude.ai can't be reached. It works in Claude desktop, terminal and IDE sessions alike.
  - **Never counts against your limits:** reading usage sends no messages to Claude, so it costs nothing.
  - **Private:** the label says so in Settings. Your sign-in (claude.ai's cookies) stays in a browser profile on this PC, `%USERPROFILE%\.claudex\claude-signin`. Claudex never sees your password, never reads the cookie values, never logs claude.ai's answers, and keeps only the two percentages and their reset times. **Sign out** clears the profile. **Refresh now** reads at once.
  - **Honest states:** an expired sign-in says so and offers **Sign in again**; an answer in an unknown format shows no percentage rather than a wrong one. The island's "Sign in…" button opens the same card.

### Changed

- **The terminal status line is now its own, optional row** in the same card, with Connect and Disconnect. It still hands over usage after every reply in a Claude Code terminal session.

### Removed

- **The Claude Stop hook** (`--claudex-stop-hook`). It had Claude read its usage card at the end of a turn, which cost model calls and counted against your limits every time. The installer removes its entries from Claude Code's settings, whichever copy of Claudex they ran, and an entry left anywhere else now ends at once without doing anything. Manual calibration (`--claudex-calibrate`) and the Codex Stop hook are unchanged.

## [0.5.13] - 2026-10-19

### Added

- **Usage strip: Settings, General, "Always display usage".** The open island folds into a strip that holds only plan usage, the gold week, month and lifetime totals, and the heatmap, with its bottom corners rounded like the top. Hovering or pinning a day adds that day's readout row.
  - **On its own:** the strip replaces the pill at rest. Rest the pointer on it and it grows into the full island; move away and it folds back.
  - **With "Keep the island open":** only the strip is shown. A tab click opens the full island until the pointer leaves.
  - **Animation:** only the content changes, and the island follows with its shape spring, so it grows and folds in one smooth motion.

### Changed

- **The island moves at half speed.** Opening (the slide down from the top), closing and the hover peek take twice as long: the shape spring's period is 160 ms instead of 80, the same curve stretched, and the content fading between states and the shadow follow at the same pace, so text never arrives before the shape. Everything still animates on the compositor at the display's refresh rate, so slower stays smooth. Tab switches and small elements keep their speed. One constant, `Motion.IslandPace`, sets it.

## [0.5.12] - 2026-10-19

### Fixed

- **Starting Claudex while it was already running did nothing you could see.** A second start (a desktop, Start menu or pinned taskbar shortcut, or a Stream Deck launcher key) only re-showed the resting island. It now opens the island in front, as clicking the tray icon does, and logs "Second start".

## [0.5.11] - 2026-10-19

### Added

- **Codex's 5-hour and weekly limits are published for other programs**, the way Claude's already are. The Claudex Mini Stream Deck plugin reads them, so its Codex keys show the same numbers as the island. Both files are in `%USERPROFILE%\.claudex`:
  - `codex-plan.json`: the newest 5-hour and weekly readings (% used, reset time, window length), written atomically whenever Codex reports new numbers. Values are as Codex reported them; a window whose reset time has passed counts as 0% used, as on the island.
  - `codex-limit-log.jsonl`: one line per reading, so usage per day can be worked out. Lines older than 35 days are dropped.
  - Numbers only: no prompts, paths or account details.

## [0.5.10] - 2026-10-19

### Fixed

- **Claude's plan bar and 5H / Weekly switch were missing whenever Claudex was started normally.** Claude desktop is a packaged (MSIX) app, and Windows redirects new files its hooks create under AppData into Claude's private package folder (`%LOCALAPPDATA%\Packages\Claude_…\LocalCache\Local\Claudex`). Every calibration from the Stop hook landed there, so Claudex started from Explorer, the Start menu or autostart never saw a reading. Only a copy started from inside a Claude session did, which is why a restart sometimes "fixed" it. The same redirection hid `pricing.json` from a normal start, so `codex-auto-review` went unpriced and history was re-priced back and forth at each start.
  - Files that hooks and other programs write for Claudex now live in **`%USERPROFILE%\.claudex`**, which Windows does not redirect: `claude-plan.json`, `calibration-log.jsonl`, `stop-hook-last.json`, `codex-stop-hook-last.json` and `pricing.json`.
  - At startup, Claudex brings in the newest copy of each from the old folder and from any packaged app's private copy, and merges the calibration log line by line. It only reads the old copies and never deletes them.

## [0.5.9] - 2026-10-18

### Fixed

- **The 5H / Weekly switch disappeared after a reset.** A window that had reset was dropped, and the switch only showed while both windows were live. After Codex's off-schedule weekly reset its old 5-hour window ran out, so Codex showed Weekly alone. A window that has reset now shows as 0%, marked "Reset, starts on next request", and the switch stays for Claude and Codex. Readings are still merged newest first, so an early reset is followed as soon as it is logged.
- **Claude's plan bar could stay "Unavailable" while readings arrived.** The island kept the reading it found at startup and only learned of new ones from file events; one running copy missed every update until it was restarted. Opening the Usage panel now re-reads `claude-plan.json`, a failed read after a file event is retried once, a failed file watcher is restarted, and read failures are logged as warnings (they were debug-only), with what was found at startup.
- **Quitting from Settings logged two errors.** Settings closed after the island and tried to change the island's always-on-top state on a window that was already gone.

### Added

- `docs/assets/heatmap-demo.gif`: the usage graph being hovered, clicked to pin a day, and left with the pin kept (demo data). The snapshot run renders the walk (`80-walk-*`), and `tools/make-heatmap-gif.py` adds the cursor and captions.

## [0.5.8] - 2026-10-17

### Fixed

- **Settings opened behind the island.** The island re-claims the top of the always-on-top layer whenever another window comes to the front, and Settings counted as one. While Settings is the active window, the island now leaves that layer, and it returns as soon as you switch away or close Settings.
- **The open island could not be moved.** Dragging worked only in the pill, peek and notch, so with "Keep the island open" there was no way to move it. The open island now drags from any part of the capsule its controls leave free.

## [0.5.7] - 2026-10-17

### Added

- **Usage by hour and Claude's peak hours.** Below the usage graph, while no day is inspected or pinned:
  - **Hour strip:** 24 bars show when you use Claude and Codex (estimated API equivalent by local hour, last 28 days), with Anthropic's peak hours shaded bright yellow. Hovering a bar shows that hour's fresh tokens and cost.
  - **Peak share:** one line gives the share of your usage that falls in peak hours.
  - **Limit drain:** another compares how fast Claude's 5-hour limit fills per $1 of usage in peak versus off-peak hours, measured from your own exact readings. It pairs consecutive readings in the same 5-hour window, at most two hours apart, against the Claude usage logged between them, and shows the result once each side has 5 intervals and $1 of usage; until then it counts the readings so far. Readings come from Claudex's calibration log and, when it is still on this PC, Tokenz's older log (read only).
- **Codex history from your ChatGPT profile.** `Claudex.exe --claudex-import-codex-profile <profile.json>` imports the "Token activity" of a ChatGPT profile (the JSON behind `chatgpt.com/u/<name>`), so the usage graph covers Codex days from before Claudex tracked them.
  - **Which days:** only days before the first Codex day Claudex measured itself. The profile counts UTC days, so later days would overlap measured evenings and count them twice.
  - **Estimates:** the profile gives one total per day, so each total is split by your measured Codex mix (input, output, cached input) and valued at your measured cost per million tokens.
  - **Labels:** the day readout says "estimated" and "Codex from your ChatGPT profile", and the gold totals note that they include imported days.
  - **Provenance:** imported days are recorded in a new `imported_days` table. A later local measurement of the same day replaces the import, and re-pricing never touches imported days.
- **Settings, General, Keep the island open.** When on, the open island stays open when you click elsewhere or switch windows, instead of rolling back into the pill. It opens as soon as you turn the option on and when Claudex starts. Esc and the keyboard shortcut still close it, and full-screen and auto-hide apps still move it aside.
- **Settings, General, Claude peak hours:** start and end hour, weekdays in US Eastern time. The default is 8 AM to 2 PM, as Anthropic announced in March 2026; it can't be confirmed for later dates, hence the setting.

### Changed

- **The hours block and the day readout show together.** Inspecting or pinning a day no longer swaps the hour strip out: the day's numbers appear in their own area below it (a short hint stands there otherwise), so the layout never jumps. The open island grows at the bottom to fit both (up to 920 DIP, from 780).

### Fixed

- **Flaky GitHub module test.** `Without_gh_the_module_explains_how_to_connect` sometimes saw `Loading` instead of `Unavailable`: the module's first refresh ran on a real timer, held the fetch lock, and the test's own refresh returned before the status changed. The test now uses a fake clock, so that first refresh runs inside `Configure`. Test-only; the app is unchanged.

## [0.5.6] - 2026-10-17

### Added

- **Pin a day in the usage graph.** Left-click (or tap) a day, and its readout below the graph stays after the pointer leaves, marked "· pinned" next to the date, so you can copy the numbers down. Hovering other days still previews them, a fainter ring keeps marking the pinned day, and leaving the graph goes back to it. Clicking another day moves the pin; the pin clears when the island rolls back into the pill. Enter or Space pins the day chosen with the arrow keys. The pin follows the date, so live updates and midnight don't move it.

## [0.5.5] - 2026-10-17

### Changed

- **No "Cache write" row for Codex.** Codex's logs carry a `cache_write_input_tokens` field, and Claudex reads it, but it is always 0 (all 10,005 records on the development PC). OpenAI caches prompts automatically and has no separate cache-write charge, so a permanent "0" only looked like a bug. Claude keeps the row (its cache writes are real and priced at 1.25× or 2× input). Codex's cached input still shows as "Cache read".

### Fixed

- `tools/publish-release.ps1` works in Windows PowerShell 5.1: its `gh` probes ("is the tag pushed?", "does the release exist?") no longer stop the script when `gh` writes to stderr.

## [0.5.4] - 2026-10-17

### Added

- **Self-updater** in Settings, About, Updates. Claudex is never public, so it updates from the private `soybean-alien/Claudex` releases through the GitHub CLI you are signed in to (`gh`); Claudex never sees or stores a token.
  - **Check:** asks for the latest release and compares it with this build. "Check for updates daily" (on by default) repeats the check once a day, starting two minutes after launch.
  - **Install:** when a newer release exists, the button becomes "Update to vX.Y.Z". Confirming downloads `Claudex-Setup-X.Y.Z.exe`, checks its SHA-256 against GitHub's digest or the release's `SHA256SUMS-X.Y.Z.txt` (it refuses to install without a match), starts the installer silently and closes Claudex. The installer updates in place, keeping usage history, settings, hooks and autostart, and starts the new version.
  - A development build checks but never installs. Demo mode doesn't check.
- `tools/publish-release.ps1` publishes a built release (installer, portable zip, `SHA256SUMS`, with this version's changelog section as notes) to the private repository, after the tag is pushed. Installed copies then find it.

### Changed

- Settings, About: the "Local-first" text names the update check as Claudex's only network request of its own, and the "API equivalent" text says US dollars (it still said euros).

## [0.5.3] - 2026-10-17

### Added

- **List prices for the current Codex models**, from OpenAI's pricing page: GPT-6.1 Sol ($2 / $10, cached input $0.10), GPT-6 Sol ($2 / $10, $0.20), GPT-6 Luna ($0.10 / $0.50, $0.01), GPT-5.6 Sol ($4 / $20, $0.40, promotional until at least November 21, 2026), GPT-5.6 Terra ($2 / $12, $0.20), GPT-5.6 Luna ($0.20 / $1.20, $0.02) and GPT-5.3 Codex ($1.75 / $14, $0.175), standard tier for prompts up to 272K tokens. Codex days now show their estimated API cost. `codex-auto-review` has no published price and stays unpriced.
- **Running cost totals.** Above the usage graph, three gold figures show the estimated API equivalent of Claude and Codex together: **This week** (from the first day of the week the graph uses), **This month** (calendar month) and **Lifetime** (every stored day). They are summed from the same daily values as the rest of the panel and refresh with every new usage, like the other figures. A line says "Partly priced" when some tokens have no list price. The open island is 80 DIP taller (up to 780) to make room.
- **Past days are re-priced at startup.** After the first log scan, every stored day is recomputed from its events with the current prices, so days recorded before a model had a list price show their cost. A day whose events are no longer all stored (pruned, or a database rebuilt from logs that are gone) keeps its stored total instead of shrinking.

### Changed

- **No scrollbar on the open island.** The panel area and the Tasks list no longer show a scrollbar; it appeared on hover and covered numbers at the right edge. The mouse wheel and touch still scroll. Settings keeps its standard bar.
- **Partly priced days show their cost.** The usage graph readout used to say "Unavailable" for any day with one unpriced model, hiding even a fully priced Claude cost. "Partly priced" is now tracked per tool: each tool shows its priced cost, a tool with unpriced models adds ", partly priced", one with none priced says "no list price", and the total reads, for example, "$4.39, partly priced".

### Fixed

- `docs/DEVELOPMENT.md` shows `.\run.cmd` and `C:\temp\shots` again; the fork's rename had turned `\r` and `\t` in those paths into control characters.
un.cmd` and `C:	emp\shots` again; the fork's rename had turned `
` and `	` in those paths into control characters.

## [0.5.2] - 2026-10-17

### Changed

- **New banner and social preview.** A black, Apple-style campaign banner ("Every limit. At a glance.") with the Claudex icon, the real compact capsule and expanded usage view from demo mode and the soybean_alien emblem. `tools/banner/render.ps1` renders `docs/assets/banner.png` (2560 x 1280) and `social-preview.png` (1280 x 640) from `tools/banner/banner.html` with headless Chrome or Edge.
- **New README animation.** `hero.gif` is 1270 x 840 on a black stage, about 22 s: the notch, the capsule, a Claude Code activity, Claude and Codex usage with the purple graph and the orange and blue day bars, Music, Focus, System and Awake, each with a one-line caption. Its palette is taken from every state, so the provider colors survive. The screenshots are re-rendered from the current app; Calendar and Git keep their earlier ones.

## [0.5.1] - 2026-10-17

### Fixed

- **Claudex could freeze right after a reboot** (no island, a tray icon that did nothing). The first scan of the Claude logs turned every line, including huge tool outputs, into a string. That forced full garbage collections while WinUI was still building the island, and the two deadlocked: the collection waited on WinUI's reference tracker, and the UI thread waited on the collection. The scan now starts once the island has rendered and the UI thread is idle, and lines without `"usage"` and `"assistant"` are skipped before they are decoded, so a full scan barely touches the large object heap.

## [0.5.0] - 2026-10-17

### Added

- **Claude desktop calibration moved from Tokenz into Claudex.** `Claudex.exe --claudex-calibrate --five-hour X --five-hour-reset T --weekly Y --weekly-reset T [--plan P] [--by NAME] [--source TEXT]` saves exact plan usage from the Claude desktop app's usage card into Claudex's own plan file and prints "applied by Claudex". Reset times take ISO 8601 or Unix seconds; `--` marks a missing window.
- **Stop hook** `Claudex.exe --claudex-stop-hook`, the same rule Tokenz used: in a Claude desktop session over 2 minutes old it asks Claude to read `get_usage`, run the calibration and end with `🟠 Usage: Claude 5h <x>% · wk <y>%`. It skips a turn when a reading arrived in the last 30 seconds. Readings go to `%LOCALAPPDATA%\Claudex\calibration-log.jsonl`, the last decision to `stop-hook-last.json`.
- **Codex Stop hook moved from Tokenz into Claudex.** `Claudex.exe --claudex-codex-stop-hook` (in `~/.codex/hooks.json`), in Codex sessions over 2 minutes old, reads that session's latest exact `codex` rate-limit snapshot from its rollout log and asks Codex to end its reply with `🔵 Usage: Codex 5h <x>% · wk <y>%`, numbers already filled in, so Codex runs nothing for it. A window that has reset, or a session without a snapshot yet, shows `--`. It skips a turn within 30 seconds of the last report, and tells Codex to pass Claude numbers you give it from claude.ai to `--claudex-calibrate`. Its last decision goes to `%LOCALAPPDATA%\Claudex\codex-stop-hook-last.json`.
- **Installer hooks.** `Claudex.exe --claudex-hooks connect` points the Claude Code status line and Stop hook, and the Codex Stop hook, at that copy of Claudex (moving them from wherever an earlier copy put them, adding missing ones, leaving your own status line alone). The installer runs it as a task, "Connect Claude Code and Codex usage", on by default. `--claudex-hooks disconnect` removes only the entries that run that copy, and the uninstaller runs it first, so Claude Code and Codex never call a missing program.
- The installer offers a **desktop shortcut** and shows the new icon in its wizard.
- Settings, Modules, "Connect" adds the Stop hook next to the status line (and adds only the hook when you already have your own status line). "Disconnect" removes both, and nothing else.

### Removed

- **Tokenz is no longer read.** The `tokenz_status.json` reader, the "Reading from Tokenz" Settings text and Tokenz's stale and waiting messages are gone. Plan bars come only from Claudex's status line and its Stop hook.

### Changed

- **New icon.** A black rounded square with the Claude mark's left half in Claude orange and the OpenAI mark's right half in Codex blue, ringed by an orange and a blue arc. It is the app, tray, taskbar, desktop shortcut and installer icon. `tools/make-icon.ps1` draws every size from vectors (thicker arcs at 32 px and below) and also writes the installer's wizard images.
- **Provider colors.** The Claude logo is drawn in Claude orange and the Codex logo in Codex blue (transparent marks, not app icons) everywhere they appear: the resting island, peeks, the Usage tab icon and the panel headers.
- Each provider's plan bar and live-session dot use its color, and the usage readout bars use the same theme colors.
- The classic resting state shows each tool's logo before its name.


## [0.4.0] - 2026-10-17

### Changed

- **Usage graph redesign.** The heatmap pools Claude and Codex and is shaded in purple: dim, brighter and brightest for the lighter, middle and heaviest third of your active days.
- Inspecting a day shows its combined fresh tokens, then an orange Claude bar above a blue Codex bar (each with its tokens and cost, on one scale), the session count and the day's total cost in USD.
- The floating tooltip over the graph is gone; the readout below it shows everything.
- The footnote is one line: "Costs are API list prices, not what you pay."


## [0.3.1] - 2026-10-17

### Changed

- Plan percentages never show a `~`. An estimate between exact readings says "estimated" next to its reset time instead.


## [0.3.0] - 2026-10-17

### Added

- **Claude plan bars from Tokenz.** When Tokenz is installed, Claudex reads its `%LOCALAPPDATA%\Tokenz\tokenz_status.json` (Claude `five_hour` and `weekly` only) and shows the 5-hour and weekly bars like Codex's. This works with the Claude desktop app, which never runs Claude Code's status line. Estimates between Tokenz's exact readings show as `~23%` and "estimated" in the reset line. They are never stored as measured daily peaks. Without Tokenz, the status line bridge is used as before.
- Settings, Modules shows "Reading from Tokenz" and when it last updated.

## [0.2.0] - 2026-10-17

### Changed

- The default global shortcut is **Ctrl + Alt + C**. Ctrl + Alt + Space was already taken by another app on this PC; it stays available as a preset in Settings.
- The estimated API equivalent is shown in **US dollars**, the currency the list prices are published in. The EUR conversion and the `usdToEur` override in `pricing.json` are gone.
- Git and Calendar are off by default until they are set up (turn them on in Settings, Modules).

### Added

- List prices for Claude Sonnet 5.5 ($2 / $10, cache reads $0.20) and Claude Haiku 5.5 ($0.10 / $0.50 for prompts up to 100K tokens), so their usage is no longer "partly priced".

## [0.1.0] - 2026-10-17

### Changed

- Renamed to **Claudex**: namespaces, projects, solution, executable, tray, Settings and installer.
- Own identity: data folder `%LOCALAPPDATA%\Claudex`, single-instance mutex, autostart entry, Awake restore task and a new installer AppId.
- The Claude status line bridge uses its own argument, `--claudex-statusline`, so a status line owned by another app counts as someone else's and is never reported as connected or removed.
- Version restarts at 0.1.0.
