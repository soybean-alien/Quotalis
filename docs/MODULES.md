# Modules

What each module shows, where its data comes from and how it behaves. The [README](../README.md) has the overview; [ARCHITECTURE.md](ARCHITECTURE.md) explains how the modules are built.

## The island

- **Three states.**
  - The **compact** capsule shows what matters right now.
  - A **live activity** (medium state) appears for AI events (a Claude Code session starting), or while you hover.
  - The **expanded** island opens on click.
- **Spring motion from the anchor.** The capsule morphs on the GPU compositor and grows away from the edge it rests on. Every animation can be interrupted and respects Windows "Animation effects".
- **Your module, in the capsule.** Star any tab in the expanded island (the star sits next to Settings, in the same place on every tab; on Usage it stands for the enabled AI tools) and the compact island features it: "Claude 376k · 68%", "Gemini 412k · 34%", or the repository and its changes. Several favorites take turns every 7 seconds; without favorites the module you opened last is shown, and hovering or opening the island shows that module too (never a fixed default). Ticking values keep their width ("376k" and "1.12M" take the same room), so the capsule does not jitter; long text ends in an ellipsis.
- **Camera and microphone.** While any app uses the microphone or the camera, a small orange microphone or green camera mark appears in the compact capsule, the live activity and the expanded island; in the notch it is only a tiny orange or green dot, and the notch keeps its size. It is a global signal, not a module, and never opens the island.
- **Hover that behaves.** A peek opens after a short, deliberate hover (about 280 ms). Hover is judged against the visible capsule, so it never sticks. A capsule that just grew under a resting mouse does not take your next click, and any click outside the expanded island closes it.
- **Auto-hide in apps.** A top-center island covers tabs and title bars. While an app you list is in front (Chrome, Edge and Firefox by default, or any app you add), the island retracts into a small notch in the screen edge (48 × 5 px). Hover it for 450 ms or click it to open. Choose per app, hide completely instead, or retract only while the app is maximized. This works the same whatever the island shows (Claude, Codex, Gemini, Git, or the open island). It reacts at once, also when you switch apps quickly: the app that is in front last always decides, and module updates (usage, wallet, Git) never bring the island back out. While a camera or microphone is in use, "hide completely" keeps the notch instead (same size) so its dot stays visible.
- **Anywhere you want it.** It sits at Top Center by default. There are five more anchors, or you can drag it anywhere; near an anchor it snaps into place. Drag it onto another monitor, also one with a different scale; the point you hold stays under the cursor. The monitor, anchor and offset are saved. The monitor is recognized by its hardware id, so the island returns to the right display after docking or reconnecting, and it falls back to the primary monitor while that display is disconnected.
- **Out of the way.** The window region follows the capsule, leaving the rest of the desktop clickable. Hovering or dragging does not activate the island. It steps aside while a fullscreen app is on its own monitor; one on another monitor does not move it.
- **Keyboard.** **Ctrl + Alt + C** opens or closes the island from anywhere; four other combinations are available if another app already uses it. Esc closes the island, and focus returns to where you were. Tab and the arrow keys move through the expanded view.
- **Tray and autostart.** The notification-area menu offers Show, Hide, Settings and Quit. Start with Windows is a native per-user setting, with no scripts.

<p align="center">
  <img src="assets/compact-featured-claude.png" alt="Compact island featuring Claude: today's fresh tokens and plan usage" width="440">
  <br>
  <img src="assets/notch.png" alt="The notch: a small dark tab in the top screen edge" width="120">
</p>

## The modules

Eleven modules, each of which can be turned off or reordered in Settings (Claude, Codex and Gemini share the Usage tab). The expanded island shows them as icon tabs, in your order, with the selected module's name beside them. A turned-off module does no work at all: no watchers, timers or processes.

Every module has the same four honest states: working; **empty** (nothing to show yet, with what to do about it); **unavailable** (a prerequisite is missing, such as Git for Windows); and **error** (reading failed, with a retry). The rest of the island always keeps working.

### Claude Code and Codex

