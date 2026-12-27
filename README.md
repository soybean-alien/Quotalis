<h1><picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/title-dark.svg"><img src="docs/assets/title-light.svg" alt="Quotalis"></picture></h1>

![Quotalis: three tools, one quiet capsule, on Windows & Linux](docs/assets/banner.png)

<p align="center"><img src="docs/assets/Quotalis-Stack.svg" alt="Built with C# 96.8%, PowerShell 1.7% (GitHub language breakdown)"></p>

Claude, Codex & Gemini plan limits in one capsule at the top of your Windows screen; all three side by side with reset times, estimated API cost for today, week, month & lifetime, every project's Git state by color, no account or telemetry, built with Anthrop\\c's Claude Opus 5.6, Opus 5.5 & Fable 5.2, plus OpenAI's Codex, 489 automated tests pass.

## Why it exists

The idea for this came from daily use of Claude Code & Codex. I wanted something small that shows how much of my 5-hour & weekly limits I've used, as close to real time as possible, without it eating into those limits. My first try had projections, which were just confusing to me; I only want to glance at what each model has used. I also like to click a day in the usage graph so its numbers stay up while I write them in my notebook. Then the projects piled up & I wanted one list of which ones have commits & which aren't merged yet. If this sounds like something you've wished for, this app was designed for myself, but I'm sharing it with you:

