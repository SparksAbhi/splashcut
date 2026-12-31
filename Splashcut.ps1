# Windows PowerShell 5.1. Build-specific resource layout for AE 27.0.1.10 x64.
[CmdletBinding()]
param(
    [string]$InstallPath,
    [string]$Design,
    [string]$Credit = 'Splashcut',
    [string]$Pack,
    [switch]$CheckOnly,
    [switch]$Yes
)
$ErrorActionPreference = 'Stop'
$stock = '478E84256763C15E1EA836E52CEE285121C9BF8F681EF8A49C3901DDF7296BA5'
$themes = [ordered]@{
    wall = 'The Last Wall'
    august = 'August Line'
    velvet = 'Velvet Eclipse'
    midnight = 'Seven After Midnight'
    reze = 'Reze'
    overdrive = 'Overdrive'
    goldfish = 'Goldfish Run'
}

function Get-Digest([string]$File) {
    (Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash
}

function Find-Library([string]$Folder) {
    $dir = $Folder.Trim().Trim('"')
    if (!$dir) { throw 'Enter the After Effects folder.' }
    if (Test-Path -LiteralPath $dir -PathType Leaf) { $dir = Split-Path -LiteralPath $dir }
    foreach ($child in @('AfterFXLib.dll', 'Support Files\AfterFXLib.dll')) {
        $item = Join-Path $dir $child
        if (Test-Path -LiteralPath $item -PathType Leaf) {
            $file = Get-Item -LiteralPath $item
            if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Select the actual installation, not a link.' }
            return $file.FullName
        }
    }
    throw 'Cannot find AfterFXLib.dll. Enter the application folder or its Support Files folder.'
}

function Show-Chooser {
    Write-Host ''
    Write-Host '   S P L A S H C U T    /    AFTER EFFECTS    27.0.1.10' -ForegroundColor Cyan
    Write-Host '   ---------------------------------------------------' -ForegroundColor DarkGray
    Write-Host '   Choose what you see before the first frame.' -ForegroundColor White
    $n = 0
    foreach ($item in $themes.Values) {
        $n++
        Write-Host ("   [{0}]  " -f $n) -NoNewline -ForegroundColor Cyan
        Write-Host $item
    }
    Write-Host ''
    Write-Host '   [C]  My .splashcut file     [G]  Gallery + prompt studio' -ForegroundColor Yellow
    Write-Host '   [R]  Restore Adobe original [Q]  Quit' -ForegroundColor Gray
    Write-Host ''
    do {
        $answer = (Read-Host '   Your pick').Trim()
        switch -Regex ($answer) {
            '^[1-7]$' { return @($themes.Keys)[[int]$answer-1] }
            '^c$' { return 'custom' }
            '^g$' { Start-Process -FilePath (Join-Path $PSScriptRoot 'docs\index.html') }
            '^r$' { return 'restore' }
            '^q$' { return 'quit' }
        }
    } while ($true)
}

function Get-CreditBytes([string]$Name) {
    $name = $Name.Trim()
    $length = [Text.Encoding]::UTF8.GetByteCount($name)
    if (!$name -or $length -gt 32 -or $name -match '[\p{C}=$]') {
        throw 'Use 1 to 32 UTF-8 bytes. Control characters, = and $ are reserved.'
    }
    # Keep the localization field and its terminator within the original 56 bytes.
    $key = '$$$/AE/AboutAE/About_ArtworkByArtist'
    $field = $key.Substring(0, [Math]::Min($key.Length, 43 - $length)) + '=Artwork by ' + $name
    return ,([Text.Encoding]::UTF8.GetBytes($field))
}

function Get-Pictures {
    if ($Design -eq 'custom') {
        $file = Get-Item -LiteralPath $Pack.Trim().Trim('"')
        if ($file.Length -gt 5100000) { throw 'Custom pack is too large.' }
        $data = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
        if ($data.format -ne 'splashcut-v1' -or $data.images.Count -ne 3) { throw 'Expected a Splashcut v1 file.' }
    }
    $i = 0
    foreach ($scale in '1x','2x','1.5x') {
        if ($Design -eq 'custom') {
            $png = [Convert]::FromBase64String($data.images[$i])
        } else {
            $path = Join-Path $PSScriptRoot "docs\art\$Design-$scale.png"
            $png = [IO.File]::ReadAllBytes($path)
        }
        $w = @(766,1532,1149)[$i]
        $h = @(516,1032,774)[$i]
        if ($png.Length -lt 57 -or $png.Length -gt 3711656 -or
            [BitConverter]::ToString($png,0,16) -ne '89-50-4E-47-0D-0A-1A-0A-00-00-00-0D-49-48-44-52' -or
            [BitConverter]::ToString($png,16,4) -ne ('00-00-{0:X2}-{1:X2}' -f ($w -shr 8),($w -band 255)) -or
            [BitConverter]::ToString($png,20,4) -ne ('00-00-{0:X2}-{1:X2}' -f ($h -shr 8),($h -band 255)) -or
            $png[24] -ne 8 -or $png[25] -ne 6 -or
            [BitConverter]::ToString($png,$png.Length-12) -ne '00-00-00-00-49-45-4E-44-AE-42-60-82') {
            throw "Expected a $w x $h RGBA PNG."
        }
        $stream = [IO.MemoryStream]::new($png, $false)
        try {
            $image = [Drawing.Image]::FromStream($stream,$false,$true)
            $image.Dispose()
        } finally { $stream.Dispose() }
        ,$png
        $i++
    }
}

function Set-Splash([byte[]]$Buffer) {
    $label = Get-CreditBytes $Credit
    [Array]::Clear($Buffer,27332408,56)
    $label.CopyTo($Buffer,27332408)
    # The new resource file is unsigned. The stock certificate is not copied.
    [Array]::Clear($Buffer,512,8)
    [Array]::Clear($Buffer,432,4)
    $start = 46204920
    $pos = $start
    [Array]::Clear($Buffer,$start,3711661)
    $entry = 36499976
    foreach ($png in Get-Pictures) {
        if ($pos + $png.Length -gt $start + 3711661) { throw 'Artwork exceeds the resource space. Reduce detail and export again.' }
        $png.CopyTo($Buffer,$pos)
        [BitConverter]::GetBytes([int]($pos+2098176)).CopyTo($Buffer,$entry)
        [BitConverter]::GetBytes([int]$png.Length).CopyTo($Buffer,$entry+4)
        $entry += 16
        $pos = ($pos + $png.Length + 7) -band (-8)
    }
    if ($entry -ne 36500024) { throw 'Three images required.' }
}

function Get-Checksum([string]$File) {
    if (-not ('Splashcut.ImageHelp' -as [type])) {
        Add-Type -Namespace Splashcut -Name ImageHelp -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("imagehlp.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling=true)]
public static extern int MapFileAndCheckSumW(string path, out uint stored, out uint computed);
'@
    }
    [uint32]$stored = 0
    [uint32]$sum = 0
    if ([Splashcut.ImageHelp]::MapFileAndCheckSumW($File,[ref]$stored,[ref]$sum)) { throw 'Cannot calculate file checksum.' }
    $sum
}

function Assert-Closed {
    if (Get-Process -Name AfterFX,AfterFXCom,aerender -ErrorAction SilentlyContinue) {
        throw 'Close After Effects and all render processes first.'
    }
}

$interactive = !$Design
if ($interactive) {
    $Design = Show-Chooser
    if ($Design -eq 'quit') { return }
}
if (!$themes.Contains($Design) -and $Design -notin 'custom','restore') { throw 'Unknown design.' }
$config = Join-Path $env:LOCALAPPDATA 'Splashcut\folder.txt'
if (!$InstallPath) {
    $default = Join-Path $env:ProgramFiles 'Adobe\Adobe After Effects 2027'
    if (Test-Path -LiteralPath $config) { $default = [IO.File]::ReadAllText($config) }
    Write-Host "   After Effects folder [$default]" -ForegroundColor Cyan
    $InstallPath = Read-Host '   Paste a path or press Enter'
    if (!$InstallPath) { $InstallPath = $default }
}
$target = Find-Library $InstallPath
$folder = Split-Path -LiteralPath $target
$backup = Join-Path $folder 'Splashcut.original'
$marker = Join-Path $folder 'Splashcut.sha256'
foreach ($path in $backup,$marker) {
    if ((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Backup and state must be ordinary files.'
    }
}
$current = Get-Digest $target
$original = $target
if ($current -ne $stock) {
    if (!(Test-Path -LiteralPath $marker) -or $current -notin [IO.File]::ReadAllLines($marker)) {
        throw 'Unknown or modified DLL. Requires the original Windows build 27.0.1.10 or a copy managed by Splashcut. No changes.'
    }
    $original = $backup
}
if ((Test-Path -LiteralPath $backup) -and (Get-Digest $backup) -ne $stock) {
    throw 'Original backup failed verification. No changes.'
}
$bytes = [IO.File]::ReadAllBytes($original)
if ([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($bytes)).Replace('-','') -ne $stock) {
    throw 'This installation does not match the supported original.'
}
if ($Design -ne 'restore') {
    if ($Design -eq 'custom' -and !$Pack) { $Pack = Read-Host '   Drop your .splashcut file here and press Enter' }
    if ($interactive) {
        $label = Read-Host '   Artwork by [Splashcut] - up to 32 UTF-8 bytes'
        if ($label) { $Credit = $label }
    }
    Add-Type -AssemblyName System.Drawing
    Set-Splash $bytes
    Write-Host "   $Design  /  Artwork by $Credit" -ForegroundColor Cyan
    Write-Host '   The custom DLL will be unsigned. The original is retained for restore.' -ForegroundColor Yellow
} else {
    Write-Host '   Restore the verified Adobe original.' -ForegroundColor Cyan
}
Write-Host "   $target"
if ($CheckOnly) { Write-Host '   Checks passed. No files written.'; return }
Assert-Closed
if (!$Yes -and (Read-Host '   Apply now? [y/N]') -ne 'y') { return }
$stage = Join-Path $folder ([guid]::NewGuid().ToString()+'.tmp')
$rollback = $stage+'.rollback'
try {
    if (!(Test-Path -LiteralPath $backup)) { [IO.File]::Copy($target,$backup,$false) }
    if ((Get-Digest $backup) -ne $stock) { throw 'Cannot verify backup.' }
    if ($Design -eq 'restore') {
        [IO.File]::Copy($backup,$stage,$false)
        $expected = $stock
    } else {
        $stream = [IO.File]::Open($stage,'CreateNew','Write','None')
        try { $stream.Write($bytes,0,50925568) } finally { $stream.Dispose() }
        $checksum = Get-Checksum $stage
        [BitConverter]::GetBytes($checksum).CopyTo($bytes,432)
        $stream = [IO.File]::OpenWrite($stage)
        try { $stream.Position = 432; $stream.Write($bytes,432,4) } finally { $stream.Dispose() }
        $digest = [Security.Cryptography.SHA256]::Create().ComputeHash($bytes,0,50925568)
        $expected = [BitConverter]::ToString($digest).Replace('-','')
        if ((Get-Checksum $stage) -ne $checksum) { throw 'Checksum mismatch.' }
    }
    Assert-Closed
    if ((Get-Digest $stage) -ne $expected -or (Get-Digest $target) -ne $current) { throw 'A file changed during preparation.' }
    # Record both states so a failed replace leaves the current version usable.
    [IO.File]::WriteAllLines($marker,[string[]]@($current,$expected))
    [IO.File]::Replace($stage,$target,$rollback)
    if ((Get-Digest $target) -ne $expected) {
        [IO.File]::Replace($rollback,$target,$null)
        throw 'Verification failed. Reverted the installation.'
    }
    Remove-Item -LiteralPath $rollback
    Write-Host '   Applied and verified.' -ForegroundColor Green
    if ($interactive) {
        [IO.Directory]::CreateDirectory((Split-Path -LiteralPath $config)) | Out-Null
        [IO.File]::WriteAllText($config,$folder)
    }
} catch [UnauthorizedAccessException] {
    throw 'Write access denied. Close After Effects and run Choose splash.cmd as administrator.'
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage }
}
