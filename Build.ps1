# Build a portable x64 WPF executable with the Windows .NET Framework compiler.
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$automation = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll'
$icon = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()+'.ico')
Push-Location -LiteralPath $PSScriptRoot
try {
    Add-Type -AssemblyName System.Drawing
    $bitmap = [Drawing.Bitmap]::new(64,64)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([Drawing.Color]::FromArgb(18,19,22))
    $orange = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,112,72))
    foreach ($x in 7,28) {
        $brush = if ($x -eq 7) { [Drawing.Brushes]::White } else { $orange }
        $g.FillPolygon($brush,[Drawing.Point[]]@(
            [Drawing.Point]::new($x,51),[Drawing.Point]::new(($x+16),13),
            [Drawing.Point]::new(($x+29),13),[Drawing.Point]::new(($x+13),51)))
    }
    $out = [IO.File]::Create($icon)
    try { [Drawing.Icon]::FromHandle($bitmap.GetHicon()).Save($out) }
    finally { $out.Dispose(); $g.Dispose(); $bitmap.Dispose(); $orange.Dispose() }

    $images = @(Get-ChildItem -LiteralPath docs\art -File -Filter '*.png' | Sort-Object Name |
        ForEach-Object { "/resource:docs\art\$($_.Name),$($_.Name)" })
    if ($images.Count -ne 21) { throw 'Expected seven designs at three resolutions.' }
    & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /debug- /codepage:65001 "/win32icon:$icon" /out:Splashcut.exe `
        "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" `
        "/r:$fx\System.Xaml.dll" "/r:$automation" /resource:desktop\Window.xaml,Window.xaml /resource:Splashcut.ps1,Splashcut.ps1 `
        @images desktop\Desktop.cs desktop\Installer.cs desktop\AdobeFiles.cs SplashResources.cs
    if ($LASTEXITCODE) { throw 'Splashcut compilation failed.' }
    Get-FileHash -LiteralPath Splashcut.exe
} finally {
    Pop-Location
    if (Test-Path -LiteralPath $icon) { Remove-Item -LiteralPath $icon }
}
