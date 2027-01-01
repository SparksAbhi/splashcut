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
    [IO.File]::Copy($src,$target)
    # Duplicate registry entries and a non-default folder must produce one choice.
    & {
        $exe = Join-Path $dir 'AfterFX.exe'
        [IO.File]::WriteAllText($exe,'')
        try {
            function Get-ItemProperty {
                param($Path, $LiteralPath)
                if ($Path -like '*\Adobe\After Effects\*') { [pscustomobject]@{InstallPath=$dir} }
            }
            $rows = @(& $script -List 6>&1 | Where-Object { "$_".Contains($root) })
            Require ($rows.Count -eq 1)
            & $script -InstallPath $exe -Design restore -CheckOnly
        } finally { Remove-Item -LiteralPath $exe }
    }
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
    $label = '=Artwork by '+('x'*32)+[char]0
    Require ([Text.Encoding]::GetEncoding(28591).GetString($modified).Contains($label))
    $marker = Join-Path $dir 'Splashcut.sha256'
    $state = [IO.File]::ReadAllLines($marker)
    Require ($state.Length -eq 3 -and $state[2] -eq $digest)
    if ($digest -eq '478E84256763C15E1EA836E52CEE285121C9BF8F681EF8A49C3901DDF7296BA5') {
        # Simulate upgrading from the original two-line marker format.
        [IO.File]::WriteAllLines($marker,[string[]]@($state[0],$state[1]))
    }
    & $script -InstallPath $dir -Design goldfish -Credit 'Another name' -Yes
    if ($Pack) {
        & $script -InstallPath $dir -Design custom -Pack $Pack -Yes
        # Also exercise the in-memory image set used by the desktop client.
        $pictures = & $script -ReadPack -Pack $Pack
        $local = $env:LOCALAPPDATA
        try {
            $env:LOCALAPPDATA = $root
            & $script -InstallPath $target -Design custom -Images $pictures -Credit 'Desktop Test' -Yes
            Require ([IO.File]::ReadAllText((Join-Path $root 'Splashcut\folder.txt')) -eq $dir)
            Require ([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($target)).Contains('=Artwork by Desktop Test'))
        } finally {
            $env:LOCALAPPDATA = $local
            $config = Join-Path $root 'Splashcut\folder.txt'
            if (Test-Path -LiteralPath $config) { Remove-Item -LiteralPath $config }
            if (Test-Path -LiteralPath (Join-Path $root 'Splashcut')) { [IO.Directory]::Delete((Join-Path $root 'Splashcut')) }
        }
    }
    & $script -InstallPath $dir -Design restore -Yes
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $digest)
    $backup = Join-Path $dir 'Splashcut.original'
    [IO.File]::WriteAllText($backup,'old backup')
    & $script -InstallPath $dir -Design reze -CheckOnly
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $digest)
    & $script -InstallPath $dir -Design reze -Yes
    Require ([IO.File]::ReadAllText((Get-ChildItem -LiteralPath $dir -Filter 'Splashcut.original.*.bak').FullName) -eq 'old backup')
    Require ((Get-FileHash -LiteralPath $backup).Hash -eq $digest)
    # A previous switcher can leave a customized DLL with no Splashcut history.
    Remove-Item -LiteralPath $backup,$marker
    $customHash = (Get-FileHash -LiteralPath $target).Hash
    Reject { & $script -InstallPath $dir -Design reze -CheckOnly } 'original Adobe file'
    Reject { & $script -InstallPath $dir -Design wall -OriginalPath $target -CheckOnly } 'original Adobe file'
    & $script -InstallPath $dir -Design wall -OriginalPath $src -CheckOnly
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $customHash)
    Require (!(Test-Path -LiteralPath $backup) -and !(Test-Path -LiteralPath $marker))
    & $script -InstallPath $dir -Design wall -OriginalPath $src -Yes
    Require ((Get-FileHash -LiteralPath $backup).Hash -eq $digest)
    & $script -InstallPath $dir -Design restore -Yes
    Require ((Get-FileHash -LiteralPath $target).Hash -eq $digest)
    [IO.File]::Copy($src,(Join-Path $dir 'Splashcut.original'),$true)
    [IO.File]::WriteAllText($target,'unknown build')
    Reject { & $script -InstallPath $dir -Design wall -Yes } 'unknown or modified'
    Require ([IO.File]::ReadAllText($target) -eq 'unknown build')
    'All isolated checks passed.'
} finally {
    foreach ($f in 'AfterFXLib.dll','Splashcut.original','Splashcut.sha256') {
        $item = Join-Path $dir $f
        if (Test-Path -LiteralPath $item -PathType Leaf) { Remove-Item -LiteralPath $item }
    }
    Get-ChildItem -LiteralPath $dir -File -Filter 'Splashcut.original.*.bak' | Remove-Item
    [IO.Directory]::Delete($dir)
    [IO.Directory]::Delete($root)
}