| Checking each tool by itself | With Quotalis |
|---|---|
| Limits are in three places: [Claude Code's `/usage`](https://code.claude.com/docs/en/costs), [Codex's Settings > Usage or `/status`](https://help.openai.com/en/articles/11369540-codex-usage-limits) & [Antigravity's `/usage`](https://antigravity.google/docs/cli/commands/usage.md) | All three side by side with reset times, at the top of your screen |
| No combined cost for all three | One estimated API cost for today, this week, this month & lifetime |
| Git is checked one project at a time | Every project in one list, colored by where its latest version lives |

[![CI](https://github.com/soybean-alien/Quotalis/actions/workflows/ci.yml/badge.svg)](https://github.com/soybean-alien/Quotalis/actions/workflows/ci.yml)
[![Latest release](https://img.shields.io/github/v/release/soybean-alien/Quotalis?include_prereleases&label=release)](https://github.com/soybean-alien/Quotalis/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Windows 10 & 11, x64](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4.svg)
![Linux x64, optional download](https://img.shields.io/badge/Linux-x64%20optional%20download-FCC624.svg)
![.NET 10, WinUI 3](https://img.shields.io/badge/.NET%2010-WinUI%203-512BD4.svg)

<p align="center">
  <img src="docs/assets/hero.gif" alt="Quotalis in action (sample data): the notch, the compact capsule with Claude, Codex & Gemini, Gemini taking its turn, a Claude Code live activity, the usage view with Claude, Codex & Gemini, hovering & pinning a day in the usage graph, the usage strip, the Today slide, the GitHub page with every project coloured by where it stands, Usage & GitHub side by side & Git at rest" width="760">
</p>

<p align="center"><sub>Demo mode with invented data, rendered by the app itself (<code>--snapshot</code>). In the live app, the states morph with springs.</sub></p>

## What it is

AI coding agents burn through plan limits & tokens where you can't see them & the projects they work in drift out of sync while you're busy. Quotalis is a small native capsule that sits at the top of your Windows screen & keeps all of it in view:

- **How much is left** of your Claude, Codex & Gemini plans, measured by each service, with reset times.
- **What each tool used today**, in fresh tokens & as an estimated API equivalent in dollars.
- **Where every project stands**: branch, uncommitted files, commits to push or pull.

Hover it for a peek, click it (or press **Ctrl + Alt + C**) for the full view. It stays local: no account, no telemetry, no cloud.

**On Linux?** There's a status bar & terminal version: [jump to it](#quotalis-for-linux).

## The three AI tools

Each tool gets its own column in its own colour: **Claude** in orange, **Codex** in blue & **Gemini** in yellow.

| | Claude Code | Codex | Gemini (Google Antigravity) |
|---|---|---|---|
| **Tokens** | Claude Code's local transcripts | Codex's local rollout files | Antigravity's local transcripts |
| **Plan usage** | 5-hour & weekly windows from claude.ai | ChatGPT's shared Work/Codex allowance, every bucket | Current & weekly windows from Antigravity's CLI (`agy`) |
| **Sign-in, in Settings** | Sign in to claude.ai | Sign in with ChatGPT | **Sign in with Google** |
| **Refreshes** | A few seconds after each reply, every 2 minutes otherwise | After Codex activity, every 2 minutes otherwise | After each Antigravity turn, every 2 minutes otherwise |
| **Model shown** | "Opus 5.5 in quotalis" | "gpt-5-codex in api-gateway" | "Neon · High", following model switches |

For every tool, today's **fresh tokens** come with the full breakdown (input, cache write, output, cache read, processed) & the session count. Plan percentages are always **measured, never guessed**: until a tool's plan is read, its block says so instead of showing an estimate. Token counts work without any sign-in.

### Money & history

- **Estimated API equivalent** per tool for today, in bold green, at public list prices (adjustable in `pricing.json`).
- **Running totals in green:** today, this week, this month & lifetime, for all three tools together.
- **A 26-week usage graph** where each day takes the colour of the tool you used most. Hover a day for each tool's tokens & cost; click to keep it on screen.
- **Usage by hour** over the last 28 days, with Anthropic's peak hours shaded (adjustable), your peak-hour share & how fast Claude's 5-hour limit drains per dollar in & out of peak hours.
- **The usage strip:** turn on "Always display usage" & the island rests as a slim strip with plan usage, totals & the graph.

## Git: every project at a glance

- **The active project** is the session you open in the Claude app, switched the moment you click it, or else the one your latest Claude Code or Codex session works in. A session without a Git repository, such as a game mod or a new idea, shows under its own name. Worktrees count as their main project, so `.claude/worktrees/…` folders don't crowd the list.
- **Each project's name says where its latest version lives:** green is on public GitHub, blue on private GitHub, red has uncommitted changes, yellow is committed but not pushed, purple exists only on this PC.
- **Uncommitted changes in hot pink, "clean" in neon green**, with every changed file one click away (git's letter beside each path: M, A, D, R, U, ?). Routine churn (regenerated stats, line endings, generated files) is listed apart in grey & left out of the count.
- **Commits to push or pull**, the last commit, the total commit count & unmerged branches.
- **A project list that never runs out:** every project in the folders your AI sessions work in, in two columns, scrolling with the wheel. New projects in your projects folders are picked up on their own once they have a `.gitignore` & a first commit.
- **Your GitHub contributions** (the last 15 weeks) through the GitHub CLI's own sign-in, if you use it.

- **Split view:** the box with a line through it, beside the star, shows Usage & GitHub side by side.

Local, through Git for Windows. Only the contributions & whether a repository is public come from GitHub.

## The island

- **Compact, live activity & expanded** states with interruptible spring animations. The compact capsule reads like `Claude 376k · 68%`.
- **Favorites:** star a tool or Git & the capsule features it; several favorites take turns, with a **Today** slide that adds up every tool's tokens.
- **Live activity** when a Claude Code session starts, with the project's name.
- **App-aware auto-hide:** while Chrome, Edge, Firefox or any app you list is in front, the island retracts into a 5 px notch in the screen edge (or hides).
- **Camera & microphone dots** in every state, from Windows' own consent store.
- **Anywhere you want it:** six anchors or a free position on any monitor, per-monitor DPI, the global shortcut, a tray menu, Start with Windows & "keep the island open".
- **Updates itself:** Settings, About checks this repository's GitHub releases (daily if you like), verifies the installer's SHA-256 & installs on your click. No account needed.

Every module in detail: [docs/MODULES.md](docs/MODULES.md).

## Screenshots

| Claude, Codex & Gemini | The usage strip |
|---|---|
| <img src="docs/assets/usage-tooltip.png" alt="Usage view (sample data): Claude, Codex & Gemini plan usage & today's tokens, the green cost totals, the usage graph & a pinned day split by tool" width="400"> | <img src="docs/assets/usage-strip.png" alt="The usage strip (sample data): plan usage for Claude, Codex & Gemini, the green cost totals & the graph" width="400"> |
| **GitHub** | **The capsule** |
| <img src="docs/assets/expanded-git.png" alt="GitHub page (sample data): the active project with its uncommitted files, every other project in two columns coloured by where its latest version lives & the last 15 weeks of contributions" width="400"> | <img src="docs/assets/compact-featured-claude.png" alt="Compact capsule featuring Claude (sample data): today's fresh tokens & plan usage" width="400"><br><img src="docs/assets/compact-featured-gemini.png" alt="Compact capsule featuring Gemini (sample data): today's fresh tokens & plan usage" width="400"><br><img src="docs/assets/notch.png" alt="The notch in the screen edge" width="100"> |

**Split view:** Usage & GitHub side by side.

<p align="center"><img src="docs/assets/split-view.png" alt="Split view (sample data): the Usage page on the left & the GitHub page on the right, joined at a middle seam" width="820"></p>

<sub>All screenshots show demo data.</sub>

## Install

1. Download `Quotalis-Setup-<version>.exe` from the [latest release](https://github.com/soybean-alien/Quotalis/releases/latest).
2. Run it. It installs per user into `%LOCALAPPDATA%\Programs`, with no administrator rights & no separate .NET runtime.
3. Start **Quotalis** from the Start menu. It appears at the top center of your screen.

The installer isn't code-signed yet, so SmartScreen may ask you to confirm ("More info", then "Run anyway"). Each release also carries a portable zip: extract it completely & run `Quotalis.exe`. Later versions install from inside the app.

**Requirements:** Windows 11 x64 (tested); Windows 10 version 2004 or later is supported by the build but not yet tested. Optional, per feature:

| For | You need |
|---|---|
| Git module | [Git for Windows](https://git-scm.com/download/win) |
| GitHub contributions | The [GitHub CLI](https://cli.github.com/), signed in |
| ChatGPT plan usage | The Codex app or CLI |
| Gemini plan usage | Google Antigravity's CLI (`agy`) |

**Just looking?** Start **Quotalis (Demo)** from the Start menu or run `Quotalis.exe --demo`. Demo mode uses invented data only, never reads your usage or repositories & keeps its settings apart.

## Quick start

| Do this | And you get |
|---|---|
| Hover the capsule | A peek at the most relevant live information |
| Click it, or press **Ctrl + Alt + C** | The full island; Esc or a click elsewhere closes it |
| Click ☆ next to a tool's name | That tool is featured in the capsule |
| Drag the capsule | Move it; it snaps to the nearest anchor |
| Settings, Modules, **Claude plan usage** | Sign in to claude.ai for Claude's 5-hour & weekly usage |
| Settings, Modules, **ChatGPT plan usage** | Sign in with ChatGPT for the Work/Codex allowance |
| Settings, Modules, **Gemini plan usage** | Sign in with Google for Gemini's current & weekly usage |
| Settings, General, **Always display usage** | The island rests as the usage strip |
| Settings, Position, **Auto-hide in apps** | Choose which apps make the island step aside |

## Privacy

Quotalis is **local-first**: no account, no telemetry, no cloud sync & it never uploads your prompts or code.

- **Read locally:** Claude Code transcripts (`~/.claude/projects`), Codex rollout files (`~/.codex/sessions`) & Antigravity's transcripts (`~/.gemini/antigravity`). Only usage metadata is taken (token counts, costs, model, times, session ids, working folder); prompts, messages & code are never stored, shown or logged. To follow the session you have open, the GitHub page also reads the Claude app's window title & each session's name, folder & last-opened time.
- **Stored locally** in `%LOCALAPPDATA%\Quotalis` & `%USERPROFILE%\.quotalis`: a SQLite database of token counts & daily totals, settings & the last plan percentages. Logs hold events & error types, never content or amounts & are kept 7 days.
- **Sign-ins never pass through Quotalis:**
  - **claude.ai** keeps its cookies in a browser profile (`.quotalis\claude-signin`); Quotalis never reads their values.
  - **ChatGPT** is handled by the locally installed Codex in its own profile (`.quotalis\chatgpt-signin`).
  - **Google** belongs to Antigravity's CLI: Settings runs `agy login`, which opens Google's page in your browser & keeps the token itself. Quotalis only asks `agy` whether it's signed in & as whom.
  - The updater needs no sign-in; the GitHub contribution graph & the public or private check use the GitHub CLI's own.
- **Network:** only what you switch on: claude.ai's usage page, Codex's ChatGPT requests, `agy` asking Google for plan usage, the update check & the GitHub CLI. None of these readings sends a message to an AI model, so none counts against your limits.
- **Camera & microphone:** only "in use or not", from Windows' consent store; app names are never stored or shown.

Full details: [docs/PRIVACY.md](docs/PRIVACY.md) & [SECURITY.md](SECURITY.md).

## Settings

Everything applies immediately:

| Section | What's there |
|---|---|
| General | Start with Windows, always on top, launch hidden, keep the island open, always display usage, keyboard shortcut, Claude peak hours |
| Position | Monitor, anchor or custom position; auto-hide in apps (notch or hide, only when maximized, app list) |
| Modules | Each module on or off & its order; Claude, ChatGPT & Gemini plan usage sign-ins; Git repositories |
| Appearance | System or Dark for Settings (the island is always dark) |
| About | Version, updates, daily update check, data folder |

API prices & the exchange rate for the API equivalent live in `%USERPROFILE%\.quotalis\pricing.json` ([example](docs/PRIVACY.md)).

## Quotalis for Linux

A smaller edition for Arch & Hyprland ([Omarchy](https://omarchy.org)): usage numbers in your bar & a terminal screen, in your theme's colours. It has no island & no claude.ai sign-in & it has its own version numbers. It is still on its 0.1.2 feature set, so it shows **Hermes** where the Windows app now shows Gemini.

- **In your bar:** it joins Omarchy's bar (Waybar works too), where Claude, Codex, Hermes & today's cost take turns every 7 seconds. Hover for all of them at once.
- **One click away:** a small floating window with the full numbers, the Git page & the usage history.

<p align="center">
  <img src="docs/assets/linux-bar.gif" alt="Omarchy's bar (sample data, sped up): the Quotalis module takes turns showing Claude, Codex, Hermes & today's cost" width="630">
</p>

<p align="center">
  <img src="docs/assets/linux-desktop.png" alt="Quotalis for Linux on Omarchy (sample data): the module on the bar & the floating window with Claude, Codex & Hermes usage" width="760">
</p>

<p align="center"><sub>Sample data, on Omarchy 4.0.6.</sub></p>

1. Download [`quotalis-0.1.2-linux-x64.tar.gz`](https://github.com/soybean-alien/Quotalis/releases/download/v0.10.2/quotalis-0.1.2-linux-x64.tar.gz) (x64, no .NET needed).
2. Install it:

   ```bash
   tar xzf quotalis-0.1.2-linux-x64.tar.gz
   cd quotalis-0.1.2-linux-x64
   ./install.sh
   ```

3. Run `quotalis`, or click its module in the bar. `quotalis setup --remove` undoes the install.

**Tested so far:** Omarchy 4.0.6 in a virtual machine with made-up usage, not yet with real Claude Code or Codex use on Linux. More in [its own README](linux/README.md) & [changelog](linux/CHANGELOG.md).

## How it works

```mermaid
flowchart LR
    subgraph Sources
        L["Claude Code, Codex and<br/>Antigravity logs"]
        A["claude.ai, ChatGPT, agy<br/>(plan readings)"]
        G["git, GitHub CLI"]
        W["WinEvents, registry"]
    end
    L & A & G & W --> P["Providers and readers<br/>(event-driven, scheduled)"]
    P --> S["State<br/>(Quotalis.Core, tested)"]
    S --> V["View models"]
    V --> UI["WinUI 3 island<br/>(composition morph)"]
    S --> DB[("SQLite<br/>usage history")]
```

Data flows one way. `Quotalis.Core` holds all the logic without UI (log parsers, aggregation, pricing, the island's state machine, the auto-hide policy) & is covered by unit tests; the WinUI app adds views, windowing & Windows integration. A module that is off runs no watchers, timers or processes. Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) & [docs/PERFORMANCE.md](docs/PERFORMANCE.md).

**Built with:** C# & .NET 10 · WinUI 3 & Windows App SDK 2.7 · WebView2 · SQLite (Microsoft.Data.Sqlite) · xUnit v3 · Inno Setup

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) & Git; Visual Studio is optional.

```powershell
git clone https://github.com/soybean-alien/Quotalis.git
cd Quotalis
dotnet test --project tests/Quotalis.Tests   # build and run the tests
.\run.cmd -Demo                              # start with demo data (.\run.cmd for your real data)
```

A release build (tests, self-contained publish, portable zip & installer, which needs [Inno Setup 6](https://jrsoftware.org/isinfo.php)), then a check that nothing personal is in it:

```powershell
powershell -ExecutionPolicy Bypass -File tools/build-release.ps1
powershell -ExecutionPolicy Bypass -File tools/privacy-scan.ps1 artifacts/publish/win-x64 artifacts/Quotalis-<version>-win-x64-portable.zip
```

Snapshots, the README media & releasing: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) & [docs/RELEASING.md](docs/RELEASING.md). The Linux edition builds from [linux/](linux/README.md).

## Accessibility

- Fully usable from the keyboard: the shortcut opens the island with focus, Tab & the arrow keys move through it, Esc closes it & returns focus where it was.
- Respects Windows' "Animation effects" setting.
- Per-monitor DPI aware, including dragging between monitors with different scaling.
- Controls carry accessible names; a full Narrator pass is still to come.

## Known limitations

- **Plan usage needs a one-time sign-in** per tool (claude.ai, ChatGPT through Codex, Google through `agy`); token counts work either way. claude.ai's usage address isn't a public API: if it changes, Quotalis says "unknown format" instead of showing a wrong number.
- The installer isn't **code-signed** yet & only **x64** is built & tested.
- More in [docs/STATUS.md](docs/STATUS.md).

## Roadmap

- Code signing & a winget package
- More for the Git tab
- More AI tools through the provider interface
- A layout per display & ARM64 builds

No dates; priorities follow feedback.

## Declaration of GenAI usage

All ideas and decisions steered by soybean_alien in cooperation with:

### Claude Opus 5.5

- **Plan limits:** Claude & Codex plan bars, the claude.ai sign-in & banked resets
- **Costs:** API prices, plus week, month & lifetime totals
- **Usage graph:** days colored by tool, pinned days, usage by hour & peak hours
- **Capsule:** the Today slide, the rotation & the usage strip
- **Gemini:** its column, live plan usage, prices & the Google sign-in
- **Git:** the list of every project, uncommitted files, contribution graph & routine-changes filter
- **Updates:** the in-app updater, release scripts & privacy scan
- **Linux:** Quotalis for Linux
- **Branding:** the rename to Quotalis, icon, banner, language panel & README pictures
- **Upkeep:** bug fixes, tests & library updates
- **Since removed:** the Hermes column & Nous wallet

### Claude Opus 5.6

- **GitHub page:** project colors, two columns, split view & following the session open in Claude
- **Capsule:** Gemini in the combined usage line
- **Costs:** the daily total, plus prices for Opus 5.6, Fable 5.2 & Sonnet 5.6
- **README:** the opening line, comparison table, green title, newest pictures & this declaration

### Claude Fable 5.2

- **Codex logs:** keeping each session's reasoning effort
- **Release:** building & publishing 0.8.1

### Sol 6.2 (Codex)

- **Plan limits:** the ChatGPT sign-in & plan usage card
- **Costs:** automatic OpenAI list prices
- **Cleanup:** retiring the old Codex hook

### GPT-6 Luna (Codex)

- **Branding:** a white design direction, on paper only

### Gemini 4 Neon (Antigravity)

- **Research:** where Antigravity keeps its plan usage, which the Gemini percentages are built on

## License

- Licensed under the **MIT License** (see [LICENSE](LICENSE)).
- Third-party components keep their own licenses: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
- Built on [.NET 10](https://github.com/dotnet/runtime) & [WinUI 3 / Windows App SDK](https://github.com/microsoft/WindowsAppSDK).
- Claude is a trademark of Anthropic, Codex & ChatGPT of OpenAI, Gemini & Antigravity of Google & GitHub of GitHub, Inc. Quotalis is an unofficial project & isn't affiliated with or endorsed by any of them. Claude Code, Codex, Gemini & GitHub are shown with the Claude, OpenAI, Google Gemini & GitHub marks (from Simple Icons, CC0).
- The design follows an [Apple design analysis](docs/design/apple-design-analysis.md), the [Taste Skill](https://github.com/Leonxlnx/taste-skill) & the [Vercel Web Interface Guidelines](https://github.com/vercel-labs/web-interface-guidelines).
