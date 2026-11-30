param(
    [Parameter(Mandatory)][string]$OutputCsv,
    [ValidateRange(1,120)][int]$Minutes = 15
)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $OutputCsv) { throw 'Choose a new output file for each run.' }
$session = (Get-Process -Id $PID).SessionId
$cores = [Environment]::ProcessorCount
$clock = [Diagnostics.Stopwatch]::StartNew()
$previous = @{}
while ($clock.Elapsed.TotalMinutes -lt $Minutes) {
    $processes = @(Get-Process -Name HolidaySnow,dwm -ErrorAction SilentlyContinue | Where-Object SessionId -eq $session)
    $engines = Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -ErrorAction SilentlyContinue
    $battery = @(Get-CimInstance -Namespace root/wmi BatteryStatus -ErrorAction SilentlyContinue)
    $now = $clock.Elapsed.TotalSeconds
    foreach ($p in $processes) {
        $prior = $previous[$p.Id]
        $cpu = $p.TotalProcessorTime.TotalSeconds
        $util = if ($prior) { 100 * ($cpu - $prior.cpu) / (($now - $prior.time) * $cores) }
        $previous[$p.Id] = @{ cpu = $cpu; time = $now }
        $gpu = $engines | Where-Object Name -Like "pid_$($p.Id)_*" | Measure-Object UtilizationPercentage -Maximum
        $watts = if ($battery.Count -gt 0 -and !($battery | Where-Object { !$_.Discharging -or $_.DischargeRate -le 0 -or $_.DischargeRate -eq 4294967295 })) {
            ($battery | Measure-Object DischargeRate -Sum).Sum / 1000
        }
        [pscustomobject]@{ Seconds = $now; Process = $p.ProcessName; PID = $p.Id
            CpuPercentOfMachine = $util; BusiestGpuEnginePercent = $gpu.Maximum
            WorkingSetMiB = $p.WorkingSet64 / 1MB; SystemDischargeWatts = $watts
        } | Export-Csv -LiteralPath $OutputCsv -NoTypeInformation -Append
    }
    Start-Sleep -Seconds 5
}
