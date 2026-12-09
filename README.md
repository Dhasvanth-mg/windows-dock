# Windows Dock

Windows Dock styles Explorer's taskbar in place on Windows 11 x64, build 26200 or newer. Native attachment and layout have been verified on builds 26200 and 26300. It centers the native app list, tray, and clock on one frosted glass surface. The Windows Dock button opens Dashboard and the adjoining row of four animated slots shows live coding chat states. Native app switching, jump lists, window previews, Start, notifications, and Quick Settings remain Explorer features.

## Run the native dock

Keep the contents of the native publish directory together and run NativeTaskbar.exe. Click or pull up on the silver-and-amber Windows Dock icon to open Dashboard. Click the icon again to close Dashboard. Use the Windows Dock notification-area menu, the dashboard's Settings page, or `--restore <controller PID>` to restore the normal appearance.

Click outside the open dock panels to hide them. Return within forty seconds to keep the same page, coding pane, draft or game view. After forty seconds the main dashboard opens on Today. Hiding preserves panel locks and background jobs. Dropdowns and owned file dialogs remain usable, and an active drag finishes before the dock hides. Explicit Close buttons retain their normal behavior.

Swipe sideways with two fingers over Dashboard to switch one tab at a time. Click the **Widgets** tab or scroll up with two fingers at the top of a Dashboard page to open Widgets in the same window. The pinned widget and favorites appear above the catalog.

At the bottom of Coding chats and Assistants, click a section or drag the handle sideways to switch. A horizontal scroll over that handle also switches sections. Drag down to close the panel. On a tool or conversation with a Back button, drag the handle right to go back.

Use one taskbar appearance module at a time. Standard startup waits for the modified taskbar and retries the connection if Explorer is still starting or another module owns the appearance. After an Explorer restart, Windows Dock starts a fresh controller. Panels open above the taskbar. Windows Dock holds auto-hide off while a panel is open and restores the previous setting when the panel closes.

If Explorer rejects the visual-tree subscription, the controller attempts to recover the existing primary XAML root and retries the full appearance connection. It leaves native app buttons unobstructed while waiting. It does not mount a second controls panel over the standard taskbar. A stale Explorer session may need an Explorer restart before the full appearance can attach again.

For a live layout check, run `NativeTaskbar.exe --inspect <controller PID>`. It reports native item counts, clipping, overlapping regions and layout bounds as JSON. Exit code 0 indicates a full native attachment with no detected clipping or overlap, 2 indicates layout problems, and 1 indicates unavailable inspection or an attachment error. The check runs only when requested and does not record app titles.

The dashboard opens on demand and exits about 20 seconds after hiding once its jobs have finished. A smaller background process keeps coding chat status and active focus timers current. Dashboard tabs and popups keep their size while content changes and scrolls. Use **Start at sign-in** in Dashboard to start the native controller automatically.

The dashboard includes media sessions and volume, a calendar, local reminders, a focus timer, system statistics, a file shelf, a wallpaper picker, and weather. **Controls** toggles Wi-Fi and Bluetooth when Windows grants radio access. Use the network and Bluetooth device links to choose a network or pair a device. Weather remembers your chosen city or rounded Windows location and has a °F/°C switch. Forecasts use Open-Meteo. In the Audio tab, the lyrics button sends track metadata to LRCLIB to look up line-synced lyrics.

## Use with Hitodama

With Windows Dock's native styling stopped, run `NativeTaskbar.exe --tray` to keep the dashboard and coding chats available while Hitodama styles the taskbar. For a normal Windows taskbar pin in this mode, create a shortcut to `WindowsDock.exe --open` and pin it through Windows. That command opens Dashboard and starts the companion controller if needed. **Ctrl+Alt+D** opens Coding chats in either mode.

In either mode, **Ctrl+Alt+A** or **Open assistant** in the tray menu opens the four-character picker. Use keys **1 to 4** to open a character, or search for their name with **Ctrl+K**. On battery, the controller sends Windows notifications at 25%, 20%, 15%, 10%, and 5%. Reconnecting power resets the alert sequence.

To switch back to Windows Dock's taskbar styling, exit tray mode from its icon, turn off Hitodama's taskbar appearance, and launch `NativeTaskbar.exe` without arguments. Hitodama's assistant can run in either mode.

## Coding chats

