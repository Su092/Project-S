param(
    [string]$Player = "$PSScriptRoot/../../Logs/BattleFrameTrace/Player/BattleFrame.exe",
    [string]$Output = "$PSScriptRoot/../../Logs/BattleFrameTrace/$(Get-Date -Format yyyyMMdd-HHmmss-fff)",
    [string[]]$Modes = @('asIs','move','miss','full','noInk','noFragments','noXP','noDeathFx','live'),
    [ValidateRange(1,10)][int]$Repeats = 2,
    [int]$Width = 1920,
    [int]$Height = 1080,
    [ValidateSet('Project','D3D11','D3D12')][string]$GraphicsAPI = 'Project',
    [switch]$HideHud,
    [switch]$Resume
)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path $Player).Path
$dir = [IO.Path]::GetFullPath($Output)
$allowed = @('crowd','crowdMiss','asIs','move','miss','full','noInk','noFragments','noXP','noDeathFx','live')
foreach ($m in $Modes) { if ($m -notin $allowed) { throw "Unknown mode: $m" } }
New-Item -ItemType Directory -Path $dir -Force | Out-Null
for ($repeat = 1; $repeat -le $Repeats; $repeat++) {
    $order = $Modes.Clone()
    if ($repeat % 2 -eq 0) { [array]::Reverse($order) }
    foreach ($mode in $order) {
        $run = Join-Path $dir ("{0:D2}-{1}" -f $repeat,$mode)
        if (Test-Path $run) {
            if (!$Resume) { throw "Run folder already exists: $run" }
            if ((Test-Path "$run/run.txt") -and (Select-String -Path "$run/run.txt" -Pattern '^outcome=complete$' -Quiet)) { continue }
            Move-Item $run "$run.partial-$(Get-Date -Format HHmmssfff)"
        }
        New-Item -ItemType Directory -Path $run | Out-Null
        Write-Output "Running $run"
        $arguments = "-screen-fullscreen 0 -screen-width $Width -screen-height $Height -battleTrace $mode -traceDir `"$run`" -logFile `"$run/player.log`""
        if ($GraphicsAPI -ne 'Project') { $arguments += " -force-$($GraphicsAPI.ToLowerInvariant())" }
        if ($HideHud) { $arguments += " -traceHideHud" }
        $p = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
        if (!$p.WaitForExit(120000)) { $p.Kill(); throw "Timed out: $run" }
        if ($p.ExitCode -ne 0 -or !(Test-Path "$run/run.txt") -or !(Select-String -Path "$run/run.txt" -Pattern '^outcome=complete$' -Quiet)) {
            throw "Incomplete run: $run"
        }
    }
}
python "$PSScriptRoot/analyze.py" $dir
if ($LASTEXITCODE -ne 0) { throw "Analysis failed: $dir" }
