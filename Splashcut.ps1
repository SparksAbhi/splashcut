# Windows PowerShell 5.1. Find and validate each installation independently.
[CmdletBinding()]
param(
    [string]$InstallPath,
    [string]$Design,
    [string]$Credit = 'Splashcut',
    [string]$Pack,
    [string]$OriginalPath,
    [switch]$List,
    # Desktop uses the same discovery, input checks and file transaction as the CLI.
    [switch]$Catalog,
    [switch]$ReadPack,
    [byte[][]]$Images,
    [switch]$CheckOnly,
    [switch]$Yes
)
$ErrorActionPreference = 'Stop'
$knownStock = '478E84256763C15E1EA836E52CEE285121C9BF8F681EF8A49C3901DDF7296BA5'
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
    # Get-FileHash is not available in every in-process Windows PowerShell host.
    $stream = [IO.File]::OpenRead($File)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','') }
    finally { $stream.Dispose(); $sha.Dispose() }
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
    Write-Host '   S P L A S H C U T    /    AFTER EFFECTS    WINDOWS x64' -ForegroundColor Cyan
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
    Write-Host '   [T]  Test compatibility     [R]  Restore Adobe original' -ForegroundColor Gray
    Write-Host '   [Q]  Quit' -ForegroundColor Gray
    Write-Host ''
    do {
        $answer = (Read-Host '   Your pick').Trim()
        switch -Regex ($answer) {
            '^[1-7]$' { return @($themes.Keys)[[int]$answer-1] }
            '^c$' { return 'custom' }
            '^g$' { Start-Process -FilePath (Join-Path $PSScriptRoot 'docs\index.html') }
            '^t$' { return 'test' }
            '^r$' { return 'restore' }
            '^q$' { return 'quit' }
        }
    } while ($true)
}

function Get-Installations {
    # Windows can register the app folder, its parent, or the executable itself.
    $roots = @(
        if (Test-Path -LiteralPath $config) { [IO.File]::ReadAllText($config) }
        foreach ($view in 'HKLM:\SOFTWARE','HKLM:\SOFTWARE\WOW6432Node','HKCU:\SOFTWARE') {
            (Get-ItemProperty -Path "$view\Adobe\After Effects\*" -ErrorAction SilentlyContinue).InstallPath
            $windows = "$view\Microsoft\Windows\CurrentVersion"
            (Get-ItemProperty -LiteralPath "$windows\App Paths\AfterFX.exe" -ErrorAction SilentlyContinue).'(default)'
            Get-ItemProperty -Path "$windows\Uninstall\*" -ErrorAction SilentlyContinue |
                Where-Object { $_.DisplayName -like 'Adobe After Effects*' } |
                ForEach-Object { $_.InstallLocation }
        }
        Join-Path $env:ProgramFiles 'Adobe'
    )
    $found = foreach ($root in ($roots | Where-Object { $_ } | Select-Object -Unique)) {
        $root = $root.Trim().Trim('"')
        if ($root -notmatch '^[A-Za-z]:\\' -or !(Test-Path -LiteralPath $root -ErrorAction SilentlyContinue)) { continue }
        $paths = @($root)
        if (Test-Path -LiteralPath $root -PathType Container) {
            $paths += (Get-ChildItem -LiteralPath $root -Directory -Filter 'Adobe After Effects*' -ErrorAction SilentlyContinue).FullName
        }
        foreach ($path in $paths) {
            if (!$path -or $path -match '(?i)\bbeta\b') { continue }
            try { $dll = Find-Library $path } catch { continue }
            if (Test-Path -LiteralPath (Join-Path (Split-Path -LiteralPath $dll) 'AfterFX.exe') -PathType Leaf) {
                $dll
            }
        }
    }
    $found | Sort-Object -Unique
}

function Select-Installation {
    $items = @(Get-Installations)
    Write-Host ''
    if (!$items.Count) { Write-Host '   No standard installation detected.' }
    for ($i = 0; $i -lt $items.Count; $i++) {
        $file = Get-Item -LiteralPath $items[$i]
        Write-Host ('   [{0}]  After Effects {1}    {2}' -f ($i+1),$file.VersionInfo.FileVersion,$file.DirectoryName) -ForegroundColor Cyan
    }
    if ($List) { return }
    if (!$interactive -and $items.Count -eq 1) { return $items[0] }
    if (!$interactive) { throw 'Specify -InstallPath to select one installation.' }
    $hint = if ($items.Count -eq 1) { 'Enter for 1, or paste another path' }
            elseif ($items.Count) { 'Choose a number or paste a path' }
            else { 'Paste the After Effects or Support Files path' }
    $pick = (Read-Host "   $hint (Q to cancel)").Trim()
    if (!$pick -and $items.Count -eq 1) { return $items[0] }
    if ($pick -eq 'q') { return }
    if ($pick -match '^[0-9]+$') {
        if ([int]$pick -lt 1 -or [int]$pick -gt $items.Count) { throw 'Invalid installation number.' }
        return $items[[int]$pick - 1]
    }
    if (!$pick) { throw 'Select one installation.' }
    return $pick
}

