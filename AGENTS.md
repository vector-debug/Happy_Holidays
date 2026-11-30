# Holiday Snow for Windows — agent handoff

Build a small, downloadable Windows 10 and 11 desktop app that lets users keep working while gentle snow falls around their open windows. The signature interaction is sweeping real accumulated snow into a ball, then stacking two balls to make a snowman. The reference image sets the mood through soft flakes and rounded snow caps. The user's own wallpaper and apps provide the scene.

## When to start

**Current state: Step 1 prototype development.** The schedule below uses milestones because the project has no fixed start date. Each row identifies the role responsible for the work. One agent can fill multiple roles over time.

| Step | Owner role | Start when | Status |
|---|---|---|---|
| 1. Snowfall and power baseline | Windows rendering agent | User starts development | Pending verification — Codex, 2026-11-30 |
| 2. Taskbar and window snowbanks | Window integration agent | Step 1 passes its performance and input checks | Waiting on 1 |
| 3. Snow shedding on resize | Snow simulation agent | Step 2 exposes stable ledges and bank depths | Waiting on 2 |
| 4. Snowballs and snowmen | Interaction agent | Step 2 exposes stable ledges and bank depths | Waiting on 2 |
| 5. Integrated testing and download | Release agent | Steps 3 and 4 are integrated into the same build | Waiting on 3 and 4 |

Before editing, claim your row by replacing its status with **In progress — agent name, date**. With one agent, follow numerical order. With two agents available after Step 2, Steps 3 and 4 can overlap. The resize agent owns edits to window-resize handling and falling clumps. The interaction agent owns pointer handling, ball growth, dragging and stacking. Coordinate changes to the shared snowbank model with its Step 2 owner.

## Step 1 — Prove the desktop can afford the snowfall

Build a single-monitor prototype using native Windows 2D rendering. Start with a 30 FPS cap, a bounded pool of flakes, and tray controls for speed, density, pause and quit. Give the flakes a few sizes, brightness levels and gentle sideways drift. Start in click-through mode and retain keyboard focus in the user's active app. Suspend animation when the display turns off or the session locks.

**Acceptance check.** Type, scroll, select text and drag windows while snow is visible. Confirm that speed changes flake motion independently of density. On a candidate low-end laptop with integrated graphics, repeat the same reading, scrolling and window-dragging workload with snow off and on. Keep brightness, power mode, resolution and test duration fixed. Record hardware, settings, CPU and GPU use for the app and Desktop Window Manager, frame times during dragging, working-set memory over time, and battery discharge in watts or Wh over the interval. Repeat noisy battery readings.

**Handoff decision.** Record the settings tested, measured cost and any visible stalls. Use those results to select the default and battery settings and establish regression limits for later steps. If interaction stutters or battery cost is unacceptable, tune density, frame rate or rendering and repeat the comparison. If battery-capable hardware is unavailable, mark power verification pending and give the user the exact comparison to run before treating the prototype as passed.

## Step 2 — Give the snow somewhere to land

Build the bank along the top of the taskbar first. Then track the exposed top edges of ordinary app windows as they move, overlap, minimize and restore. Accumulate landed flakes into a bounded row of depth samples per ledge. Use the depth samples to draw a soft, uneven cap. Refresh window geometry when it changes and reuse settled bank data between changes.

**Acceptance check.** Leave two overlapping windows on screen. Only exposed ledges collect visible snow. Move the front window, then minimize and restore it. Check for misplaced caps, snow drawn through foreground apps and interference with title-bar or taskbar clicks.

**Handoff.** Document how to identify a ledge, map screen coordinates to bank samples, and remove a measured quantity of snow from a span. Steps 3 and 4 need the same units and removal operation so a deposited patch can only be spent once.

## Step 3 — Release only the snow that loses support

When either side of a window moves inward, preserve the cap over the surviving span. Convert snow from the removed span into a bounded number of visible falling clumps and deposit it at the taskbar. Distinguish a move from a resize so dragging a window across the desktop carries its cap with it.

**Acceptance check.** Narrow a snow-covered window from the left and from the right, then perform several rapid resizes. Check that the surviving cap stays aligned, the released snow visibly falls, and the amount removed from the ledge matches the amount in flight and subsequently deposited, within the model's rounding tolerance. Growing the window again gives it bare new ledge space.

## Step 4 — Turn a mouse sweep into a snowman

Detect horizontal pointer travel through a bank. Grow a ball according to snow collected along that path and lower the bank by the same amount. A return sweep through a cleared path should add snow only where some remains. Make formed balls draggable. Dropping one ball onto the top of another should snap them into a stable, recognizable snowman.

**Acceptance check.** Roll balls on two different patches. Drag the second onto the first, then repeat with a drop just beside the first to verify that nearby balls can remain separate. Test beside a close button, a window resize border and taskbar icons. Ordinary desktop clicks must reach their targets outside the draggable ball, including while loose flakes pass under the cursor. Repeat the sweep while a window is being resized to check for double collection or disappearing snow.

## Step 5 — Verify and package the combined app

Produce a single user-facing download with straightforward launch, pause, exit and removal instructions. Test the actual packaged build on Windows 10 and 11, including a clean installation without development tools. Exercise mixed display scaling, a second monitor, an auto-hidden taskbar, maximized windows, full-screen playback, and lock and resume. Record any unsupported configurations.

**Release check.** Repeat the Step 1 comparison at default and battery settings with populated banks, resize shedding and snowball dragging. Include a longer session to check that memory stabilizes. Verify that exiting removes every overlay and stops the process. Hand off the download location, tested Windows versions and hardware, measured results, and known limitations. The project owner decides when to publish.

## Recording progress

At the end of your step, update its row and append one short entry below. Include the build or commit, what passed, the measurements or reproduction steps, and which owner can start next. Use **Pending verification** for checks that still need hardware or user input. Reserve **Done** for steps whose acceptance checks passed.

| Step and date | Agent and build | Result and evidence | Next owner or outstanding check |
|---|---|---|---|
| 1 · 2026-11-30 | Codex · AFC2F14C | Windows 11 desktop smoke passed focus, sampled hit test and clean close. Median update 46.987 ms, p95 49.834 ms, working set 45.1 MiB. See STEP1.md. | Pending verification of interactive workload, lock/display behavior and unplugged low-end comparison before Step 2. |