Quotalis reads usage metadata from Claude Code's local transcripts (`~/.claude/projects`, or `CLAUDE_CONFIG_DIR`) and Codex rollout files (`~/.codex/sessions`, or `CODEX_HOME`).

Tokens are counted the way the providers bill them:

| Metric | Meaning |
|---|---|
| **Input** | New, uncached input |
| **Cache write** | Input written to the prompt cache |
| **Output** | Generated tokens |
| **Cache read** | Context re-read from the cache on every turn |
| **Fresh** | Input + cache write + output: the work of the day |
| **Processed** | Fresh + cache read: everything the model processed |

Each provider shows its **plan usage** first, when it is known:

- **Claude:** the current (5-hour) and weekly (7-day) windows with their reset times, read from claude.ai the way its own Usage page reads them. Sign in once in Settings, Modules, "Claude plan usage", on claude.ai's own page in a small window. Quotalis then reads a few seconds after Claude Code writes a reply (at most every 15 seconds while it keeps writing) and every 2 minutes otherwise, backing off when claude.ai can't be reached. These requests send no messages, so they never count against your limits. Your sign-in stays on this PC; Quotalis keeps only the two percentages and reset times. An expired sign-in or an answer in an unknown format shows no percentage and says why, never a guessed number.
- **Claude Code terminal sessions (optional):** Connect the terminal status line in the same card and Claude Code also hands over the two windows after every reply in a terminal session. Quotalis shows nothing in the terminal and leaves an existing status line of yours alone. The Claude Stop hook of versions before 0.5.14, which had Claude read its usage card and cost model calls, is gone; the installer removes its entries.
- **ChatGPT / Codex:** sign in once from Settings, Modules, "ChatGPT plan usage" using the locally installed Codex app or CLI. Quotalis asks Codex for its account rate limits every 2 minutes and after Codex activity. The card lists the shared Work/Codex allowance and every additional limit bucket the account service returns, with five-hour and weekly reset times where supplied. Codex keeps credentials in a separate local profile; usage reads send no AI requests. The Codex module uses this shared allowance when connected and its own rollout records otherwise. An optional Codex Stop hook, `Quotalis.exe --quotalis-codex-stop-hook` in `~/.codex/hooks.json`, has Codex end replies in sessions over 2 minutes old with that session's exact numbers, such as `🔵 Usage: Codex 5h 18% · wk 41%`.
- A **Current / Weekly** switch picks the window. Without data the block says "Unavailable" and why. Percentages are never computed from token counts.

Below it, **Today on this PC** keeps the full local breakdown. The compact island shows today's **fresh** tokens and the plan percentage when known ("Claude 1.12M · 72%", or "Claude 1.12M tokens"); the estimated API equivalent appears only in the expanded view. The expanded view shows the full breakdown, and a tooltip on the figure lists every exact count. Hovering a day in the usage graph shows its date, fresh tokens per tool on one scale (Claude, Codex and Gemini), sessions and API equivalent below the graph; a click pins that day until the island closes.

Above the graph, **cost totals** in green add up the estimated API equivalent of Claude, Codex and Gemini for today, this week, this month and every stored day. Below it, **usage by hour** (the last 28 days) shades Anthropic's peak hours (weekdays, US Eastern time, adjustable in Settings, General), shows your share of usage in them, and compares how fast Claude's 5-hour limit drains per dollar in and out of peak hours once enough plan readings are collected. **Always display usage** (Settings, General) keeps the island as a slim usage strip: plan usage, the Hermes wallet, the gold totals and the graph.

<p align="center">
  <img src="assets/usage-tooltip.png" alt="The Usage tab (sample data): Claude, Codex and Hermes, the gold totals, the graph and a pinned day split by tool" width="560">
</p>
 Cache reads repeat the whole conversation context on every turn, so in long agent sessions they are often 80–90 % of processed tokens; counting them as "usage" made earlier numbers look inflated. The usage graph is shaded by fresh tokens too.

