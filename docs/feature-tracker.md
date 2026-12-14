# Feature tracker

## Add the supplied business analysis to the ObjectDNS mind map

- Status: Added to the live dock-owned board and verified on December 14.
- Scope: Read the pasted ObjectDNS assessment and add its full substance to the existing ObjectDNS board as connected, clearly grouped branches.
- Acceptance criteria: Cover the assessment, product layers, positioning, recovery boundary, competitors, business model, pricing/revenue scenarios, phased roadmap, demonstration, risks and strategic verdict. Preserve labels distinguishing opinion, illustrative figures and proposed timelines from validated results. Retain existing and locked content, avoid duplicating covered branches, and apply revision-checked, undoable edits. Verify persistence, connections and readable layout using the dock's canvas APIs.
- Implementation: Added a third section, `03 / BUSINESS ASSESSMENT`, below the existing protocol and multi-cloud backup material. Ten categories and 31 detail cards cover the full supplied analysis: eight qualitative ratings and the overall score, the three product layers and six customer outcomes, application-recovery boundaries, all eight named alternatives, differentiation, five business risks, the five pricing tiers, all five revenue scenarios and their assumptions, four roadmap phases, the failover/refusal demonstration and strategic direction. Source qualifications remain visible, and the commercial roadmap/pricing example is distinguished from the earlier prototype schedule and service-level plans.
- Verification: Read the original 127-item board and applied two revision-checked 42-operation edits through the dock's canvas editing APIs. All original items retain identical field values. The saved board contains 211 items, including 42 new content nodes and 42 new connections. Every new content node connects to the existing validation branch, no new nodes overlap, and two undo steps restore the exact original item list. Side anchors keep the longer category links clear of the text cards. The native renderer measured all 42 new text cards at the app's 14-pixel font without clipping, and the rendered sections were inspected. Evidence, snapshots, review previews and the final native image are under `artifacts/objectdns-analysis-20261214`.
- Limits: The pasted material was organized as supplied rather than independently validating business claims or pricing. Opinion scores, prices, revenue arithmetic and timelines are labelled accordingly. This was a saved-board edit with no application source changes, provider call, restart or rebuild of the installed app. The dock-owned map and source attachment remain outside Git.
- Remaining work: None for this request.

## Format agent replies as a polished chat conversation

- Status: Built, verified, pushed and running as `0.9.1800` on December 12.
- Scope: Inspect the current dock reply and improve its native rendering to read like a properly formatted ChatGPT conversation, including the canvas chat. Follow the existing restrained black interface and preserve reply text, chat history, copy/save and agent controls.
- Acceptance criteria: Headings, paragraphs, inline emphasis/code, nested lists, quotes, code and tables render with readable typography and spacing rather than raw Markdown. The current real reply is verified at canvas/sidebar and ordinary chat widths. Long content scrolls within the same window, streaming remains responsive, and links do not gain local execution access. Keep the renderer lightweight, test the affected parsing and native layout, then commit, push and launch the stable update.
- Remaining work: None for this increment. Mathematical typesetting, syntax colouring and resuming requests after process restart remain outside this scope.
- Additional request: Keep responses running in the background so the owner can leave and return. Inspect the existing view/request lifecycle, preserve saved chats and attachments across navigation, show progress/completion and provide Stop without blocking other chats or pages. Verify leaving, returning and completion with an isolated delayed provider before deployment.
- Formatting implementation: Added a shared native reply view for completed and streaming answers, with CommonMark parsing, properly aligned tables, nested ordered/unordered lists, task lists, headings, quotes, inline emphasis/code, strikethrough and web links. Code and ASCII diagrams retain whitespace and horizontal scrolling with Copy and Save controls beside each block. Tables wrap their cells and scroll horizontally when necessary. Body text uses 14.5-pixel type with 22-pixel leading and a clearer heading scale on the existing black surfaces. The original Markdown remains available for copying/export, and named code files keep their exact contents and safe filenames. Ordinary code previews are visible while tool protocols remain hidden.
- Background implementation: Each conversation retains its own request and view rather than replacing a shared mutable conversation during a send. Same-agent history remains usable during a reply, and closing a canvas does not cancel its request. Dashboard and canvas headers show working/ready replies with return and Stop actions. Hidden completions save normally and signal the existing completion cue. Reopening a canvas rebinds its retained chat to the new owner, and screen-control chat returns to the correct window. Pending board edits still require review. Concurrent requests are capped at four. Hidden previews skip layout work, completed Markdown blocks are reused during streaming, and unused idle views are discarded.
- Verification: The warning-free Release build and all 351 managed tests pass. Nine new formatting cases cover real tables and alignment, nested lists, escapes/emphasis, entities/strikethrough, unchanged diagram/file contents, unsafe links, protocol suppression and reuse of completed native blocks while streaming. The native fixture renders the actual current response without changing its text, including six tables and its diagrams, at ordinary chat and narrow canvas widths. It verified one chat continuing while another conversation of the same agent answered, completion on Today, return from Replies, persistence after closing a board, reopening and Stop with correct request accounting. Evidence is under `artifacts/chat-formatting-20261212/ui-final` and `test-results/chat-formatting-deploy.trx`.
- Compatibility verification: The existing native canvas and continuous-screen workflow also passes with this source. It covers per-agent drafts, board-specific history, new-chat retention, fresh board context, reviewed edits, undo/redo, native screen reads/actions, password exclusion, continued AI mode, live guidance, switching agents, outside-hide, pause/continue, owned dialogs, Stop and target-window restoration. This check found and corrected an empty New chat incorrectly restoring previous canvas history. Evidence is under `artifacts/chat-formatting-20261212/screen-check-2`. All model calls in these UI checks used deterministic transports. No new paid-provider request or input to a user app was sent.
- Resource and safety limits: Rendering remains native WPF with a 513,024-byte Markdown parser assembly and its preserved BSD license. No browser engine, remote image loading, HTML execution, background polling worker or extra provider call was added. Only ordinary HTTP/HTTPS links are clickable. Background responses require the dock process to remain running and do not resume across quitting, deployment or Windows restart. Provider deadlines and explicit Stop still apply. Mathematical typesetting and code syntax colouring are outside this formatting increment.
- Deployment: Application changes are committed and pushed as `2afaafa`, followed by license-whitespace normalization in `640fc57b5e3c91a7123a22dcbc3cc0bfa6533422`. Published self-contained ReadyToRun release `0.9.1800` from that clean source snapshot. All 435 payload hashes and archive SHA256 `fca646fe225fad94d0f385858670c1f3b4bd0c30301bd0f918111f4d09f3a6c2` passed. Controller 45604, monitor 2616 and dashboard 41680 run from `artifacts/chat-formatting-20261212-final/release/WindowsDock-win-x64/payload`. Startup points there and its probe returned zero without duplication. The native launcher opened in 1,689 ms and the visibility signal confirmed the updated panel opened. Existing saved responses are formatted without regenerating their content.
- Installed verification: Full native taskbar appearance is active with eight realized items, zero clipping and zero overlaps. The raw nine-item inspector also reports one recycled child at the exact cleared-element parking signature. Explorer remained process 23008 and external MCP processes 39152 and 5940 were preserved. The monitor used 24.2 MB private memory and zero measured CPU over a short three-second sample, not a steady-state guarantee. Evidence is under `artifacts/chat-formatting-20261212-final`.

## Fix the PDF-to-mind-map provider timeout

- Status: Built, verified, pushed and running as `0.9.1700` on December 12.
- Scope: Diagnose the reported "took too long to respond" failure when a canvas agent uses ChatGPT plan with GPT-6.3 Astra to turn an attached PDF into a mind map. Preserve the board, chat, attachments and retry context.
- Acceptance criteria: Long reasoning and document requests receive an appropriate response window, active streaming is not aborted by a short generic timeout, cancellation still works promptly, and timeout/error messages identify the actual failure. Verify slow and streaming responses with controlled tests and the native canvas flow, then commit, push and launch the stable fix.
- Remaining work: None for these requests. External MCP clients retain their existing executable until separately reconnected.
- Additional request: Build the ObjectDNS mind map from the PDF attached to the canvas chat while fixing the timeout. Locate only the relevant dock-owned board and chat attachment, read the document as reference data, then add an accurate, undoable map without replacing unrelated or locked board items.
- Additional request: Show clear progress while an agent works, including current provider/task stage and elapsed time, with periodic UI updates during long reasoning waits. Keep Stop responsive and avoid displaying hidden reasoning or inventing percentage progress.
- Implementation: Removed the response client's overlapping 40-second header timeout and 90-second total limit. Interactive responses now allow two minutes for upload/headers, ten minutes without stream activity and twenty minutes overall. Heartbeats and response data extend only the inactivity allowance. API chat providers share the same interactive limits, while quick summaries retain their 45-second budget. User cancellation stays distinct from timeout. ChatGPT streaming reports connection, PDF upload, working, thinking and reply stages and accepts completed response text when deltas are absent. Errors explain the failed phase and retain the saved message and attachments for explicit retry.
- Progress outcome: Native chats and canvas chats show the current stage and elapsed time beside the working agent and above the composer. The existing visible-view timer refreshes elapsed time every five seconds, and tool stages, fallback and reviewed changes update it immediately. No extra background timer, runtime dependency, reasoning transcript or estimated percentage was introduced.
- Mind-map outcome: Read all nine pages of the chat's ObjectDNS whitepaper and added eight main branches, 24 subtopics, 32 curved connections, a central frame and a source/status note to the existing ObjectDNS board. The original text item remains. The 67-item board distinguishes proposed architecture, candidate uses, verification limits and unproven performance/demand. The entire addition used the revision-checked canvas action as one undoable change. No other board was edited.
- Verification: Release build passed with zero warnings/errors. All 342 managed tests passed, including nine new deadline, stream-completion, reasoning-privacy, cancellation and elapsed-status cases. A controlled stream remained active for a simulated 19 minutes 40 seconds, while silent headers/body and the total budget timed out correctly. The isolated native canvas fixture passed saved-PDF restoration, periodically changing visible status, actionable timeout, unchanged attachment bytes on retry, review before edit, apply/undo and Stop. The actual board rendered with all 67 items, 32 connectors and no overlapping nodes. Evidence is under `artifacts/pdf-timeout-20261212`.
- Live provider verification: The connected ChatGPT plan successfully read the same PDF with `gpt-6.3-astra` and returned a 3,613-character mind-map outline in 18.7 seconds. Real progress events covered connection, PDF upload, working, thinking and receiving. This live request generated reference text without editing the board. The native retry/edit workflow used a controlled provider response, and the completed board was applied through the local reviewed action API.
- Limits: Provider and network failures can still occur. Stop remains available during long waits, and failed requests are not automatically resubmitted. A real provider wait beyond the former deadline was verified with a deterministic stream rather than by intentionally running another long paid request.
- Deployment: Committed and pushed application source `c7b294c060a2caebc2f18cc57b1366bcf45ab4b7` and published self-contained ReadyToRun version `0.9.1700` from that clean snapshot. All 433 payload hashes and archive SHA256 `843690b4f81f5045595fd00c4831eef73617ada4d63cdf239b51150c4fb497e6` passed. Controller 25572, monitor 39792 and dashboard 46096 run from `artifacts/pdf-timeout-20261212-final/release/WindowsDock-win-x64/payload`. Startup points to that release and its probe returned zero without duplicating the controller. Explorer remained process 23008 and the existing external MCP processes 39152 and 5940 were preserved.
- Installed verification: Full native taskbar appearance is active with seven realized items, zero realized clipping and zero overlaps. Two recycled visuals have the exact cleared-element parking signature and remain recorded in the raw nine-item inspection. The launcher opened in 1,521 ms. The installed ObjectDNS canvas is foreground, uncloaked and input-enabled at 1,120 by 665 pixels. Its separate transparent dashboard host is intentional while the tracked tool panel is open. A fresh storage read confirms all 67 map items persisted. The monitor used 35.8 MB private memory and 31.25 ms CPU during a short three-second sample, not a steady-state performance guarantee. Installed evidence is under `artifacts/pdf-timeout-20261212-final`.

## Launch the newest release on December 12

- Status: Verified and launched on December 12.
- Scope: Identify the newest stable local release, check for newer application commits and launch its Dashboard.
- Acceptance criteria: The latest verified application build runs with its native taskbar attachment and Dashboard available, without duplicate controllers or disruption to external MCP connections.
- Initial check: The working tree is clean at `400dbec`. The most recent package and startup entry both point to `0.9.1600`, whose controller, monitor and dashboard are already running.
- Outcome: Fetched origin and confirmed main matches origin/main. No application source has changed since the verified `5d79546` build, and no newer local stable package exists. All 433 file hashes passed for `0.9.1600`. Its existing controller 508, monitor 3176 and dashboard 27408 were preserved. The native attachment remains active with seven realized items, zero realized clipping and zero overlapping regions. Two additional visual children have the exact recycled-element parking signature. Dashboard's visibility event confirmed it opened. Startup remains registered to the newest release. External MCP processes were preserved. Evidence is under `artifacts/launch-20261212`.
- Remaining work: None. No application changes, rebuild or additional tests were necessary.

## Continuous screen control with a visible live chat

- Status: Built, verified, pushed and deployed on December 9 as `0.9.1600` from `5d79546`.
- Scope: Reduce repeated authorization and new-prompt requirements during screen-control tasks. Keep the selected app accessible across steps and ordinary navigation, add a clear automatic mode with a stop control, and keep the chat visible so the owner can guide an agent while it works.
- Acceptance criteria: One explicit screen grant allows a task to progress through repeated read/action/verification cycles without approving routine clicks or entering a prompt for every step. Access is retained for the selected app until its configured end or Stop. The working chat remains visible while that app has focus, accepts guidance during a run and preserves drafts and history. Stop and cancellation interrupt further input. Review mode remains available, grants are not saved across app restarts, and other app windows do not gain access implicitly. Verify the model/tool loop, grant lifecycle, mid-task updates and native UI with an isolated app, then commit, push and launch a stable build.
- Additional scope: The follow-up asks for the chat to remain visible in AI mode and accept updates while the agent is acting.
- Additional correction: The owner reports approval requests on every prompt and asks for greater independence. AI mode must execute the requested screen task through successive steps without returning each step as a new approval or requiring the owner to type another continuation prompt.
- Implementation: AI mode is the default for newly enabled screen grants, with remembered choices for automatic execution, until-stopped access and keeping chat visible. The model loop executes authorized screen actions, reads fresh state and continues automatically. Review mode and fifteen-minute grants remain available. Grant lifetime is independent of page lifetime, cached role views preserve running requests, and active access prevents idle exit. Scope follows same-process owned dialogs while preserving the original window anchor. Other dock changes retain their existing review.
- Live chat: The existing conversation moves into a native panel beside the shared app. Outside clicks preserve it, the composer accepts live updates, and unsent typing holds further input. Updates arriving during a model call supersede that pending response before another action is applied. Pause/Continue retains the grant. Stop and the global hotkey cancel the model as well as native input. Closing Dashboard closes the companion. Temporary window placement restores only if the owner has not changed it. Compact footer wrapping was corrected.
- Resource and recovery behavior: Screen context is compacted between actions and obsolete images are released. Native operations are serialized without adding workers behind a stalled app. Repeated app errors and extended runs pause with a continuation control. Input checks foreground ownership, exposes focus state, uses bounded text batches and reads again after UI input settles. No new package or idle screen polling was added.
- Final verification: All 333 managed tests pass and the Release build is warning-free. The final isolated WPF workflow passed continuous native read/click/text/invoke, a foreground app with visible chat, mid-task guidance superseding a pending action, no per-step approval, switching agents without losing access, outside-hide retention, pause/continue, owned-dialog navigation, Stop revocation and exact restoration of the app's original visible placement. Enabling AI mode also resumed an existing screen review from fresh context without applying the old proposal or requiring a new prompt. Native keyboard injection and preview passed. Rendered images were inspected and the footer correction was verified. Evidence is under `artifacts/continuous-screen-20261209/ui-final` and `test-results/continuous-screen-deploy.trx`.
- Live provider verification: The actual Codex CLI connection completed a local form task in four model calls. It read the window, replaced the exact requested text, activated Save once and verified completion, with zero pending reviews. The final native observation confirmed both the exact value and one save. The CLI chat bridge now explicitly treats tool results as intermediate state and continues the person's task. Evidence is under `artifacts/continuous-screen-20261209/live-check-final`. No real email or external message was sent.
- Limits: Other providers, elevated or protected apps, cross-process dialogs and mixed DPI remain environment-specific verification limits. Grants cover the selected window and same-process owned dialogs, not unrelated windows. Stop prevents further input but cannot undo an app action already accepted. Automatic runs remain bounded and may pause for missing task details, repeated app errors or a long run. No new runtime dependency or idle screen polling was added.
- Deployment: Published the committed source snapshot to `artifacts/continuous-screen-20261209-final/release/WindowsDock-win-x64/payload`, keeping the unchanged native taskbar and AirPods binaries. All 433 manifest hashes and the release ZIP checksum passed. Controller 508, monitor 3176 and dashboard 27408 run from the new release. Startup points to it, and a startup probe returned zero without duplicating the controller. Explorer remained process 23008. The first native launcher request opened Dashboard in 1,551 ms, and the updated Dashboard was reopened after verification. Archive SHA256: `82ac2e155e7f920399330fda7177cadc1f8f3430a74274e053a7afcb1b719246`.
- Installed checks: Full native appearance is active with eight realized taskbar items, zero realized clipping and zero overlapping regions. Three raw clipped children retain the exact recycled-element parking signature, with raw and realized counts preserved separately. The unchanged monitor sampled 26.7 MB private memory and 46.9 ms CPU over three seconds. This is a short process sample, not a whole-app resource guarantee. External MCP processes were preserved. Installed evidence is under `artifacts/continuous-screen-20261209-final`.
- Outcome of follow-ups: Live chat and mid-task updates remain available during automatic screen work. Normal screen steps no longer become per-action approvals, grants survive navigation and pauses, and enabling AI mode can resume a waiting screen review without another prompt. All implementation commits are published under the configured owner identity.
- Remaining work: None for this increment. The provider and environment verification limits above still apply.

## Commit, push and launch the current release

- Status: Verified and launched on December 9.
- Scope: Check the current checkout, commit any pending work using the configured owner identity, push all pending commits and launch the latest verified native dock.
- Acceptance criteria: Local commits are published, the working tree is clean after the verification record, and the current release runs with Dashboard available. Preserve running apps and external MCP connections.
- Initial check: The checkout is clean at `7eba948`. The verified `0.9.1500` controller, monitor and dashboard are already running from the canvas-agent release, and startup points to that release.
- Outcome: Fetched origin successfully. All existing local commits were already published, with main matching origin/main and zero local branch commits absent from origin. No application changes required a new build. All 433 release file hashes passed. The running controller retains full native appearance, eight realized taskbar buttons without clipping and zero overlapping regions. The three raw clipped entries retain the exact recycled-element parking signature documented above. Dashboard's visibility event confirmed it opened on the current `0.9.1500` release. Evidence is in `artifacts/canvas-agents-20261209-final/relaunch-result.json`.
- Git: This request's verification record is committed and published under the configured owner identity. Application code remains at the verified release source `c7c0e4b`.
- Remaining work: None. No application code changed, so another test run or release build was unnecessary.

## Launch the latest dock

- Status: Launched `0.9.1400`, then updated the running dock to the verified canvas-agent release `0.9.1500` below.
- Scope: Launch the newest stable build and open Dashboard. The registered startup target is the earlier skill/canvas release, while the tracker records a newer verified Uncodixfy release.
- Acceptance criteria: The latest verified native dock runs with one controller, its monitor and Dashboard. Open Dashboard and verify the actual executable and native appearance. Preserve the owner's running apps and external MCP connections.
- Outcome: All 433 manifest file hashes passed. Controller 39392 attached the native dock to the existing Explorer 23008 from `artifacts/release-20261207-uncodix/WindowsDock-win-x64/payload`. Its Dashboard visibility event confirmed the dashboard opened. Startup now points to this newer stable release. External MCP processes were preserved. Evidence is under `artifacts/canvas-agents-20261207/launch-result.json` and the launch logs.
- Follow-up outcome: The canvas-agent increment is now running as `0.9.1500` with its startup entry updated. The native launcher opened the new Dashboard and its visibility event confirmed it was open after verification. See the deployment record below.
- Remaining work: None for the launch request. Continue the canvas-chat and screen-access increment below.

## Chat with agents on the canvas and give them screen access

- Status: Built, verified, pushed and deployed on December 9 from `c7c0e4b` as `0.9.1500`.
- Scope: Add agent chat inside the Miro-style canvas so the owner and agents can actively edit the same board. Add useful, explicit screen-reading and control capabilities for the dock's agents.
- Acceptance criteria: Canvas chat stays with its board and can read the current board, discuss selections and propose edits without leaving the editor. Accepted edits appear on the board, retain undo and protect locks and unsent drafts. Screen access has a clear enabled state, target context, review for actions and a way to stop. Verify screenshots/element reads and permitted pointer/keyboard actions against an isolated test window, protect typing targets and stale actions, and preserve tool permissions and provider capability limits. Keep the feature native and inactive when unused.
- Implementation: The canvas has an Agents/Properties sidebar with four cached agent chats, board-specific saved history, independent drafts, attachments and the existing provider/model picker. Each send refreshes the board and selection context. Reviewed edits refresh the board without leaving the chat and retain undo, locks and conflict protection. Handoffs retain their board and provider context. Apply and continue requests another step while preserving an unsent draft. Active requests prevent idle exit and hidden pages stop their UI timers.
- Screen access: An explicit, temporary grant shares one selected app with one persona. On-demand native reads provide bounded accessibility controls, values and toggle states, with an in-memory window image for supported providers. Reviewed actions include accessible invoke/text/toggle, pointer clicks/drag/scroll and app keyboard input. Fresh observation IDs, role and target checks, a fifteen-minute grant, sixty-second observations, cancellation and a global Ctrl+Alt+Pause stop protect pending actions. Pointer input checks window coverage and foreground ownership. Password controls are excluded from accessibility reads. No new package, background screen polling or screenshot persistence was added.
- Verification: The Release build has no warnings. All 323 tests pass, including model/tool/image-index routing with deterministic providers, grant isolation and revocation, in-flight cancellation, stale observations and moved windows, coordinate and shortcut validation, fresh board context, reviewed edits/undo and board history storage/branch compatibility. The isolated WPF workflow passed agent switching and draft retention, board-only history, new-chat retention, reviewed in-place board edits, undo/redo and reopening. A separate fixture process passed image capture, password exclusion, accessible text/invoke/toggle, pointer click and keyboard text entry. The actual Screen access dialog enabled, previewed and stopped access. Rendered images were inspected. Evidence: `artifacts/canvas-agents-20261207/ui-check-6` and `test-results/canvas-desktop-final.trx`.
- Limits: No live paid-provider request or input into the owner's apps was sent. Hardware-accelerated/protected windows, mixed DPI, physical drag/scroll behavior and elevated apps remain environment-specific verification limits. Text-only providers receive controls rather than images. Stopping prevents further actions but cannot undo an action already accepted by an app. External MCP clients do not inherit screen grants and background coding jobs keep their existing workspace boundary.
- Deployment: Published the committed source snapshot to `artifacts/canvas-agents-20261209-final/release/WindowsDock-win-x64/payload`, retaining the unchanged native taskbar and AirPods binaries from the verified Uncodixfy release. All 433 payload hashes and the ZIP checksum passed. Controller 42856, monitor 38988 and dashboard 29492 run from the new release. Startup points to it and a startup probe returned zero without duplicating the controller. Explorer remained process 23008. The native launcher first opened Dashboard in 584 ms, and Dashboard was reopened after verification. Archive SHA256: `e98e3b3d508b88c10bfb020e839f026aba81ef6100ad48a81c67101afea0f7a5`.
- Installed verification: Full native appearance is active with eight realized buttons, zero realized clipping and zero overlapping regions. Three additional recycled visual children have the exact WinUI cleared-element parking signature. Raw counts are retained in the evidence rather than treated as missing apps. The unchanged monitor sampled 47.6 MB private memory and zero measured CPU over three seconds. This is a short process sample, not a whole-app steady-state guarantee. External MCP processes were left intact. Installed evidence is under `artifacts/canvas-agents-20261209-final`.
- Remaining work: None for this increment. The environment-specific and live-provider limits above remain unverified.

## Apply the Uncodixfy design rules to the dock

