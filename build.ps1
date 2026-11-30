$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
& $compiler /nologo /target:winexe /optimize+ /platform:anycpu "/out:$PSScriptRoot\HolidaySnow.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$PSScriptRoot\HolidaySnow.cs"
exit $LASTEXITCODE
