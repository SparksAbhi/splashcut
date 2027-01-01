# Run with Windows PowerShell -STA after Build.ps1. No Adobe files required.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
$null = [Reflection.Assembly]::LoadFrom((Get-Item -LiteralPath "$PSScriptRoot\..\Splashcut.exe").FullName)
function Require($ok) { if (!$ok) { throw "Product check failed at $((Get-PSCallStack)[1].ScriptLineNumber)" } }
function Wait-Workspace {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!$w.FindName('Workspace').IsEnabled -and $timer.Elapsed.TotalSeconds -lt 30) {
        $w.Dispatcher.Invoke([action]{},[Windows.Threading.DispatcherPriority]::Background)
        Start-Sleep -Milliseconds 10
    }
    Require $w.FindName('Workspace').IsEnabled
}
function Reject([scriptblock]$operation) {
    try { & $operation } catch { return }
    throw "Expected rejection at $((Get-PSCallStack)[1].ScriptLineNumber)"
}
function Digests($paths) {
    return ((Get-FileHash -LiteralPath $paths).Hash -join ';')
}
function MakePng([int]$width) {
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($width,($width*2/3),96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $buffer = [IO.MemoryStream]::new()
    $encoder.Save($buffer)
    return ,$buffer.ToArray()
}
function Field($array,$offset,$value) {
    [BitConverter]::GetBytes([int]$value).CopyTo($array,$offset)
}
function MakeArchives($folder) {
    $header = [Text.Encoding]::ASCII.GetBytes("Photoshop Icon Resource Index 1.0`n")
    $slot = $header.Length + 512
    $index = [byte[]]::new($slot + 736)
    $header.CopyTo($index,0)
    [Text.Encoding]::ASCII.GetBytes('SplashBackground').CopyTo($index,$slot)
    [Text.Encoding]::ASCII.GetBytes('OtherIcon').CopyTo($index,($slot+368))
    foreach ($i in 0,1) {
        $name = @('PSIconsLowRes.dat','PSIconsHighRes.dat')[$i]
        [Text.Encoding]::ASCII.GetBytes($name).CopyTo($index,($header.Length+128*$i))
        $width = 750*($i+1)
        $png = MakePng $width
        Field $index ($slot+48+4*$i) $width
        Field $index ($slot+64+4*$i) ($width*2/3)
        Field $index ($slot+112+32*$i) 4
        Field $index ($slot+240+32*$i) $png.Length
        $file = Join-Path $folder $name
        [IO.File]::WriteAllBytes($file,([Text.Encoding]::ASCII.GetBytes('fdra')+$png+@(11,22,33)))
        $file
    }
    $file = Join-Path $folder 'IconResources.idx'
    [IO.File]::WriteAllBytes($file,$index)
    $file
}

$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$root = Join-Path $temp ('splashcut-test-' + [Guid]::NewGuid().ToString('N'))
$null = [IO.Directory]::CreateDirectory($root)
try {
    $ui = [Splashcut.Desktop]::new()
    $w = $ui.Window
    [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
    $ui.Populate([Splashcut.Installer]::Catalog().Themes,[string[]]@())
    $picker = $w.FindName('Product')
    Require ($picker.Items.Count -eq 4)
    foreach ($idx in 1,2,3) {
        $picker.SelectedIndex = $idx
        $app = $picker.SelectedItem.Content
        Wait-Workspace
        Require ($w.FindName('Workspace').IsEnabled -and $w.FindName('Rail').Children.Count -eq 7)
        Require ($w.FindName('Overlay').Visibility -ne 'Visible')
        $folder = Join-Path $root $app
        $null = [IO.Directory]::CreateDirectory($folder)
        $exe = Join-Path $folder ([Splashcut.AdobeFiles]::Executable($app))
        [IO.File]::WriteAllBytes($exe,[byte[]]@(1,2,3))
        $ui.Populate([Splashcut.Installer]::Catalog().Themes,[string[]]@($exe))
        Require ($w.FindName('Apply').IsEnabled)
        $w.FindName('Credit').Text = 'Fixture'
        $art = $ui.GetType().GetMethod('RenderDesign',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($ui,@())
        Require ($art.PixelWidth -eq 1532 -and $art.IsFrozen)
        Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$art,$true,$false) }
        if ($idx -eq 1) {
            $folder = [IO.Directory]::CreateDirectory("$folder\Resources").FullName
            $files = @(MakeArchives $folder)
        } else {
            if ($idx -eq 2) { $folder = [IO.Directory]::CreateDirectory("$folder\PNG").FullName }
            $stem = @('','','pr_splash','ai_cc_splash')[$idx]
            $files = foreach ($scale in 0,1,2) {
                $path = $folder + '\' + $stem + @('','@3to2x','@2x')[$scale] + '.png'
                [IO.File]::WriteAllBytes($path,(MakePng (750+375*$scale)))
                $path
            }
        }
        $original = Digests $files
        $w.FindName('Check').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
        Wait-Workspace
        Require ($w.FindName('State').Text -like '3 files checked*')
        Require ((Digests $files) -eq $original -and ![Splashcut.AdobeFiles]::CanRestore($app,$exe))
        if ($idx -eq 1) {
            $index = [IO.File]::ReadAllBytes($files[2])
            $bad = $index.Clone()
            Field $bad ($index.Length-736+112) 2147483647
            [IO.File]::WriteAllBytes($files[2],$bad)
            Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$art,$false,$false) }
            [IO.File]::WriteAllBytes($files[2],$index)
        } else {
            $unknown = Join-Path $folder ($stem + '@other.png')
            [IO.File]::WriteAllBytes($unknown,@(1))
            Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$art,$false,$false) }
            Remove-Item -LiteralPath $unknown
        }
        Require (![Splashcut.AdobeFiles]::CanRestore($app,$exe))
        $null = [Splashcut.AdobeFiles]::Execute($app,$exe,$art,$false,$false)
        $applied = Digests $files
        Require ($applied -ne $original -and [Splashcut.AdobeFiles]::CanRestore($app,$exe))
        if ($idx -eq 1) {
            $index = [IO.File]::ReadAllBytes($files[2])
            foreach ($i in 0,1) {
                $data = [IO.File]::ReadAllBytes($files[$i])
                $offset = [BitConverter]::ToInt32($index,($index.Length-736+112+32*$i))
                Require ($data[$offset-1] -eq 33 -and $data[$offset] -eq 137)
            }
        } else {
            foreach ($i in 0,1,2) {
                Require ([Splashcut.AdobeFiles]::ReadPng([IO.File]::ReadAllBytes($files[$i])).PixelWidth -eq 750+375*$i)
            }
        }
        $other = [Splashcut.AdobeFiles]::ReadPng((MakePng 900))
        $null = [Splashcut.AdobeFiles]::Execute($app,$exe,$other,$false,$false)
        Require ((Digests $files) -ne $applied)
        $bytes = [IO.File]::ReadAllBytes($files[0])
        [IO.File]::WriteAllBytes($files[0],@(0,1))
        Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$null,$false,$true) }
        [IO.File]::WriteAllBytes($files[0],$bytes)
        $null = [Splashcut.AdobeFiles]::Execute($app,$exe,$null,$false,$true)
        Require ((Digests $files) -eq $original)
        $lock = [IO.File]::Open($files[1],'Open','Read','Read')
        try { Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$art,$false,$false) } }
        finally { $lock.Dispose() }
        Require ((Digests $files) -eq $original)
        $backup = Get-ChildItem -LiteralPath $folder -Directory -Filter 'Splashcut.*.original'
        [IO.File]::WriteAllBytes((Join-Path $backup.FullName (Split-Path -Leaf $files[0])),@(1))
        Reject { [Splashcut.AdobeFiles]::Execute($app,$exe,$null,$false,$true) }
        Require ((Digests $files) -eq $original)
        "$app fixture passed preview, check, apply, switch, changed-file refusal, restore and rollback."
    }
    $picker.SelectedIndex = 0
    Wait-Workspace
    Require ($w.FindName('Overlay').Visibility -eq 'Visible' -and $w.FindName('Rail').Children.Count -eq 7)
} finally {
    if ((Split-Path -Parent $root) -eq $temp.TrimEnd('\') -and (Split-Path -Leaf $root) -match '^splashcut-test-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}