- Status: Built, tested and photographed. Running as `artifacts/release-20261207-uncodix`.
- Scope: Owner's request to put the dock's interface through Uncodixfy (github.com/cyxzdev/Uncodixfy), the design guidance the owner shared in another conversation on 4 December.
- Acceptance criteria: Remove the patterns the guide bans where they appear (decorative and explanatory copy, transform animations, corners over 12 px, upper-case labels, weak muted contrast) while keeping the project's own palette and anything the owner asked for, such as the animated characters and the chat-site layout. Every page photographed before and after.
- Implementation: The project palette stays, as the guide puts the project's own colours first. Faint text was lifted from #79746C to #8C867D for contrast on black. Explanatory notes were removed or cut to a few words: Today's empty coding chats ("No coding chats yet."), the subtitle under every widget in the catalogue (now a hover tooltip and still searchable), each assistant's tagline in the empty chat, Desk's drop zone ("Drop files here"), the wallpaper hint, and the taskbar note in Controls. Pages, panels and coding chats no longer slide in, and the confirmation strip fades in over 120 ms instead of rising. The message box and user chat bubbles went from 18 to 20 px corners to 12 px, and the legacy Studio card from 14 to 12 px. The pool table's "8 BALL" and "SCROLL TO SET POWER" are now in sentence case. Desk's shortcut buttons no longer touch. The Controls mixer now shows its volume slider straight away rather than after audio loads.
- Kept on purpose: the characters' bobbing and the coding agents' state animations (the owner asked for animated characters), the felt gradients on the card and pool tables, the toggle switches' rounded shape, and the privacy and billing notes under the assistant's message box.
- Verification: 296 of 296 tests pass. All eight pages and eleven panels were photographed before and after with the owner's data.
- Limitations: The canvas editor's keyboard-shortcut hint and the game instructions were left for the session working on those areas.
- Remaining work: None.

## Verify all commits are pushed

- Status: Verified on December 6. All existing application commits are published.
- Scope: Refresh origin's references, check every local branch for unpublished commits and push anything pending. Record the result without changing application code.
- Acceptance criteria: No local branch commits remain unpublished to origin, and the active branch matches its remote after any verification-note commit.
- Verification: Fetched origin successfully. The repository has one local branch, main. There are zero local branch commits absent from origin, and main and origin/main match through `0afa45f`. The working tree contained only this request's tracker update. No application changes or tests were needed. This verification record is included in the final push under the configured owner identity.
- Remaining work: None for application history. Confirm synchronization after publishing this record.

## Agent skill creator and canvas improvements

