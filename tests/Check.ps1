# Only writes to a fresh temporary simulation. Supply a verified original as input.
param([Parameter(Mandatory=$true)][string]$Original, [string]$Pack)
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ('splashcut-test-'+[guid]::NewGuid())
$dir = Join-Path $root 'Support Files'
$target = Join-Path $dir 'AfterFXLib.dll'
$script = Join-Path $PSScriptRoot '..\Splashcut.ps1'
function Require($ok) { if (!$ok) { throw "Test failed at $((Get-PSCallStack)[1].ScriptLineNumber)" } }
function Reject([scriptblock]$Action, [string]$Message) {
    try { & $Action } catch {
        if ($_.Exception.Message -like "*$Message*") { return }
        throw
    }
    throw "Expected a failure containing $Message"
}
[IO.Directory]::CreateDirectory($dir) | Out-Null
try {
    $src = (Get-Item -LiteralPath $Original).FullName
    $digest = (Get-FileHash -LiteralPath $src).Hash
    Require ($digest -eq '478E84256763C15E1EA836E52CEE285121C9BF8F681EF8A49C3901DDF7296BA5')
    [IO.File]::Copy($src,$target)
    # Exercise both process states without starting or stopping any application.
    function Get-Process { 'AfterFX' }
    Reject { & $script -InstallPath $root -Design wall -Yes } 'Close After Effects'
    function Get-Process { }
    Reject { & $script -InstallPath $root -Design custom -Pack $target -CheckOnly } 'too large'
    Reject { & $script -InstallPath $root -Design wall -Credit ('x'*33) -CheckOnly } 'UTF-8'
    foreach ($id in 'wall','august','velvet','midnight','reze','overdrive','goldfish') {
        & $script -InstallPath $root -Design $id -Credit 'Studio Test' -CheckOnly
    }
    Require ((Get-ChildItem -LiteralPath $dir).Count -eq 1)
    & $script -InstallPath $root -Design overdrive -Credit ('x'*32) -Yes
    $modified = [IO.File]::ReadAllBytes($target)
    Require ([Text.Encoding]::ASCII.GetString($modified,27332408,55).EndsWith('Artwork by '+('x'*32)))
    Require ($modified[27332463] -eq 0)
    $index = 36499976
    foreach ($size in '1x','2x','1.5x') {
        $offset = [BitConverter]::ToInt32($modified,$index)-2098176
        $count = [BitConverter]::ToInt32($modified,$index+4)
        $hash = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($modified,$offset,$count)).Replace('-','')
        Require ($hash -eq (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot "..\docs\art\overdrive-$size.png")).Hash)
        $index += 16
    }
    & $script -InstallPath $dir -Design goldfish -Credit 'Another name' -Yes
    if ($Pack) { & $script -InstallPath $dir -Design custom -Pack $Pack -Yes }
    & $script -InstallPath $dir -Design restore -Yes
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $digest)
    [IO.File]::WriteAllText((Join-Path $dir 'Splashcut.original'),'bad backup')
    Reject { & $script -InstallPath $dir -Design reze -Yes } 'backup failed'
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $digest)
    [IO.File]::WriteAllText($target,'unknown build')
    Reject { & $script -InstallPath $dir -Design wall -Yes } 'unknown or modified'
    Require ([IO.File]::ReadAllText($target) -eq 'unknown build')
    'All isolated checks passed.'
} finally {
    foreach ($f in 'AfterFXLib.dll','Splashcut.original','Splashcut.sha256') {
        $item = Join-Path $dir $f
        if (Test-Path -LiteralPath $item -PathType Leaf) { Remove-Item -LiteralPath $item }
    }
    [IO.Directory]::Delete($dir)
    [IO.Directory]::Delete($root)
}
