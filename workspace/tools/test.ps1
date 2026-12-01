param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('HudFonts', 'ArenaHud', 'ArenaHudPlay', 'EnemyHealth', 'DewOrb', 'HeartCandy', 'LandscapePalette', 'StartMenu', 'All')]
    [string]$Suite,
    [string]$UnityEditor,
    [string]$ProjectPath
)

$ErrorActionPreference = 'Stop'
if (!$ProjectPath) { $ProjectPath = (Get-Item $PSScriptRoot).Parent.Parent.FullName }
$project = (Resolve-Path $ProjectPath).Path
if ($Suite -eq 'EnemyHealth') {
    dotnet run --project (Join-Path $PSScriptRoot 'loadout-tests') -c Release -- EnemyHealth
    if ($LASTEXITCODE -ne 0) { throw 'Enemy health checks failed' }
    return
}
if ($Suite -eq 'All') {
    dotnet run --project (Join-Path $PSScriptRoot 'loadout-tests') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Core rule checks failed' }
}

if (!$UnityEditor) {
    $version = ((Get-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt') |
        Select-String '^m_EditorVersion: ').Line -split ': ')[1]
    $candidates = @(
        "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe",
        "D:/Unity/$version/Editor/Unity.exe"
    )
    $UnityEditor = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (!$UnityEditor) { throw 'Supply the Unity executable with -UnityEditor.' }
$logDir = New-Item -ItemType Directory -Path (Join-Path $project 'workspace/Logs') -Force
function Invoke-UnityCheck($name, $method, $marker, $play = $false) {
    $log = Join-Path $logDir.FullName ("{0}-{1}.log" -f $name, [Guid]::NewGuid().ToString('N'))
    $arguments = @(
        '-batchmode', '-projectPath', ('"{0}"' -f $project),
        '-executeMethod', $method, '-logFile', ('"{0}"' -f $log)
    )
    if (!$play) { $arguments += '-quit' }
    $proc = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -Wait -PassThru
    if ($proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch $marker -Quiet)) {
        throw "$name check failed. See $log"
    }
    Write-Output "$name check passed. $log"
}

if ($Suite -in 'HudFonts', 'All') {
    Invoke-UnityCheck 'HudFonts' 'BattleHudFontCheck.Run' 'HUD FONT PASS'
}
if ($Suite -in 'ArenaHud', 'All') {
    Invoke-UnityCheck 'ArenaHud' 'BattleArenaHudCheck.Run' 'BATTLE ARENA HUD PASS'
}

if ($Suite -in 'ArenaHudPlay', 'All') {
    Invoke-UnityCheck 'ArenaHudPlay' 'BattleHudPlayCheck.Run' 'BATTLE HUD PLAY PASS' $true
}

if ($Suite -in 'LandscapePalette', 'All') {
    Invoke-UnityCheck 'LandscapePalette' 'LandscapePaletteCheck.Run' 'LANDSCAPE PALETTE PASS' $true
}

if ($Suite -in 'StartMenu', 'All') {
    Invoke-UnityCheck 'StartMenu' 'StartMenuFlowCheck.Run' 'START MENU FLOW PASS' $true
}

if ($Suite -in 'DewOrb', 'All') {
    Invoke-UnityCheck 'DewOrb' 'DewOrbPlayCheck.Run' 'DEW ORB PLAY PASS' $true
}

if ($Suite -in 'HeartCandy', 'All') {
    Invoke-UnityCheck 'HeartCandy' 'DewOrbPlayCheck.RunHeart' 'HEART CANDY PLAY PASS' $true
}