function Require-Original([string]$Message) {
    throw [System.Management.Automation.ErrorRecord]::new(
        [InvalidOperationException]::new($Message), 'SplashcutOriginalRequired',
        [System.Management.Automation.ErrorCategory]::InvalidData, $null)
}

function Assert-Original([string]$File, [string]$Hash) {
    if ($Hash -eq $knownStock) { return }
    $meta = [Diagnostics.FileVersionInfo]::GetVersionInfo($File)
    $signature = Get-AuthenticodeSignature -LiteralPath $File
    if ($meta.OriginalFilename -ne 'AfterFXLib.dll' -or $signature.Status -ne 'Valid' -or
        $signature.SignerCertificate.GetNameInfo('SimpleName',$false) -notin 'Adobe Inc.','Adobe Systems Incorporated') {
        Require-Original 'Unknown or modified DLL. Splashcut needs the original Adobe file for this exact After Effects build.'
    }
}

function Get-Pictures {
    if ($Design -eq 'custom' -and !$Images) {
        $file = Get-Item -LiteralPath $Pack.Trim().Trim('"')
        if ($file.Length -gt 5100000) { throw 'Custom pack is too large.' }
        $data = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
        if ($data.format -ne 'splashcut-v1' -or $data.images.Count -ne 3) { throw 'Expected a Splashcut v1 file.' }
    }
    $i = 0
    foreach ($scale in '1x','2x','1.5x') {
        if ($Images) {
            $png = $Images[$i]
        } elseif ($Design -eq 'custom') {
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

function Assert-Closed {
    if (Get-Process -Name AfterFX,AfterFXCom,aerender -ErrorAction SilentlyContinue) {
        throw 'Close After Effects and all render processes first.'
    }
}

$interactive = !$Design -and !$Catalog -and !$ReadPack
trap {
    if (!$interactive) { throw $_ }
    Write-Host ('   ' + $_.Exception.GetBaseException().Message) -ForegroundColor Yellow
    exit 1
}
$config = Join-Path $env:LOCALAPPDATA 'Splashcut\folder.txt'
if ($Catalog) {
    return [pscustomobject]@{ Themes = $themes; Paths = [string[]]@(Get-Installations) }
}
if ($ReadPack) {
    Add-Type -AssemblyName System.Drawing
    $Design = 'custom'
    return ,([byte[][]]@(Get-Pictures))
}
if ($List) { Select-Installation; return }
if ($interactive) {
    $Design = Show-Chooser
    if ($Design -eq 'quit') { return }
    if ($Design -eq 'test') { $Design = 'wall'; $CheckOnly = $true }
}
if (!$themes.Contains($Design) -and $Design -notin 'custom','restore') { throw 'Unknown design.' }
if (!$InstallPath) {
    $InstallPath = Select-Installation
    if (!$InstallPath) { return }
}
$target = Find-Library $InstallPath
$folder = Split-Path -LiteralPath $target
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($target).FileVersion
Write-Host "   After Effects $version  /  $target" -ForegroundColor Cyan
$backup = Join-Path $folder 'Splashcut.original'
$marker = Join-Path $folder 'Splashcut.sha256'
foreach ($path in $backup,$marker) {
    if ((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Backup and state must be ordinary files.'
    }
}
$current = Get-Digest $target
$original = $target
$stock = $current
if ($OriginalPath) {
    $file = Get-Item -LiteralPath $OriginalPath
    if ($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Choose an original Adobe file from a local backup.'
    }
    $original = $file.FullName
    $stock = Get-Digest $original
    $installedInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($target)
    $originalInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($original)
    if (!$version -or $version -ne $originalInfo.FileVersion -or
        $installedInfo.ProductVersion -ne $originalInfo.ProductVersion -or
        $installedInfo.OriginalFilename -ne 'AfterFXLib.dll') {
        throw 'That backup does not match the selected After Effects build. Choose the original from the same release and build number.'
    }
} elseif (Test-Path -LiteralPath $backup) {
    $stock = Get-Digest $backup
    $installedIsOriginal = $current -eq $stock
    if (!$installedIsOriginal) {
        # A Creative Cloud reinstall can leave a previous Splashcut backup behind.
        try {
            Assert-Original $target $current
            $stock = $current
            $installedIsOriginal = $true
        } catch {
            if ($_.FullyQualifiedErrorId -notlike 'SplashcutOriginalRequired*') { throw }
        }
    }
    if (!$installedIsOriginal) {
        if (!(Test-Path -LiteralPath $marker)) { Require-Original 'Splashcut found a backup but its switch history is missing.' }
        $history = [IO.File]::ReadAllLines($marker)
        if ($history.Length -notin 2,3) { Require-Original 'Splashcut found a backup but its switch history could not be read.' }
        # Older releases wrote only two hashes and accepted exactly one stock build.
        $bound = if ($history.Length -eq 2) { $knownStock } else { $history[2] }
        if ($bound -ne $stock) { Require-Original 'Original backup failed verification.' }
        if ($current -notin $history[0,1] -or $version -ne [Diagnostics.FileVersionInfo]::GetVersionInfo($backup).FileVersion) {
            Require-Original 'Unknown or modified DLL. It does not match the last Splashcut switch, or the installation was updated.'
        }
        $original = $backup
    }
}
Assert-Original $original $stock
if ($Design -ne 'restore') {
    if ($target -match '(?i)\bbeta\b') { throw 'Beta builds use a separate splash. Choose a release installation.' }
    if ($Design -eq 'custom' -and !$Pack -and !$Images) { $Pack = Read-Host '   Drop your .splashcut file here and press Enter' }
    if ($interactive -and !$CheckOnly) {
        $label = Read-Host '   Artwork by [Splashcut] - up to 32 UTF-8 bytes'
        if ($label) { $Credit = $label }
    }
    $Credit = $Credit.Trim()
    if (!$Credit -or [Text.Encoding]::UTF8.GetByteCount($Credit) -gt 32 -or $Credit -match '[\p{C}=$]') {
        throw 'Use 1 to 32 UTF-8 bytes. Control characters, = and $ are reserved.'
    }
    Add-Type -AssemblyName System.Drawing
    if (-not ('Splashcut.Resources' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'SplashResources.cs') }
    [byte[][]]$pictures = @(Get-Pictures)
    Write-Host "   $Design  /  Artwork by $Credit" -ForegroundColor Cyan
    if ($CheckOnly) { Write-Host '   Testing a temporary copy. This can take a few seconds.' }
    else { Write-Host '   The custom DLL will be unsigned. The original is retained for restore.' -ForegroundColor Yellow }
} else {
    Write-Host '   Restore the verified Adobe original.' -ForegroundColor Cyan
}
if (!$CheckOnly) {
    Assert-Closed
    if (!$Yes -and (Read-Host '   Apply now? [y/N]') -ne 'y') { return }
}
$workDir = if ($CheckOnly) { [IO.Path]::GetTempPath() } else { $folder }
$stage = Join-Path $workDir ([guid]::NewGuid().ToString()+'.tmp')
$rollback = $stage+'.rollback'
try {
    if ($Design -eq 'restore') {
        [IO.File]::Copy($original,$stage,$false)
        $expected = $stock
    } else {
        $bytes = [IO.File]::ReadAllBytes($original)
        $hash = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($bytes)).Replace('-','')
        if ($hash -ne $stock) { throw 'Original changed during preparation.' }
        [Splashcut.Resources]::Build($bytes,$stage,$Credit,$pictures)
        $expected = Get-Digest $stage
    }
    if ((Get-Digest $stage) -ne $expected -or (Get-Digest $target) -ne $current) { throw 'A file changed during preparation.' }
    if ($CheckOnly) { Write-Host '   Checks passed. Installation unchanged.'; return }
    Assert-Closed
    if (!(Test-Path -LiteralPath $backup) -or (Get-Digest $backup) -ne $stock) {
        $stagedBackup = $stage + '.original'
        try {
            [IO.File]::Copy($original,$stagedBackup,$false)
            if ((Get-Digest $stagedBackup) -ne $stock) { throw 'The selected backup changed during recovery.' }
            if (Test-Path -LiteralPath $backup) {
                [IO.File]::Replace($stagedBackup,$backup,($backup + '.' + [guid]::NewGuid() + '.bak'))
            } else {
                [IO.File]::Move($stagedBackup,$backup)
            }
        } finally {
            if (Test-Path -LiteralPath $stagedBackup) { Remove-Item -LiteralPath $stagedBackup }
        }
    }
    if ((Get-Digest $backup) -ne $stock) { throw 'Cannot verify backup.' }
    # Bind both sides of the atomic swap to this installation's original.
    [IO.File]::WriteAllLines($marker,[string[]]@($current,$expected,$stock))
    if ((Get-Digest $target) -ne $current) { throw 'Installation changed before the swap.' }
    [IO.File]::Replace($stage,$target,$rollback)
    if ((Get-Digest $target) -ne $expected) {
        [IO.File]::Replace($rollback,$target,$null)
        throw 'Verification failed. Reverted the installation.'
    }
    Remove-Item -LiteralPath $rollback
    Write-Host '   Applied and verified.' -ForegroundColor Green
    if ($interactive -or $Images) {
        try {
            [IO.Directory]::CreateDirectory((Split-Path -LiteralPath $config)) | Out-Null
            [IO.File]::WriteAllText($config,$folder)
        } catch { Write-Warning 'Applied successfully, but the last folder could not be saved.' }
    }
} catch [UnauthorizedAccessException] {
    throw 'Write access denied. Close After Effects and run Splashcut as administrator.'
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage }
}
