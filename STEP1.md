# Holiday Snow | Step 1 prototype

Double-click **HolidaySnow.exe** on Windows. Look for **Holiday Snow** in the notification area (including hidden icons). Right-click its icon to choose Speed or Density, Pause/Resume, or Quit. Pause freezes the flakes. Quit removes the overlay. The prototype covers the primary monitor and requires no installation. After quitting, delete the executable to remove it.

## Build and operation

Run `./build.ps1` in PowerShell on Windows with the .NET Framework 4.x compiler. The executable uses WinForms, native GDI+ rendering, and a topmost color-keyed layered window with click-through and no-activation styles. The simulation uses elapsed time and invalidates the old and new bounds of moving flakes. Its fixed pool holds 96 flakes. Density selects 24, 48 or 96 active flakes. Speed scales motion by 0.55, 1 or 1.65 independently. A 34 ms timer caps the requested update rate. Windows timer scheduling can reduce the actual rate. Lock, display-off and suspend notifications stop the timer. Animation resumes once those conditions clear and user pause is off.

## Evidence from 2026-11-30

Build SHA-256 `AFC2F14CC8409932B8DC25929A46035212052622B6A85D1DE9F51B1103F6173F`. Tested on a Lenovo 83DV, Core i7-13650HX, Intel UHD driving 1920 × 1080, RTX 4050 also present, Windows 11 Home build 26300, on AC. Run `./test-smoke.ps1` with the app closed to repeat the short desktop test.

| Check | Observed |
|---|---|
| Initial foreground window | Same handle before and after launch |
| Input routing | Layered, transparent and no-activation styles present. Windows hit testing at (300, 200) skipped the overlay. |
| Default animation, 201 timer intervals | Median 46.987 ms, p95 49.834 ms. These measure simulation updates. Presented frame timing and visible stalls during dragging still require a workload trace. |
| App working set | 45.1 MiB near the end of the short run |
| Close | Overlay processed WM_CLOSE and process exited with code 0 |

## Acceptance run on a low-end laptop with integrated graphics

1. Use one display. Record laptop, CPU/GPU, RAM, Windows build, resolution, scaling, refresh rate, brightness, power mode and starting battery percentage. Unplug, disable adaptive brightness, and keep those settings, background apps and document content fixed. Let the system settle before each trial.
2. With snow on, type in Notepad, scroll a long local document, select text, and drag and resize its window under the flakes. Confirm that clicks and selection reach the app and that its caret stays active. At fixed density switch Slow → Brisk. Then hold speed fixed and switch Light → Dense. Check Pause/Resume and tray Quit. Lock/unlock and allow display timeout/wake separately, including once while paused. Record visual stalls, focus changes or flakes jumping on wake.
3. Run three 15-minute conditions: app exited, Normal speed/Normal density (candidate default), and Normal speed/Light density (candidate battery). Start each from the same document and window position. For each trial, read for five minutes, scroll the same document at the same pace for five minutes, then drag the same window repeatedly between the same two points for five minutes. Alternate trial order across repeats. Repeat each at least twice, and repeat again if discharge readings disagree.
4. For each trial run `./measure-baseline.ps1 -OutputCsv off-1.csv` in PowerShell, changing the filename for each trial. The sampler records process CPU (% of whole machine), busiest reported GPU engine (%), working set (MiB), and whole-system battery discharge (W) for the app and current session's Desktop Window Manager. Blank values mean unavailable. Compare averages per process and phase, and inspect working set over time. Battery is duplicated across process rows: use only DWM rows for a time-weighted mean, or integrate watts × elapsed hours for Wh. If the driver omits watts, record battery remaining capacity in Wh at the start and end using the laptop's battery telemetry.
5. For snow-on trials, launch from PowerShell with `./HolidaySnow.exe --frames normal-1.csv` (use a fresh filename). Select the condition from the tray, start the sampler and workload, and note the elapsed offset from launch. Quit through the tray to flush the interval log. Sum frame intervals to locate the five-minute drag phase and compare its median, p95 and longest intervals. For presented frame times in all conditions, collect a Windows Performance Recorder GPU Activity trace for each drag phase and compare the DWM present intervals in Windows Performance Analyzer. Record visible stalls alongside the timings.
6. Record the on-minus-off battery and CPU/GPU deltas, drag frame times, memory trend and input results. Select defaults and regression limits from repeated measurements. Step 2 awaits this decision. The 48- and 24-flake settings are candidates until this comparison passes.