The four faces in the taskbar row animate as chats work, finish, or need attention. A new completion briefly lights the taskbar rim and the open dock panel. Click a face to open **Coding chats**, or use **Chats** in Dashboard. Search or filter the conversations on the left. The right pane holds replies, approvals, slot assignment, and usage. **Jobs**, **Activity**, and **Setup** use that same pane. **Agent slot** pins a chat, follows the latest matching chat in a project, or restores automatic selection. The grid reads local desktop metadata and turn events, so cloud-only chats may be missing. Motion follows the Windows animation preference.

Under **Connections and defaults**, enable the provider hooks for live updates. Turn on **Allow or deny individual requests here** before enabling the hooks if you want the dock to handle one-time tool approvals. Codex requires you to review the new hooks in **Settings → Hooks**. Start or resume a Claude Code session for the new settings to take effect. Each supported request shows its tool, working directory, and arguments. After 30 seconds the dock yields to the provider's own approval flow. The dock stores status metadata locally and removes the approval payload when the request ends.

**Save defaults** updates the provider's user configuration and creates a backup. These are defaults for new sessions when the provider loads its settings. Existing chats can have their own model and thinking overrides. Use **Remove dock hooks** to remove this integration from a provider.

**Summarize reply** sends the latest completed local reply to the saved provider and model in one click. The result appears alongside the conversation list. Use **Original reply** to return to the source or **Source & provider** to edit it, change providers, or paste a reply when a transcript is unavailable. Codex and Claude Code use their installed Windows CLI and saved sign-in. Leave the model blank to use the CLI's default. Gemini and Groq accept a key from the editor, `GEMINI_API_KEY`, or `GROQ_API_KEY`. Keys entered in the editor are saved after a successful request using Windows account encryption. Use **Forget saved key** to remove a saved key.

Reply and notification summaries remember the last selected provider and each provider's model across dock restarts. Clear the model field to restore the selected provider's default.

CLI summaries run in a temporary directory with model tools disabled and session history off. They use the selected CLI's account and usage limits. Sign in to the CLI before choosing it in the dock.

**Usage** shows the selected chat's recorded token counts, Codex account usage and quota reset times, and Claude Desktop's last cached plan percentages. The Claude usage page opens from the panel for reset times that aren't in its local cache.

## Assistant conversations

Open an assistant to search previous Windows Dock conversations or start a new one. The provider and model are selected from one menu inside the message box. Use the attachment button, drop in a file, or paste a screenshot to preview it before sending. Text and Word documents can be used with any assistant provider. PDF, PNG, and JPEG uploads require an eligible ChatGPT plan, Claude API, or Gemini model. If the last message is unanswered, **Retry reply** resends it with its original attachments.

Use **Organize this chat** in the header to rename, group, or pin it. The controls on individual messages branch the conversation, edit a prompt in a branch, or regenerate a reply in a branch. Assistant memory in the sidebar is editable for each character and is included when that character sends a message. Direct API providers and Ollama show text as it arrives. **Usage-limit fallback** in the model menu can send the same request to Gemini or Grok using your configured key when the primary provider reports a usage limit.

Choose **Chat storage folder** in the sidebar to put the chat library under a folder you select. Windows Dock copies past chats, attachment copies, and exports into the new library. Each conversation has its own transcript, attachments, and files. The folder icon in the conversation header opens its output files. Named text and code files are saved automatically when **Auto-save named files** is enabled. The controls beside replies let you save a Markdown copy or individual code blocks.

Choose **Skills** below an assistant's message box to create a reusable workflow, edit its instructions and choose which agents can use it. **Draft with** prepares a request for the current agent to write the skill, and **Use in chat** inserts `$skill-name` into the draft. You can also ask any assistant to create a skill directly. Every agent has a built-in skill creator. Saving an agent's proposal uses the existing change review, and the complete instructions and assignments are shown before saving. Skills are stored by the dock and can be exported as a portable `SKILL.md`.

Assigned skill descriptions are available to the assistant, while their instructions are loaded only when needed. Skills do not enable tools or change their permissions. Background coding jobs include explicitly named `$skills` assigned to Bolt. External coding clients can list or read coding skills with the **dock_skills** MCP tool and propose changes through **dock_action**. Point the client's `WindowsDock.exe --dock-mcp` command to the updated release and reconnect to discover the new tools. Already running external MCP servers are left intact during deployment.

## Widgets