The **estimated API equivalent today** in US dollars prices every category at public list prices, including cache writes (1.25× or 2× input) and cache reads (0.1× input unless listed). If you use a subscription, it is not what you pay. Models without a known list price are reported as "partly priced" instead of being guessed. Codex also shows its latest primary rate-limit usage (usually a 5-hour window), with a live activity at 50, 75 and 90 %.

### Gemini

Google Antigravity gets the third, yellow column of the Usage tab, the same size as Claude's and Codex's.

- **Tokens, from Antigravity's own transcripts** (`~/.gemini/antigravity/brain/<conversation>/.system_generated/logs/transcript.jsonl`, read-only): today's fresh tokens with the full breakdown, sessions and the estimated API equivalent at Google's list prices.
- **The model and its effort level** ("Neon · High", "Hydrogen · Medium"), which follows model switches inside a conversation. Claude models run through Antigravity count here too, under their own names.
- **Plan usage** (current and weekly, with reset times) from Antigravity's own CLI, `agy usage --json`, at start, every 2 minutes and a few seconds after each turn. Without `agy`, signed in, the block says so; percentages are never computed from token counts.
- **Sign in with Google** in Settings, Modules, "Gemini plan usage": starts `agy login` (Google's page in your browser), then shows the signed-in account with Refresh now and Sign out (`agy logout`). The sign-in and its token belong to `agy`.
- Gemini's tokens join the usage graph, the day readout and the heatmap in yellow, and its money joins the cost totals.

### Git

<p align="center">
  <img src="assets/expanded-git.png" alt="GitHub page (sample data): the active project, every other project in two columns coloured by status, and the last 15 weeks of contributions" width="480">
</p>

The repository of the session open in the Claude app, switching the moment you click another one, or of your latest Claude Code or Codex work when that app isn't in front, plus any you add in Settings (a session whose folder has no repository shows under its own name, with "No Git" and its folder, until it gets one; if a followed project has the session's name, that project shows instead): branch, uncommitted changes (staged, modified, new), commits to push or pull, and the last commit. Every other project is one click away, in two columns that scroll with the wheel. Quotalis never searches your whole disk: it walks up from a session's folder to find its repository, and looks once at the folders directly beside that repository for other projects (a `.gitignore` and a commit).

A project's name is green when its latest version is on public GitHub, blue on private GitHub, red with uncommitted changes, yellow when committed but not pushed, purple without any remote, and white when it is pushed but GitHub can't say whether it is public. Below the list, the last 15 weeks of your GitHub contributions. The box with a line through it, beside the star, shows Usage and GitHub side by side.

Git runs only when you open the panel or when you commit, check out or fetch.

## Settings

<p align="center">
  <img src="assets/settings-modules.png" alt="Settings, Modules section with every module, its order and its switch" width="720">
  <img src="assets/settings-auto-hide.png" alt="Settings, Auto-hide in apps with Chrome, Edge and Firefox and buttons to add apps" width="720">
</p>

| Section | Settings |
|---|---|
| General | Start with Windows, always on top, launch hidden, keep the island open, always display usage, keyboard shortcut, Claude peak hours; Quit Quotalis (ends the app, its tray icon and all background work) |
| Position | Monitor, anchor, custom position; Auto-hide in apps (on or off, notch or hide, only when maximized, an app list with icons and Add application or Browse) |
| Modules | Every module on or off and in which order; Claude plan usage; ChatGPT plan usage; Git repositories |
| Appearance | System or Dark (the island itself is always dark) |

Changes apply immediately.

## Using it

| Action | Result |
|---|---|
| Hover the capsule | A peek at the most relevant live information |
| Click | Opens the expanded island |
| Ctrl + Alt + C | Opens or closes the island from anywhere |
| Esc, or click elsewhere | Closes the expanded island |
| Drag | Moves the island; it snaps to the nearest anchor when close |
| Tray icon | Opens the island with keyboard focus; right-click for the menu |
| `--settings=modules` | On a fresh launch, opens Settings at a section (`general`, `position`, `modules`, `appearance`, `about`) |
