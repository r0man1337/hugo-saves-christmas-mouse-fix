# Run against a local, original graphics DLL. Only copies in test-tmp are used.
param(
    [Parameter(Mandatory)][string] $GraphicsDll,
    [Parameter(Mandatory)][string] $CncZip
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'dist\HugoMouseFix.exe'
$run = Join-Path $root ('test-tmp\' + [Guid]::NewGuid().ToString('N'))
$original = '4279596FA8D21802CE2B3FD87C97A22EBD355F17BCBE1B4FF67B44905FF63F31'
$fixed = 'D8393EEBEEE614F461781FB235FD1AB8336778F8E196B3B901B4452357BF878F'
$wrapper = '85E0F7D530DFDA134793A57CB3E76B0287DCC96892EE57162DD68F47283B03A9'
function Assert-True($Condition, $Message) {
    if (!$Condition) { throw $Message }
}
function Invoke-Setup([string]$Action, [int]$Expected = 0) {
    & "$run\HugoMouseFix.exe" $Action
    Assert-True ($LASTEXITCODE -eq $Expected) "Unexpected exit code for $Action"
}
Assert-True ((Get-FileHash -LiteralPath $GraphicsDll).Hash -eq $original) 'Need original gfxdirx.dll'
New-Item -Type Directory -Path $run | Out-Null
Copy-Item -LiteralPath $exe -Destination $run
Set-Content "$run\run.exe" 'placeholder'
Set-Content "$run\gfxdirx.dll" 'unsupported game'
Set-Content "$run\cnc-ddraw.zip" 'bad archive'
Invoke-Setup --install 1
Assert-True ((Get-Content "$run\gfxdirx.dll") -eq 'unsupported game') 'Unknown file changed'
Copy-Item -LiteralPath $GraphicsDll -Destination "$run\gfxdirx.dll" -Force
Invoke-Setup --install 1
Assert-True (!(Test-Path "$run\HugoMouseFix-backup")) 'Bad archive wrote a backup'
Copy-Item -LiteralPath $CncZip -Destination "$run\cnc-ddraw.zip" -Force
Invoke-Setup --install
Invoke-Setup --install
Assert-True ((Get-FileHash "$run\gfxdirx.dll").Hash -eq $fixed) 'Wrong result'
Assert-True ((Get-FileHash "$run\ddraw.dll").Hash -eq $wrapper) 'Wrong wrapper'
Assert-True ((Get-FileHash "$run\HugoMouseFix-backup\gfxdirx.dll").Hash -eq $original) 'Backup changed'
$settings = [IO.File]::ReadAllBytes("$run\ddraw.ini")
Set-Content "$run\ddraw.ini" 'custom'
Invoke-Setup --restore 1
Assert-True ((Get-Content "$run\ddraw.ini") -eq 'custom') 'Local edits lost'
[IO.File]::WriteAllBytes("$run\ddraw.ini", $settings)
Copy-Item "$run\ddraw.dll" "$run\saved-wrapper"
Invoke-Setup --restore
Assert-True ((Get-FileHash "$run\gfxdirx.dll").Hash -eq $original) 'Rollback mismatch'
Assert-True (!(Test-Path "$run\ddraw.*")) 'New files left after restore'
Set-Content "$run\ddraw.dll" 'another wrapper'
Invoke-Setup --install 1
Assert-True ((Get-Content "$run\ddraw.dll") -eq 'another wrapper') 'Other wrapper overwritten'
Copy-Item "$run\saved-wrapper" "$run\ddraw.dll" -Force
Set-Content "$run\ddraw.ini" 'pre-existing config'
Invoke-Setup --install
Invoke-Setup --restore
Assert-True ((Get-Content "$run\ddraw.ini") -eq 'pre-existing config') 'Original config lost'
Assert-True ((Get-FileHash "$run\ddraw.dll").Hash -eq $wrapper) 'Existing wrapper lost'
Write-Output "All checks passed. Temporary files are in $run"
