# Run on an unlocked desktop with Holiday Snow closed. No mouse or keyboard input is injected.
$ErrorActionPreference = 'Stop'
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class OverlayCheck {
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int x, y; }
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    public delegate bool EnumCallback(IntPtr hwnd, IntPtr arg);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumCallback callback, IntPtr arg);
    public static IntPtr FindOverlay(int pid) {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate(IntPtr h, IntPtr unused) {
            uint owner;
            GetWindowThreadProcessId(h, out owner);
            if (owner != pid || (GetWindowLong(h,-20) & 0x80000) == 0) return true;
            found = h;
            return false;
        }, IntPtr.Zero);
        return found;
    }
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
}
'@
if (Get-Process HolidaySnow -ErrorAction SilentlyContinue) { throw 'Quit the running Holiday Snow instance first.' }
$log = Join-Path $env:TEMP ("snow-" + [guid]::NewGuid() + ".csv")
$before = [OverlayCheck]::GetForegroundWindow()
$proc = Start-Process (Join-Path $PSScriptRoot HolidaySnow.exe) -ArgumentList "--frames `"$log`"" -PassThru
try {
    Start-Sleep -Seconds 2
    $hwnd = [OverlayCheck]::FindOverlay($proc.Id)
    if ($hwnd -eq [IntPtr]::Zero) { throw "Could not find the layered overlay. Process exited: $($proc.HasExited)" }
    $style = [OverlayCheck]::GetWindowLong($hwnd, -20)
    if (($style -band 0x08000020) -ne 0x08000020) { throw 'Unexpected input flags.' }
    $point = New-Object OverlayCheck+Point
    $point.x = 300
    $point.y = 200
    if ([OverlayCheck]::WindowFromPoint($point) -eq $hwnd) { throw 'Overlay intercepted sample point.' }
    $after = [OverlayCheck]::GetForegroundWindow()
    Start-Sleep -Seconds 8
    $proc.Refresh()
    $memory = [math]::Round($proc.WorkingSet64 / 1MB, 1)
    [void][OverlayCheck]::PostMessage($hwnd, 0x10, 0, 0)
    if (!$proc.WaitForExit(5000) -or $proc.ExitCode -ne 0) { throw 'Graceful close failed.' }
    $samples = @(Import-Csv $log | ForEach-Object { [double]::Parse($_.frame_interval_ms, [cultureinfo]::InvariantCulture) } | Sort-Object)
    if ($samples.Count -lt 2) { throw 'No animation intervals recorded.' }
    [pscustomobject]@{ ForegroundPreserved = ($before -ne [IntPtr]::Zero -and $before -eq $after)
        InputFlags = 'pass'; SampleHitTest = 'pass'; Intervals = $samples.Count
        MedianMs = $samples[[int]($samples.Count/2)]; P95Ms = $samples[[int][math]::Floor($samples.Count*0.95)]
        WorkingSetMiB = $memory; ExitCode = $proc.ExitCode }
} finally {
    if (!$proc.HasExited) { $proc.Kill() }
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
}