Choose **Widgets** from the dashboard or the compact Coding chats panel. Pick one live widget from the **Pinned** menu, then star up to four other widgets for compact shortcuts below it and on Overview. If you pin a favorite, the previous pinned widget takes its shortcut slot. Press **Ctrl+K** in any dock panel to search open windows, chats, widgets, apps, workspaces, and settings. Type `window:` to limit the search to open windows on your current desktop. Use **↑** and **↓** to select a result, **Enter** to open it, and **Esc** to close the popup.

Right-click a favorite and select **Move earlier** or **Move later** to change its position in Widgets and Today. Use the two icons beside **Favorites** to export or import the pinned widget and favorite order as a JSON profile.

- **Audio switchboard** changes the default output and offers per-app volume and output routing across connected devices. Each mixer row shows the device hosting the audio session. If the app keeps an open stream on an older device, the mixer shows the saved route and prompts you to resume playback or reload the player. Windows routes at the app level.
- **Audio presets** saves the default output, master volume, and available per-app levels and mute states. Reapply a preset after an absent app opens an audio session.
- **AirPods** adds battery and wear status, listening modes, press controls, hearing features, microphone models, device monitoring, a mixer and global shortcuts using a headless WPods backend. Open **AirPods > Setup** for its one-time Bluetooth bridge installation. Background monitoring is opt-in and the worker stops when unused. See the [feature map and hardware requirements](docs/airpods-features.md).
- **Activity inbox** keeps the last three days of observed chat replies, approval requests, and limits. Open it from **Activity** in Coding chats or from Widgets. Mark all read saves your position.
- **Meetings** reads a local `.ics` export and offers Join and Copy link for supported meeting providers. Create, edit, delete, and export events in the local calendar. Local events appear on Today and in Fern’s planner lookup.
- **Clipboard history** records supported text, image and copied-file content even while Dashboard is closed. Browse, search, pin, restore and export items. The inline **Raw formats** view shows retained text or bytes and lists formats that remain owned by their source app. Pause recording with **Record history**. Up to 100 unpinned recent items and 128 MB are retained, with a 32 MB item limit. Pinned and shelf items are kept when recent history is cleared.
- **Document shelf**, also available from Desk, keeps its own copies of imported documents and clipboard items. Preview images and PDF/text content, edit names and tags, copy, open, drag out or save original files elsewhere. Removing an original file does not remove its shelf copy. Clipboard and shelf data is encrypted locally using a key protected by the Windows user account. Source clipboard-history exclusions are respected. Selecting text in a PDF copies text; copy or import the actual PDF to retain the document.
- **GitHub checks** reads your PRs, review requests, and recent Actions runs through the signed-in GitHub CLI. Enter a repository as `owner/repo`.
- **Workspaces** reopen a folder, explicit website URLs and local files, and the windows you chose to capture. Use **Choose open windows** in a workspace to capture specific windows, tile them side by side, stacked, or in a grid, and undo a tiling change. Existing windows with different titles are left in place during restore. Add browser URLs and documents you want reopened to the workspace.
- **Downloads** shows recent files and partial browser downloads from the Downloads folder, alongside Windows background transfers. Browser progress is limited to what the partial files expose.
- **Focus timer** runs locally. **Windows Focus** opens the system controls for a focus session with Do Not Disturb.
- **Notifications** reads recent Windows alerts when access is allowed. Select alerts and review the draft before sending it to any of the four summary providers.
- **Assistant** opens the four-character picker. Choose **ChatGPT plan** and continue in your browser to authorize eligible plan usage. **Claude API** uses a Claude Console key. Gemini, Grok, and Groq use their own API keys. Configure them in the panel or with `ANTHROPIC_API_KEY`, `GEMINI_API_KEY`, `XAI_API_KEY`, or `GROQ_API_KEY`. On a usage error, you can switch to Gemini or Grok and resend the draft. Each send shares the current character's recent conversation with the selected provider.
- **Assistant jobs** shows running tasks and saved results. Open a job to cancel it, copy its result, or save it as Markdown.
- **Voice memos** records and imports WAV files, plays them back, and searches saved transcripts. An optional transcription request sends the selected memo to Groq after you confirm. You can review the transcript and use it as an Orbit draft.
- **File library** accepts files you pick or drop into the widget. It stores a private copy and tokenized search index in one Windows Dock database. Search names, supported document text, or image text and visual tags. Open a result for an in-dock preview or to remove it. Uploads stay on the device and the library is excluded from assistant and MCP access. Earlier folder indexes do not appear in the library.
- **Calculator** and global Search accept expressions such as `56 KB to MB`, `100 Mbps to MB/s`, `5'11" to cm`, `1 g/cm³ to kg/m³`, and `30 mpg to L/100 km`. They use decimal prefixes for kB and MB and binary prefixes for KiB and MiB. Uppercase B denotes bytes and lowercase b denotes bits. Enter copies the result, and Search can open the same expression in Calculator. [NIST binary prefixes](https://pml.nist.gov/cuu/Units/binary.html)

File Library accepts uploads up to 32 MB each. Document extraction indexes up to 300 PDF pages, 24 worksheets, or 250,000 extracted characters. Images use the Windows OCR languages installed on the device and a bundled model for common object tags. The database encrypts filenames, contents, and analysis at rest and stores keyed hashes for search terms. Windows protects the key under the signed-in account. Software running as that account has access to the Windows decryption API.

### Deskspace

Open **Desk → Deskspace** or find it in Widgets. Each named space keeps selected Windows windows, HTTPS links, sticky notes, and voice memos together. Restore reopens saved links and places matching windows. Sticky notes and voice memos are linked to their existing entries.

- **People networks** link contacts with named relationships. Use the directory to save an email address, phone number, website, notes, and a chosen or pasted photo. Each network can also keep its own notes about a contact.
- **Project canvases** hold sketch strokes, sticky notes, text boxes, shapes, stickers, images, charts, tables, and connectors. Paste a copied image, plain text, or spreadsheet cells. Select an item to recolor it, resize it from its corner, or connect it to another item. Scroll to zoom and right-drag to pan.

Open **Project canvases** directly from Desk, Widgets, or Search to use a board on its own. Shift-click or drag across empty space to select several items. The selection controls offer grouping, alignment, duplication, locking, framing, and fit selection. Frames carry their contents when moved. Click the minimap to move around the board. **Ctrl+A** selects everything, **Ctrl+D** duplicates the selection, **Ctrl+G** groups it, and **Ctrl+Z/Ctrl+Y** undo and redo. History is saved with the board.

Choose **Agents** in the canvas sidebar to chat beside the board. Switch between Orbit, Lark, Fern and Bolt without losing drafts. Each board keeps its own saved conversations, with the existing file attachments and provider/model menu. Messages include the current board revision and selection. Review proposed changes in the chat, then apply them directly to the board. They remain undoable and preserve locked items. **Properties** returns to the selection inspector. **Apply and continue** asks for the next step after applying a review and leaves any existing unsent draft intact.

**Screen access**, beneath an assistant's message box, defaults to **AI mode**. Choose an app and enable access once. The agent can then read, act and check its work through the requested task without approving each step. Access follows dialogs owned by the shared window in the same process and returns to the original window when they close. Other windows require their own selection. Access stays on until stopped by default. You can choose a fifteen-minute grant or turn AI mode off to review each step. These preferences are remembered, while grants are never saved across app restarts.

**Keep chat visible beside the app** opens the same chat in a movable panel and temporarily places the shared app beside it. The chat stays visible while that app has focus. Send updates from its message box while the agent works. An unsent update holds further input while you type, and submitted updates take priority over a pending action. **Pause** stops the current run without revoking access. **Continue task** resumes from current state. **Stop access**, closing the AI chat, or **Ctrl+Alt+Pause** cancels further access. The prior app layout is restored if you have not changed it yourself. Closing Dashboard also closes the AI chat.

Reads provide accessible controls, values, focus and toggle states and, with ChatGPT plan, Claude API or Gemini, a window image. Other providers receive control text. Agents can activate controls, edit text, click, drag, scroll and use app keyboard input. Pointer and keyboard actions bring the selected app forward and stop if it loses focus. Other dock changes keep their existing review. Automatic runs pause after repeated app errors or an extended run rather than retrying indefinitely. Only recent screen context and the current image are retained during a run. No capture or polling runs while screen access is off.

Some protected or accelerated windows cannot provide a usable image or accessibility tree, and Windows can block input to apps running with different privileges. A stalled app can time out. Stopping access prevents further actions but cannot undo an app action already accepted. Screen sharing is available in native assistant chats, including canvas chats. Background coding jobs keep their existing workspace boundary, and external MCP clients do not inherit screen access.

Double-click a note, shape or text box, or press **F2**, to edit its text directly on the canvas. **Ctrl+Enter** saves, **Esc** cancels, and clicking away saves. **N** adds a note and **T** adds text. Hold **Space**, use the **H** hand tool, middle-drag or right-drag to pan. **V** returns to selection, and arrow keys move selected items by one pixel, or ten with **Shift**. **Ctrl+F** searches text and shape types on the current board and jumps to a matching item.

Select an idea and press **Tab** to create a connected child, or **Enter** to create a sibling sharing its parent. The new idea opens for editing. **Tab** while editing saves the text and starts the next child. **Ctrl+C/Ctrl+X/Ctrl+V** copy, cut and paste selections between canvases in this dock, preserving groups, frames, pictures and internal connectors with new item identities. Locked items must be unlocked before cutting. External pictures, text and spreadsheet cells still paste normally.

The canvas files button exports PNG, PDF, and an editable `.dockboard` backup containing its pictures. Import a backup from the canvas shelf, or restore a recent version from the files panel. **Agent task** opens an editable brief containing selected notes. Completed jobs can add their result to the original board. A resulting note links back to its source job.

All assistant characters can discover and read canvas boards, create a standalone board, and propose changes to text, shapes, connectors, colors and layout. They can move, delete, group and align items in one reviewed batch. A batch applies as one undo step, and a proposal based on an older board revision is rejected. Locked items and locked connections are protected. External coding clients use **dock_canvases** to read boards and **dock_action** with **canvas_edit** or **canvas_create** for proposals. Open boards refresh after accepted changes. An unsent inline text edit is retained if the same item changes elsewhere, with a conflict message before any overwrite.

**Projects** in Desk and Widgets links repositories, canvases, contacts, notes, recordings, reminders, and saved window layouts. The links open the original items. Boards can remain standalone and can be linked to several projects.

### Play

**Play** remembers the last selected game, starting with the casino lobby. Illustrated tables lead to blackjack, both roulette wheels, baccarat, slots, pass-line craps, sic bo, four-spot keno, video poker, three-card poker, and the poker room. The casino has a remembered expanded view. Use its expand button or **F11** to switch sizes. Other dock pages return to their usual size when you leave the casino. Chips and round history stay local and fictional.

Cards deal onto the felt, hidden dealer cards turn over, bets move chips into the pot, reels stop separately, wheels land on their recorded pocket, and dice settle on their actual roll. Wins release a short chip burst. Motion has no idle render loop, stops when the casino hides or closes, and respects Windows animation settings and **Settings → Reveal results instantly**. Video poker supports clicking cards or using **1–5** to hold them.

Choose **Play → Pool** for practice, an offline computer opponent or two players sharing one PC. Aim with the mouse, use the scroll wheel or power slider for shot strength, then click the table or select Shoot. Space shoots, arrow keys adjust aim or power, and G switches the projection guide. After a foul, click a clear position to place the cue ball, or press Space to accept its suggested position. Each mode keeps its own saved table. Computer mode has three difficulties. These are arcade eight-ball rules: pot your group, then the eight, with ball in hand after a foul. Spin and call-pocket rules are not included.

Pool's optional guide shows the first-contact ghost ball and projected cue/object-ball paths. The expand button or F11 switches the remembered table size. Leaving or hiding finishes the current roll and saves the table, cancels a pending computer turn and removes the rendering callback. Turning Animate off resolves shots immediately. Token snake also has movement, eating and loss effects, while Copycat animates its sequence portraits and can replay a paused round. All game motion respects Windows reduced-motion settings.

**Minesweeper** has Beginner, Intermediate and Expert fields with separate saves and best times. The first reveal and its neighbours are safe. Right-click or press F to flag, or enable Flag mode for touch. Click a revealed number with the right number of adjacent flags to reveal its remaining neighbours. Arrows move the keyboard cursor and Space reveals. The clock pauses while the game is hidden or parked.

**Solitaire** is Klondike with separate draw-one and draw-three deals. Click a card or exposed stack, then its destination, or drag it across. Double-click or right-click a top card to send it to its foundation. Undo, Hint and Auto-finish are available above the table. D draws, H hints, Ctrl+Z undoes, Left/Right chooses a pile, Up/Down chooses an exposed stack and Enter selects. Empty columns accept kings, tableau stacks descend in alternating colours and each foundation builds from ace to king in its own suit.

**Chess** and **Reversi** offer two players on one PC or an offline computer with three difficulties. Both save progress, show legal destinations and support takebacks and hints. Chess includes board flipping, move history, castling, en passant, promotion to any of the four pieces, checkmate, stalemate and common insufficient-material draws. Claim draw appears for threefold repetition or fifty moves without a capture or pawn move. Fivefold repetition and seventy-five moves end automatically. Movement and these draw conditions follow the [FIDE rules](https://handbook.fide.com/chapter/e012023). Reversi flips bracketed discs, passes automatically when a player cannot move and counts the result when neither can move. These are untimed local games, with no claimed rating for the computer opponents.

The new games share the dock's native controls and remembered expanded/compact view. Their action feedback is finite, has no idle render loop and respects Windows animation settings. Pending computer searches are cancelled when their view hides, parks or unloads. No extra runtime or network model is needed to play.

Cash Hold’em lets you choose a rival and big blind, then check, call, bet, raise, go all in, or fold as each street allows. Both seats start with the same effective stack, capped at 100 big blinds, and the button alternates. Records show results by table and rival, milestones, and recent profit and loss. [Poker TDA rulebook](https://www.pokertda.com/view-poker-tda-rules/)

Choose **Casino → Poker → Tournament** for a four-player bracket with two heads-up rounds. Quick and Standard formats use different starting stacks and blind intervals. The other semifinal runs locally using the same poker engine. Each new round starts with fresh stacks. The tournament resumes from the saved hand, tracks finishes, and uses its own tournament chips.

**Casino → Poker** keeps cash Hold’em, Tournament, Practice and Hand review in the same window and table style. Practice uses a separate bankroll. Its equity calculator uses your hole cards and the visible board against random opposing cards. It samples runouts before the river and checks every opposing combination on the river. Hand review steps through the pot, board and actions from all three modes. A hand's review button selects its original mode and recording. Unrevealed opponent cards stay hidden. Older hands remain readable as transcripts or summaries.

Use the fullscreen button or **F11** in a game panel, Hand review, the People network, or a project canvas to expand and return to the popup.

### Assistant actions and background jobs

Any of the four dock assistants can look up dock state, change volume or output, manage reminders and focus timers, switch radios, change startup settings, and arrange widgets. Review the exact proposed changes in chat and select **Apply changes**. The chat can use its enabled role-specific MCP connections when a lookup is useful. Codex CLI and Claude Code CLI are also available as chat providers with their local sign-in.

Ask Orbit to hand off substantial work. Lark handles research, Scribe drafts and edits, Fern plans, and Bolt codes. Confirm the brief to start it, then open **Jobs** to check its progress after closing the chat. Bolt asks for a local Git workspace and uses the signed-in Codex CLI. A standalone CLI can run workspace commands. When the Windows command runner cannot start, Bolt can still read and edit project text files through the dock's workspace editor. The job result identifies shell checks that remain. Up to two jobs can run at once. A job that loses its dock process is marked interrupted the next time you open Jobs.

**Retry job** can start a new coding run in its original project after confirmation. For the other specialists it puts the brief in Orbit’s draft for review.

**Resume job** keeps the existing job and recorded progress. Coding runs resume their saved CLI session when available. The workspace editor saves an encrypted checkpoint after each operation and continues from that step after an interruption. Specialist jobs retain their provider and completed responses. The job details show recent checkpoints and links to their source board.

In Coding chats, **Controls** can use a shared local Codex app-server connection configured in Setup. The pane shows progressive replies and turn status, reconnects after a connection drops, and offers the selected model's supported thinking levels. Live actions check the selected chat and active turn before sending. The shared connection must host the selected conversation. Private desktop connections offer a separate saved-copy conversation.

Live model and thinking changes require the shared server's `step_model_switching` feature. Start that host with `--enable step_model_switching` to apply settings to upcoming steps of a running turn. **Apply to next turn** saves the selected settings for the next turn on the current host.

External coding agents can connect over stdio. Replace the executable path with your installed path.

```powershell
codex mcp add windows-dock -- "C:\Path\To\WindowsDock.exe" --dock-mcp
claude mcp add --scope user --transport stdio windows-dock -- "C:\Path\To\WindowsDock.exe" --dock-mcp
```

The MCP connection exposes dock status, supported edits, and the coding role's enabled lookup tools. An external write request opens a Windows confirmation with the exact change.

### Assistant connections

- **Lark** follows claims back to their sources with Exa web search.
- **Fern** helps plan your day with a local MCP connection to dock reminders and the imported calendar. Calendar join links stay out of the result.
- **Bolt** debugs and reviews code with Microsoft Learn. Set `GITHUB_MCP_TOKEN` to a token allowed to read your pull requests, then enable the read-only GitHub PR reader. Enter a PR as `owner/repository#123`.
- **Orbit** is for conversation and brainstorming.

In the picker, **Search the web** previews Exa results, **Preview schedule** reads today or seven days from the local planner, **Attach logs** accepts an editable excerpt, and **Idea jar** adds a conversation starter to Orbit’s draft. Search results, schedules, and logs have an attachment preview before you send a message. Use **Copy reply** to put any assistant reply on the clipboard.

Open **MCP connections** inside a character's chat. **Fetch context** runs the selected read and shows a preview. **Attach to draft** adds that manually fetched result to your next explicit send. Close the panel to cancel an in-progress read.

**Custom connections** adds a Streamable HTTP endpoint to the selected assistant. Enter an HTTPS URL or a local HTTP address and an optional bearer token. Discover tools the server marks read-only, choose one, and save it. Fetch with JSON arguments and preview the result before attaching it. If a tool takes one text argument, you can explicitly allow the assistant to use it during a chat. The app protects the endpoint and token with Windows account encryption. External coding clients can discover enabled coding lookups through the dock's MCP server.

In **Weather**, choose **Use my location** for automatic forecasts, or search for a city. The automatic option requests Windows location access and sends rounded coordinates to Open-Meteo when refreshing the forecast.

## Build the native dock

To build a distributable Windows x64 ZIP and its SHA-256 checksum, run:

~~~powershell
.\scripts\Build-WindowsDockRelease.ps1 -Output .\artifacts\release -Version 0.1.0
~~~

Extract the ZIP and run .\Install-WindowsDock.ps1 from the extracted folder. The default per-user install adds a Start menu shortcut and starts at sign-in. Use -NoStartAtSignIn to omit startup on first install.

Run the installer from a newer extracted ZIP with -Action Update to select that build. -Action Rollback selects the previous build. The selected build takes effect on the next sign-in or after the running controller exits and the app launches again. -Action Uninstall removes the owned startup and Start menu entries. Saved chats, settings, and app data stay on disk. If Explorer is holding an installed native file, run uninstall again after a fresh sign-in to finish removing its files.

Install lifecycle verification can run against any built package in an isolated workspace folder:

~~~powershell
.\tests\Test-ReleaseLifecycle.ps1 -PackagePath .\artifacts\release\WindowsDock-win-x64\payload
~~~

### Development build

Use MSVC, the Windows SDK, CMake, and the .NET 10 SDK on Windows:

```powershell
cmake -S src/NativeTaskbar -B artifacts/native-build -G "Visual Studio 18 2026" -A x64
cmake --build artifacts/native-build --config Release
dotnet publish src/WindowsDock -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true -o artifacts/native-dock
Copy-Item artifacts/native-build/Release/NativeTaskbar.exe,artifacts/native-build/Release/NativeTaskbar.Xaml.dll artifacts/native-dock
.\artifacts\native-dock\NativeTaskbar.exe
```

Explorer can retain the native DLL until it exits. If that locks the build output during development, use a different build directory or set `NATIVE_TASKBAR_MODULE_NAME` to a new DLL basename and copy the matching DLL with the controller.

## Legacy companion build

From the repository root with the .NET 10 SDK on Windows:

```powershell
dotnet build src/WindowsDock -c Release
dotnet publish src/WindowsDock -c Release -r win-x64 --self-contained -o artifacts/win-x64
.\artifacts\win-x64\WindowsDock.exe
```

Keep the complete publish directory together. Run with `--safe-mode` to load defaults and keep edits in memory for the session. Normal settings are stored in `%LOCALAPPDATA%\WindowsDock\dock.json` with a previous-version backup.

The companion Studio edits dividers and custom shortcuts for the companion bar. Native mode uses Windows app pins and the dashboard's Workspace shortcuts.

See the [architecture and feasibility matrix](docs/ARCHITECTURE.md) and [roadmap](ROADMAP.md) for the remaining product milestones.

Use the [engineering handoff](docs/engineering-handoff.md) and [review and redesign prompt](docs/review-redesign-prompt.md) to brief a new contributor on the current implementation.