- Status: Built, verified and deployed from `cf76018`.
- Scope: Add a usable skill creator and reusable skills to the dock's agents. Improve the standalone Miro-style canvas through its existing editing routes, preserving saved boards, native styling and lightweight idle behavior.
- Acceptance criteria: Agents can create, inspect, update and use persisted skills with clear descriptions and instructions, and the owner can manage assignments in the app. Skill storage and tool calls preserve existing data and do not grant new capabilities beyond the agent's configured tools. Improve direct text editing, search/jump, cross-board selection transfer, panning and keyboard access, and quick mind-map branches. Verify selection, editing, undo/redo, persistence and ordinary UI entry points. Build, test, commit and push milestones, and launch the stable update when ready.
- Implementation: Added an owner-managed skill library, role assignments, a built-in creator available to every agent, lazy skill reading in assistant turns, reviewed skill save/delete actions, SKILL.md export and a coding MCP read tool. Explicit coding-job skill references include assigned instructions in both execution paths. The native skill editor can prepare a creation request or skill invocation without sending it. Canvas editing now supports direct text entry, search/jump, copy/cut/paste between boards, hand/Space/middle-button panning, note/text shortcuts, keyboard nudging and automatic child/sibling mind-map layout with curved connectors.
- Verification so far: All 287 managed tests pass. Added cases cover skill persistence and role isolation, stale edit/delete protection, invalid names and assignments, native agent read/proposal/use flow without a live model, coding/MCP reads, portable export, cross-board ID/group/frame/connector remapping, invalid clipboard isolation, branch layout, locked text and branch protection, search ranking and undo/redo. Release builds have no warnings. The native WPF workflow fixture is being checked against isolated data.
- Native UI verification: The isolated WPF fixture passed standalone shelf entry, search/jump, inline save/cancel, child/sibling creation, persistent undo/redo, locked text protection, skill creation/assignment/update, creator read-only behavior, export content, saved-skill invocation and draft generation that preserves the prior unsent draft without sending a provider request. Screens were inspected and control spacing was corrected. Evidence is under `artifacts/skills-canvas-20261202/ui-agent-check`.
- Final verification before packaging: All 294 managed tests pass and the Release build is warning-free. The final WPF fixture passed the complete skill/canvas workflow and initialized a real isolated stdio MCP server, discovered both new read tools and successfully read a saved skill and board through the client transport. No paid-provider request was sent and mutating external reviews were not auto-approved. Final images under `artifacts/skills-canvas-20261202/ui-final` were inspected after the spacing correction.
- Final refinement: All 296 tests now pass, including deskspace-owned batch layout/rename and protection against connector-to-connector attachments. Canvas tool-rail wheel input scrolls its own controls, and a renamed panel header follows the window title. The exported SKILL.md passed the bundled skill validator through the available Python runner.
- Resource check: The earlier samples were taken during startup and were not steady idle measurements. The final unchanged renderer used 31.3 ms CPU over a warmed three-second visible sample and 15.6 ms hidden. Whole-fixture private memory was 163.0 MB visible and 163.9 MB hidden after several edit/preview/MCP workflows. These are short framework-dependent process samples, not a long-running memory guarantee. Temporary bitmap-cache experiments did not help and were removed. No new runtime dependency, always-running worker or idle rendering subscription was added. Final workflow and resource evidence is under `artifacts/skills-canvas-20261202/ui-release`.
- Deployment: Published source `cf7601808aef4f3f910c914cd793514ce266c1ae` to `artifacts/skills-canvas-20261202-final/release/WindowsDock-win-x64/payload`. All 435 payload hashes and the ZIP checksum passed. Controller 31740, monitor 41448 and dashboard 41872 run from this release. Startup points to it and its probe returned zero without creating a duplicate controller. Explorer remained the deployment's original process 23008. The native launcher opened Dashboard in 1,376 ms on its first request. The final window probe found an uncloaked, input-enabled 896 by 454 dashboard on screen. The monitor sampled 35.2 MB private memory and zero measured CPU over three seconds. Archive SHA256: `5c356fdb037fa275ca8777e5f227b097cc82b9c4be2503c8b3a8d0b17783ddbe`. Installed evidence is under `artifacts/skills-canvas-20261202-final`.
- Native layout verification: Full native appearance is active, with ten realized taskbar buttons, zero clipping of those buttons and zero overlapping regions. The raw inspector also counts one recycled visual at the exact cleared-element parking position, giving eleven visual children and one raw clipped count. The verification retains both raw and realized counts and excludes only that exact parking signature, following [the WinUI repeater's cleared-element arrangement](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/Repeater/ItemsRepeater.cpp). The production inspector's raw exit code remains two for that recycled visual. No taskbar layout or native binary was changed to make the check pass.
- Limits and remaining work: None for this feature increment. Physical drag/touch, mixed DPI and a live paid-provider skill-writing request remain separate verification limits. Existing external MCP processes use an older executable and were left intact. External clients need their command pointed to the updated release and their connection restarted. Native assistant chats use the new tools immediately.

## Let agents edit project canvases

- Status: Built, verified and deployed in the skill/canvas release from `cf76018`.
- Scope: Give native assistants and connected coding agents access to read and edit standalone or deskspace-owned canvas boards.
- Acceptance criteria: Agents can discover/read boards and propose coherent edits to notes, shapes, text, connectors and layout. Show an accurate review before applying. Validate operation targets and geometry, respect locks, reject stale proposals and apply a batch atomically as an undoable change. Existing boards and picture data stay intact. An open canvas picks up accepted agent edits without discarding a current text edit or drag. Verify actual tool calls and persistence with isolated data.
- Implementation: Added paged board reads with IDs and revisions, reviewed standalone creation and batched add/update/move/delete/group/align/rename operations for all assistant characters and coding MCP clients. Local keys let a batch create shapes and their connectors. Validation, locked-target and incident-connector checks, a fresh-content revision check and the existing mutex-protected history prevent partial or stale updates. A file watcher runs only for a visible canvas, refreshes external changes and waits while text or drag interactions are active. Conflicting inline text remains available to copy or cancel rather than overwriting an accepted edit.
- Verification: All 25 focused skill/canvas/agent tests pass. Seven new agent-edit tests cover reviewed native tool flow, single-step undo/redo, stale proposals, invalid batches, locked frames and incident connectors, paged full-text reads and new connected standalone boards. The isolated WPF fixture also passed real cross-process edits, visible-board refresh, preservation of an unsent conflicting draft, conflict rejection, cancellation/reload and hidden-board refresh on return.
- Full verification: All 294 tests pass. The real isolated MCP transport discovered and read the canvas tool successfully. Cross-process edit and draft-conflict checks passed in the final WPF workflow. Evidence is under `artifacts/skills-canvas-20261202/ui-final` and `test-results`.
- Final refinement verification: All 296 tests pass in `skills-canvas-deploy.trx`. Added coverage exercises a deskspace-owned board, grouped alignment/movement, renaming and isolation from another board. A connector cannot attach to another connector. The final native workflow and MCP read checks pass under `ui-release`.
- Deployment outcome: Included in the running, startup-registered release above. All 296 managed tests, native WPF workflow checks, cross-process conflict/refresh checks and real MCP read/discovery checks passed before packaging.
- Limits and remaining work: None for the implemented board tools. Physical input and a live model-generated edit remain separate verification limits. New canvas/skill capabilities are available to native assistant chats. Sandboxed coding jobs retain their existing workspace boundary and can use explicitly assigned skill instructions, while external MCP clients require the updated executable and a reconnect.

## Hide on outside clicks and resume for forty seconds

- Status: Built, verified and deployed from `4a1c5c3`. The updated native controller, monitor and dashboard are running. Additional visual checks were stopped when the owner pressed Escape in Computer Use.
- Scope: Clicking another window or the desktop hides the dock's open surfaces. Reopening within forty seconds restores the same page and chat/game context. After the interval, reopen the main dashboard. Preserve saved games, chat drafts, locked panels and background jobs, and keep the modified native taskbar integration.
- Acceptance criteria: Outside clicks dismiss visible dock surfaces in the native-controller build, while clicks within the dock, owned popups and file dialogs keep their interactions usable. A short return preserves Agents/Play and other current views without reconstructing or losing their state. The forty-second boundary behaves consistently across launcher paths and idle cleanup. Verify actual activation/input paths, state retention, timers/search cancellation and startup/native layout after deployment. Preserve the completed classic-games work and commit/push milestones.
- Remaining work: Physical clicks without activation, dragging/touch and mixed-DPI behavior remain hands-on checks. Exact timeout and retained view identity passed the isolated fixture. Further installed visual inspection was stopped by the owner.
- Run follow-up: The owner asked to run the app. Inspect the current process/session state, launch the registered stable build and bring Dashboard up while completing the pending return-behavior build. Record which version is actually running.
- Startup finding: Windows is now build 26300 (26H2). The last deployed native controller requires exactly build 26200 and exits before attaching. Extend its safe minimum-build check, build a fresh native module and verify real native appearance/layout on the current Explorer before replacing the installed release. The initial standalone debug launch is not evidence of a running modified taskbar.
- Recovery outcome: The rebuilt native controller and `NativeTaskbar.Resume.dll` attached fully to Explorer 14372 on build 26300. The native layout test passes and live inspection reports nine original/native taskbar items, zero clipping and zero overlaps. Controller 26192 is running from `artifacts/dock-resume-20261130/trial/payload` with the last stable classic-games managed payload. The dashboard visibility signal confirms it opened. The forty-second behavior is still being verified before the final package replaces this recovery build.
- Implementation: Added a temporary hide path that retains the live view and its controls rather than closing or rebuilding them. The main launcher and agent grid restore the cached surface before forty seconds, including compact coding views, hosted widgets and floating tools. Expired returns open Today. Idle cleanup cannot discard the coding pane during the return interval. Short-lived checkpoints retain page/chat/coding identity if the ready process has to be recreated. Outside detection observes foreground changes and outside button presses only while dock surfaces are visible, never consumes input, protects owned dialogs and defers while a drag holds capture. Explicit close and lock behavior remains separate.
- Frame correction: A visible dashboard could retain `WS_EX_TRANSPARENT` after WPF had already removed `WS_EX_LAYERED`, because the old show path only cleared both when the layered flag remained set. The visible path now clears either stale flag. This prevents clicks from passing through the visible panel and includes a dedicated native-HWND regression test.
- Verification so far: All 269 managed tests pass, including exact timeout boundaries, checkpoint compatibility and a native HWND regression that removes the layered bit while leaving click-through set, then verifies the visible path clears both. The final semantic WPF fixture passed Play/game object identity through 39.999 seconds, the exact forty-second Today fallback, compact Agents pane/draft identity, idle-cleanup grace, main and grid launcher returns, owned popup/modal handling, locked hosted and floating tool state, saved checkpoints and fresh-window preparation. Its native focus/click injection was disabled because the fixture could not reliably own foreground focus; physical callback behavior remains a separate live check. Evidence is under `artifacts/dock-resume-20261130/ui-cache-verified`. The native Release build and layout test pass on Windows 26300, and the recovery dashboard is visible, uncloaked and on screen according to the live HWND probe.
- Final deployment and run outcome: Application source `4a1c5c31817757f2d49244d821eece569ceb3f95` is committed and pushed. The controller (6208), monitor (29376) and dashboard (10648) run from `artifacts/dock-resume-20261130/release/WindowsDock-win-x64/payload`. All 435 payload hashes and the archive checksum passed. Startup now points to this release, its probe returned zero without duplicating the controller, and Explorer stayed in process 14372. Installed native inspection reports full appearance, nine original/native items, zero clipping and zero overlapping regions. The live dashboard was foreground, uncloaked, on screen and free of stale layered/click-through flags. Evidence is under `artifacts/dock-resume-20261130`, including `installed-verification.json` and `installed-window.json`.
- Live return verification: Moving focus to an existing outside PDF window hid Dashboard, wrote a temporary Play checkpoint and reopened the same dashboard process through the native launcher about six seconds later. `installed-focus-return.json` records that successful check. The following screenshot check was stopped by the owner's physical Escape key. No further Computer Use or timeout testing was performed after that stop. The exact forty-second fallback remains verified by the semantic fixture rather than a completed physical installed-session test.

## Add Minesweeper, Solitaire, Chess and another game

- Status: Built, verified and deployed from `3856508`.
- Scope: Add Minesweeper, Klondike Solitaire and Chess to Play. The owner also requested another game outside the previous shortlist, so add Reversi. Preserve the current native black UI, pool and casino integrations, and lightweight idle behavior. Commit and push milestones and launch the stable build.
- Acceptance criteria: Minesweeper has standard difficulties, a safe first reveal, flags, flood/chord reveals, win/loss and saved progress. Solitaire supports draw-one/draw-three, legal tableau/foundation moves, stock recycling, undo, hints and saved progress. Chess enforces legal moves including check, castling, en passant and promotion, identifies game endings, supports local two-player and an offline computer, and saves games. Reversi supports legal flips, forced passes, local two-player and an offline computer. Every game has clear controls and finite action feedback, stops work while hidden and preserves existing games. Verify game rules, save round-trips and actual UI routes, then package and inspect the installed native taskbar.
- Implementation: Added native models and Play views for all four games. Minesweeper has three difficulties, safe first-click generation, flood/chord reveals, flags, paused timing and per-difficulty saves/bests. Klondike has draw-one/draw-three saves, stock recycling, click/drag and keyboard moves, foundations, undo, hints and auto-finish. Chess has legal move filtering, castling, en passant, four promotion choices, SAN history, takeback, flipping, hints, resignation, draw claims and automatic draw endings. Chess and Reversi support local two-player and bounded offline computer searches with three difficulties. Reversi includes bracket flips, forced passes and scoring. Finite native effects stop while hidden, and the last selected game and view sizes are remembered. The table and piece drawings are native, with no added runtime, package or network dependency.
- Verification: The Release build is warning-free and all 264 managed tests pass. New tests cover Mines generation/reveal/flags/chords and saves, Solitaire legality/recycling/foundation/reveal/undo/auto-finish and saves, Chess reference move counts through 97,862 nodes in the castling test position, pins, en passant, promotions, checkmate, stalemate, repetition/material/move-count draws, search cancellation and saves, and Reversi legal moves/flips/forced passes/completed games/search cancellation. The final WPF fixture passed normal Play routes, active-only Mines timing, hidden/parked pause, keyboard flags and draws, native wheel bypass, draw modes and click moves, computer replies and cancellation, takebacks, hints, flipping, compact underpromotion, explicit draw claims, auto-finish/undo, remembered sizes and saved progress. Final screens and finite card/chess animation previews are under `artifacts/classic-games-20261127/ui-release` and were visually inspected. Tests use isolated data and do not change the real games or wallet.
- Resource verification: No classic view retains an animation clock at rest or when hidden. The card scene initially consumed about 600 ms CPU in a three-second idle sample despite no managed repaints. Caching its composed table reduced two comparable samples to 31 ms each. A warmed fresh Solitaire dashboard used 119.7 to 127.3 MB private memory, with zero measured CPU during a three-second hidden sample. Separate warmed Mines/Chess/Reversi samples used 0 to 94 ms CPU per three seconds. These are short whole-process fixture samples, not a long-running memory guarantee. Mines has a one-second clock only during visible active play; AI work is bounded and cancelled on hide/park/unload.
- Deployment: The running controller, monitor and dashboard use `artifacts/classic-games-20261127/release/WindowsDock-win-x64/payload`. All 434 payload hashes and the ZIP checksum passed. Startup points to this release, the launcher opened Dashboard in 374 ms, and the startup command returned successfully without a duplicate controller. Live native inspection on November 30 reports full appearance, eight original/native items, zero clipped items and zero overlapping regions in the same Explorer 22716. The archive SHA256 is `f5d06e52033d17b7b075605dca1203cc848ec5bf509b2deff0ba09d560b54258`. Verification records are under `artifacts/classic-games-20261127`.
- Limits and remaining work: None for the implemented classic-games increment. Offline opponents have no claimed Elo rating. Games are untimed and local. Physical dragging/touch and mixed-DPI use remain hands-on checks, separate from the routed UI fixtures. Continue the new outside-click/resume request above.

## Pool with scroll-wheel shot power

- Status: Built, verified and deployed from committed source `3c81049`.
- Scope: Add a playable pool game to Play, using mouse aiming and the wheel to adjust shot strength. Integrate it with the existing game navigation and native visual style.
- Follow-up scope: Include a cue-ball projection guide with a ghost ball at first contact and short projected cue/object-ball paths. Keep projections legible and inexpensive while aiming, with an option to hide them.
- Mode expansion: Add an offline computer opponent and multiplayer. The owner clarified that multiplayer means two players sharing one PC. Deliver local two-player, computer and practice modes. No network room is required by the clarified request.
- Acceptance criteria: Balls roll, collide and enter pockets consistently, aiming and power are clear, the wheel changes shot power without scrolling the dashboard, shots cannot overlap while balls move, and resetting or leaving cleans up simulation work. Provide usable keyboard alternatives, local turn switching, offline computer play, separate saved modes and verify physics and input routing.
- Implementation: Added Pool to Play with practice, offline computer and two-player modes on one PC. The native table includes collision and pocket physics, arcade eight-ball turns and fouls, cue placement, power controls, an optional first-contact ghost and projected cue/object-ball paths, three computer difficulties and separate saved tables. Motion runs only while a shot or short effect is active.
- Verification: The Release build is warning-free and all 240 managed tests pass. Tests cover racks, break collisions, settled shots, scratches and placement, group and eight-ball outcomes, projection geometry, computer placement and actual potting, saved-state independence and malformed coordinates. The final native WPF fixture passed actual UI entry, wheel power and native gesture bypass, duplicate-shot protection, local turn switching and keyboard cue placement, automatic computer turns and cancellation while hidden, saved mode isolation, compact sizing, instant shots and parked/hidden cleanup. Screens and motion were captured under `artifacts/pool-20261127/ui-final` and visually inspected.
- Resource check: The pool uses frozen native table/ball drawings and no idle frame subscription. After warmup, four-second whole-dashboard samples used 109 ms CPU with pool visible and 16 ms hidden, versus 234 ms on Today. Private memory was 128.4 MB visible and 123.3 MB hidden. These are short fixture samples, not a long-running memory guarantee. The earlier sample immediately after several shots and recording previews included startup and cleanup activity and was not treated as steady state.
- Deployment: All 434 payload hashes and the ZIP checksum passed. The native controller, monitor and prepared dashboard are running from `artifacts/pool-20261127/release/WindowsDock-win-x64/payload`, with startup updated to the same release. The launcher opened and dismissed Dashboard in 332 ms. Full native appearance attached to the existing Explorer 22716, with all eight native items present, no clipping and no overlapping regions. The startup probe exited successfully without another controller. The background monitor used 24.8 MB private memory and no measurable CPU in a three-second sample. The package retains the clipboard/shelf, casino and AirPods features. Archive SHA256: `50b100bf5952c90bed9ad5b7147c4a42fa3e75a5f236f7f6a5a370b31056225f`.
- Limits and remaining work: None for the implemented pool increment. The game uses arcade eight-ball rules, without spin or a call-pocket tournament ruleset. Physical input and mixed-DPI use remain separate hands-on checks. Actual future sign-in behavior has not been observed beyond registration and the startup-command probe.

## Finish game animations and plan the next additions

- Status: Built, verified and deployed with the Pool release. The proposed additions are listed below for the owner's choice.
- Scope: Audit the other existing games and add missing action and outcome animations. Plan additional games and useful dock features, without treating those ideas as approved implementations.
- Acceptance criteria: List the existing game surfaces and verify their animation coverage, add meaningful finite effects where missing, respect reduced motion and stop hidden animations, verify gameplay and lifecycle behavior, and provide a concrete shortlist of games and utility features in chat.
- Implementation: Token snake now interpolates movement, bursts when eating and briefly shakes on a loss. Copycat portraits and tile lighting animate through each real sequence step. Effects are finite and removed while hidden or parked, and Copycat can replay an incomplete round on resume without losing or double-counting its score. The existing casino already animates cards, wagers, reels, wheels, dice and results, and poker shares its table flow. A small clipboard listener correction resets its bounded busy retry allowance for each new clipboard event.
- Verification: The final native UI fixture passed visible Snake/Copycat motion, hidden clock cleanup, Copycat resume, repeated hide and unload without errors. All 240 managed tests pass, including partial-round replay and score preservation.
- Proposed additions: Minesweeper was approved in the newer classic-games request above. Nine-ball, trick-shot layouts, carrom and 2048 remain unapproved ideas. Useful proposed increments include on-demand clipboard OCR, saved shelf collections, paste-as transformations, optional clip expiry and per-app history rules.
- Outcome: Motion changes are in the running Pool release. The chat response supplies the proposed games and utility shortlist, without implementing unapproved additions.
- Remaining work: None for the animation increment. Proposed additions await the owner's selection.

## Clipboard history, raw formats and a document shelf

- Status: Built, verified and deployed from committed source `36f095a`.
- Scope: Add persistent clipboard history, previews and export for copied images, PDFs and other supported content, inspection of the raw clipboard formats, and a dock-owned document shelf for saved items. Preserve the ongoing taskbar verification request.
- Acceptance criteria: Capture supported clipboard changes without freezing the shell, browse and restore history, save copied images or file/document data to a chosen location, inspect text and raw format information, and save/import/open/remove items in a persistent document shelf. Support content limits and unavailable clipboard data without losing previous entries. Reuse the dock's current native UI and storage patterns, verify persistence and exports, and leave the updated stable build running.
- Implementation: Added dock-owned encrypted clipboard/shelf storage, an event-driven Win32 clipboard listener in the existing monitor, recent history, deduplication, pause/resume, pin migration, search and filters. Text, portable image data and copied files can be restored. Previews and raw format inspection stay inline, and export supports original bytes or ordinary UTF-8 text. The document shelf copies imported/captured files, supports names and tags, and retains items independently of the original file or history pruning. Clipboard and shelf widgets are accessible from Widgets and Desk. Raw format selection is remembered without being replaced by temporary fallbacks for other content types.
- Verification: The Release build is warning-free and all 230 managed tests pass. Tests cover deduplication, preserved pins/shelf flags, encrypted storage, exact PDF export after deleting the source, name/tag search, retention and clear behavior, migration, native listener shutdown, raw byte previews, path safety, authenticated payloads and UTF-8 versus raw export. A private noninteractive clipboard fixture passed actual native Unicode/HTML, PNG/DIB and PDF capture/restore, history exclusions, self-copy suppression and clipboard-update events without changing the interactive clipboard. The final Windows UI fixture passed widget entry, inline HTML raw data, image/PDF previews, name/tag updates, shelf persistence and remembered raw selection. Native clipboard evidence is under `artifacts/clipboard-shelf-20261127/native-clipboard-4`, UI evidence under `ui-final`, and test results under `test-results`.
- Limits: Retains up to 100 unpinned recent items and 128 MB of unpinned history, with 32 MB per captured item or imported file. Pinned and shelf items survive automatic pruning and Clear history. The raw viewer lists source-owned handles/deferred formats that cannot be retained as bytes, rather than inventing data. Copying selected text from a PDF does not include the entire PDF. The shelf provides file previews and name/tag search; the existing upload-only File library retains its separate document index. Plaintext copies are created only for explicit open/copy-file/drag/export actions; materialized working copies are cleaned after seven days on monitor startup when they can be removed.
- Deployment: All 434 payload hashes and the ZIP checksum passed. The controller, monitor and dashboard are running from `artifacts/clipboard-shelf-20261127/release/WindowsDock-win-x64/payload`. Startup points to this release. The native launcher opened and dismissed Dashboard in 330 ms, and the full native taskbar attached to the same Explorer 22716. The package preserves the AirPods backend and the casino redesign. Archive SHA256 is `57490c868c93924539fbac114945dd9c252ed967fbc8b90c9eb676ff4db988a0`.
- Remaining work: None for this implemented clipboard/shelf increment. Pool and the game animation follow-up are now included in the running Pool release. Future real sign-in behavior remains a separate live check.

## Verify taskbar recovery while the owner is remote

- Status: Native geometry and controller restart verified, with the corrected binaries deployed in both the clipboard/shelf and Pool releases.
- Scope: Continue the taskbar investigation and verification without depending on an in-person icon check. Inspect native app-button layout, the tray and dock controls for clipping or overlap. Exercise controller recovery and relaunch and leave the corrected build running.
- Acceptance criteria: Obtain live native layout evidence for app buttons and controls, fix any discovered clipping, verify the full native attachment across a controlled restart and the dashboard launcher, preserve other apps and saved data, and commit and push the result. Report any remaining limits of remote verification.
- Implementation: Added an on-demand native `--inspect <controller PID>` command. It reads actual root, app-item, controls and tray bounds on Explorer's UI thread, without logging app captions. Inspection reuses the existing timer and does no tree walk while idle. A small weak-root cache can survive controller changes and is released when the taskbar window is destroyed. The failed-subscription recovery can consult it without creating another island.
- Verification so far: Native Release builds and all 11 native geometry checks pass. Live snapshots before and after a controller restart in Explorer 22716 report eight original/native items, zero clipped items and zero overlapping regions. The same checks passed while Dashboard was open. The full native styling reattached without an Explorer restart. Evidence is in `artifacts/taskbar-fix-20261127/layout-1.json`, `layout-after-restart.json` and `layout-dashboard-open.json`.
- Outcome: The Pool release is running with the inspected native binaries. Controller 2912 reattached to the same Explorer 22716. Live inspection still shows eight original/native app items, zero clipped items and zero overlapping regions. Startup and the native dashboard launcher passed, and unrelated dock MCP processes were preserved. Evidence is under `artifacts/pool-20261127/installed-layout.json`, `installed-verification.json` and `deployment-final-result.json`.
- Remaining work: None for the remote geometry, relaunch and startup-command checks. Physical touch and mixed-DPI checks remain open. The stale-session cache recovery branch has not yet been forced successfully, so it is not claimed as verified by the ordinary restart check.

## Restore the modified taskbar and visible app icons

- Status: Full native appearance restored and relaunched. Physical icon visibility confirmation remains pending.
- Scope: The running release appears as the default Windows taskbar with a dock overlay, and some app icons are obscured. Diagnose the actual installed taskbar integration, restore accessible native app buttons, and relaunch the dock with the intended taskbar appearance.
- Acceptance criteria: One dock controller is running, native app buttons and the tray remain visible and usable, the dock is attached to the taskbar without covering app buttons, and the installed appearance and launcher are verified. Preserve running apps and saved data. Record any compatibility fallback explicitly.
- Cause: Explorer's visual-tree subscription failed with `0x8000FFFF` before any element callbacks. The previous release accepted an embedded-controls fallback as a successful deployment, leaving the default taskbar plus another controls panel. That did not satisfy the requested full taskbar design and could obscure native app buttons.
- Implementation: The failed-subscription path now attempts recovery of the existing primary XAML root on its own UI thread. If that is unavailable, it leaves native app buttons alone and retries full styling, without creating the overlay island or signalling a successful appearance attachment. README now describes this behavior.
- Live recovery: Gracefully detached the old controller and verified that the new recovery attempt left the existing taskbar unobstructed. The stale session still exposed no usable root, so restarted Explorer and restored the one open File Explorer folder. All 51 tracked processes belonging to the other running apps remained alive. The new controller then reported `Native dock active in Explorer 22716` and the Explorer module logged `Taskbar styled`, rather than the embedded-controls message.
- Verification: The native x64 Release build passed. Exactly one controller, 36060, is running with its monitor and dashboard from `artifacts/taskbar-fix-20261127/trial-1/payload`, retaining the casino and AirPods managed binaries. The native launcher opened and dismissed Dashboard in 19 ms. Startup points to this payload and invoking the startup command exited successfully without another controller. `artifacts/taskbar-fix-20261127/verification.json` records the checks. The 221 managed tests passed for the unchanged managed source in the preceding release, and were not rerun for this native-only change.
- Limits and remaining work: The root-recovery attempt could not repair the stale Explorer session, so its successful recovery branch remains unverified. The failure behavior and normal full-style attachment were exercised live. The computer-use inventory does not expose the taskbar as a targetable window, so physical icon visibility is awaiting the optional user check rather than being inferred from a screenshot. Mixed-DPI displays, physical gestures and future sign-in behavior still need their existing live checks.

## Redesign the casino and integrate poker

- Status: Built, verified and deployed from committed source `640ce9c`.
- Scope: Give the casino a substantial visual and interaction redesign with animated dealing, bets, game outcomes and transitions. Integrate poker and its tournament, practice and review flows into one casino experience while retaining progress and saves. Match the dock's native black UI and keep background resource use low.
- Acceptance criteria: A coherent casino lobby and shared navigation lead to every existing game and poker mode. Poker uses the same visual table language, balance context and return path as the other games. Existing cash, tournament and training saves remain readable. Card, chip, reel, dice and result animations communicate real game actions, respect reduced motion and stop when their view is hidden or closed. Controls remain responsive and cannot duplicate wagers during transitions. Verify relevant game logic, normal UI entry points, saved progress, animation cleanup and an updated running package. Commit and push milestones using the owner's configured identity.
- Remaining work: None for the implemented redesign. Physical touch gestures and mixed-DPI display transitions remain unverified.
- Implementation: Replaced the text menu and small card rows with an illustrated lobby and shared native table renderer. Added original vector cards, chips, felt, reels, wheels, dice and a tournament trophy. Cash poker, tournament, practice and review now use one casino shell and shared navigation. The expanded casino view is remembered and supports F11, while leaving restores the normal dock size. Dealing, reveal flips, betting chips, reel stops, wheel motion, dice rolls and win bursts use finite WPF animation clocks. Frozen card art and felt are reused, with no casino idle rendering loop. Existing saves and separate bankrolls remain unchanged.
- Verification: The Release build succeeds without warnings and all 221 tests pass. New tests cover public-card presentation, hidden opponents in folded replays, recorded wheel pockets, real dice and reel results, and keno picks. The final Windows workflow fixture passed all poker routes in one window, cash/practice/tournament save isolation, targeted review, duplicate wager protection, animation completion and hide cleanup, instant results, remembered compact/expanded sizing, and restoration of the normal dock size. Rendered screens were visually inspected and native animation previews were recorded under `artifacts/casino-20261127/ui-final`. The fixture uses isolated data, so its bets do not change the real wallet.
- Resource verification: Frozen card and felt drawings are reused and the casino adds no idle rendering callback. A dedicated fixture recorded zero active casino animation clocks both visible and hidden. Four-second samples used 266 ms CPU with the casino visible and 31 ms hidden, compared with 109 ms on Today. Whole-fixture private memory was 142.6 MB for the casino and 151.3 MB on Today. These short process-wide samples include the existing dashboard, runtime and background work and are not a long-running performance guarantee. The earlier sample immediately after recording all previews included 1,516 ms CPU over two seconds and was not treated as steady-state evidence.
- Deployment: All 433 payload hashes and the archive checksum passed. Published `WindowsDock-20261127-casino-win-x64.zip` with SHA256 `3ca5a370dd20cfe43525a609393b48076d8bf227cfc4f830a0124c94bda6377e`. The controller, monitor and prepared dashboard are running from `artifacts/casino-20261127/release/WindowsDock-win-x64/payload`. The installed taskbar launcher opened and dismissed Dashboard in 288 ms. Startup registration points to this release and the startup command exited successfully without duplicating the controller. Explorer remained process 2252 and the controller error log is empty. The existing AirPods backend and native binaries are preserved in this package.
- Motion preference: The real wallet had instant results enabled. To fulfill the requested animated experience, changed only its `Instant` preference to false through the normal mutex-protected settings update. Existing balance, cards, history, opponent and theme were preserved. Casino > Settings > Reveal results instantly can disable motion again, and Windows reduced-motion and High Contrast settings still take precedence.
- Limits: The installed Explorer session still uses the embedded native taskbar controls fallback. UI workflow tests operated real WPF controls in a fixture, not physical touch input. The installed window was not exposed by the Windows automation helper, so final installed casino navigation was not verified through that helper. Installed launcher/startup checks and preference persistence were verified separately. Cash, tournament and practice save schemas and game rules are unchanged.

## Integrate WPods features without adding an always-running UI

- Status: Integration built, verified and deployed. Physical device validation remains pending.
- Scope: First commit and push the current checkout, then integrate the features of `https://github.com/FPNDev/wpods` into the dock. Preserve the native taskbar, existing audio controls and saved data. Keep new monitoring, processing and device UI lightweight.
- Acceptance criteria: Record a pinned upstream feature inventory, provide dock access to supported AirPods connection, battery, listening, microphone, accessibility, automation and audio features, and distinguish unsupported hardware from failed commands. Keep expensive audio models and capture pipelines inactive unless enabled and in use. Avoid adding a permanently running browser UI. Verify protocol handling, settings persistence, lifecycle and idle resource use, build the application, and commit and push the resulting work under the owner's configured identity.
- Initial findings: The checkout has the previous taskbar visibility change and its investigation notes uncommitted. WPods is a C# project with an extended AirPods feature set and separate background and audio components. Its advanced microphone support depends on more than ordinary Windows Bluetooth APIs.
- Initial checkpoint: Committed and pushed the pre-existing taskbar work as `eb422a6` before implementing the AirPods integration.
- Follow-up scope: Launch the updated dock as soon as a stable build is ready, then update its startup registration to that release and verify the native launcher without restarting Explorer.
- Implementation: Added a native AirPods widget with device, microphone, mixer, shortcuts and setup pages. Vendored the pinned GPL WPods application source with its original notices. A separate adapted backend retains its complete device/audio logic while replacing WebView2 panes with private redirected streams and suppressing standalone windows and the tray icon. Monitoring is off by default, the backend stops after unused views close, and model processing remains capture-driven. The release build shares runtime files with the existing dashboard. `docs/airpods-features.md` maps the upstream features and required hardware setup.
- Initial verification: The first managed build and all 211 regression tests passed, including state merge, per-pair isolation, detach clearing, preference persistence, popup isolation and missing-engine checks. The headless backend built without warnings. Later checks below supersede this initial result.
- Stable-build launch outcome: The first 433-file package passed its payload hashes, archive checksum and packaged backend diagnostic and was launched from `artifacts/wpods-20261127/release-stable-1` while final checks continued. Explorer selected its embedded native taskbar controls. The initial deployment check required the full native appearance and rolled back, then the embedded path was accepted and its launcher opened and dismissed Dashboard in 124 ms without an Explorer restart.
- Follow-up verification: All 213 tests pass, including microphone-stage state isolation and formatted provider errors. A Windows fixture rendered all five pages, the actual upstream model catalog, mixer devices and all 26 hotkey actions. A packaged headless process initialized with native assets extracted from the hash-verified official installer and round-tripped mic-model and hotkey settings. It used 19.1 MB of private memory, loaded neither WebView nor suppression runtimes, and exited when its input pipe closed. No drivers were installed and no live AirPods control/audio claim follows from that check.
- Final deployment: Published the committed source `faa1b2f` with the already verified native binaries after confirming their source was unchanged. All 433 payload hashes and the final archive checksum passed. The final native controller, monitor and dashboard are running from `artifacts/wpods-20261127/release-stable-2`. The launcher opened and dismissed Dashboard in 372 ms, startup points to this release, and invoking the startup command exited successfully without creating another controller. Explorer stayed in process 2252 throughout.
- Final resource and lifecycle verification: The final packaged backend initialized with fresh settings using GTCRN Standard, light DFN3 Voice Isolation and Raw Wide Spectrum. It sampled 18.2 MB of private memory before capture. A self-contained Windows fixture started the actual native-backed worker when its AirPods view opened, observed its exit after the 15-second unused lease, and reopened the view with a fresh worker. Monitoring stayed off and all fixture workers exited. The earlier framework-dependent lifecycle harness could not start beside a self-contained runtime and was replaced with a correctly published harness. This was a test packaging issue.
- Limits and remaining work: The system Bluetooth bridge and signed USB/IP driver were not installed during these checks. Device connection takeover, audible audio/mic quality, worn detection, nearby behavior and health sensors still need a supported pair and adapter with that bridge installed. Use AirPods > Setup for the one-time upstream installer. The measured worker memory excludes the separate bridge service. Explorer is using embedded native taskbar controls rather than the full native appearance. General dock setup text remains in the dock's language.

## Build the seven coding, canvas, and project increments

- Status: Built, verified and deployed. Startup points to the verified release.
- Scope: Implement all seven increments selected from the previous response. Add canvas multi-selection, grouping, alignment and redo, frames and locking with a minimap, export and version recovery, agent tasks linked to selected board content, progressive coding replies with reconnect handling and model-aware thinking choices, resumable background jobs, and project pages linking existing dock resources.
- Acceptance criteria: Existing boards and jobs remain readable. Selection operations and undo preserve connectors. Frames move their contents and locked items resist edits. Exports and editable backups include images, and recovery can restore a saved version. Agent task briefs and results refer back to their source board. Shared coding sessions stream events, recover state after reconnecting, and use available model capabilities. Interrupted jobs retain checkpoints and resume through their existing workspace or conversation. Project links open original resources and removing a link preserves its target. Verify normal Windows UI entry points, run relevant regression checks, build and install the completed release, and commit milestones under the configured owner identity.
- Built: Added selection, group editing, alignment, frames, locking, a minimap, persistent history, PNG/PDF and editable-board export, recoverable versions, board-linked agent tasks and results, project resource links, coding event streaming and reconnect handling, model capability discovery, and saved job checkpoints with coding-session continuation.
- Verification: All 203 tests pass. New checks cover group connector remapping, locked frame contents, rotated alignment, persisted undo and recovery, image backups, invalid import isolation, project link isolation, full retained drafts, streamed messages, connection recovery, and next-turn settings when live switching is disabled. A Windows fixture passed selection, frames, undo/redo, PNG/PDF/backup export, version restoration, selected agent context, board-linked job results, checkpoint resumption, and project linking and unlinking. PNGs were visually inspected and the generated PDF was parsed to verify its image content. A signed-in shared Codex server passed progressive replies, steering, active model and thinking changes, and interruption. A real coding run persisted and resumed its session ID.
- Provider requirement: Active settings changes require the host's `step_model_switching` feature. The UI explains that requirement and has an Apply to next turn action. Shared-session attachment was checked against a saved chat with a completed seed turn. Private desktop connections still use their existing saved-copy flow.
- Deployment: Published committed application source from `f3461be` into `artifacts/seven-increments/release-20261121`. All 319 payload hashes and the archive checksum passed. Gracefully restored and stopped the previous controller, then launched the new full native dock in the same Explorer process. The installed controller, monitor and prepared dashboard are running. The native launcher event opened Dashboard in 552 ms on its first request and dismissed it again. The existing startup registration now points to this release, and invoking that command exited successfully without creating another controller. The hidden dashboard sampled about 101 to 114 MB of private memory. No Explorer restart was needed.
- Limits and remaining work: Physical pointer and mixed-DPI checks remain outside the automated fixtures. Native launcher verification used its event interface. The pre-existing taskbar visibility edits remain uncommitted and were excluded from this release. Private desktop attachment and provider approval-hook checks remain separate follow-up work.

## Continue coding controls and standalone canvases after checking the running build

- Status: Verified and deployed. Startup now launches the verified release.
- Scope: Continue the coding chat controls and standalone Miro-style canvas request against the latest checkout and running installation.
- Acceptance criteria: Check the current build and deployment first, preserve other unfinished edits, verify the normal entry points for both features, and make the verified version available from the registered startup copy.
- Findings: The feature implementation was committed in `6d3b157`. Later canvas work adds templates, connection points, rotation, paths, fills, borders, and a shaded palette. The latest recorded suite passed 179 tests. On November 19 the running controller and startup registration pointed to the previous `dock-reveal-20261116-105047` installation. Its managed DLL lacks the standalone canvas entry point, coding controls, and newer canvas geometry. The tracker records that newer packages were launched separately and startup still pointed to the earlier copy.
- Follow-up scope: Plan additional improvements after reviewing the current feature gaps. Record priorities, dependencies, and acceptance criteria for the proposed work.
- Verification: All 191 tests passed from a snapshot of the committed application source. Twelve focused cases cover live protocol payloads, turn identity, unsupported server methods, endpoint validation, and standalone board persistence. A Windows fixture created, edited, reopened, and rendered an independent board, then checked coding controls and draft and thinking-choice retention across pane navigation. The signed-in Codex CLI listed models, accepted model and thinking settings, and returned the expected answer in an ephemeral test chat. The 319-file x64 package and archive checksum passed verification.
- Deployment: Stopped the old controller through its restore command, launched the verified native package, and updated the existing sign-in registration. The new controller, monitor, and prepared dashboard are running. Explorer stayed in the same process and the controller reported the full native dock active. The installed native launcher event opened and dismissed Dashboard.
- Follow-up outcome: Added `docs/feature-roadmap.md` with prioritized canvas editing, shared coding controls, recovery, and project integration increments, plus additional feature ideas and completion checks.
- Limits and remaining work: The existing desktop clients' private connections still require a supported shared transport for direct live control. The saved-copy flow is text-only. Real Claude continuation, image and PDF uploads, and provider approval-hook decisions still require live checks. Pointer dragging of canvas anchors and rotation still needs a physical check. The pre-existing taskbar visibility edits are still uncommitted and were excluded from the verified release.

## Make the dock open much faster

- Status: Built, tested and measured on release-mode builds. Running as `artifacts/release-20261118-fast3`.
- Scope: Owner asked to make it work much faster. Taken to mean the dock's own responsiveness: opening the dashboard and moving around it.
- Acceptance criteria: Opening the dashboard no longer waits for an application start, including the first open after sign-in and after long idle. Data shown on reopening is current. The Controls page no longer freezes the interface. Hidden memory use is limited, and the before and after are measured on release builds.
- Findings: Measured on the published build through a stand-in controller: a cold open took 3,403 to 4,658 ms to report visible and used about 4.9 s of CPU, while reopening a live dashboard took 43 to 200 ms. The hidden dashboard exited after 20 seconds, so most opens were cold. In a cold start, about 1.3 s went to loading WPF and the window, 0.55 s to first showing it, and up to 1.6 s to building the page. The audio mixer took 811 to 1,231 ms on the interface thread every time the Controls page was built; other pages took about 12 to 240 ms to build.
- Implementation: The taskbar controller now starts the dashboard with the dock and restarts it if it exits, stopping after three exits within 30 seconds of starting. The dashboard prepares its saved page and first frame while cloaked by Windows, so nothing appears and it takes no focus, then waits hidden instead of exiting after 20 seconds. A request from the taskbar interrupts preparation. A page hidden for 15 seconds or more is rebuilt before it shows, except Chats, the assistant chat and Play, which hold work in progress. While hidden it does no timed work; after 20 seconds it collects memory, returns it to Windows only when memory use is 75% or more, and restarts if private memory passes 900 MB. The audio mixer and output slider now read and write Windows audio on background threads, show the last known values at once, redraw only on a real change, and send only the newest slider position. Profile-guided tiering is off for a lighter start.
- Verification: 179 of 179 tests pass. On a release-mode build driven by a stand-in controller, the first open after background preparation took 296 to 329 ms (3,403 to 4,658 ms before), quick reopens 57 to 98 ms, and opens after idle, including the page refresh and a memory trim, 41 to 138 ms. Controls now builds in 9 to 16 ms and is drawn in 46 to 74 ms (about 830 to 1,230 ms to build before). 150 consecutive opens of a tool panel had a median of 40 ms and a maximum of 90 ms. During preparation a window sampler found the window cloaked, never visible to the user, never focused, and never reporting itself open. Hidden, the dashboard used about 100 to 127 MB of private memory.
- Attach fix: While launching this build, Explorer's element list stopped after 2 entries, before reaching the taskbar, and the dock kept retrying without appearing. The direct attach to the taskbar window now runs whenever the list fails before the taskbar was seen, not only when it returned no entries at all (`Diagnostics.cpp`).
- Limitations: The dashboard now keeps that memory reserved instead of exiting. Two isolated one-second stalls were seen during testing and did not recur in repeated runs, so their cause is unknown. The first open before background preparation finishes, about 2.5 seconds after the dock starts, still has to wait for it. Opening was timed through the stand-in controller, not with real clicks on the taskbar.
- Remaining work: Confirm the feel in normal use.

## Canvas connectors, rotation, line types, fills, borders and a fuller palette

- Status: Built, tested, photographed and running as `artifacts/release-20261118-1200` (from `ca114d2`, which also carries the hosted panels, inline confirmations and canvas restyle). Connection-point dragging and the rotation handle were not exercised with a real pointer.
- Scope: Message received during the UI standardization work. On Project canvases: clip lines and arrows to preset points on shapes; rotate items; add types of lines, shape fills, borders and more colours, including the primary colour with lighter, darker, saturated and muted versions. Launch the build once done.
- Acceptance criteria: Selected shapes show connection points, and dragging from one onto another item clips an arrow between the nearest points, which stay attached when either item moves. Connector ends can be moved to other points. Items can be rotated by a handle and by a number. Lines can be straight, elbow or curved, solid, dashed or dotted, of several widths, with arrowheads at either end, both or neither. Shapes have a fill (or none), a border colour, width and style. The colour picker offers the dock's primary colour and the other hues, each with lighter, darker and muted versions. Old canvases open unchanged. Covered by tests where logic allows, built, photographed and launched.
- Implementation: Canvas items gained rotation, fill (a soft tint, none, or any colour), border colour and width, line routes (straight, elbow, curved), arrowheads (none, end, start, both) and the side each connector end is clipped to; older canvases load with the old look (`DockCanvas.cs`). `DockCanvasGeometry.cs` works out connection points on rotated items, the nearest point to a drop, which sides two items face, elbow corners, curve controls, 15-degree snapping, and the palette. In the editor a selected item shows a dot at the middle of each side; dragging from one draws a line that snaps to the nearest point of whatever item is under the pointer, and dropping there clips an arrow between the two points. Arrows stay clipped when either item is moved or rotated. A selected connector shows its two ends, which can be dragged to another point or item. A handle above the item rotates it (snapping near 15-degree steps, or in steps with Shift), and the sidebar has a degrees box, plus and minus 15, plus 90 and Straighten. The sidebar groups the options as segmented choices: border width, line style, line width, arrowheads, path, and which side each end starts and ends at. Colours are one row each, showing the current swatch; a click opens a palette that starts with the dock's own colour and then seven hues, each from pale to deep and then the same steps muted, a row of neutrals, No fill, and a box for any hex colour. Item text saves when you click away.
- Verification: 179 of 179 tests pass, 10 new for the geometry, snapping, palette and loading older items. A harness seeded a board with a rotated, filled rectangle, a dashed see-through ellipse and a sticky, joined by an elbow connector and a dotted curved connector with heads at both ends, and photographed it before and after selecting the rectangle.
- Limitations: Lines dropped on empty board space are discarded rather than left loose. Only connectors (not loose lines) clip to points. Pointer dragging was not driven by the harness.
- Remaining work: Try the dragging by hand in the running build.

## Keep the taskbar up under the dashboard

- Status: Built and running as `artifacts/release-20261118-1030`. Not yet confirmed on screen.
- Scope: Message received during the popup work: "lock the taskbar to the dashboard". With auto-hide on, the taskbar slid away while the dashboard was open. The owner chose to try holding it up without switching auto-hide off, falling back to switching it off (which makes Windows shrink maximised windows) if that cannot work.
- Acceptance criteria: While the dashboard shows, the auto-hide taskbar stays on screen under it, and maximised windows keep their size and position. When the dashboard closes, the taskbar hides as usual. If the hold cannot be set, the dock falls back to switching auto-hide off.
- Implementation: `TaskbarHold` runs inside Explorer with the dock's taskbar controls. It watches the taskbar window and, while the dashboard is showing, holds back a bottom taskbar's move further down the screen (its slide away). Auto-hide stays on throughout, so the work area never changes. A quarter-second timer finishes the held-back hide once the dashboard closes. Explorer sets a new `TaskbarHeld` session event when the hold is in place; when it is not (the taskbar window belongs to another thread, or the hook fails), the controller switches auto-hide off as before.
- Verification: The native module builds cleanly. After the swap, Explorer logged "Holding the auto-hide taskbar up while the dashboard shows", so the hold is in place and the fallback is not in use. Not seen on screen from this session.
- Limitations: If this Windows build slides the taskbar away by some route other than moving its window, the hold will not catch it; the log will still say it is holding, so it has to be checked by eye. Only a bottom taskbar is handled.
- Remaining work: Owner to open the dashboard with a maximised window behind it and confirm the taskbar stays up and the window does not move.

## Relaunch the dock after it disappeared overnight

- Status: Relaunched; the owner has not yet confirmed it is visible. Exit logging is in the running build `artifacts/release-20261118-1030`.
- Scope: Message received during the popup work: the dock was gone from the taskbar the next morning; launch it again.
- Acceptance criteria: The dock runs and shows on the taskbar again. The reason a dock stops is recorded, so a repeat can be explained.
- Findings: No Windows Dock process was running. No crash was reported to Windows, Explorer had not restarted, and the PC slept from 08:22 to 10:13. The native log ends at 15:42 the day before with no reason, because the controller did not log why it left its loop.
- Implementation: Relaunched `artifacts/release-20261117-1600`; Explorer logged "Taskbar styled", as it did on the previous working launch. The controller now logs whether it stopped because it was asked to, because Explorer exited, or because waiting failed, and `--restore` logs that it requested a stop (`src/NativeTaskbar/Main.cpp`).
- Verification: The native module compiles. The relaunched controller, monitor and dashboard processes are running. The taskbar could not be photographed from this session.
- Remaining work: Owner to confirm the dock is visible. Ship the exit logging in the next build and read it if the dock disappears again.

## Chat delete, rename and hide, and the dashboard no longer moves the window behind it

- Status: Built and tested, and running as `artifacts/release-20261117-1600` (built from a clean worktree at `8dfe02b`, which also carries the pull-down and casino work). Not yet checked by hand in the running app.
- Scope: Message received during the work below. Add delete, rename and hide for assistant chats. When the dashboard opens, the maximised window behind it moves up so it sits above the dock; it should open without disturbing that window.
- Acceptance criteria: Each chat in the Assistant history can be renamed, hidden and deleted without opening another window. Hidden chats leave the list but can be shown again and unhidden. Delete asks first and can be undone. Opening the dashboard leaves the size and position of other windows alone.
- Implementation: The cause of the moving window was the native controller switching taskbar auto-hide off while the panel showed, so the taskbar stayed up. That changes the screen's work area, and Windows resizes every maximised window to stop above the taskbar (in the owner's screenshots the window's bottom row moved from about y=876 to y=824). The controller now leaves auto-hide as the owner set it (`src/NativeTaskbar/Main.cpp`). In the chat history each row shows rename, hide and delete icons while the pointer or keyboard is on it. Rename turns the row into a text box (Enter or clicking away saves, Esc cancels). Hide moves the chat into a Hidden group shown only after "Show hidden chats (n)"; hiding unpins it. Delete turns the row into a short question with Delete and Keep, and sends the chat folder and its files to the Recycle Bin. A chat whose reply is still arriving cannot be changed. `DockChats.SetHidden` and `DockChats.Delete` hold the storage side; `SavedChat` has a new `Hidden` flag, so older chat files load unchanged.
- Verification: 169 of 169 tests pass, including a new one for rename, hide, unhide and delete. A harness seeded four chats in a throwaway data folder, opened the real Assistant page and photographed the list plain, with the row tools showing, with the delete question, and with hidden chats shown.
- Limitations: With auto-hide on, the taskbar may now slide away while the dashboard is open, because nothing holds it up any more; the dashboard keeps its place. The delete-to-Recycle-Bin path was exercised only through the plain-delete test seam, so the real Recycle Bin call has not been run yet.
- Remaining work: Check both in the running build.

## Run the new build

- Status: Running and verified.
- Scope: Message received during the work below. Let the owner use the current build.
- Implementation: Built `6d3b157` with `scripts/Build-WindowsDockRelease.ps1` into `artifacts/release-20261117-1350`. Stopped the previous controller (`artifacts/dock-reveal-20261116-105047`) through its own stop signal, which also ended its monitor, then started the new `NativeTaskbar.exe` from the package's `payload` folder. The previous folder is kept as a fallback.
- Verification: The release build succeeded. The old controller exited within 20 seconds of the signal. The new controller logged one retry while Explorer's taskbar was unavailable, then Explorer logged "Taskbar styled", and its monitor started. `WindowsDock.exe --open` from the new package exited cleanly and Windows UI Automation found the visible 896 by 454 dashboard owned by the new executable.
- Limitations: The taskbar was auto-hidden when checked, so the styled taskbar was confirmed from the log, not a screenshot. The Windows sign-in entry still starts the previous build; turning Start at sign-in off and on in Controls points it at the new one. The two `--dock-mcp` processes used by the coding assistants still run from `artifacts/native-dock` and were left alone. The installer was not used, so nothing was registered in the Start menu.
- Remaining work: None for running the build.

## Fix the casino, polish the Miro-style canvas, and standardize the UI

- Status: In progress.
- Scope: Owner's request after the assistant chat merge. Fix the casino widget, identify the Miro-like canvas and make it look good, and make the UI consistent across the whole app. Preceded by the merge into `main` (`350f4be`) and a commit of the stopped session's coding-control and canvas work (`6d3b157`).
- Acceptance criteria: The casino's broken behaviour is identified, reproduced, fixed and covered by a test where the fault is in logic. The Miro-like surface is named and restyled to match the rest of the dock without losing features. Panels across the app share the same title bar, spacing, buttons, fields and empty states, checked by rendering every reachable surface before and after. Build and all tests pass.
- Findings so far: The Miro-like surface is Project canvases (`DashboardProjectCanvas.cs`, library in `DashboardCanvasLibrary.cs`). The casino engine has no functional fault: a probe played 66 rounds across all 11 tables through the real panel against throwaway data, and every round settled, no action was missing, nothing threw, and the chips added up exactly. What is broken is the panel itself: a 690 by 615 popup whose 11 games hide in a dropdown, cards shown as text for every game except Hold'em, collapsible sections styled like dropdowns, and cramped labels.
- Implementation so far (casino): The casino no longer opens its own 690 by 615 window. It is the third game on the Play page, beside Token snake and Copycat, and Poker's Cash Hold'em and the tournament's back link land there with the right table chosen. The table dropdown became a column of named tiles with a small mark each; the other tables are dimmed while a hand is in play. The table itself is a felt panel with the name, rules and balance on top. Cards are drawn as cards (rank in the corner, a large suit, red or black, face-down backs, and empty places for board cards still to come) for blackjack, three-card poker, video poker and Hold'em, and finished hands are redrawn from the result text, so the last hand stays on the table with a green or red won or lost line. Video poker holds by clicking the cards, which lift with a HELD tag. Stakes are round chips plus a custom amount; bets and the Hold'em opponent are segmented choices. The folded Statistics, History and Settings sections became three small tabs; history replays open inline, and resetting the wallet asks by turning its button into Yes, reset instead of a message box. The main action on every view is the accent button.
- Verification so far (casino): 169 of 169 tests pass. A harness ran a throwaway wallet through the real Play page: blackjack bet and stand, video poker hold and draw, a roulette bet with statistics open, and a Hold'em deal, with each state photographed.
- Implementation so far (Miro-style canvas): Project canvases (`DashboardProjectCanvas.cs`, `DashboardCanvasLibrary.cs`) were the Miro look-alike. The editor's tool dropdown, Add item button and row of text buttons became a floating tool rail down the left of the board, with an icon drawn as the thing each tool makes (pen, connector, sticky, text, rectangle, ellipse, diamond, line, arrow, sticker, picture, chart, table); one click drops that item in the middle of the view, and the pen and connector stay lit while on. The board has a dot grid that pans and zooms with it. Undo, paste and canvas settings float top right; zoom out, the zoom level, zoom in and fit float bottom right. Fit leaves room for these. Deleting a canvas asks by turning its button into Yes, delete instead of a message box. The library is now a shelf of tiles, each with a small live drawing of its board and its item count, and a new canvas can start Blank, as a Kanban board, a mind map or a retro.
- Verification so far (Miro-style canvas): 169 of 169 tests pass. A harness made one canvas from each template in a throwaway data folder, photographed the library, and opened the mind map in the editor.
- Remaining work: Standardize the remaining surfaces.

### Fewer popups, swipe down to dismiss and resume, and agents that run the widgets

- Status: In progress.
- Scope: Message received during the work above. Reduce popup windows as far as possible. Add a downward swipe on the taskbar to dismiss the dock, and reopen it at exactly the same spot. Let the assistants control the dock's widgets fully, including timers, alarms, focus mode, notes, stickies and to-dos.
- Acceptance criteria: Tool panels that open their own window are moved into the dashboard window where practical, and what remains is listed with the reason. A downward swipe dismisses the dock; reopening returns to the same page, assistant, conversation and scroll position, including after the hidden dashboard process exits. Assistant dock actions cover the focus timer, alarms, Windows Focus, stickies, memos and to-dos, each proposed for review before it runs like the existing actions, and covered by tests.
- Implementation so far (agents that run the widgets): New alarms (`DockAlarms.cs`): one-off alarms kept in `alarms.json`, rung by the background monitor with a sound and a topmost message even while the dashboard is closed, or by the dashboard itself when it runs without the taskbar. Each alarm is taken and removed in one locked step, so it never rings twice. Typing a time first in Today's box ("7:30 call mum") sets an alarm instead of a to-do; alarms show in Coming up with a bell and a cancel button. Assistants and MCP clients get new reviewed actions: add_todo, complete_todo, set_alarm, cancel_alarm, open_windows_focus, add_sticky (with paper colour and show on Today), add_memo, append_note and show_sticky_on_today, beside the existing focus timer. Their status now lists to-dos, alarms and note titles; notes that look like they hold a password, key or card number are withheld and cannot be found or changed by an assistant. Note text from assistants may span several lines.
- Verification so far: 169 of 169 tests pass, 6 new for alarms and these actions (timing rules, ring-once, preview before running, secret notes withheld).
- Limitations so far: Windows Focus itself can only be opened, not switched on, because Windows offers no supported way for an app to turn Do Not Disturb on. Alarm ringing was not heard live.
- Implementation so far (swipe down and resume): A short pull down (8 px or more, mostly vertical) on the taskbar's dock button puts the dock away; the taskbar only sends it while the dock is showing, through a new `HidePanel` session event, and the dashboard clears any leftover signal when it starts. Pulling the dashboard's header down 36 px or more does the same from the dashboard itself. When the dashboard hides it writes down its spot (`dashboard-view.json`: page, assistant, open conversation, scroll offset), and a dashboard that has not shown a page yet, such as a fresh one after the hidden process closed itself when idle, opens there. Spots older than 12 hours are ignored.
- Verification so far (swipe down and resume): The native module and the app build cleanly, and 169 of 169 tests pass. A harness opened a real dashboard, went to Controls and scrolled 128 px, hid and closed it, and a new dashboard opened on Controls at 128 px; the same with an assistant conversation reopened the same assistant and chat. Neither pull was made with a real pointer, on the taskbar or the header.
- Limitations so far (swipe down and resume): A half-typed message is not kept across the idle close, and neither is the selected coding chat. Hidden chats are not reopened. A locked dashboard ignores the pull, the same as its close button.
- Implementation so far (fewer popups): Tool panels now open inside the dashboard, in place of the page and under the dashboard's tabs, instead of as their own window over the taskbar. This covers every panel up to the dashboard's width that does not go fullscreen: the focus timer, audio switchboard and presets, activity inbox, assistant jobs and job details, notifications, downloads, clipboard and files, meetings, workspaces, Search, Poker, Project canvases (the library), the calculator, Wi-Fi, Bluetooth, favorites, file library, GitHub, custom MCP connections, voice memos, the idea jar, attached logs, connections and the coding-agent panels. Each still has an invisible, off-screen window behind it, so locking, switching between locked panels, parking and closing behave as before. Closing a panel returns to the page that was showing; choosing a tab puts the panel away; Esc closes it; message boxes belong to the dashboard. Panels that stay windows, and why: the Project canvas editor and People network (wider than the dashboard, and they go fullscreen), and Deskspace, Hold'em practice, hand review and the tournament (taller than the dashboard and able to go fullscreen, where scrolling a game table would be worse). `DashboardToolHost.cs` holds the hosting.
- Verification so far (fewer popups): The app builds with 0 warnings. A harness opened 14 panels in a real dashboard with a throwaway data folder: 13 showed inside it and Deskspace kept its window, as intended. It also passed four behaviour checks: the focus timer shows inside, closing returns to Notes, the Play tab puts the audio panel away, and a click inside a panel keeps it open.
- Remaining work: Try both pulls and the hosted panels in the running build; restyle Project canvases; standardize the remaining surfaces.

## Assistant chat inside Dashboard, styled like ChatGPT and Claude, with learned memory

- Status: Built, tested, and rendered. Merged into `main` by fast-forward to `350f4be`. Not installed.
- Scope: Owner's go-ahead to build the assistant chat follow-up, then "make it better". Assistant chats should look like a ChatGPT or Claude web conversation, sit inside the dashboard window instead of their own popup, and learn lasting preferences from the owner. Attachments, saved history, branching and streaming already exist (other session, `9aa0b1b`, `d356fc4`, `93415d6`) and are kept.
- Acceptance criteria: Every entry point that opened the 890 by 610 chat window opens the chat inside Dashboard instead. A reply keeps streaming if the owner switches pages and comes back. The empty chat has a centred welcome; user messages are right-aligned bubbles; replies are full width with their actions underneath; the message box is one rounded field with a round send button, and Enter sends. Assistants can add lasting preferences to their existing encrypted memory, which the owner can see, edit, and switch off. Learning logic is covered by tests.
- Implementation: The chat is now the dashboard's Assistant page, opened from the four faces in the header (the open one is underlined) or Alt+1 to Alt+4. The separate Assistants chooser window is gone; the tray menu, Ctrl+Alt+A, the Assistant widget and the panel footer open the last assistant instead, and each assistant's quick action (web search, schedule, logs, idea jar) now sits under its message box. The page for the open assistant is kept between visits, so a reply that is still arriving is not cancelled, and on return it picks up drafts and attachments added from elsewhere. An empty chat shows the character, its question, its description and starters, centred. Your messages are bubbles on the right with edit and branch on hover; replies are full width with copy (which turns into a tick), regenerate, save and branch underneath. The message box is one rounded field that starts one line tall and grows, with attach on the left and the model and a round send button on the right; Stop replaces Send while a reply comes in, and the character in the top bar wobbles until it lands. Enter sends and Shift+Enter starts a new line. The history rail lists chats as single lines grouped Pinned, your groups, Today, Yesterday, Previous 7 days and so on, with other assistants' chats marked by their face; Memory and Chat files sit at its foot. With "Learn from my chats" on (the default), an assistant can end a reply with a "REMEMBER:" line; the line is removed before you see the reply, checked against secret-looking text, and appended as a "- note" to that assistant's existing encrypted memory, oldest learned lines first out when full and your own lines never removed. A status line says what was remembered. `AssistantLearning.cs` holds the rules and `DashboardChatStyle.cs` the round button, message actions and bubble.
- Verification: Built with 0 warnings and 0 errors from a clean checkout of `584840c`, because the shared working tree did not compile at the start (another session was mid-edit). 162 of 162 tests pass, 11 of them new for learning. A harness drove the real dashboard window and passed 11 behaviour checks: the old chooser route opens the page with no popup, returning reuses the same page, switching assistant builds that assistant's page, a draft sent to Orbit appears in its message box, a kept page picks up a draft added while away, and the header mark follows the open chat. Rendered the empty chat and two seeded conversations.
- Limitations: The Alt+1 to Alt+4 keystroke itself was not exercised, because the harness cannot hold a real Alt key; the handler it calls was. No live provider reply was sent, so learning was checked through its tests, not a real model writing a "REMEMBER:" line. Whether a given model follows the instruction is up to that model. The chat now uses the dashboard's 896 by 454 window, smaller than the old 890 by 610 popup. Tool panels opened from the chat (connections, jobs, logs, attachment review) are still separate popups.
- Remaining work: Merge into `main` once the other session's work in the shared tree is committed, then install. Fold the remaining tool popups into the page.

## Coding chat controls and the Deskspace canvas

- Status: Built, verified, and deployed. The original implementation in `6d3b157` includes the fix for handlers referring to controls before their declaration. The November 19 continuation above records the current 191-test run, Windows UI checks, signed-in Codex protocol check, and installed release.
- Scope: Work on item 3 of the remaining-work review, including in-dock controls for existing coding chats. The follow-up confirms the Miro-style project canvas should also be usable on its own, with no workspace required.
- Acceptance criteria: The coding pane exposes supported in-dock turn and model controls for the selected conversation and reports connection state. Project canvases have a direct entry point, create and reopen boards independently, and preserve the editor and existing Deskspace boards. Verify the changed paths with focused tests and the Windows dashboard.
- Remaining work: Direct control of chats on private desktop connections, real Claude continuation, and live approval and upload checks remain open. Project canvases can be created and reopened independently from Desk, Widgets, and Search. Existing Deskspace boards can be moved to the standalone shelf.

## Remaining work review

- Status: Review complete. The work below remains open.
- Scope: Review what is still open after the native taskbar recovery and calculator update.
- Acceptance criteria: Compare the current source with the tracker and prior requirements. Identify unfinished features separately from features that need a live check, and account for superseded requests.
- Taskbar: Restore reliable attachment for the full centered glass layout. The running controller has the embedded launcher and four chat slots. Native layout editing, including custom dividers and shortcuts, is still open. Verify the full layout at sign-in, recovery, physical gestures, and mixed display scaling. The release scripts passed an isolated install, update, rollback, and uninstall. Their real Start menu and sign-in registration still need a live check.
- Devices: Hear Brave playing over Bluetooth while a second app plays on another output. Routing is implemented per app and Windows confirmed a test route. Verify radio changes with real devices. First-time Wi-Fi setup and Bluetooth pairing still use Windows Settings.
- Coding and assistants: Sending into already-open desktop chats and changing their live model or reasoning effort remain open. Test real in-dock approval hooks, account sign-in, and image and PDF uploads. Claude reset times still link out to its usage page. Background jobs can run while the dashboard is closed and retry from scratch. Checkpoint recovery, reusable workflows, and additional MCP connection methods are open.
- Deskspace and productivity: People networks, project canvases, and the upload-only library are built. Continue with deeper window and browser session restore, links among contacts, projects, meetings, and memos, and broader search across dock items. Calendar sync, recurring events, connected document editing, spoken commands, text-to-speech, and scanned PDF indexing remain open. Any library expansion stays within the dock-owned upload flow.
- Other open features: An encrypted personal vault and password manager, timestamped currency conversion, and richer offline poker rivals and table presentation. Life Simulator was retired. Performance targets were set aside during feature development.
- Verification: Reviewed the current source, tracked verification, and original requirements. Confirmed that the active native controller reported its embedded controls in the current Explorer process. No application source changed, and no fresh device or account tests were run in this review.

## Universal calculator conversions

- Status: Implemented, verified, and installed.
- Scope: Expand the calculator shown in the screenshot and continue the installed taskbar verification. Give Calculator and global Search the same general unit conversion engine, including data sizes, transfer rates, and common compound units.
- Acceptance criteria: The exact expression in the screenshot returns a result. Decimal and binary units are distinguishable. Arithmetic, dates, history, and favorites keep working. Calculations are available from the taskbar and Search.
- Implementation: Calculator and global Search use the same offline conversion engine. It supports decimal and binary data sizes, transfer rates, mixed quantities, fractions, temperatures, customary and SI units, and compound units. Search can open the expression directly in Calculator. History and favorites use the existing storage.
- Verification: All 151 tests passed. A Windows dashboard fixture checked `56 kb to mb` in Calculator, saved a favorite, converted a compound unit in Search, and reopened that expression in Calculator. All five managed files in the startup installation match the published build. The installed monitor started and the controller reattached to the same Explorer process.
- Limits: Conversion works offline with built-in units. Live exchange rates are outside this scope.

## Restore native taskbar attachment

- Status: Historical embedded-controls recovery. Superseded by the full native restoration at the top of this tracker.
- Scope: Recover the running Explorer taskbar and the dock launcher in the current Windows session. Diagnose the repeated XAML diagnostics failure and fix the relevant controller or Explorer integration.
- Acceptance criteria: The native taskbar shows the dock styling, launcher, and coding chat row. The launcher opens Dashboard. The update preserves the active Explorer session and the native startup path.
- Implementation: If the visual-tree subscription is rejected before any elements arrive, the controller embeds the existing launcher and four chat slots in free space inside Explorer's taskbar. The embedded section follows taskbar layout and DPI. The full appearance path still runs when Explorer provides its visual tree.
- Verification: The x64 native build passed. In the current Explorer session, the embedded child was visible and hit-testable, the launcher event opened and dismissed Dashboard, and a controller-only restart removed and remounted the child. The startup registration and Explorer process stayed in place through the managed update.
- Remaining work: Explorer still rejects the visual-tree subscription in this session. The embedded section uses the current taskbar arrangement for the app icons and system tray. The full appearance path needs a live check in a session where the visual tree is available.

## Remove Life Simulator and focus Play on poker

- Status: Implemented, verified in an isolated Windows dashboard, and installed.
- Scope: Remove the Life Simulator applet and its entry points. Give poker a direct home in Play, with cash Hold’em, tournaments, isolated practice, and hand review.
- Acceptance criteria: The dock no longer exposes or loads Life Simulator. Existing personal save files stay on disk. Poker has a direct entry point. Practice leaves the casino wallet and tournament untouched. Review plays through saved poker hands and keeps previous transcripts readable.
- Implementation: Removed the Life Simulator, town schedule, relationship graph, and their application routes. Existing local save files stay on disk. Play now has a Poker hub for cash-table Hold’em, tournaments, practice, and hand review. Practice uses separate chips and calculates equity from public information. New cash, tournament, and practice hands save visible boards, actions, and pot amounts for replay. Historical cash records remain readable as transcripts or summaries.
- Verification: All 120 tests passed. The isolated Windows dashboard opened Poker from Play, used its cash and tournament routes, dealt a practice hand, calculated equity, and opened both a legacy transcript and a visual replay. The fixture confirmed an existing Life Simulator save stayed untouched. Engine tests checked mode isolation, hidden cards on folds, showdown steps, and exact river ties. All five managed startup files matched the published build.
- Remaining work: See [Restore native taskbar attachment](#restore-native-taskbar-attachment) for the current taskbar status.

## Poker tournaments and the living town

- Status: Historical release. The tournament remains available. Life Simulator was retired in the update above.
- Scope: Add a saveable offline Hold’em tournament with a bracket and rising blinds. Give residents individual places to go during the day, business opening hours, and social events that progress when time is skipped.
- Acceptance criteria: Bracket matches, chip stacks, and open hands survive a restart. Tournament chips stay separate from the casino wallet. Residents have usable schedules, form friendships independently, and attend gatherings. Time skips produce the same events as incremental advances. Older casino wallets and life saves remain readable.
- Casino implementation: The new Hold’em tournament has a four-player bracket, Quick and Standard structures, automated rival matches, rising blinds, short-stack all-ins, and a persistent record of recent finishes. The player plays two heads-up rounds with fresh stacks at the final. Tournament chips and outcomes live in a separate save.
- Life Simulator implementation: Residents have individual work shifts, school attendance, and locations during the day. Businesses list opening hours, and groceries follow market hours. Residents form friendships at Saturday gatherings without player input. The player can attend and gain rapport. The schedule viewer shows businesses and resident routines by date. Older saves carry forward the shift already credited on the day of the upgrade.
- Verification: All 122 tests passed. Engine tests covered bracket advancement, short-stack elimination, wallet isolation, shift timing, legacy saves, and identical town outcomes across split and continuous time skips. The isolated Windows dashboard opened the tournament from Casino, reopened an unfinished hand, and verified the blind and wallet state. It also navigated the town schedule and attended a gathering. All five managed startup files matched the published build.
- Remaining work: Dealer profiles, additional casino betting variants, and artwork. Live native taskbar access remains blocked by Explorer error 0x8000FFFF in this session.

## Continue the Casino and Life Simulator applets

- Status: Implemented, verified in an isolated Windows dashboard, and installed.
- Scope: Continue the open game specification from the installed applets. Give Hold’em real heads-up betting decisions, add lasting casino statistics and progress, and make the simulator's character relationships and everyday choices usable from the dashboard.
- Acceptance criteria: Preserve existing wallets, open hands, and saved worlds. Settle bets, refunds, and payouts correctly as a hand progresses across the four betting streets. Persist useful per-game results beyond the recent ledger. Show family and relationship connections from already saved worlds, add relationship actions with time and state consequences, and keep the clock deterministic across skips and reloads.
- Casino implementation: Heads-up Hold’em supports alternating blinds, selectable rivals, four betting streets, minimum raises, all-in runouts, split pots, and uncalled refunds. The original reveal flow remains available for hands saved by the previous version. Hand transcripts, a recent profit chart, milestones, and table and rival totals are available in the panel. Totals survive ledger truncation and recover whatever results an older wallet still has in its ledger.
- Life Simulator implementation: Character profiles have stable local portraits and recent memories. Contextual choices support helping, meals, dating, partnership, marriage, adoption, and separation. Career applications build on study. Relationship cards open a family and social graph for the selected resident. NPC households can marry independently and newly created children retain both parents.
- Verification: All 117 automated tests passed. The isolated Windows dashboard checked opponent selection, call and check controls, invalid raise handling, wallet state, the profit chart and replay disclosure, family creation, a career application, and relationship navigation. Engine tests covered old hands, all-in ties, refunds, stale actions, and simulations split across different time skips. All five managed files in the startup installation matched the published release by hash.
- Remaining work: Persistent dealer profiles, additional wagers, and artwork remain open. Life Simulator work was retired with the applet. Explorer still returns 0x8000FFFF, so access through the live taskbar remains unverified.

## Deskspace, mind maps, and game applets

- Status: Deskspace and playable versions of both applets are implemented, tested in an isolated dashboard, and installed. The advanced game specification remains open.
- Scope: Build named Deskspaces that save windows, web links, sticky notes, voice memos, and two kinds of boards. Build an offline casino and life simulator as separate applets.
- Acceptance criteria: Deskspaces persist saved items and offer restore for chosen windows and pages. Both board types persist edits independently. Casino outcomes follow local rules and use fictional currency. The simulator persists characters and changes their lives when simulated time advances.
- Implementation: Deskspace is available in Desk and Widgets. It saves selected windows, explicit HTTPS links, sticky note references, and voice memo references. Casino contains eleven table selections with described wagers, a chip wallet, daily bonuses, a round ledger, configurable starting chips, instant results, table palettes, and five-spin slots batches. Hold’em uses a fixed-stake heads-up showdown. Life Simulator saves worlds independently and advances NPC schedules, retirement, careers, moves, households, births, deaths, and prices. It provides clock multipliers, custom time skips, a resident directory, and text or button actions for work, study, rest, talking, travel, and shopping. Both applets have compact and fullscreen modes.
- Verification: All 113 tests passed. The isolated Windows dashboard completed a Hold’em hand, advanced a world three years, performed a work shift, switched between two saves, and toggled fullscreen. Determinism tests compared the same simulation span with different time skips. The installed startup release matched the five published managed files by hash.
- Remaining work: Confirm live native taskbar access and restore against the user's windows. Explorer continued returning 0x8000FFFF during native taskbar attachment. The continuation entry above tracks advanced Casino and Life Simulator work.

### Separate People networks and project canvases

- Status: Implemented, verified in the Windows dashboard, and installed.
- Scope: Give each Deskspace separate People networks and project canvases. People networks focus on contacts, photos, notes, and labeled relationships. Canvases are for sketching ideas and design projects.
- Acceptance criteria: Save and reopen both board types independently. The People network displays named contacts and relationship links and lets the user edit contact details, notes, and a photo. The canvas supports movable sticky notes, text, shapes, stickers, line and arrow styles, colors, pasted images, charts, and tables.
- Implementation: People networks share a directory with profile photos, email, phone, website, notes, and labeled relationships. Each network keeps its own notes and node positions. Project canvases support freehand ink, notes, text, three shapes, solid, dashed, and dotted connectors, adjustable line direction, colors, stickers, images, bar charts, and tables. Paste accepts pictures, text, and tab-separated spreadsheet cells. Both editors offer zoom, pan, fit, and undo.
- Verification: The isolated Windows dashboard created both boards, linked contacts, changed contact fields, displayed a saved contact image, created ten canvas item types, edited a table, and displayed a saved canvas image after reopening. Automated tests verified board separation, state persistence, graph cleanup, and chart and table parsing. Pictures in the isolated UI fixture were seeded from a generated test image. Live native access remains blocked by the Explorer attachment failure above.

## Keep uploaded files in a dock-owned library

- Status: Implemented, verified, and installed.
- Scope: Replace folder scanning with an upload-only library. Store uploaded files and their search index together in a single local dock-owned database. Expose the library through the dock UI.
- Clarifications: Use a dock-owned file instead of a user-selected folder. Access is through the dock, with no exports, shared folder, assistant attachment, MCP, or external image processing path.
- Acceptance criteria: Only explicit uploads are searchable. Text is tokenized, and local image analysis supplies searchable text and image characteristics. Files, extracted text, and stored search terms are protected on disk. Users can search, preview, and remove items inside the dock. The previous folder indexes are excluded.
- Implementation: File Library handles explicit file selections and drag-and-drop. A single dock-owned SQLite database contains encrypted filenames, uploaded bytes, and analysis. Search uses HMAC-protected Unicode word prefixes. A Windows account-protected key unlocks the library for the dock. Image analysis uses Windows OCR, visual properties, and a bundled local object classifier. Previews and removal run inside the dock.
- Verification: All 109 tests passed. A separate Windows desktop fixture dropped files into the widget, found a document after its source was moved, excluded an unselected neighbor, found recognized screenshot text and a sample photo by object tag, and rendered an image preview. File tests also verified duplicate handling, cancellation, encrypted filenames and text, removing search terms, and excluding the previous folder index. All nine files in the installed update matched the release package.
- Limits: Windows account protection does not isolate the library from another process running under the same account. Source files remain where they were uploaded from. Extraction is bounded to 32 MB per upload, 300 PDF pages, 24 worksheets, and 250,000 characters. PDF previews show extracted text. Scanned PDF pages are outside the image OCR path.
- Remaining work: Explorer is still rejecting native taskbar attachment in this session. The library was verified in an isolated dashboard window.

## Continue with custom MCP and document retrieval

- Status: Implemented, tested, and installed.
- Scope: Add configurable MCP connections for assistant roles, and extend local file search and excerpt sharing.
- Acceptance criteria: Discover tools from a user-chosen endpoint, save and remove connections, limit availability to the assigned role, and keep credentials local. Extract and search text from indexed PDFs and spreadsheets, and let users review an excerpt before sharing it with an assistant. Verify with isolated fixtures.
- Retrieval implementation: Index text-based PDFs and cached Excel .xlsx values in the folders the user selected. Updating an existing index detects the extraction upgrade. Search results can be selected, reviewed, redacted, and attached to an assistant's draft.
- Retrieval verification: Automated tests passed for both document extractors, an upgraded index, and including filenames without absolute paths. An isolated Windows fixture selected an excerpt and attached the edited text to an assistant draft.
- MCP implementation: Added per-assistant Streamable HTTP connections with encrypted endpoint settings and bearer tokens. Discovery lists tools the server marks read-only. The user can save one tool per connection, provide JSON arguments, preview a result, and attach it to a draft. Automatic lookup is opt-in for tools with one string parameter. The external coding MCP server lists enabled lookup sources and still asks before forwarding an external query.
- Verification: All 108 tests passed. A local MCP server fixture verified bearer authentication, discovery filtering, role assignment, manual preview and attachment, removal of an echoed credential, automatic lookup, and refusal to call a tool whose read-only flag changed. The x64 publish succeeded and all 11 updated installed files matched the release build.
- Limitations and remaining work: Custom connections support Streamable HTTP over HTTPS or loopback HTTP with an optional bearer token. OAuth and custom stdio connections remain open. Live third-party accounts and existing external client registrations were not changed or tested. Document extraction is bounded and supports text-based PDFs and cached .xlsx values. OCR and other spreadsheet formats remain open. Native attachment still returns `0x8000FFFF` in the current Explorer session.

## Continue with workspace restore and installation

- Status: Workspace update installed. Release ZIP built and installer verified in isolated directories.
- Scope: Improve manual workspace capture, restore, and window tiling. Add a packaged per-user install, update, rollback, and uninstall path. Check the current native attachment state.
- Acceptance criteria: Workspace actions operate on selected windows only, retain saved documents and links, and continue to read existing workspace records. Verify the release lifecycle in isolation and preserve user data when removing the app. Record any native Explorer work that still requires a fresh session.
- Workspace implementation: Pick which open windows to capture, tile selected windows side by side, stacked, or in a grid on their current displays, and undo the last tiling change. Add explicit files through a file picker. Restore uses saved titles for existing windows and limits title fallback to windows opened during restore.
- Workspace verification: All 98 tests passed. The Windows fixture tiled two selected windows, left a third window in place, captured both tiles, undid the move, and reapplied the saved layout. Window geometry and placement were checked against synthetic windows.
- Release implementation: The build script packages the managed app and native controller in a self-contained x64 ZIP with dependency notices, per-file hashes, and an archive checksum. The installer manages per-user startup, the Start menu shortcut, the current and previous builds, and uninstall. Uninstall preserves app data.
- Release verification: The ZIP checksum matched. Isolated PowerShell 7 and Windows PowerShell runs exercised install, rejection of a modified payload, update, rollback, and uninstall with preservation of an unrelated test file. The final package repeated the lifecycle test with dependency notices included. The installed managed app matched the tested workspace build.
- Limitations and remaining work: The packaged installer still needs a live Start menu and sign-in registration check on a fresh installation. The current Explorer still returns `0x8000FFFF` during native attachment. Browser URLs and documents must be added to the workspace explicitly.

## Complete the remaining Windows Dock features

- Status: In progress.
- Scope: Build the outstanding assistant chat, coding session, agent, Windows control, native customization, workspace, calendar, document, voice, search, knowledge graph, vault, and release features from the inventory below.
- Acceptance criteria: Each feature has a working entry point, persistent state where applicable, and verification appropriate to its provider or device. Check taskbar attachment and recovery without interrupting the owner's current Explorer session. Record account and hardware checks separately.
- Conversation milestone: Added chat renaming, pinning, groups, branching, editing in a branch, and regenerating in a branch. Assistant memory is opt-in content editable per role and protected under the Windows account. Supported HTTP providers and Ollama progressively show reply text. The optional usage-limit fallback can reuse the same request with the configured Gemini or Grok API key when compatible.
- Conversation verification: 92 tests passed. The isolated Windows fixture confirmed chat organization, a branch retaining the original draft attachment, saved memory in a request, progressive Ollama text before completion, attachment retry, and automatic file export. Cloud streaming and fallback still need a live account test. CLI providers return text after their process completes.
- Productivity milestone: Added editable local calendar events, overlap detection, ICS export, and local planner context. Voice memos can record, import, play, and export WAV files and save searchable transcripts. Optional Groq transcription asks before sending audio. File search adds a bounded SQLite full-text index for selected directories with incremental updates and removal. Widget favorites can be reordered and the pinned widget and favorites can be imported or exported. Job retry starts a new run or moves the previous brief to Orbit for review.
- Productivity verification: All 96 tests passed. An isolated Windows fixture verified saving an event, finding an excerpt from an indexed file, editing and searching a saved memo transcript, reordering a favorite, and opening an interrupted writing brief in Orbit's composer. The self-contained x64 publish succeeded and the nine installed managed files matched the release package.
- Limitations: Local calendar editing covers same-day timed events. Indexing covers supported text and Word content, with filename search for PDF, spreadsheet, and media files. Indexing runs only on request. Voice microphone capture, audible playback, and live transcription need real device and account checks. Job retry starts over. The Explorer log still shows `0x8000FFFF` with zero callbacks, so the refreshed dashboard could not be opened from the native button in this session.
- Remaining work: Verify native attachment and recovery after a fresh sign-in, live audio routing across devices, account sign-in and uploads, supported coding approvals, and the packaged installer's shell registration. Build live desktop chat controls, shared custom MCP setup and resumable workflows, the remaining wireless and native customization controls, deeper workspace restoration, connected calendar and document editing, voice command and text-to-speech controls, more file extractors and retrieval, and linked contacts, mind maps, and the vault.

## Remaining features inventory

- Status: Inventory reviewed against the current source, the expansion specification, and the original roadmap.
- Scope: Check the expansion specification, the original roadmap, and the current implementation for unfinished features.
- Acceptance criteria: Identify outstanding builds, partial features, and work that only needs live verification. Reconcile older entries with newer releases.
- Partial features: Assistants has searchable history, attachments, combined provider selection, and retry for unanswered messages. Live response streaming, conversation organization and branching, editable memory, and automatic provider fallback are outstanding. Coding chats can display local sessions, summarize replies, and handle supported approvals. Sending into existing desktop sessions and changing their live model or effort remain open. Orbit handoffs and role-specific MCP tools exist. General connector setup, reusable multi-step workflows, and job recovery are outstanding.
- Additional builds: Calendar sync and event editing; cloud and local document editing integrations; voice memos, transcription, and voice commands; opt-in file content indexing and retrieval; knowledge graph, contact profiles, and mind maps; encrypted vault and password manager. Existing workspace layouts, favorites, calculator, and wireless controls still have gaps documented below. Native dock editing and a verified install, update, and rollback path are also outstanding.
- Verification: Inspected current code and checked the installed controller log. Explorer is still returning `0x8000FFFF` during attachment. A fresh shell needs to verify the native button, four-slot row, gestures, and recovery. Live device and account checks still include Bluetooth playback across outputs, wireless transitions, provider sign-in and uploads, and coding approvals. No application source changed for this inventory.

## Assistant chat history, attachments, and shared storage

- Status: Built, verified, and installed.
- Scope: Give Assistants a conversation layout with saved chats, file and image attachments, and a configurable directory for chat data and generated files.
- Acceptance criteria: Previous dock conversations reopen and continue. Attachments can be reviewed before sending and survive with their conversation. The chosen directory holds transcripts, attachment copies, and exported files. Folder changes preserve existing chats. Unsupported providers and file types surface a clear error.
- Implementation: Added a searchable conversation sidebar, Markdown replies, an anchored message box, file upload and preview, and a shared chat folder. Selecting a new folder copies the current library and retains the original copy. Conversations store their transcript, original attachments, and output files together. Named text and code files are saved automatically unless switched off. Replies and code blocks can also be saved individually.
- Verification: All 86 tests passed. Tests covered folder migration and failure recovery, media request formats, complete transcript history, and output name collisions. The Windows fixture reopened a saved chat, displayed its image, and saved a code block with matching bytes. The Release publish succeeded and the installed managed files matched the tested package.
- Limitations: Image and PDF request formats were verified without live account credentials. Upload limits are four MB per file, six files per message, and ten MB combined for images and PDFs. History covers Windows Dock conversations saved by this version. The current Explorer session is still retrying native attachment.
- Remaining work: Verify live image and PDF uploads with an eligible provider account.

### Provider and model menu in the composer

- Status: Built, verified, and installed.
- Scope: Place provider and model selection behind one control in the message box, following the supplied composer reference.
- Acceptance criteria: The control shows the current provider and model. One menu exposes both choices and the relevant account or API key controls. Changing either updates the composer without leaving the conversation.
- Implementation: Moved the provider, model, account, and API key controls into one menu opened from the message box. The button displays the current provider and model beside Send.
- Verification: The isolated Windows fixture changed the provider and model inside the same popup and confirmed that the composer showed both selected values.
- Remaining work: None for the verified selection flow.

### Continue refining the conversation workflow

- Status: Built and installed. Retry and attachment handling verified with an isolated Windows fixture.
- Scope: Paste screenshots into the composer, open the current conversation's files directly, and retry unanswered messages with their original attachments.
- Acceptance criteria: Image paste adds a reviewable attachment while text paste works normally. The files shortcut opens the chosen library's folder for the current chat. Retrying a saved unanswered message does not duplicate its transcript entry.
- Implementation: The composer turns pasted images into previewable attachments and preserves regular text paste. A folder button opens the current conversation's output directory. Retry uses the saved message and attachment copies with the current provider selection and keeps any new draft in the composer.
- Verification: All 86 tests and the Windows x64 Release publish passed. The Windows fixture verified screenshot encoding, image preview, the shared menu and its provider list, retry with the original attachment and a single saved user message, preservation of the draft, and the exported file's contents. The installed executable, assembly, and symbols matched the release package.
- Limitations and remaining work: The fixture covered screenshot encoding and the chat output path. Hands-on clipboard paste and opening the folder from the taskbar remain to be verified when Explorer attaches.

## Require the modified taskbar and integrate Widgets into Dashboard

- Status: Widgets is integrated and verified. The installed controller is retrying native attachment in the current Explorer session.
- Scope: Run Windows Dock on the modified native taskbar and put Widgets in the main Dashboard window.
- Acceptance criteria: Normal launch attaches the modified taskbar and retains it across dock restarts. Attachment problems are surfaced and retried without switching to tray mode. The Widgets tab, gestures, and return actions navigate within Dashboard. Existing pinned widgets and favorites carry over.
- Implementation: Widgets now renders in Dashboard with the pin, favorites, and full catalog. Standard launch and sign-in use the native controller. Native startup retries taskbar attachment, backs off between attempts, and keeps separate readiness and shutdown signals for each connection. The controller relaunches after Explorer exits. The watcher detaches before acknowledging restoration.
- Verification: All 80 tests passed in the working tree and staged snapshot, and the x64 controller and managed Release publish built. The desktop check opened Widgets in the same Dashboard window and confirmed the saved pin and four favorites. The installed native-only controller stopped cleanly and relaunched into retries without creating a tray companion.
- Limitations: Explorer 4200 returned `0x8000FFFF` with zero visual-tree callbacks on all three available connections. Native launcher rendering, the taskbar status row, and recovery after an Explorer exit require testing in a fresh shell session.
- Remaining work: Confirm native attachment after Windows sign-in refreshes Explorer.

### Continue the interrupted dock work

- Status: Reviewed, implemented, and deployed. Native attachment remains blocked in the current shell.
- Scope: Review the recent commits and unfinished changes, then continue the modified taskbar and inline Widgets work from the current checkout.
- Acceptance criteria: Preserve the recent redesign and weather changes. Build and verify Widgets in Dashboard. Verify normal startup keeps trying for the modified taskbar and records any shell attachment failure.
- Outcome: Continued from the committed redesign and weather changes, verified inline Widgets, and installed the native-only startup change. The separate drafts for assistant history and Markdown remain local.
- Remaining work: Verify the native launcher in a fresh Explorer session.

## Restart the installed dock

- Status: Restarted and verified.
- Scope: Restart the running Windows Dock installation and reopen Dashboard.
- Acceptance criteria: The old controller exits, the same installed build starts with a new process ID, and Dashboard becomes visible.
- Implementation: Stopped the installed controller through its shutdown signal and started the same executable with Dashboard open.
- Verification: The old controller exited, the replacement reported readiness with a new process ID, and Windows UI Automation found the visible Dashboard and its close button.
- Limitations: The controller started in tray mode. Native launcher recovery remains tracked under System expansion features.
- Remaining work: None for the restart.

## System expansion features

- Status: First feature increment built, installed, and verified in the tray session. The wider specification is in progress.
- Scope: Implement the feature workflows from the supplied system expansion specification in working increments. Reuse the current design and integrated dock surfaces. Preserve the existing redesign, settings, and taskbar behavior.
- Acceptance criteria: Confirm the installed baseline and run the existing suite. Each shipped increment has a real entry point, functional behavior and an error path, persistence where applicable, and targeted verification. Record live, simulated, and deferred work distinctly.
- Implementation: Added global Search with Ctrl+Alt+K, offline calculator results and history, Wi-Fi and Bluetooth panels, grouped favorites, and named workspace window layouts. Search and Widgets share the new entries. Bluetooth pairing and new Wi-Fi credentials use Windows Settings. Existing shortcut-only workspaces remain supported.
- Verification: The original native installation and 43 baseline tests passed. The final working-tree suite passed all 80 tests, and the staged feature snapshots passed their own suites. The x64 native controller and managed Release publish built. Windows UI Automation verified a calculator result, Wi-Fi signal and paired Bluetooth status, saving and finding a favorite again, and capturing open windows. Unit tests checked workspace placement on a secondary and a smaller work area.
- Performance: One warm tray Search reveal took 120 ms from the controller's hotkey message to visible panel. Windows released the dashboard worker after closing it. The tray controller and monitor then used 37.7 MiB private memory and an 83 MiB combined working set, with no CPU time measured during the five-second idle sample.
- Limitations: Live radio toggling, switching networks, and moving the owner's open windows were left untested. Workspace capture stores supported visible windows and geometry. Exact app state, browser tabs, and documents still depend on manual workspace links or the application restoring its own session. The calculator works offline and has no live exchange rates.
- Remaining work: Restore the native launcher in a shell session that accepts the existing taskbar connection. Continue the remaining Windows control and workspace features, provider and MCP expansion, calendar and document integrations, voice, local indexing, knowledge graph, encrypted vault, and broader performance checks.

### Continue implementation and installed-build checks

- Status: Installed. Search and the feature entry points were checked on Windows. Native launcher recovery is pending.
- Scope: Continue the feature expansion and finish the installed-build checks for Search, the Windows controls, favorites, workspaces, sign-in, and panel locking.
- Acceptance criteria: Verify the installed entry points and behavior, recover the native launcher if Explorer accepts the connection, and record any remaining limitations.
- Outcome: Ctrl+Alt+K registered in the running controller and opens Search. Windows already had Ctrl+Alt+Space registered. The new and previous controllers both fell back to the tray after Explorer rejected the existing taskbar connection. The installed build stays on the native-preferred startup path and can use its tray launcher while the current Explorer session rejects the connection.
- Remaining work: Verify the taskbar launcher and four-slot row when Explorer accepts native attachment again.

### Ollama for Assistants

- Status: Installed. Simulated model discovery and conversations are verified.
- Scope: Allow Assistants to use installed Ollama text models through the local Ollama service.
- Acceptance criteria: Selecting Ollama lists available local models and requires no API key. The assistant sends to the loopback service, retains the existing dock action approval flow, and handles missing models or a stopped service. Simulated tests cover listing and sending.
- Implementation: Added Ollama to the Assistant provider picker. It fetches installed local models on selection or refresh. It checks that the selected model is still installed before sending, filters cloud-backed aliases, and uses a 30-second model keep-alive so the local service can release model memory after a turn.
- Verification: The provider tests covered request formatting, roles, loopback transport and rejection of remote or uninstalled models before sending any message. The installed app handled a stopped service, refreshed against a synthetic loopback service, selected the local model, and displayed its reply. The staged suite passed all 68 tests.
- Remaining work: Verify generation time and memory with an actual installed local model. No Ollama model was installed during this check.

### ChatGPT browser sign-in

- Status: Implemented, installed, and verified with synthetic OAuth callbacks. A real account sign-in still requires the owner.
- Scope: Fix the ChatGPT plan callback that reached an unavailable loopback listener.
- Acceptance criteria: The active sign-in can survive using the browser and leaving the assistant panel. It is cancelable, expires cleanly, and still validates the OAuth state and account before saving credentials. Verify the callback with synthetic data.
- Implementation: The dock session owns the sign-in task for up to five minutes. The assistant panel can close or switch without canceling its loopback listener. Reopening the assistant can resume observing that task. Explicit cancel and dock shutdown still stop the attempt.
- Verification: The TCP callback tests accepted a matching synthetic response after the panel observer closed, rejected a mismatched state, and confirmed single-attempt and cancel behavior. No real account tokens were requested during verification.
- Remaining work: Start a fresh browser sign-in through Continue with ChatGPT and confirm the owner's account exchange and access.

### Independent panel dismissal and locks

- Status: Implemented, installed, and verified from Windows UI Automation.
- Scope: Close only the selected agent or tool panel and restore Dashboard when it was open. Closing Dashboard closes its unlocked panels. Add a session lock to Dashboard and each panel.
- Acceptance criteria: Close buttons, Escape, and panel gestures respect the active panel. A locked panel survives navigation and another panel's dismissal and can be unlocked from the dock. A normal Dashboard close returns the dock to its idle state when no locked panel or task remains.
- Implementation: Tool close returns to the previously open Dashboard. Dashboard close dismisses unlocked panels. Dashboard, compact Coding chats, and tools have session locks. The Locked panels menu returns to a locked panel after switching surfaces. Closing a surface leaves any active background job or browser sign-in running.
- Verification: The installed build passed Dashboard lock and unlock, Assistants-only and Coding-chats-only close, restoration of a previously open Dashboard, and survival of the same locked Assistants window after Dashboard closed.
- Limitations: Locks reset when the dock process exits. Explicit application exit closes its surfaces.
- Remaining work: None for the verified close-button flows.

## Dock startup and panel reliability

- Status: Implemented, verified, and installed in native taskbar mode.
- Scope: Address the native startup failures exposed by the redesign rollout and make Dashboard and Coding chats open reliably from the existing launchers, shortcuts, and sign-in entry.
- Acceptance criteria: The controller publishes a usable entry point only after it is ready. The requested view opens on a cold launch and when the dashboard is already running. Native startup uses a single shell attachment and restores its styling on failure or exit. A styling conflict keeps the dock usable through a working tray session. Preserve the existing redesign and Hitodama coexistence.
- Implementation: Decoupled appearance ownership and cleanup from controller lifetime, prevented a partial visual tree subscription from aborting another ready callback, and added a bounded retry for Explorer's startup window. Native styling denial falls back to the tray. The sign-in and shortcut launchers share a ready-controller check, and a click on the tray icon opens Dashboard.
- Verification: The native Release build and self-contained managed publish passed. All 43 working-tree tests and all 31 tests in the staged source passed. The rollout reproduced an abandoned native appearance and verified automatic tray fallback. Refreshing Explorer cleared the earlier session's styling. The installed build then stopped, restored, and reattached in the same Explorer process. The sign-in command started one controller, two launcher requests showed the same dashboard, and a native slot opened inline Coding chats.
- Limitations: The initial shell refresh cleared styling left by a previous build. Hitodama's appearance is paused for native mode while its assistant is still running. Sign-in registration and the launch command were verified in the current session.
- Remaining work: None for the installed controller and panel routes.

### Faster reveal and original dock direction

- Status: Implemented and verified on the installed native dock.
- Scope: Shorten the delay between requesting the dock and seeing it. Refine the taskbar and first-open experience against the owner's original centered, macOS-inspired frosted dock direction.
- Acceptance criteria: Record repeatable launch or reveal timings, preserve low background resource usage, and give the primary dock launcher, four-slot status row, and Windows tray and clock clear placement on a centered surface. Preserve fixed-size, same-window chat interactions and the current feature access.
- Implementation: Refined the shared acrylic, grouped the launcher, four wider animated slots, system tray, and clock, and shortened the upward pull threshold. A launcher press can start the hidden dashboard ahead of the release gesture. The managed panel renders before its live refresh, pauses its scan while hidden, and uses a compact 896 DIP main width with the same 454 DIP height.
- Verification: Reviewed the original brief and reference video. Windows UI Automation found the visible launcher and four same-row slots, opened a selected chat inline, and measured 896-by-454 and 764-by-454 panels at 96 DPI. Captured the real taskbar. On this machine, the earlier tray run recorded 2,692 ms cold and a 446 ms warm median. The final native run recorded 687 ms cold and a 15 ms warm median across five warm samples, with one 381 ms warm sample.
- Remaining work: None for this visual and reveal pass.

## Run the current dashboard redesign

- Status: Running and verified in tray mode. Native taskbar attachment remains unresolved on this Explorer session.
- Scope: Build and run the current checkout, including the local review commit and uncommitted redesign, in place of the previous installed dashboard.
- Acceptance criteria: Managed and native Release builds succeed, available tests pass, and the real taskbar launches the redesigned Dashboard and Coding chats. Preserve the source working tree, sign-in preference, and any active dock jobs.
- Implementation: Published the current working snapshot in an isolated x64 folder because the previous install is held open by the existing Claude Code and Codex MCP clients. Started the new controller and Dashboard, and pointed the enabled Windows sign-in entry at the new build in tray mode.
- Verification: The native Release build and self-contained managed publish passed, and 43 of 43 tests passed. Windows UI Automation opened Notes, both Play choices, and the inline Coding chats view. Dashboard remained 960 by 454 pixels across page changes, and the compact 764 by 454 chat view reused the same window. The published source hashes match the working snapshot.
- Limitations: Explorer rejected native attachment with Hitodama active and during a retry after Hitodama acknowledged its styling pause. Hitodama's original taskbar rules were restored. The launcher and status icon are available from the notification area and keyboard shortcuts in the working tray mode. The sign-in command was inspected in the current session.
- Remaining work: Verify the native launcher and four visible slots in a clean Explorer session.

## Dashboard redesign: less generated, more hand-made

- Status: Built and checked in the running standalone dashboard with rendered screenshots of every page and panel. Committed. The owner is running a published copy of this working tree in tray mode (see "Run the current dashboard redesign").
- Scope: Redesign the WPF dashboard and its panels (Dashboard pages, Widgets, Coding chats, Assistants, shared controls) so they stop reading as a generated dark dashboard: fewer outlined chips and tinted cards, one neutral control language, colour kept for chat status and the characters, plainer copy, and a tighter header. Functionality may change where it makes a screen more useful.
- Acceptance criteria: Managed Release build and the committed tests pass. Every existing feature stays reachable by click and keyboard. The window keeps its fixed size and taskbar anchor. The result is checked in the running standalone dashboard with screenshots, not only compiled.
- Implementation: `DashboardTheme.cs` holds the palette, type scale, and shared controls (primary button, quiet link, segmented switch, on/off switch, setting row). Buttons are filled blocks instead of outlined chips, cards lost their borders and tints, headings lost their icon badges, hand cursors and label-repeating tooltips are gone, and text fields no longer apply their padding twice. The brand row and clock were removed from the header. Coding chats lost its own title bar inside Dashboard, filters are a segmented switch, Jobs, Activity and Setup sit on the tab row, and the Summarize and Allow buttons are the single filled action. The assistant chat puts the conversation and message box first and folds provider, model and account behind one link that opens by itself when setup is unfinished.
- Verification: 0 warnings and 0 errors on the managed Release build. A scratch harness rendered each page and panel before and after.
- Limitations: The Stats, Power, Settings, Calendar, Weather, Audio, Files and Wallpapers pages no longer exist as pages; their old names still open the right place from the command line and from search. The ignored `artifacts/WidgetSmoke` harness was written against the old layout and was not updated.
- Remaining work: None for this pass. The assistant chat itself is being reworked under a later request.

### Colour, games, and a lighter dashboard

- Status: Built, tested, and measured. Committed.
- Scope: Message received during the redesign. Colour is welcome, more features are welcome, the dashboard should be very light and responsive, it should have some quirk, and it should include a game or two.
- Acceptance criteria: An accent colour the owner can choose and that survives a restart. A Play tab with two small games that only run a timer while a game is actually being played. Less work on the once-a-second tick. Pages stack instead of squeezing when the window is narrow. Game rules covered by committed tests.
- Implementation: Six named accents (Marmalade by default) in Controls, saved in `accent.json`, used for the main action on a view, switches, the current tab, sliders, and the focus bar. Play has Token snake (the coding-chat cat with a growing tail, wrap-around edges) and Copycat (repeat the order the four assistants light up in), with best scores in `games.json`. Rules live in `DockGames.cs`. Stickies and memos live in `DockNotes.cs` and `DashboardNotes.cs`.
- Lighter: Dock windows are no longer per-pixel transparent WPF windows. They are ordinary hardware-accelerated windows with Windows 11 rounded corners (`DockWindowFrame.cs`), which cut the cost of one repaint from about 65 ms of CPU to about 20 to 30 ms on this PC. `AgentSessions.Read` remembers what each unchanged file produced, so a repeat scan of 36 chats went from 200 to 330 ms to about 3 ms; the background monitor runs that scan every six seconds. Media session reads dropped from every second to every four, with the position worked out from the clock in between. The dashboard clock ticks every two seconds unless a timer, the Desk readings, lyrics, or a widget panel needs one second.
- Verification: 80 of 80 tests pass, 12 of them new for the snake, Copycat, notes, and accent lookup. With the window away from the mouse pointer and after start-up settled, Today idled at 1.5% of one core (1.7% with a synthetic track playing) against 2.8% for commit `1358025`; Chats idled at 1.7% against 13.5%; Notes, Controls and Play at 0.2 to 0.4%.
- Limitations: Measurements came from one PC, with a scratch harness hosting the dashboard in-process. Working set stayed around 220 to 310 MB with the dashboard open, so the 120 MB target in the expansion specification is not met while a WPF dashboard is showing. A repaint still costs 20 to 30 ms here for a reason that was not found. The owner then asked to set performance targets aside.
- Remaining work: None requested.

### Fewer tabs, pages and clicks

- Status: Built and rendered. Committed.
- Scope: Second message received during the redesign. Minimise the number of interactions, tabs and pages, prefer the smaller option when in doubt, do not remove functionality, and make it easier to navigate.
- Acceptance criteria: Fewer top-level tabs, with every earlier function still reachable by click and from search. Everyday things usable from the first page without navigating. Old page names passed on the command line still open the right place.
- Implementation: Eleven pages became Today, Chats, Notes, Controls, Desk, and Play. Today holds the date, a week strip, reminders with meetings mixed in, a pinned sticky note, now playing with volume, the focus timer, a five-day forecast, the top coding chats with Allow and Deny inline when one is waiting, favourite shortcuts, and CPU, memory and battery. Controls holds the sound mixer and lyrics on the left and Wi-Fi, Bluetooth, start at sign-in, accent, weather location and units, and dock settings on the right. Desk holds system readings, the file shelf, and wallpapers. The four assistants are one click away in the header. Search knows the old page names.
- Verification: Rendered every page. Inline approvals were exercised only through the build, not against a live provider request.
- Limitations: Reminders can now only be dated by picking a day in the week strip, not by typing a date. A separate session added a Widgets tab afterwards, so the strip currently shows seven tabs.
- Remaining work: Fold the remaining popup panels into the dashboard window (requested later).

### Coucou-style assistants, more chat control, no dead space

- Status: Partly done. Committed.
- Scope: Third message received during the redesign. Make the assistants look and move like the agents in Coucou. Do as much as possible from the dock with Claude Code and Codex chats: permissions, sending messages, excerpts. Remove dead space and put small quick features there.
- Outcome: Coucou (`Louis-CFM/coucou`) has MIT-licensed code, but its `LICENSE-ASSETS.md` reserves the Mochi character's design, expressions and animations and asks forks to use their own character, so nothing was copied. The dock's own four characters now blink, sway, hop on hover, wobble while thinking, and hop when a reply lands (`AssistantFigure.cs`), with motion off when Windows animations are off. Approvals can be answered from Today. Dead space on Today, Desk and Controls now holds the sticky note, Task Manager and screen-snip links, and lyrics.
- Not done: Sending a message into a Claude Code or Codex session from the dock, and reply excerpts on Today. Both need a design for how a headless turn is permitted to act in a project and a live test on the owner's accounts.

### Hover details on the taskbar slots, and commit

- Status: Tooltip built and compiled, not yet run inside Explorer. Committed.
- Scope: Messages received during the redesign. Hovering a slot in the taskbar widget should show which app the chat is from, which chat it is, and its status, and nothing else. Commit everything.
- Implementation: `TaskbarAgents.cpp` sets a three-line tooltip per slot: Claude Code or Codex, the chat title, and the state label.
- Verification: The native Release build compiled in a scratch directory. The module was not loaded into Explorer by this session.
- Remaining work: Confirm the tooltip on the real taskbar once native attachment works again.

### More weather detail, and a Reddit reference

- Status: Weather detail built, rendered, and committed (`f5e0c11`). The Reddit post could not be read.
- Scope: Messages received during the redesign. Fill the space under the forecast on Today with humidity, chance of rain, chance of snow, and other useful readings. Use a linked Reddit post about a 1.5 MB Windows taskbar replacement as a reference if needed.
- Implementation: The Open-Meteo request now also asks for feels-like temperature, humidity, wind, chance of precipitation, snowfall, UV index, sunrise and sunset. Today shows them in two short rows under the five-day strip, converted with the same °F and °C switch. The one precipitation chance is labelled Snow, with the expected snowfall, when snow is what is forecast, and Rain otherwise.
- Verification: Rendered on Today with a live forecast. 80 of 80 tests pass.
- Limitations: Open-Meteo gives a single chance of precipitation, not separate rain and snow chances. Reddit answered the headless browser with a network-security block, which was not worked around, so nothing from that post was used.
- Remaining work: Read the post if the owner pastes its text or the project's repository link.

### Assistant chats like ChatGPT or Claude, files, history, memory, fewer popups

- Status: Partly delivered in the newer Assistant chat history and Widgets work above.
- Scope: Messages received during the redesign. Assistant chats should look like a ChatGPT or Claude conversation, accept attached files, keep earlier conversations, and learn from the owner's behaviour. Minimise popups and extra windows. Performance targets are set aside for now in favour of feature work.
- Remaining work: Add user-controlled, editable memory and consolidate the remaining separate panels where appropriate.

## Fix top repository-analysis findings

- Status: Built and verified by builds, tests, and standalone dashboard measurements. Not yet run on the installed native taskbar.
- Scope: Fix the highest-priority findings from the full repository analysis: no logging, no committed tests, unconfirmed `dock_lookup`, loose coding-job confinement and environment scrubbing, silent overwrite of corrupt data files, hook-config backup growth, comment loss and install-path fragility, an untracked reference video, and two small code nits. Out of scope: the 750 ms in-Explorer timer, splitting `DashboardWindow`, and removing the legacy companion.
- Acceptance criteria: Managed and native Release builds pass with no new warnings. A committed test project covers the new logic and passes. No prompts, replies, or credentials are written to logs.
- Implementation: `DockLog` (managed `dock.log`) and `Log.h` (native `native.log`), both size-rotated and writing exception types and HRESULTs, with messages only for startup and crash events. Logging added at crash, startup, controller failure, Explorer styling, MCP, and job failure points. `DockData` moves unreadable files aside (newest three kept) and `Update` aborts instead of overwriting after a read failure. `dock_lookup` now asks for desktop approval like `dock_action`. Coding workspaces reject drive roots, the user profile, and system folders, and job environment scrubbing now covers secret, credential, cookie, `_PAT`, `_AUTH`, `AWS_`, `AZURE_`, and similar names. Hook and defaults writes keep the newest three backups, refuse to rewrite a JSON config that contains comments, take the install path from `AppContext.BaseDirectory`, and give status hooks a 5 second budget. Added `tests/WindowsDock.Tests` (xUnit). Added `inspiration/` to `.gitignore`, fixed a `%zu` argument type in `DockTray.cpp`, and fixed an indentation nit.
- Verification: Managed and native Release builds pass with 0 warnings and 0 errors. 31 of 31 tests pass. The 5 new native and 1 changed managed files compiled in the scratch build output.
- Limitations: Hook installs made earlier keep their 2 second timeout until reinstalled. The environment scrub is still a name-pattern heuristic. Native logging was compiled but not exercised in Explorer, because the app was not installed over the running dock. `dock_lookup` approval was not exercised against a real MCP client.
- Remaining work: Install the new build to confirm the native log and the dashboard size on the real taskbar.

### Dashboard window resizes every time it opens

- Status: Fixed and verified for the standalone dashboard. Native taskbar not re-run.
- Scope: Message received during the fixes above. The user reports that each time the dashboard appears its tab or window is resized. The screenshot shows the Overview page clipped at the bottom of the panel, with the calendar, weather, and CPU/RAM tiles cut off.
- Acceptance criteria: The dashboard opens at the same size on every show, with the same anchor above the taskbar, and the Overview content fits inside it.
- Findings: Repeated standalone opens were already a stable 960 by 412. Overview needed about 297 px of a 290 px viewport, so its bottom was clipped. Dashboard (412) and Chats (454) had different heights, so moving between them resized the window vertically. A pre-show measurement was tried and rejected, because media, weather, and clock text are filled in after layout and it under-measured by about 12 px.
- Implementation: Dashboard and Chats now share one height, `PanelHeight` 454 DIP, set in `ConfigureWidth`. The handoff document states the new size.
- Verification: Three repeated opens each gave 960 by 454 at the same position (240, 392) at 96 DPI. Overview now has a 332 px viewport for about 297 px of content and is no longer scrollable. A window opened from the Chats panel could not be tested without the native controller.
- Limitations: Switching between Dashboard and Chats still changes the width (960 to 764). A user with a large DPI scale or a small display is clamped by `MaxHeight`, so Overview can scroll there.
- Remaining work: Confirm on the installed native taskbar.

## Full repository analysis

- Status: Complete. Analysis delivered in chat; no source changes.
- Scope: Analyse the whole Windows Dock repository (structure, architecture, code quality, risks, and verification state) and report findings. Analysis only; no source changes requested.
- Acceptance criteria: Cover the native C++ taskbar module and the .NET WPF app, their boundaries, persistence and security-relevant surfaces, documentation accuracy, and the result of a fresh build where possible. Findings cite files.
- Implementation: Read the docs, project files, the whole native layer (Main, Diagnostics, TaskbarStyle, TaskbarAgents, DockTray, Connection, AgentGridState, BatteryAlerts), and the managed entry point, data, credentials, approvals, hooks, MCP, actions, coding jobs, workspace editor, summary and ChatGPT clients, monitor, shared-memory bridge, startup, and launch paths. The Dashboard\*.cs UI partials were sampled (widgets, meetings, GitHub, agents), not read line by line.
- Verification: Fresh managed Release build (0 warnings, 0 errors) and native Release build (CMake with VS 18 Build Tools) both succeeded, with output in a scratch directory outside the repo. Confirmed the C++ and C# shared-memory offsets agree (tile 528, selection 204, quota offset 2320). Confirmed 37 commits, all by the owner identity, with no coauthor or generation trailers. The app was not launched, because that would restyle Explorer, and no automated tests exist in the repository to run.
- Limitations: Static review only. Findings about runtime behavior, UI confirmation text, and external service contracts (ChatGPT plan OAuth, model IDs, API version) are unverified.
- Remaining work: None for the analysis. Follow-up fixes are up to the owner.

## Code review and UI redesign handoff

- Status: Complete.
- Scope: Document the current Windows Dock functions and implementation for a new agent performing a code review and UI redesign.
- Acceptance criteria: Provide a source-linked handoff that covers entry points, features, architecture, limitations, and verification. Provide a separate prompt ready to paste into a fresh agent chat, with review and redesign deliverables and user preferences.
- Implementation: Added the engineering handoff and paste-ready review and redesign prompt, and linked both from the README. The handoff inventories all eleven Dashboard tabs, all twelve widgets, the native and tray entry points, Coding chats, persona providers and jobs, and the persistence and permission boundaries.
- Verification: Audited the source and the recorded `7ceca1b` smoke and installed checks. Rebuilt managed and native Release targets, produced a self-contained x64 staging publish, and verified the internal document links and table structure.
- Limitations: This work documents prior live results and open hardware, account, and compatibility checks. The new agent performs the review and redesign.
- Remaining work: None for the handoff.

## Repository initialization

- Status: Complete.
- Scope: Initialize the empty Windows Dock repository and connect the local checkout to GitHub.
- Acceptance criteria: Create a main branch, add the project README and repository instructions, and verify the initial commit on GitHub.
- Implementation: Added README.md, AGENTS.md, and this tracker in the initial commit.
- Verification: The initial commit passed the staged whitespace check, and the GitHub main ref matched the local commit.
- Limitations: This request covered repository setup. Application requirements and implementation have yet to be defined.
- Remaining work: None for repository initialization.

## Standalone Windows Dock

- Status: In progress.
- Scope: Build the Windows 11 dock, visual Studio, system integration, profiles, extensions, recovery, and distribution described in the product brief.
- Acceptance criteria: Install a standalone application, edit the centered glass layout live, use it for daily switching and system access, and restore native Windows behavior safely.
- Implementation: Added the shell feasibility matrix and a WPF companion dock with grouped window discovery, executable and shortcut pins, running indicators, live appearance settings, clock/date, system Settings links, and backup-backed JSON. Added single-instance startup and a session-only Safe Mode.
- Verification: Release build and self-contained x64 publish passed. Windows UI Automation verified dock visibility, the Explorer pin, duplicate prevention, Studio opening, live dock resizing, and clean shutdown with Studio open.
- Limitations: Real app activation, minimize/restore, mixed-DPI monitor transitions, and settings recovery still need integration coverage. The initial layout includes Explorer, settings links, and the clock. ChatGPT and Brave defaults, Start, the tray layout, and live system status remain pending.
- Remaining work: Complete companion integration testing, then implement the visual layout editor, full default preset, system integration, auto-hide, profiles, extensions, replacement validation, and installer/release.

### Commit cadence and attribution

- Status: Verified for this milestone.
- Scope: Commit stable milestones regularly using the configured owner identity.
- Acceptance criteria: New commits use the owner as author and committer, with no AI attribution or coauthor trailers in commit metadata or project outputs.
- Verification: Architecture and implementation were committed separately. All commits use Dhasvanth-mg as author and committer and contain no coauthor or generation trailers.
- Remaining work: Continue this cadence and recheck attribution at each milestone.

## Centered panels, reveal, and Studio

- Status: Built and smoke-tested on one Windows display.
- Scope: Center dock-owned popups, add an overflow panel and tray access, improve reveal, and expand Studio with appearance and widget controls.
- Acceptance criteria: Dock-owned popups center above the dock, reveal works from configured triggers, and Studio changes appear immediately.
- Implementation: Centered dock menus and added a quick-controls overflow panel, a Windows notification-area icon, edge and hotkey reveal, and a dark Studio with four settings pages. Added battery, network, memory, and date widgets.
- Verification: Release build and self-contained x64 publish passed. Windows UI Automation checked overflow geometry above the dock, live memory widget insertion, idle hide, physical edge reveal, and the hotkey message handler.
- Limitations: Windows owns the location of its own flyouts and tray menu. The dock overflow opens Windows Settings for system actions. Mixed-DPI, fullscreen reveal, the physical hotkey chord, and tray clicks were not verified. Widget support covers the four built-ins.
- Remaining work: Drag-and-drop layout, custom widgets, inline system toggles, and broader monitor and fullscreen testing.

## Dividers, shortcuts, media, and assistant widgets

- Status: Built and smoke-tested on Windows.
- Scope: Add editable dividers, shortcuts, and media controls, and assess a compact mixer and optional API-key chat.
- Acceptance criteria: Studio edits update the dock live, the media panel opens centered, and any unavailable integrations have an explicit fallback.
- Implementation: Added live layout editing for dividers and shortcuts at four section boundaries, a centered media and mixer popup using Windows Core Audio, and an optional Gemini/Groq chat widget with a window-scoped key and conversation.
- Verification: Release build and self-contained publish passed. Windows UI Automation opened Studio directly, added a divider, opened the media popup and found transport controls, and opened the Assistant key form.
- Remaining work: Live provider calls require credentials. Actual playback changes, per-app volume changes, and shortcut launches still need manual coverage. Mixer targets the default output and offers Windows Settings for routing.

### Settings access

- Status: Verified on Windows.
- Scope: Provide a visible, direct Studio entry point after the screenshot showed the Windows tray overflow.
- Acceptance criteria: Open Studio directly from a labeled dock button.

- Outcome: Settings is a labeled button outside the scrollable app row. UI Automation verified that it was visible and opened Studio in the published executable. The screenshot shows the Windows tray overflow.

## Restart Windows Dock

- Status: Verified.
- Scope: Restart the latest published Windows x64 build.
- Acceptance criteria: Verify that the published process stays running and exposes its Settings button.
- Outcome: Started the published executable and verified its dock window and Settings button through Windows UI Automation.

## Publish local milestones

- Status: Verified.
- Scope: Push local main commits to GitHub.
- Acceptance criteria: GitHub main matches local main and new commits use the configured owner identity.
- Outcome: Pushed the five local milestones and confirmed that GitHub main matched the local tip. Verified owner attribution and commit messages.

## Match the reference dock and flyout

- Status: Built and verified on one Windows display.
- Scope: Match the screenshots with a compact dark dock, grouped status icons, and a centered quick-controls flyout.
- Acceptance criteria: Verify compact geometry and flyout placement on Windows and preserve direct Studio access.

- Follow-up: User rejected the visual quality. Prioritize the screenshot proportions and replace the list flyout with a custom tile surface.
- Outcome: Reworked the live dock into a compact dark bar, grouped status icons, and a centered six-tile quick-controls surface with volume and battery. Kept the Studio gear outside the scrolling row.
- Verification: Published self-contained x64, launched the updated build, measured a 38 px dock, checked flyout centering and Studio access, and visually inspected the captured output.
- Remaining differences: The reference shows native Quick Settings with a media card, brightness slider, and live system toggles. The custom popup uses Settings links for its tiles, with its own output-volume slider. App icons depend on running and pinned applications.

## Style the native Windows taskbar

- Status: Standalone dock stopped. Native styling pending administrator access.
- Scope: Apply a macOS-inspired style to Explorer’s existing taskbar while keeping native Windows controls and flyouts.
- Acceptance criteria: The separate dock is stopped and Explorer still owns the taskbar, icons, tray, and flyouts.
- Outcome: Stopped the project’s standalone process and found Windhawk Taskbar Styler 1.11.1 installed with the DockLike theme and existing overrides.
- Verification: The standalone process exited. Launching the installed Windhawk application started its service. Taskbar Styler remains disabled, and Windows denied direct write access to its protected settings.
- Remaining work: Enable Taskbar Styler from an administrator Windhawk session, apply DockLike or refine its existing overrides, then visually verify the native dock and Windows flyouts.

## Hitodama-inspired custom dock

- Status: Custom dock built and visually checked. In-place taskbar styling remains open.
- Scope: Research Hitodama and implement a cohesive macOS-style dock with integrated date, time, and status, independent of Windhawk.
- Acceptance criteria: Verify the visual treatment on Windows and document whether the result modifies Explorer in place.
- Outcome: Replaced the taskbar-like appearance with a floating layered glass treatment, larger native app icons, running dots, and an integrated clock and status group. The status and clock buttons invoke Windows shortcuts for Quick Settings and notifications. No Windhawk dependency was added.
- Research: Hitodama publicly describes a Windows assistant. Its taskbar implementation could not be verified. Apple's macOS Tahoe design informed the dock visuals.
- Verification: Self-contained x64 publish passed. Started the build and captured the 529 by 56 px dock on Windows. UI Automation found Explorer, the status button, and the Settings gear. The Quick Settings invocation did not produce a conclusive automation result.
- Remaining work: The dock still runs as a separate companion surface. Explorer's taskbar remains active. In-place restyling, confirmed native flyout invocation, and production release testing remain open.

## Native taskbar design correction

- Status: In-place styling and restoration verified on Windows 11 build 26200.
- Scope: Replace the rejected companion preview with custom styling of Explorer's native Windows 11 taskbar. Keep native Start, apps, notification area, clock, and flyouts. The visual target is a centered macOS-inspired glass dock with a single shared surface and no magnification.
- Acceptance criteria: Use no Windhawk dependency, verify that Explorer still owns the interactive taskbar, validate the rendered layout on this Windows build, and verify a way to restore the original appearance.
- Verification: XAML Diagnostics reached the Explorer-owned app and tray controls. The compact bar rendered with the native clock and tray on the same glass surface. A stop request restored the full-width bar without restarting Explorer.

### Video and DG-Dock reference

- Status: The first clip is reviewed. The native dock and core dashboard pages are implemented.
- Scope: Inspect the saved inspiration video and DG-Dock source, then reproduce the demonstrated appearance and behavior using the applicable implementation route.
- Acceptance criteria: Verify the video reference, account for any differences between it and the source, and test the resulting UI on Windows.

### Hitodama implementation reference

- Status: In-place taskbar styling and the dashboard are working on the tested build.
- Scope: Inspect Hitodama's taskbar and the supplied demo, then reproduce their visible design and interactions with independent project code.
- Acceptance criteria: Native Explorer taskbar styling and a same-edge dashboard, with evidence that the two work together on Windows.
- Research: The installed app has a taskbar appearance component running inside Explorer. The public site focuses on the assistant. DG-Dock was reviewed as a separate reference for interactions and its code is excluded from this implementation.

### Additional reference clip

- Status: Reviewed and applied to the current dashboard.
- Scope: Inspect the newly attached MOV and incorporate compatible visual or interaction details into the native dock and dashboard.
- Acceptance criteria: Record the relevant details and verify the resulting implementation on Windows.
- Outcome: The second clip showed Docktor's widgets, lyrics, focus timer, and live app previews. Implemented the compact media/mixer and focus drawers, with Explorer retaining native app previews. Verified the live system statistics, media slider and audio-session list, calendar page, and timer countdown on Windows.
- Remaining work: Added opt-in LRCLIB line-synced lyrics. Live track matching and synchronization remain unverified. Full power/sleep scheduling, independent inline widgets, and the richer wallpaper carousel are outstanding. The dashboard currently uses Windows settings links for radio/display controls, a local wallpaper picker, and manual city search for weather.

### Continue native dock verification

- Status: Built and smoke-tested on Windows 11 25H2.
- Scope: Complete the pending native dock and dashboard build, live checks, and milestone publication.
- Acceptance criteria: Publish a build, verify the dashboard can reopen in native mode with auto-hide restored, and record remaining gaps.
- Outcome: Built and launched the x64 native dock and dashboard. Scoped styling to the primary Explorer taskbar. Added an opt-in lyrics drawer and kept the dashboard host alive between openings.
- Verification: Rebuilt and published both components. Confirmed normal restore and controller-termination recovery without restarting Explorer, and confirmed a second native dashboard request reuses the host with Windows auto-hide enabled. Earlier live UI checks covered the media session list, calendar timer, and system graphs. A sample weather request returned a five-day forecast. The final screen capture was unavailable.
- Desktop state: Restored the original Windows auto-hide preference. Turned off Hitodama's taskbar appearance while this dock is active to avoid styling the same Explorer controls twice. The original appearance rules are backed up locally in the ignored artifacts directory.
- Remaining work: Physical reveal and click-through with the final build, live track lyrics verification, other Windows builds, other monitors, and full reference parity.

## Mobile screenshot download

- Status: Verified.
- Scope: Package the two Windows screenshots as a phone-accessible download.
- Acceptance criteria: Verify the archive includes both PNGs and provide a working remote link.
- Outcome: Published a screenshot-only GitHub prerelease with both PNGs in a ZIP. Verified the public download and archive contents.

## Desktop coding session dashboard

- Status: Built and smoke-tested on Windows.
- Scope: Review the Omarchy reference and add a dock view for Claude Code and Codex desktop sessions.
- Acceptance criteria: Show useful session information without requiring terminal sessions, and verify the dashboard on Windows.

### Desktop approvals and model controls

- Status: Built. Provider-level confirmation pending.
- Scope: Surface approval requests, display observed model and reasoning effort, and expose supported default model and effort settings from the dock.
- Acceptance criteria: Approval alerts lead back to the provider, default changes preserve unrelated configuration, and desktop behavior is accurately labeled.

### Keep approval and settings actions in the dock

- Status: Built and verified with simulated requests.
- Scope: Evaluate in-dock one-time decisions via supported hooks, and keep default model and thinking edits inside the dashboard.
- Acceptance criteria: Decisions are tied to a single pending request, and provider prompts remain available when the dock cannot handle a request.
- Outcome: Added the Coding chats dashboard with provider filters, recent desktop sessions, observed model and effort, status chips, and an approval queue. Optional per-provider hooks relay explicit one-time choices locally and yield to the provider after 30 seconds. The defaults editor writes supported provider settings and creates backups.
- Verification: Published x64 and restarted the native dock. Windows UI Automation verified local session cards and default controls. Simulated Claude and Codex requests exercised deny and allow through the Windows relay. Temporary TOML and hook configuration tests verified edits and preservation of unrelated settings.
- Remaining work: The live hooks require user enablement and provider trust where applicable. A genuine desktop approval from each provider and provider application of the saved defaults remain unverified. The editor does not change the model or effort of a chat already open in another client.

## Active chat controls and reply summaries

- Status: Summary popup built and smoke-tested. Active desktop chat model changes remain open.
- Scope: Investigate per-chat model and thinking controls and add a dock popup for summarizing recent assistant replies.
- Acceptance criteria: Verify any supported active-chat controls, and keep summary requests explicit and scoped to the selected chat.
- Outcome: The popup reads the selected chat's latest completed local reply or accepts pasted text. It previews the editable input, supports Gemini and Groq, and links back to the chat. Summary requests require an explicit click.
- Verification: Windows popup and transcript fixtures passed for both providers. Gemini and Groq response fixtures passed.
- Remaining work: Live summarization needs a provider key. The installed Codex desktop server uses private stdio, and its separately launched account server cannot control those turns. Its generated protocol exposes model and effort updates when connected to the host of a loaded chat. Claude Desktop applies per-session changes through its own picker. Existing desktop turns still require the provider's controls.

## Coding chat token usage and resets

- Status: Built and verified with live Codex account data and local Claude metadata.
- Scope: Add token usage and provider rate-limit reset times to the Coding chats dashboard.
- Acceptance criteria: Show reported counts and reset times where available, label their scope and freshness, and verify behavior when a provider does not report them.
- Outcome: Added the Usage panel with Codex account totals, quota percentages and reset countdowns, selected-chat token counts, and Claude Desktop's cached percentages. Claude transcript counts include input and cache usage where present.
- Verification: The signed-in Codex app server returned two quota windows with reset timestamps. Fixtures verified current Codex token records, deduplicated Claude input counts, and missing fields.
- Remaining work: Exact Claude reset times require the linked Claude usage page on this setup. Claude's local assistant records only expose placeholder output counts.

## Coucou-inspired coding agents

- Status: Built. Native attachment and panel routing verified.
- Scope: Review Coucou and redesign the Coding chats interaction around animated status, hover details, and slide-up actions.
- Acceptance criteria: Recognizable states for working, approval required, finished, and quota reached. A mouse or keyboard user can reach chat actions, reply summaries, and usage without leaving the dock.
- Outcome: Coucou's compact status, hover, and click patterns informed four original status tiles. Working, approval, reply, and usage-limit states have distinct symbols, colors, and animation timing. Reduced-motion settings are respected.
- Verification: The Explorer module attached, and the native event opened the centered slide-up panel. The four slots populated with local chats. Physical hover and animation capture were unavailable in the verification session.

### Minimal dock interface

- Status: Built and smoke-tested.
- Scope: Bring the new coding-agent experience into the existing native dock, drawing on Coucou's compact interaction and Hitodama's restrained styling.
- Acceptance criteria: A small 2×2 grid on the native taskbar displays up to four chat states. Hover identifies the chat and its current status. Click opens the chat's actions in a compact panel from the dock.
- Outcome: The 2×2 grid occupies the existing taskbar surface beside the dashboard button. Clicking routes to a 506-pixel chat panel on the tested display. The dashboard page initializes on first open.

### Dock and tray refinement

- Status: Built and smoke-tested on Windows 11 25H2.
- Scope: Refine the dock surface, tray, date, clock, and calendar presentation while keeping Windows controls usable and background work small.
- Acceptance criteria: Shared spacing and styling across the native dock and flyouts, with the clock and tray controls still using Windows interactions. Keep refresh and animation work scoped to what is visible or changing.
- Outcome: Refined the glass rim, tray and clock treatment, calendar, and battery readout. The native tray can display a compact charge glyph inside the existing Quick Settings control when the expected battery element is present.
- Verification: Both components built and the native controller attached to Explorer. The controller used about 3 MB private memory and the hidden dashboard about 55 MB before first open on the tested machine.
- Remaining work: Native battery glyph and hover visuals could not be captured in this desktop session. Other screen sizes and Windows builds remain unverified.

### Grid previews, navigation, and assignments

- Status: Built. Panel routing smoke-tested.
- Scope: Show a quick preview when hovering over a tile. Open an all-chat menu from the grid, surface pending approvals and fresh replies, and provide a direct open action and saved chat or project assignments.
- Acceptance criteria: Hover shows the tile's chat and status, click keeps all chats accessible and highlights an urgent or recently finished chat, and slot assignments survive a restart.
- Outcome: Each tile exposes a hover preview. The slide-up list prioritizes a pending approval or recent reply, includes a direct chat action, and can save a chat or project assignment per slot.
- Verification: The slot assignment, reply summary, and usage windows opened. The main and compact dashboard views reopened through the native event. A fixture confirmed that pinned chat and project slots retain their assigned positions. An off-screen WPF render verified the compact layout with sample sessions.
- Remaining work: Physical hover, deep-link handling in each provider, and persistence after a user changes a slot on the installed build remain to be checked.

### Automatic weather location and styled controls

- Status: Built. Forecast service verified with sample coordinates and city search.
- Scope: Add weather location detection and make the dashboard's controls visually consistent with the native dock.
- Acceptance criteria: Weather can use the Windows location permission flow with city search still available. Custom inputs, selectors, buttons, and scrolling remain readable and usable by keyboard.
- Outcome: Weather can request a Windows location fix, round the coordinates, and refresh when the dashboard is open. City search remains available. Dashboard buttons, selectors, scrollbars, checkboxes, fields, and menus use shared dark styles.
- Remaining work: Windows location permission and a live device fix require an interactive check.

### Widget ideas

- Status: Shortlist delivered. The owner selected all eight and asked for more ideas.
- Scope: Suggest additional widgets that fit the dock.
- Acceptance criteria: Provide a short list of useful, distinct widgets with the action each would make easier.
- Outcome: Shared the initial eight choices, then suggested mic/camera activity, saved window layouts, network status, a capture shelf, battery details, and a branch/worktree picker for a later selection.

### Selected widgets and notification summaries

- Status: Built and smoke-tested. Account and device limitations remain.
- Scope: Add the audio switchboard, meeting card, clipboard and file shelf, GitHub checks and reviews, workspace shortcuts, download queue, focus controls, command palette, and notification summaries. Suggest more widgets separately.
- Acceptance criteria: Every enabled widget has a usable dock entry, operates on real local or connected data, and identifies any Windows or service limitations. Notification text leaves the device only when the user sends it for summarization.
- Outcome: The Widgets launcher and Ctrl+K palette provide entry to the switchboard, meetings, clipboard and files, GitHub checks, workspace shortcuts, downloads, focus, and notifications. The digest reuses the editable Gemini/Groq summary popup.
- Verification: Nine WPF panels opened and laid out. An off-screen render verified the widget launcher. Recurring calendar import and meeting links passed with a fixture. Audio endpoints enumerated and an isolated process successfully changed and cleared its app route. Windows allowed clipboard and notification reads. The signed-in GitHub CLI returned this repository's empty PR, review, and Actions lists. The Windows transfer queue also responded with an empty result.
- Remaining work: Verify a physical output switch between devices, notification summaries with a real API key, and actual review and transfer rows. Meetings currently use a local calendar export. Browser transfer details come from partial files, and system Do Not Disturb is controlled through Windows Focus.

### Continue implementation and verification

- Status: Native build published locally and restarted. Scoped limitations are recorded above.
- Scope: Complete the queued native dock, coding chat, weather, and widget work, then publish a tested Windows build.
- Acceptance criteria: Build and launch the native dock, smoke-test new UI flows, record remaining provider constraints, and push the commits.
- Outcome: Release C++ and .NET builds passed. The native controller and dashboard loaded, and repeated native signals switched between the compact chat list and full dashboard. The installed build uses the existing native publish directory.

### Playful dock and panel refresh

- Status: Built and running locally. Release builds and panel smoke tests passed.
- Scope: Give the dock and its panels a more playful visual identity, with expressive agent tiles and a more distinctive widget launcher.
- Acceptance criteria: Preserve the compact 2×2 grid and native tray behavior. Make common actions easy to spot and keep status readable through shapes, labels, and reduced-motion behavior.
- Outcome: Added original pixel faces and state-specific motion to the agent grid, with static alternatives for reduced motion and high contrast. The chat panel now highlights the selected chat, its status, and its actions. The widget launcher groups actions into labeled tiles under a search field. The native dock and panels share a plum and lavender palette.
- Verification: The Release native and self-contained dashboard builds passed. Nine WPF panels opened and rendered, and the chat and widget previews were inspected. Explorer loaded the refreshed module, the four grid slots received live chat data, and native dock signals opened both centered panel sizes and switched back to the compact chat view.
- Remaining work: Inspect the native hover animation and high-contrast appearance on the physical desktop.

### Feature coverage and full dashboard refresh

- Status: Built, smoke-tested, and running in the native dock.
- Scope: Check the previously requested features in the current native dock and extend the visual refresh to the dashboard and its individual widgets.
- Acceptance criteria: Verify that the selected widgets and existing dashboard pages remain reachable from the native build. Give each surface a consistent layout and recognizable controls. Distinguish what works in the native dock from companion-only features and provider-dependent behavior.
- Outcome: Added labeled dashboard tabs, redesigned overview, audio, controls, calendar, weather, stats, file shelf, wallpapers, power, and settings surfaces, and styled each widget popup. The switchboard and focus timer open over the compact dock panel. The Gemini/Groq assistant now has a native dashboard popup. Widget popups have a back button and can open the command palette with Ctrl+K.
- Verification: All eleven dashboard pages laid out at 1060 and 640 DIP. Ten launcher routes opened from the compact chat panel, and the timer preset, countdown, reset, audio output list, assistant provider control, and back buttons worked. Inspected rendered dashboard and widget previews. Account quota, transcript, provider response, calendar recurrence, slot, and audio routing fixtures passed.
- Remaining work: Live Gemini/Groq replies and summaries, a physical audio output switch, an automatic location fix, and real approval events remain unverified. Active chat model and thinking changes remain in the provider. Custom dividers and inline shortcuts are companion Studio features. Native mode has Windows app pins and workspace shortcuts.

#### Continue the full dashboard refresh

- Status: Verified on the installed build.
- Scope: Resume the dashboard and widget changes in the current checkout.
- Acceptance criteria: Finish rendering and smoke checks, restart the native dashboard with the verified build, and publish the commit.
- Outcome: Published the self-contained x64 dashboard into the existing dock installation and relaunched it through the native controller. The controller stayed active, and its signals reopened the full dashboard, the compact chat panel, and the full dashboard again.
- Remaining work: Provider and device checks listed in the preceding entry.

### Faster widget and chat navigation

- Status: Built, smoke-tested, and running in the native dock.
- Scope: Improve everyday task and widget access in the native dashboard.
- Acceptance criteria: Frequently used widgets can be favorited and reopened from the dock. Search prioritizes strong matches and supports keyboard selection. Users can find chats, dashboard pages, and common actions through the same search.
- Outcome: Added saved widget favorites to the launcher and Overview. Search now ranks direct matches first and includes local chats, dashboard pages, widgets, installed apps, and workspaces. Selecting a chat keeps its details and actions in the dock. The search panel supports arrow keys and Enter, and closing a popup restores focus when its original control is still visible.
- Verification: Favorite and unfavorite round-tripped through local settings. A reopened search loaded the saved favorite first, ranked a dashboard page and widget keyword correctly, and opened a sample chat. The eleven pages and ten widget routes from the previous pass still passed. Inspected the launcher and search render.

#### Reduce idle memory

- Status: Built and running. Dashboard lifecycle measured on Windows 11 25H2.
- Scope: Reduce memory used by the native dashboard between openings and measure the running build.
- Acceptance criteria: Release unused UI and media resources when idle, preserve live chat status and timer behavior, and report measured memory and its limits.
- Outcome: The native controller starts a monitor without loading WPF. The monitor publishes chat status and tracks focus deadlines. The dashboard starts when requested and exits after twenty seconds hidden. The rollout scan reuses a byte buffer and decodes only candidate status records.
- Verification: Release native build and self-contained x64 publish passed. The monitor populated the live grid. Full and compact panels shared one process within an open session. The Close button hid the panel, its process exited after idle, and the native Agent event reopened it in a fresh process. Private committed memory across the controller and UI processes dropped from about 151 MiB to 31–33 MiB on this desk. The final idle sample showed 29 MiB of private resident memory across the controller and monitor. The figures exclude the in-process Explorer module.
- Desktop state: Explorer restarted during deployment. Hitodama re-enabled its appearance after that restart and blocked native attach. Its taskbar appearance was paused, with the original rules backed up locally.
- Remaining work: Cold opens pay the dashboard startup cost. API keys entered in the UI expire when the dashboard process exits. The running timer countdown passed the smoke test. Audible expiry while the UI is closed needs a live check. The memory figures reflect a single Windows session and can vary with activity and paging.

### Additional lightweight feature ideas

- Status: Shortlist ready for selection.
- Scope: Suggest additional dock features for the owner to choose from.
- Acceptance criteria: Give each idea a concrete use, build on existing dock behavior, and identify the strongest candidates for an on-demand implementation.
- Outcome: Proposed an activity inbox, running-window search, project resume cards, audio presets, paste transforms, a local project scratchpad, quota reset reminders, and a file action menu. Prioritized the inbox, window search, and presets, with the latter two evaluated only on demand.
- Remaining work: Await feature selection.

### Run alongside Hitodama

- Status: Built, smoke-tested, and running with Hitodama.
- Scope: Make Windows Dock's dashboard, chat grid data, and widgets accessible while Hitodama styles Explorer's taskbar.
- Acceptance criteria: Both applications can run together with one owner of the taskbar appearance. Windows Dock remains accessible on demand and keeps the lean idle lifecycle. Document the entry points and the tradeoff for the in-taskbar chat tiles.
- Outcome: Added `--tray` mode to the native controller. It uses a four-cell status icon in the Windows notification area. Its click and Ctrl+Alt+D open the compact chat panel, and its menu also exposes the full dashboard and an exit command. The mode shares the same monitor and on-demand dashboard.
- Verification: Native Release and self-contained dashboard builds passed. Started tray mode and restored Hitodama's previously paused taskbar appearance. Hitodama reported styling 23 elements. The tray controller did not load the XAML taskbar styler. Windows registered the new icon, and the tray activation and hotkey handlers opened the compact panel. The full panel opened from its controller signal, and the compact panel's Widgets button opened the installed launcher. The dashboard exited after idle and reopened on a fresh process. The controller and monitor used about 25 MiB of private resident memory in the post-close sample.
- Remaining work: Physical tray clicks, hover visuals, and right-click menu selection still need a manual check. Tray mode displays the four states inside one notification-area icon.

#### Clarify how the apps interact

- Status: Answered in chat.
- Scope: Explain how a separate assistant and a separate dock can share the same Windows desktop.
- Acceptance criteria: Distinguish the independently running apps from the shared Explorer taskbar appearance.
- Outcome: Each app runs independently. Their appearance modules can target the same Explorer taskbar. The tray mode provides an independent entry point for Windows Dock when Hitodama styles the taskbar.

### Activity inbox, window search, and audio presets

- Status: Built, smoke-tested, and running in tray mode.
- Scope: Build the three prioritized features from the shortlist.
- Acceptance criteria: Track recent chat completions, approvals, and usage limits with read state. Find and activate open windows through Ctrl+K. Save and recall an output device and per-app volume settings from the audio switchboard.
- Outcome: The monitor records up to 80 recent replies, approvals, and usage limits. The bell in Coding chats opens the inbox with a saved read position. Ctrl+K searches running window titles and `window:` filters to those results. Presets capture the output device, master level and mute state, and levels and mute states for available apps.
- Verification: Inbox fixtures covered persistence across scans and duplicate suppression. The installed build opened the inbox and the live monitor populated it. The smoke harness found a separate process by window title, saved and removed a preset against the real audio endpoint, and verified the disconnected-output path before audio changes. Twelve launch routes and eleven dashboard pages passed.
- Remaining work: Verify a physical switch between separate outputs and the foreground transition when selecting a live window on the desktop. Saved app levels can be applied while the app has an audio session.

### Assistant accounts, personalities, and battery alerts

- Status: Built and running. Local flows verified. Live provider authorization and alert delivery still need interactive checks.
- Scope: Review the attached clip. Investigate paid ChatGPT and Claude account access, support Gemini and Grok fallbacks, add four personalities, and alert at 25, 20, 15, 10, and 5 percent.
- Acceptance criteria: Label subscription and API access accurately, preserve explicit consent before changing providers, and keep battery alerts lightweight and de-duplicated while unplugged.
- Outcome: The attached Atticus demo informed the centered, shortcut-first composer. Ctrl+Alt+A opens the assistant from the controller. Research, Housekeeping, Coding, and Casual chat maintain separate drafts and histories for the dashboard session. ChatGPT plan access uses the browser authorization flow and Windows-protected credentials. Claude API has separate key billing. Gemini and Grok are selectable after usage failures and require an explicit send. The native controller alerts while unplugged at 25%, 20%, 15%, 10%, and 5%.
- Verification: Release native and self-contained dashboard builds passed. Windows opened the installed assistant with its four roles and sign-in button. The harness checked draft separation, loopback state validation, completed and quota-failed response streams, and the five battery thresholds, duplicate suppression, and recharge reset. Hitodama remained styled while tray mode ran at about 27 MiB private resident memory across the controller and monitor.
- Remaining work: Complete a real browser grant and one response on the owner's ChatGPT account. Live Claude, Gemini, Grok, and Groq replies require API keys. Physically verify Windows notification delivery at a battery threshold. The four roles currently provide text assistance. The clip's voice capture, screen context, and learned desktop routines were reference material.

#### Clarify subscription tokens

- Status: Answered in chat. Supported account flow built and ready for sign-in.
- Scope: Confirm whether the assistant can consume existing consumer subscriptions.
- Acceptance criteria: Use the official ChatGPT plan grant and keep Claude Console billing separate from Claude Pro.
- Outcome: Official documentation confirms plan usage through Sign in with ChatGPT for eligible accounts. Anthropic directs third-party apps to Claude Console API keys and does not permit reuse of Claude Pro credentials.
- Remaining work: The owner's browser consent and a live response will verify plan eligibility on this installation.

### Named assistants and role-specific MCP connections

- Status: Built and running in tray mode. Three MCP connections verified live.
- Scope: Give the four dock assistants distinct voices and useful, independently configurable MCP connections.
- Acceptance criteria: Each assistant has its own name, style, and starter prompts. MCP tools are discoverable and callable from the selected assistant only. Show the user which connections are available and keep casual chat tool-free by default.
- Outcome: Vega uses a skeptical research voice and Exa web search. Miso uses a practical organizing voice and privately reads dock reminders and the imported calendar through a local, read-only MCP server. Patch uses a direct debugging voice and can query Microsoft Learn and the optional read-only GitHub PR server. Fizz stays conversational with no connections. Connection settings are per role. Each result can be previewed, attached to a draft, and removed before sending to the selected model.
- Verification: The Windows Release build and x64 publish passed. Live MCP discovery and calls succeeded on Exa, Microsoft Learn, and the local planner. The WPF smoke harness verified no tools for Fizz, separate drafts, the planner preview and attachment path, direct search by persona name, and all twelve launcher routes. The installed tray build opened Patch and its MCP connection selector while Hitodama reported active styling.
- Remaining work: GitHub PR access requires a user-supplied `GITHUB_MCP_TOKEN` and a live PR check. A model response using attached context needs a signed-in plan or configured provider key. This flow uses user-initiated reads and reviewable attachments.

#### Quick personality grid

- Status: Built, verified, and running in tray mode.
- Scope: Add a compact 2×2 assistant picker with distinct character art and a fast route into each role.
- Acceptance criteria: All four assistants are identifiable by name and appearance. Selecting a tile opens that role directly and preserves its draft. The grid works from the existing assistant shortcut and tray mode.
- Outcome: Ctrl+Alt+A, the tray Assistant entry, and the Assistant widget open the centered 2×2 picker. Each character has original pixel art, its own color, and a one-click route into its chat. The picker supports keys 1 through 4, arrow navigation, and Esc.
- Verification: Inspected the Windows picker and chat renders. The installed shortcut opened all four tiles, and selecting Patch opened its chat. The smoke harness checked separate drafts as it switched between characters and reopened the picker.

#### Assistant character refresh

- Status: Built, verified, and running in tray mode.
- Scope: Reimagine the four assistants’ characters, voices, and artwork and refine the quick picker.
- Acceptance criteria: Each character is recognizable at a glance and has a distinct way of talking and starting a conversation. The 2×2 picker remains keyboard-accessible. Existing drafts and connections continue to map to the same roles.
- Outcome: Lark researches like a field reporter, Fern helps make a busy day manageable, Bolt starts by reproducing a failure, and Orbit picks up conversational tangents. The compact picker uses original vector portraits, and each character offers two editable draft starters. The role IDs and MCP mappings stayed the same.
- Verification: The Release build and x64 publish passed. Inspected the Windows render and verified all four names, starter behavior, draft switching, MCP routing, and planner context attachment in the smoke harness. Live MCP discovery and calls passed for Exa, Microsoft Learn, and the local planner. The installed tray opened the refreshed picker and Bolt’s chat while Hitodama remained running.
- Remaining work: The revised prompts still need live response evaluation with a configured provider. This refresh verified prompt setup and local behavior without sending an assistant message.

#### Quick actions and reusable assistant context

- Status: Built, verified, and running in tray mode.
- Scope: Add character-specific actions within reach of the 2×2 picker and make assistant replies easier to reuse.
- Acceptance criteria: Each character offers a useful shortcut that preserves existing drafts. Context is gathered by explicit actions and can be reviewed before any model send. The picker remains compact and usable by keyboard.
- Outcome: Lark previews Exa results from an explicit search. Fern previews today or seven days from the Dock Planner. Bolt can attach a reviewed excerpt of pasted logs and Orbit’s Idea jar adds a starter without overwriting the current draft. Assistant replies expose a copy button. All four shortcuts sit under their character tiles.
- Verification: Release build and x64 publish passed. Windows smoke checks exercised draft preservation, both live planner ranges, stale-preview invalidation, the log size limit and attachment preview, Idea jar insertion, and presence of the copy action on a fixture reply. Exa and Microsoft Learn MCP calls passed. UI Automation opened all four actions in the installed tray app, and Hitodama remained running.
- Remaining work: Live model replies using the new attachments and clipboard output from Copy reply were not exercised in this run.

#### Frontend design skill pass

- Status: Built, verified, and running in tray mode.
- Scope: Load the requested frontend-design skill and use its design guidance for the native assistant interface.
- Acceptance criteria: Read the complete skill instructions and supporting files it requires. Apply a coherent visual direction to the assistant picker while preserving existing shortcuts, accessibility, and draft routing.
- Outcome: The skill command completed successfully and its full output and supporting license were reviewed. The picker uses a compact slate surface and each character has one compartment with two separate targets for chat and its quick action. Type hierarchy comes from the native Segoe UI Variable family, with portraits and role colors reserved for character recognition. The displayed 1 to 4 keys map directly to chat shortcuts.
- Verification: Release build, x64 publish, Windows smoke checks, and visual review of the 366-DIP render passed. The installed tray build advertised all four keyboard shortcuts to Windows UI Automation, exposed all four quick actions as focusable, and opened Orbit’s Idea jar. Hitodama remained running.
- Remaining work: High-contrast theme and alternate monitor scaling were not exercised live in this pass.

#### Black assistant surfaces and frosted taskbar

- Status: Built, verified, and running in tray mode.
- Scope: Rerun frontend-design, review Astryx, and refine the native assistant interface around true black and neutral surfaces. Preserve the taskbar material and current styling mode.
- Acceptance criteria: The picker and assistant panels use a consistent neutral palette and clear keyboard focus. The 2×2 grid and quick actions keep their existing routes. The taskbar retains its frosted appearance.
- Outcome: Reran the requested skill and reviewed Astryx’s dark surfaces and interaction states. The picker uses a single black surface with neutral rules, plain shortcut numbers, and color in the portraits. Assistant chats and tools use the same black surface and neutral inputs, buttons, reply cards, and focus states. No change was made to native acrylic styling or Hitodama settings.
- Verification: Release build, x64 publish, and Windows smoke checks passed. The harness checked opaque black picker and chat surfaces, neutral provider controls, and quick-action behavior. Inspected the picker, chat, and connection screenshots. The installed tray build exposed all four numbered chats and quick actions and opened Lark’s chat. The native taskbar binary hash and Hitodama processes matched before and after installation.
- Remaining work: Alternate display scaling and high-contrast mode were not exercised live.

#### Taskbar launcher and docked panels

- Status: Built, verified, and running in native dock mode.
- Scope: Make the dock accessible directly from the taskbar with a new icon. Replace hover-driven access and overlapping panels with a click-driven flow tied to taskbar visibility.
- Acceptance criteria: The taskbar launcher opens the dock without the hidden-icons menu, the taskbar stays visible while the panel is in use, and panel navigation stays in one visible surface. Preserve the frosted taskbar styling and verify the launch and close behavior on Windows.
- Outcome: The taskbar launcher uses a multiresolution silver-and-amber grid icon. It opens the black Widgets panel with direct access to Coding chats, Assistants, and Dashboard. Navigating into a panel hides the underlying dashboard surface. The taskbar stays visible while the dock is open and auto-hide resumes on close. Companion mode can open the launcher via `WindowsDock.exe --open` for a standard Windows taskbar shortcut.
- Verification: The native Release build, x64 publish, and Windows widget smoke checks passed. In the installed native mode, UI Automation found the launcher and live taskbar grid, activated both, and verified that Widgets sits six pixels above the measured taskbar. Auto-hide changed from on to off while Widgets was open and returned to on after close. Hitodama's taskbar appearance was paused so the native dock could own the glass styling. Its app remained running, and the previous appearance rules were backed up locally.
- Remaining work: A permanent pin in companion mode is a separate Windows shell action. It was not used for the installed native widget.

##### Double-height taskbar and live grid

- Status: Live grid built and verified. Double-height resize remains open.
- Scope: Double the current taskbar height and place the live 2×2 chat widget on the main taskbar.
- Acceptance criteria: The frosted bar and its reserved desktop space grow together. The grid displays live states and opens chats on click. Existing shell controls remain usable.
- Outcome: The wider 2×2 status grid lives in Explorer's main taskbar beside the new launcher. Its four faces still follow live chat states and accept direct clicks. The taskbar uses the native acrylic material.
- Verification: Windows exposed the live state of the first slot and opened Coding chats from a grid click. The tested Windows build held both the shell window and reserved taskbar height at 48 pixels after the resize probes.
- Remaining work: Validate an Explorer sizing path that moves the shell window, XAML layout, and reserved desktop area together before shipping 96 pixels. Verify app overflow, shell flyouts, scaling, and auto-hide with the taller geometry.

#### Gesture navigation

- Status: Built and installed in native mode. Gesture thresholds, horizontal wheel routing, and click navigation verified.
- Scope: Use Hitodama's compact, taskbar-first interaction as a reference for gesture navigation.
- Acceptance criteria: Gestures start on a clear, dedicated target and mirror the same actions available by click or keyboard. Scrolling, text selection, and normal Windows taskbar input retain their existing behavior. Navigation stays in one visible panel.
- Outcome: The native taskbar icon accepts an upward pull to open Widgets. Widgets, Coding chats, and Assistants share a bottom section switcher. The handle accepts mouse and touch swipes and horizontal wheel input for section changes. Dragging down dismisses the panel. In panels with a Back button, dragging right follows the same route. Section changes use a directional transition and respect the Windows animation preference.
- Verification: Release, x64 publish, Windows smoke, and screenshot review passed. The gesture fixture checked axis thresholds, small and diagonal rejection, horizontal wheel routing and accumulation on the handle, clicks between sections, and all twelve launcher routes. The native module loaded in Explorer and the installed launcher started from its open command.
- Remaining work: Live pointer and hardware touch tests could not be completed. Computer Use received access denied from GetCursorPos and the available capture showed the display idle screen. Verify an upward pull on the Explorer button and physical touch and touchpad input on an unlocked desktop.

##### Dashboard-first trackpad navigation

- Status: Built, verified with Windows wheel messages, and running in native mode.
- Scope: Make Dashboard the dock's default entry. An upward scroll opens Widgets, and a sideways swipe moves between Dashboard tabs.
- Acceptance criteria: Taskbar activation opens Dashboard, trackpad gestures work across its surface, and a single swipe moves only one tab. Scrollable content can still scroll to its top, and coming back from Widgets preserves the selected tab.
- Outcome: The taskbar launcher and `--open` open Dashboard. A fresh upward scroll over its header or content opens Widgets when the content under the pointer has reached the top. Horizontal navigation follows the visible tab order and consumes the momentum of each gesture. Returning from Widgets or compact coding chats restores the last Dashboard tab.
- Verification: Native Release, x64 publish, and Windows smoke checks passed. The fixture tested partial wheel deltas, momentum, tab boundaries, nested scrolling, and tab preservation. The installed build opened Dashboard, switched to Audio with a horizontal wheel message, opened Widgets with an upward wheel message, and returned to Audio from the Explorer taskbar button. Explorer was restarted after the old shell session refused to reload the native integration.
- Remaining work: Physical touchpad input was not exercised. Windows wheel messages verified the input routing.

#### Native dock visual refresh and animated horizontal slots

- Status: Built, verified, and running in native mode.
- Scope: Apply uncodixify to the native dashboard, widgets, and overlay panels. Arrange the live coding slots and assistant picker in one row of four.
- Acceptance criteria: Preserve the taskbar height and existing panel widths. The four slots are interactive and animate to communicate state or focus. Dashboard navigation, forms, and popovers share styling and keep their existing routes.
- Outcome: Dashboard and popovers share black surfaces, neutral controls, and simpler row separators. The assistant picker keeps its 366 DIP width and shows the characters side by side. The native coding strip stays on the taskbar and uses state-specific motion. Both surfaces respect the Windows animation setting.
- Verification: Release builds, Windows smoke tests, and Windows renders passed. Verified all dashboard pages at 1060 and 640 DIP, four assistant tiles in one row, and the existing click and wheel navigation. An installed Explorer slot opened Coding chats.
- Remaining work: None.

##### Taskbar contrast and agent spacing

- Status: Built and running in native mode. Installed geometry and routing verified.
- Scope: Address the light-background screenshot and use the allowed extra width for the four live agent slots.
- Acceptance criteria: The frosted taskbar remains legible over light content. The native faces are readable and separated, and the shell height stays fixed. The assistant picker uses the existing width.
- Outcome: Added a neutral shade over the acrylic to limit its brightness and brightened the date. Removed the heavy fill from the agent strip. Each slot now has a 22 DIP column and a larger face.
- Verification: Installed native build loaded in Explorer. At 96 DPI, all four click targets measured 20 by 36 pixels, spaced 22 pixels apart. The taskbar stayed 48 pixels tall.
- Remaining work: The new native glass was not visually rechecked over a white browser page.

##### Remember summary choices

- Status: Built, verified, and installed.
- Scope: Remember the last selected provider and each provider's model across reply and notification summary popups and dock restarts.
- Acceptance criteria: Both popups open ready to use with the saved selection. Switching providers restores its own model, including a CLI default. Opening a new popup does not require navigating to another settings screen.
- Outcome: The two summary popups share locally saved provider and per-provider model preferences. Changing provider or leaving the model field saves the choice without a summary request. Clearing a model restores that provider's default. The installed profile was initialized to Codex with the CLI default from the screenshot.
- Verification: Windows smoke checks passed for switching providers, reopening both summary types, invalid saved models, clearing a custom model, and restored preferences in a fresh process. A fixture confirmed the key stays out of the preference file. An installed Reply summary opened directly with Codex and the CLI default.
- Remaining work: None.

#### Pinned widgets and dock assistant actions

- Status: Built, verified, and installed.
- Scope: Put one live widget above four favorite shortcuts and the main widget list. Let dock assistants carry out app actions and use their relevant MCP connections in chat. Add a Windows sign-in option.
- Acceptance criteria: The pinned widget stays usable inside Widgets. Up to four favorites remain easy to reach, and selections survive a restart. Every dock persona can use the shared actions for volume, reminders, timers, Wi-Fi, Bluetooth, and startup. Role-specific MCP tools are available through the conversation.
- Outcome: Widgets opens with one live panel, four optional favorites, and the remaining catalog. A favorite and the existing pin trade places when the favorite is pinned. All personas can propose supported dock actions and read from their enabled MCP connections. Installed external coding clients have the same dock controls through the local MCP server.
- Verification: Windows fixtures checked pinned controls, the four favorites, persistence, and the shared reminder and timer stores. The installed MCP server exposed three tools, read live state, and rejected an out-of-range volume. Codex and Claude Code both have the installed stdio connection.
- Remaining work: Actual Wi-Fi and Bluetooth radio transitions were not exercised during deployment.

##### Background assistant jobs and Orbit handoffs

- Status: Built, verified, and installed.
- Scope: Let Orbit delegate tasks to specialists. Keep accepted jobs running when the conversation closes and surface their status, results, and cancellation in the dock. Add a writing specialist and a workspace-scoped coding path.
- Acceptance criteria: Orbit can propose the right handoff based on the task. Confirming it starts a background job that can be tracked without leaving another app. Writing produces usable drafts. Coding targets an explicitly selected workspace. Jobs report completed, failed, canceled, or interrupted states.
- Outcome: Orbit routes to Lark, Scribe, Fern, or Bolt. Confirm a handoff to start it. Jobs shows progress, cancellation, and saved results. The dock stays running while jobs are active. Bolt can edit project text through a workspace-scoped tool when the Windows shell runner is unavailable.
- Verification: A fixture ran a writing handoff to completion after the dock window hid and verified the saved result. The live coding fixture wrote and checked a file in an isolated Git project. The Windows shell runner returned a package-identity error and the scoped text editor completed the edit.
- Remaining work: Shell-based coding checks remain unverified on this Windows installation.

##### Launch the dock

- Status: Verified.
- Scope: Open the installed Windows Dock while the new widget and assistant work continues.
- Acceptance criteria: The launch command opens Dashboard through the installed controller.
- Outcome: Launched the previous installed build during development and reopened Dashboard after installing the native update.
- Verification: Windows reported the visible Dashboard window and the final native controller signaled Dashboard open.
- Remaining work: None.

##### Audio routing, fixed windows, and saved setup

- Status: Built and installed. Windows routing and shell layout verified.
- Scope: Repair browser and multi-device routing, keep panel dimensions stable, retain provider credentials and weather preferences, add in-app radio controls, and restore native mode at sign-in with the visible four-slot widget.
- Acceptance criteria: Brave routing targets the correct Windows audio processes and shows whether the requested route is active or pending. Data changes scroll inside stable windows. Local provider setup and weather location and units survive restart. Wi-Fi and Bluetooth have direct controls and native startup keeps the launcher and 1×4 row visible.
- Outcome: Mixer routing follows related browser processes and verifies the saved device separately from active playback. Windows account encryption stores provider keys. Weather saves the chosen location even if the network fetch fails and renders °F or °C from one forecast. Controls toggles radios. The installed controller uses native mode and the Windows sign-in entry points to that mode. Hitodama's taskbar appearance was paused so the two apps can coexist.
- Verification: Windows confirmed an isolated app route to the connected Bluetooth Echo Spot and restored it afterward. Smoke checks verified fixed dashboard size, the saved unit preference, and provider and model persistence. Explorer exposed the visible dock launcher and four live slots.
- Remaining work: Live Brave playback on Bluetooth and separate simultaneous streams across devices were not heard or verified. The sign-in entry was inspected during the existing Windows session.

##### Agent completion glow

- Status: Built, verified, and installed.
- Scope: Give completed coding turns and finished dock jobs a brief rim animation on the native taskbar and any open dock window.
- Acceptance criteria: A new completion triggers a single cue. Old completions do not continually replay. Animations respect Windows accessibility preferences and do not keep a render loop active.
- Outcome: A new finished turn or background job signals a single brief mint rim pulse. The cue respects Windows animations and high contrast.
- Verification: The managed fixture measured animation and restoration and confirmed it does not replay. The installed Explorer module consumed the native completion event.
- Remaining work: No pixel capture of the native pulse was recorded.

##### Compact dock and richer graphics

- Status: Built, rendered, and installed.
- Scope: Reduce excess space in fixed-size windows and improve the visual hierarchy, especially Dashboard Overview, Widgets, and the shared panel controls.
- Acceptance criteria: Windows stay stable while navigating, with content scrollable when needed. The dashboard uses artwork, weather graphics, and status visuals at useful sizes. Controls remain accessible and the black surfaces and frosted taskbar remain consistent.
- Outcome: Overview uses a compact fixed window, larger media artwork, an illustrated forecast, a calendar tile, and CPU and RAM gauges. Widgets and other popups have fixed per-panel heights.
- Verification: Windows rendered the dashboard and panels. Layout and scrolling fixtures passed in the final managed build.
- Remaining work: None.

##### Taller taskbar glass

- Status: Built and installed.
- Scope: Increase the visible native taskbar surface height by approximately 15 percent.
- Acceptance criteria: Grow the 42-pixel glass surface to the full 48-pixel taskbar at 96 DPI. Preserve Explorer's reserved desktop area, launcher access, and the 1×4 layout.
- Outcome: Removed the six combined pixels of vertical margin around the native glass at 96 DPI. The surface now fills the existing 48-pixel shell height.
- Verification: The updated DLL attached to Explorer. Windows reported a 48-pixel reserved taskbar and exposed the launcher and four equal-height buttons in a single row.
- Remaining work: None.

##### One-click summaries and quieter scrollbars

- Status: Built, verified, and installed.
- Scope: Open a reply summary and generate it with the remembered model on the first click. Replace the wide scrollbar chrome with a slim indicator throughout the dock.
- Acceptance criteria: Summarize reply immediately runs with a configured provider. Source and provider settings remain reachable, and missing reply text or credentials have a recovery path. Wheel, touch, keyboard, and dragging still scroll.
- Outcome: Summarize reply runs with the remembered provider and model. Source editing and provider settings are available in the optional details. Outer panel tracks are hidden and inner scroll indicators are slim.
- Verification: Windows fixtures verified saved provider and model selection and the recovery path for a missing reply. A synthetic reply generated a live summary with the saved Codex setting from the initial click. The Coding chats render showed the outer track hidden.
- Remaining work: None.

##### Coding chats controls redesign

- Status: Built and installed.
- Scope: Reorganize the Coding chats panel and surface relevant controls within the dock.
- Acceptance criteria: The selected chat and its next action are easy to find. Users can switch chats, open summaries, assign slots, review usage and approvals, and reach jobs and provider defaults from the panel.
- Outcome: The selected conversation and summary action lead the panel. Open chat, assignment, and copy are next to them. Jobs, Usage, and Setup sit in the header. All, Codex, and Claude filter the list below. Setup shows the selected provider's hook and default controls first.
- Verification: Windows rendered the redesigned Coding chats panel and verified existing chat navigation. Invoking a native slot opened the installed 506 by 454 pixel panel with Jobs and Setup visible.
- Remaining work: None.

##### Single-window Coding chats workspace

- Status: Implemented, verified, and installed in native taskbar mode.
- Scope: Replace the stacked Coding chats layout with a conversation rail and a work pane. Keep reply summaries and related controls inside the Coding chats window.
- Acceptance criteria: The native taskbar slots and the Dashboard Chats tab open the new layout. Selecting a conversation keeps its summary, approvals, slot assignment, usage, provider settings, jobs, and activity accessible from the same window. One click uses the saved summary provider and model. Navigation keeps the window size and selected conversation stable.
- Implementation: Added a searchable conversation rail, inline original reply and summary views, and same-window controls for approvals, slots, usage, provider setup, jobs, and activity. The compact view uses a width of 764 DIP. At narrow widths, a conversation selector replaces the rail. Both panes scroll independently.
- Verification: Release build and widget smoke tests passed, including narrow layout, inline navigation, and saved provider settings. A live Codex request summarized a synthetic reply and retained the result across slot and usage navigation. The installed native taskbar opened the workspace from its four-slot grid and kept the same window handle and dimensions when opening Agent slot.
- Limitations: Summaries use completed replies available in local provider history. Provider setup and approval controls use the provider's existing integrations.
- Remaining work: None for this request.

##### Coding providers for summaries

- Status: Built and installed. Codex verified live. Claude Code sign-in required on this machine.
- Scope: Add signed-in Codex and Claude Code as selectable sources for coding reply summaries and notification digests.
- Acceptance criteria: Both choices work through the installed local CLIs, use the editable preview, and require no separate API key in the dock. A summary call runs without project access or tool use. Existing providers remain available.
- Outcome: Reply and notification summaries share a provider picker with Gemini, Groq, Codex, and Claude Code. The CLI routes use saved sign-in, accept an optional model override, and read the reviewed text from standard input. They run outside project folders with model tools and session persistence disabled. API providers retain their existing key fields.
- Verification: Release build, x64 publish, and Windows smoke checks passed. Both preview panels preserved edits across provider changes. A synthetic live request succeeded through Codex, and the installed Claude Code CLI reported that it needs sign-in. The installed notification flow exposed both new options, and the native taskbar controller stayed running during the managed update.
- Remaining work: Sign in to the installed Claude Code CLI and verify a live summary with that account.

## Uncodixify frontend skill

- Status: Installed and structurally validated.
- Scope: Turn the supplied frontend design guidance into a personal Codex skill.
- Acceptance criteria: Install a discoverable skill that preserves the component rules, recurring pitfalls, and supplied palettes and passes skill validation.
- Implementation: Installed the personal uncodixify skill. Consolidated duplicate rules and removed stray diff markers while retaining the component guidance and four supplied palettes.
- Verification: The bundled skill validator passed, and all four palette rows match the source exactly.
- Limitations: Automatic selection and generated frontend output have yet to be tested in a fresh Codex session.
- Remaining work: None for installation.

## Weyv taskbar behavior investigation

- Status: Verified by static inspection of the supplied installer.
- Scope: Inspect Weyv Setup 1.1.1 and compare its taskbar behavior with Windows Dock.
- Acceptance criteria: Identify what Weyv changes and explain how the Windows taskbar stays visible, with evidence.
- Outcome: Extracted the Electron app from the NSIS installer. The shipped `scene-window.js` calls `attachBehindIcons`, and `win32.js` parents the wallpaper scene into Explorer's `Progman` or `WorkerW` desktop layer. The ordinary windowed layout also uses the display work area. Windows Dock instead embeds its controls in the Explorer taskbar and anchors the dashboard above it.
- Verification: Inspected the packaged JavaScript and the Windows Dock positioning and taskbar hold code. Weyv was not run.
- Remaining work: None for the installer investigation.

### Keep the dock visible with the dashboard open

- Status: Built and tested. Live Explorer verification pending.
- Scope: Keep the dock visible while the Windows Dock dashboard is open.
- Acceptance criteria: Opening the dashboard leaves the dock visible and usable.
- Implementation: Send the panel visibility signal as soon as the dashboard becomes visible. If Explorer's bottom taskbar is already up, use the existing Explorer hold. If it is already hidden, use the existing temporary auto-hide fallback and restore auto-hide when the panel closes.
- Verification: Native x64 Release build succeeded, all 169 managed tests passed, and the edited files passed the diff whitespace check.
- Limitations: The fallback can temporarily change the display work area. The running dock session still uses its existing build.
- Remaining work: Verify the hidden and revealed cases with the updated native dock running in Explorer.

### Weyv feature comparison

- Status: Static comparison completed.
- Scope: Compare the supplied Weyv build with Windows Dock and identify feature gaps.
- Acceptance criteria: Identify concrete gaps and distinguish them from existing equivalents and unverified behavior.
- Outcome: Weyv adds a raw audio visualizer, desktop and monitor-spanning scenes, independently placed media and lyrics widgets, fullscreen stage and screen saver modes, automatic layout switching by app or schedule, and fullscreen performance controls. Windows Dock already has media sessions, artwork, a mixer, line-synced lyrics, saved Deskspaces, and a static wallpaper picker.
- Verification: Compared the Weyv 1.1.1 packaged dashboard and main-process modules with Windows Dock source and README. Feature availability by license and live behavior were not tested.
- Remaining work: No implementation requested. The prior taskbar visibility change still needs a live Explorer check.

### Repository features file review

- Status: Document review complete.
- Scope: Review the repository's features.md for missing features.
- Acceptance criteria: Locate the file and report the status it records.
- Outcome: No file named `features.md` was found in the checkout or reachable Git history. The remaining-work review and older inventory are in this tracker. The roadmap lists milestones without completion states.
- Verification: Checked the working tree, tracked paths, and reachable commits by filename and read the tracker and roadmap. This was a document review.
- Remaining work: None for the document review.

### Merge poker with the rest of the casino

- Status: Built, verified and deployed with the casino redesign above.
- Scope: Integrate poker with the other casino games in a single Casino experience.
- Acceptance criteria: Poker is accessible from the same Casino entry point as the other games, and existing poker progress and saves remain usable.
- Remaining work: None for this integration.
- Outcome: Play opens the unified Casino lobby. Its Poker room provides cash Hold'em, tournaments, practice, hand review, video poker and three-card poker in the same dashboard window. The final workflow fixture verified these routes, source-specific replays, saved hands and independent bankrolls. All 221 managed tests pass and the stable package is running.
- Verification: Tracker entry only.
