# Run against a local, original graphics DLL. Only copies in test-tmp are used.
param(
    [Parameter(Mandatory)][string] $GraphicsDll,
    [Parameter(Mandatory)][string] $CncZip,
    [string] $GameExe,
    [string] $LegacyInstaller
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
Assert-True ((Get-Content "$run\run.exe") -eq 'placeholder') 'Unknown run.exe changed'
Assert-True (!(Test-Path "$run\HugoMouseFix-backup\run.exe")) 'Unknown run.exe backed up'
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
if ($GameExe) {
    $stock = '94CC3084CE87FA0297B39D8BD0E6E31871A4B1F678116BFB2CB8B3698CE9B8D5'
    $rotated = 'E463E62C6E4D4B162565AEBCA6907A530A32F71D70B9CC7FC3587E84E5102AC7'
    Assert-True ((Get-FileHash -LiteralPath $GameExe).Hash -eq $stock) 'Need original run.exe'
    Copy-Item -LiteralPath $GameExe -Destination "$run\run.exe" -Force
    Invoke-Setup --install
    Assert-True ((Get-FileHash "$run\run.exe").Hash -eq $rotated) 'Rotation patch failed'
    Assert-True ((Get-FileHash "$run\HugoMouseFix-backup\run.exe").Hash -eq $stock) 'Bad EXE backup'
    Set-Content "$run\run.exe" 'local change'
    Invoke-Setup --restore 1
    Assert-True ((Get-Content "$run\run.exe") -eq 'local change') 'Restore overwrote changed EXE'
    Assert-True ((Get-FileHash "$run\gfxdirx.dll").Hash -eq $fixed) 'Partial restore'
    Move-Item "$run\run.exe" "$run\edited.exe"
    Invoke-Setup --restore
    Assert-True ((Get-FileHash "$run\run.exe").Hash -eq $stock) 'Original EXE missing'
    if ($LegacyInstaller) {
        $legacyHash = '5D589CDD5B9CF57981F111E677337D495F8E9A8296D7EC772650DFC2A00A19C2'
        Assert-True ((Get-FileHash -LiteralPath $LegacyInstaller).Hash -eq $legacyHash) 'Need v1.0.0 installer'
        Copy-Item -LiteralPath $LegacyInstaller -Destination "$run\HugoMouseFix.exe" -Force
        Invoke-Setup --install
        Assert-True ((Get-FileHash "$run\run.exe").Hash -eq $stock) 'Legacy setup modified EXE'
        Copy-Item -LiteralPath $exe -Destination $run -Force
        Invoke-Setup --install
        Invoke-Setup --install
        Assert-True ((Get-FileHash "$run\run.exe").Hash -eq $rotated) 'Upgrade failed'
        Assert-True ((Get-FileHash "$run\HugoMouseFix-backup\run.exe").Hash -eq $stock) 'Upgrade lost EXE backup'
        Invoke-Setup --restore
        Assert-True ((Get-FileHash "$run\run.exe").Hash -eq $stock) 'Upgrade rollback failed'
        Assert-True ((Get-FileHash "$run\gfxdirx.dll").Hash -eq $original) 'Lost original graphics DLL'
        Assert-True ((Get-Content "$run\ddraw.ini") -eq 'pre-existing config') 'Upgrade lost original config'
    }
}
Write-Output "All checks passed. Temporary files are in $run"
